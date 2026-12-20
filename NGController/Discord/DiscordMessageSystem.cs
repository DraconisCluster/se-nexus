using Discord;
using Discord.WebSocket;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NGController.Configs;
using NGController.Services;
using NGController.SQL;
using NGController.SQL.Tables;
using NLog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NGController.Discord
{
    public class DiscordMessageSystem
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private System.Timers.Timer _msgTimer;

        private Random rand = new Random(getSeed());
        private static int getSeed()
        {
            var now = DateTime.UtcNow;
            return now.Year + now.Month + now.Day + now.Hour + now.Minute + now.Second + now.Millisecond;
        }

        private readonly DiscordSocketClient _client;
        public BaseDiscordConfig Configs => ConfigService.DiscordConfigs;

        public BaseConfig BaseConfigs => ConfigService.MainConfigs;

        public ControllerConfigService ConfigService { get; }

        private readonly ControllerSQLService _database;
        private Dictionary<int, ulong> allKeys = new Dictionary<int, ulong>();

        private readonly ConcurrentQueue<DiscordAPIMessage> IncomingMessageQueue = new ConcurrentQueue<DiscordAPIMessage>();

        public DiscordMessageSystem(ControllerSQLService database, ControllerConfigService configService, DiscordSocketClient client)
        {
            _database = database;
            ConfigService = configService;
            _client = client;
            _msgTimer = new System.Timers.Timer(1000);
            _msgTimer.AutoReset = false;
            _msgTimer.Elapsed += _msgTimer_Elapsed;
            _msgTimer.Start();
        }

        private async void _msgTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            /*
             *  
             *  Method loops through queue and sorts to a dictionary.
             *  
             */

            Dictionary<ulong, List<DiscordAPIMessage>> sortedMessages = new Dictionary<ulong, List<DiscordAPIMessage>>();
            while (IncomingMessageQueue.TryDequeue(out var message))
            {
                if (sortedMessages.ContainsKey(message.ChannelID))
                {
                    sortedMessages[message.ChannelID].Add(message);
                }
                else
                {
                    sortedMessages.Add(message.ChannelID, new List<DiscordAPIMessage>() { message });
                }
            }


            //Loop through dictionary so we can combine
            foreach (var kvp in sortedMessages)
            {
                try
                {
                    ITextChannel channel = await _client.GetChannelAsync(kvp.Key) as ITextChannel;
                    if (channel == null)
                    {
                        Log.Warn($"Channel: {kvp.Key} doesnt exist or is not a valid text channel");
                        continue;
                    }

                    //All Messages
                    for (int i = 0; i < kvp.Value.Count; i++)
                    {
                        await kvp.Value[i].TrySendMessage(channel, i == kvp.Value.Count - 1);
                    }

                }
                catch (Exception ex)
                {
                    Log.Fatal(ex);
                }
            }

            _msgTimer.Start();
        }


        /* Called when _client receives a msg */
        public async Task ProcessIncomingDiscordMsg(SocketMessage msg)
        {
            if (msg.Author.Id == _client.CurrentUser.Id)
                return;




            /* Check to see if this is a discord or global chat config channel */
            var group = BaseConfigs.ConfiguredServers.Where(x => x.DiscordGlobalChatID == msg.Channel.Id || x.DiscordAdminChatID == msg.Channel.Id);
            if (group.Any())
            {
                foreach (var config in group)
                {
                    if (config.DiscordAdminChatID == msg.Channel.Id)
                    {
                        //If Admin Chat

                        if (!TryGetTorchCommand(config, msg.Content, out TorchCommandMsg TochMsg))
                            continue;


                        TochMsg.SetDiscordCommandParameters(msg.Author.Id, msg.Channel.Id);
                        TochMsg.Publish(NexusAPI.Structures.MessageType.TorchCommand, config.ServerID);
                        Log.Warn("Message is torch command");
                    }
                    else
                    {
                        //If Global Chat
                        var guildChannel = msg.Channel as SocketGuildChannel;
                        if (guildChannel == null)
                            return;

                        var guild = guildChannel.Guild;
                        var guildUser = guild.GetUser(msg.Author.Id);
                        string username = guildUser?.Nickname ?? msg.Author.GlobalName ?? msg.Author.Username;

                        ChatSyncMessage ChatMsg = new ChatSyncMessage();
                        ChatMsg.AuthorDisplayName = $"[D] {username}";
                        ChatMsg.Text = msg.Content;
                        ChatMsg.Channel = 0; //Global
                        ChatMsg.Color = 4282578293;



                        ChatMsg.Publish(NexusAPI.Structures.MessageType.ChatSync, config.ServerID);
                    }
                }

                return;
            }


            /* See if message is from a faction */
            if (Configs.EnableFactionDiscord && _database.TryOpenConnection(out SqlConnection sql))
            {
                using (sql)
                {
                    FactionDiscordTable found = await sql.GetFactionByChannel(msg.Channel.Id);
                    if (found != null)
                    {
                        ChatSyncMessage ChatMsg = new ChatSyncMessage();
                        ChatMsg.AuthorDisplayName = $"[D] [{found.Tag}] {msg.Author.GlobalName}";
                        ChatMsg.Text = msg.Content;
                        ChatMsg.Channel = 2; //Faction
                        ChatMsg.Color = 4282578293;
                        ChatMsg.TargetId = found.FactionID;

                        ChatMsg.Publish(NexusAPI.Structures.MessageType.ChatSync, 0);


                    }
                }
                
            }


            return;
        }




        public void StartNetworking()
        {
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.DiscordLink, processMsg);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.TorchCommand, ProcessTorchResponse);
        }

        public async Task ProcessIncomingServerChat(byte fromServer, ChatSyncMessage msg)
        {
            DiscordAPIMessage QueingMsg;
            string message = string.Empty;


            switch (msg.Channel)
            {
                case 0: //Global Chat
                    if (!ConfigService.TryGetServer(fromServer, out Server server) || server.DiscordGlobalChatID == 0)
                        return;

                    message = $"**{msg.AuthorDisplayName}**: {msg.Text}";
                    QueingMsg = new DiscordAPIMessage(server.DiscordGlobalChatID, message);
                    IncomingMessageQueue.Enqueue(QueingMsg);
                    break;


                case 2: //Faction Chat
                    if(!_database.TryOpenConnection(out SqlConnection sql))
                        return;
                    using (sql)
                    {
                        FactionDiscordTable faction = await sql.GetFactionByID(msg.TargetId);
                        if (faction == null)
                            return;

                        message = $"**[{faction.Tag}] {msg.AuthorDisplayName}**: {msg.Text}";
                        QueingMsg = new DiscordAPIMessage(faction.DiscordChannelID, message);
                    }

                    IncomingMessageQueue.Enqueue(QueingMsg);
                    break;


                case 6: //ModAPI
                    QueingMsg = new DiscordAPIMessage(msg.TargetDiscordChannel, msg.Text, msg.IsEmbed, msg.EmbedTitle, msg.EmbedFooter);
                    IncomingMessageQueue.Enqueue(QueingMsg);
                    break;

                default:

                    return;



            }
        }



        private void ProcessTorchResponse(Msg obj)
        {
            if (!obj.GetMessage(out TorchCommandMsg msg) || !Configs.EnableDiscord)
                return;

            DiscordAPIMessage api = new DiscordAPIMessage(msg, obj.fromServer);
            IncomingMessageQueue.Enqueue(api);
            Log.Info("Received Command Reply!");
        }

        private async Task<bool> processMsg(Msg Received)
        {
            if (!Configs.EnableDiscord)
                return false;


            if (!Received.GetMessage(out DLinkMessage msg))
                return false;


            switch (msg.messageType)
            {
                case DLinkMessage.DLinkMessageType.dLink:
                    ProcessDLink(msg);
                    break;


                case DLinkMessage.DLinkMessageType.dFaction:
                    ProcessFactionLink(msg);
                    break;

                default:
                    Log.Error("Unknown message type!");
                    break;

            }

            Received.UpdateMessageData(msg);
            return true;
        }

        private bool TryGetTorchCommand(Server Server, string CommandMessage, out TorchCommandMsg msg)
        {
            msg = null;
            if (string.IsNullOrEmpty(CommandMessage) || CommandMessage.Length < 1)
                return false;

            List<string> stringList = Server.DiscordCommandPrefixes.Split(',').ToList();

            if (stringList.Count == 0)
                return false;

            string cmd = string.Empty;
            foreach (var item in stringList)
            {
                if (!CommandMessage.StartsWith(item))
                    continue;


                cmd = CommandMessage.Substring(item.Length).Trim();
                break;
            }


            if (string.IsNullOrEmpty(cmd))
                return false;


            msg = new TorchCommandMsg(cmd);
            return true;
        }


        #region DiscordLinking & Faction Linking
        private void ProcessDLink(DLinkMessage msg)
        {
            if (!_database.TryOpenConnection(out SqlConnection sql))
            {
                msg.response = $"DATABASE ERROR";
                return;
            }

            using (sql)
            {
                if (!allKeys.TryGetValue(msg.passKey, out ulong discordID))
                {
                    msg.response = $"Failed to find specified code of {msg.passKey}!";
                }
                else
                {
                    IdentityTable s = sql.IdentityTables.Find(msg.steamID);
                    if (s == null)
                    {
                        msg.response = $"Your steamID is not registered in SQL!";
                    }
                    else
                    {
                        if (s.DiscordID != 0)
                        {
                            msg.response = $"You have already registered this account to discord. ID:{s.DiscordID}";
                            return;
                        }


                        msg.response = $"Successfully registered!";
                        s.DiscordID = discordID;
                        sql.SaveChanges();
                    }
                }
            }
               

        }

        public int newDiscordLinkRequest(ulong discordID)
        {
            int number = rand.Next(100000, 999999);
            if (allKeys.ContainsKey(number))
            {
                allKeys[number] = discordID;
                return number;
            }
            else
            {
                allKeys.Add(number, discordID);
                return number;
            }
        }

        private void ProcessFactionLink(DLinkMessage msg)
        {
            msg.response = "NOT IMPLEMENTED";
        }

        public void AddMessageToQueue(DiscordAPIMessage msg)
        {
            if (msg == null)
                return;
            IncomingMessageQueue.Enqueue(msg);
        }
        #endregion


    }
}
