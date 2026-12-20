using NetMQ;
using NetMQ.Sockets;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace NexusAPI.Networking
{
    public class NetPublisher : IDisposable
    {
        public static Logger Log = LogManager.GetCurrentClassLogger();

        /*
         *  This class is used on controller and on torch instances themselves
         *  
         *  NetPublisher handles all outbound connections and messages
         * 
         * 
         */

        private ushort subSyncPort;
        private ushort pubSyncPort;
        private string targetIP;
        public static byte thisID;
        private bool debugState;
        private bool dispose = false;

        private bool isEncrypted = false;
        private string encryptionKey;

        private static ConcurrentQueue<NetMQMessage> MessageQueue = new ConcurrentQueue<NetMQMessage>();
        private static string staticEncryptionKey = string.Empty;
        private static bool staticIsEncrypted = false;

        public NetPublisher(string IP, ushort subPort, ushort pubPort, byte thisServerID) 
        {
            this.subSyncPort = subPort;
            this.pubSyncPort = pubPort;
            thisID = thisServerID;
            this.targetIP = IP;

            StartPublisher();
        }

        /// <summary>
        /// Set the encryption key for this publisher instance
        /// </summary>
        /// <param name="encryptionKey">GUID format encryption key</param>
        public void SetEncryptionKey(string encryptionKey)
        {
            if (string.IsNullOrWhiteSpace(encryptionKey))
            {
                Log.Warn("Encryption key is empty or null. Network traffic will not be encrypted.");
                isEncrypted = false;
                staticIsEncrypted = false;
                return;
            }

            this.encryptionKey = encryptionKey;
            staticEncryptionKey = encryptionKey;
            isEncrypted = true;
            staticIsEncrypted = true;
            Log.Info("Network encryption enabled for publisher");
        }

        public void SetDebug(bool state = true)
        {
            this.debugState = state;
        }

        public void SetEncryption(string key)
        {
            this.encryptionKey = key;

            if (string.IsNullOrEmpty(encryptionKey))
            {
                Log.Warn("Your encryption is empty!");
                return;
            }

            isEncrypted = true;
        }

        private void StartPublisher()
        {
            Task.Run(() => RunPublisher());
        }

        private void RunPublisher()
        {
            try
            {
                InitializePublisher();
            }
            catch (Exception ex)
            {
                Log.Fatal($"Publisher thread crashed: {ex}");
            }
        }


        private void InitializePublisher()
        {
            Log.Info($"Attempting connection at -> {targetIP}:{pubSyncPort}");
            using (var pubSocket = new PublisherSocket($">tcp://{targetIP}:{pubSyncPort}"))
            {
                pubSocket.Options.SendHighWatermark = 25;
                Log.Info("Publisher socket initialized successfully.");

                while (!dispose)
                {
                    if (MessageQueue.TryDequeue(out NetMQMessage Result))
                    {
                        pubSocket.SendMultipartMessage(Result);
                    }
                    else
                    {
                        Thread.Sleep(5);
                    }
                }
            }
        }


        private static bool PublishMsg(Msg Data, byte targetID, string encryptionKey = null)
        {
            Data.toServer = targetID;
            MessageQueue.Enqueue(NetUtils.getMultipartMsg(Data, targetID, encryptionKey));
            return true;
        }

        public static bool PublishMsg(Msg Data)
        {
            if (Data.toServers.Count == 0 && Data.toServer != 0)
                return PublishMsg(Data, Data.toServer, staticIsEncrypted ? staticEncryptionKey : null);

            foreach (var server in Data.toServers)
            {
                if(!PublishMsg(Data, server, staticIsEncrypted ? staticEncryptionKey : null))
                {
                    return false;
                }
            }

            return true;
        }

        

        public void Dispose()
        {
            dispose = true;
        }
    }

    
}
