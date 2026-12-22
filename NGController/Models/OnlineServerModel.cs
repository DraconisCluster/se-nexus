using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using NexusAPI.Structures;
using System;
using System.Collections.Generic;

namespace NGController.Models
{
    public class OnlineServerModel : SharedViewModel
    {
        private OnlineServer _data;
        public OnlineServer Serializable => _data;

        public OnlineServerModel()
        {
            _data = new OnlineServer();
            SetColor("#03A9F4");
        }


        public OnlineServerModel(OnlineServer server)
        {
            _data = server;
            SetColor("#03A9F4");
        }

        public int MissedScans = 0;

        public double _ping;
        public double ping { get => _ping; set => SetValue(ref _ping, value); }

        public string _ServerStatusColor;
        /// <summary>Hex color of the status badge. A string so the model does not depend on WPF; the binding converts it.</summary>
        public string ServerStatusColor { get => _ServerStatusColor; set => SetValue(ref _ServerStatusColor, value); }

        public Queue<double> previousPings = new Queue<double>();

        public byte ServerId 
        { 
            get => _data.ServerId; 
            set => SetValue(x => _data.ServerId = x, value); 
        }

        public ServerStatus status 
        { 
            get => _data.status; 
            set => SetValue(x => _data.status = x, value);
        }

        public TimeSpan upTime 
        { 
            get => _data.upTime; 
            set => SetValue(x => _data.upTime = x, value); 
        }

        public DateTime sentTime
        {
            get => _data.sentTime;
            set => SetValue(x => _data.sentTime = x, value);
        }

        public DateTime receivedTime
        {
            get => _data.ReceivedTime;
            set => SetValue(x => _data.ReceivedTime = x, value);
        }

        public ushort onlinePlayersCount 
        { 
            get => _data.onlinePlayersCount; 
            set => SetValue(x => _data.onlinePlayersCount = x, value); 
        }

        public string gameVersion 
        { 
            get => _data.gameVersion; 
            set => SetValue(x => _data.gameVersion = x, value); 
        }


        public string torchVersion 
        { 
            get => _data.torchVersion; 
            set => SetValue(x => _data.torchVersion = x, value); 
        }

        public float simSpeed 
        { 
            get => _data.simSpeed; 
            set => SetValue(x => _data.simSpeed = x, value); 
        }

        public int totalGrids 
        { 
            get => _data.totalGrids; 
            set => SetValue(x => _data.totalGrids = x, value); }


        public ServerType serverType 
        { 
            get => _data.serverSyncType; 
            set => SetValue(x => _data.serverSyncType = x, value); 
        }

        public string displayName 
        {
            get => _data.displayName;
            set => SetValue(x => _data.displayName = x, value);
        }

        public List<ulong> onlinePlayers
        {
            get => _data.onlinePlayers;
            set => SetValue(x => _data.onlinePlayers = x, value);
        }


        public List<OnlinePlayer> players
        {
            get => _data.Players;
            set => SetValue(x => _data.Players = x, value);
        }


        public void update(OnlineServerModel model)
        {
            this.MissedScans = 0;
            this.ServerId = model.ServerId;
            this.simSpeed = model.simSpeed;
            this.status = model.status;
            this.onlinePlayersCount = model.onlinePlayersCount;
            this.gameVersion = model.gameVersion;
            this.torchVersion = model.torchVersion;
            this.totalGrids = model.totalGrids;
            this.upTime = model.upTime;
            this.displayName = model.displayName;
            this.serverType = model.serverType;
            this.receivedTime = model.receivedTime;
            this.sentTime = model.sentTime;
            this.onlinePlayers = model.onlinePlayers;
            this.players = model.players;

            UpdateStatusColor();
            addNewPing();
            computePingAverage();
        }


        private void computePingAverage()
        {
            double total = 0;
            foreach (var ping in previousPings)
                total += ping;

            ping = Math.Round(total / previousPings.Count, 1);
        }

        private void addNewPing()
        {

           

            int i = 10;
            previousPings.Enqueue((receivedTime - sentTime).TotalMilliseconds);

            if (previousPings.Count > i)
            {
                previousPings.Dequeue();
            }



        }

        private void UpdateStatusColor()
        {
            string Color;
            switch (status)
            {
                
                case ServerStatus.Stopped:
                    Color = "#F44336";
                    break;
                    
                case ServerStatus.Loading:
                    Color = "#FF9800";
                    break;

                case ServerStatus.Running:
                    Color = "#4CAF50";
                    break;

                case ServerStatus.Unloading:
                    Color = "#FFEB3B";
                    break;



                default:
                    Color = "#03A9F4";
                    break;
            }

            SetColor(Color);
        }

        private void SetColor(string Color)
        {
            ServerStatusColor = Color;
        }


    }
}
