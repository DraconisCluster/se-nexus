using System;
﻿

using NexusAPI.Structures;
using NexusAPI.Attributes;
using System.Collections.ObjectModel;


namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class BaseDiscordConfig : ConfigModelBase
    {
        private bool _EnableDiscord = true;
        public bool EnableDiscord { get => _EnableDiscord; set => SetValue(ref _EnableDiscord, value); }

        private string _BotToken = "";
        public string BotToken { get => _BotToken; set => SetValue(ref _BotToken, value); }

        private bool _AllowBotResponsesIngame = false;
        public bool AllowBotResponsesIngame { get => _AllowBotResponsesIngame; set => SetValue(ref _AllowBotResponsesIngame, value); }


        private bool _AllowPlayerPings = true;
        public bool AllowPlayerPings { get => _AllowPlayerPings; set => SetValue(ref _AllowPlayerPings, value); }


        private bool _AllowRolePings = true;
        public bool AllowRolePings { get => _AllowRolePings; set => SetValue(ref _AllowRolePings, value); }


        private int _PingLimit = 3;
        public int PingLimit { get => _PingLimit; set => SetValue(ref _PingLimit, value); }


        private bool _EnableFactionDiscord = false;
        public bool EnableFactionDiscord { get => _EnableFactionDiscord; set => SetValue(ref _EnableFactionDiscord, value); }

        private bool _EnablePlayerJoinLeaveMessages = false;
        public bool EnablePlayerJoinLeaveMessages { get => _EnablePlayerJoinLeaveMessages; set => SetValue(ref _EnablePlayerJoinLeaveMessages, value); }


        private bool _EnableDLink = true;
        public bool EnableDLink { get => _EnableDLink; set => SetValue(ref _EnableDLink, value); }


        private bool _FactionLinkWhitelist = true;
        public bool FactionLinkWhitelist { get => _FactionLinkWhitelist; set => SetValue(ref _FactionLinkWhitelist, value); }

        private string _CustomFactionLinkResponse = "";
        public string CustomFactionLinkResponse { get => _CustomFactionLinkResponse; set => SetValue(ref _CustomFactionLinkResponse, value); }



        private ObservableCollection<string> _whitelistMentions = new ObservableCollection<string>();
        public ObservableCollection<string> whitelistMentions { get => _whitelistMentions; set => SetValue(ref _whitelistMentions, value); }




        /* D-Link Configs */
        private string _CommunityName = "MyNewCommunity";
        public string CommunityName { get => _CommunityName; set => SetValue(ref _CommunityName, value); }

        private ulong _GrantDiscordRoleID = 0;
        public ulong GrantDiscordRoleID { get => _GrantDiscordRoleID; set => SetValue(ref _GrantDiscordRoleID, value); }

        private bool _GrantInGameScripter = true;
        public bool GrantInGameScripter { get => _GrantInGameScripter; set => SetValue(ref _GrantInGameScripter, value); }

        private int _SelectedScript = 1;
        public int SelectedScript { get => _SelectedScript; set => SetValue(ref _SelectedScript, value); }

        private string _CustomDiscordResponse = "Hello there {PLAYERNAME}! Welcome to ...! \n \n By linking your discord, you will get ingame scripter access and a special role in our discord. Please read the following rules " +
            "when using scripts: \n 1. \n 2. \n 3.";
        public string CustomDiscordResponse { get => _CustomDiscordResponse; set => SetValue(ref _CustomDiscordResponse, value); }
    }
}
