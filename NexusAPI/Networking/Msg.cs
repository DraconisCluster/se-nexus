using NetMQ;
using NexusAPI.Utilities;
using NLog;
using ProtoBuf;
using System;
using System.Collections.Generic;
using NexusAPI.Structures;
using System.ComponentModel;

namespace NexusAPI.Networking
{
    [ProtoContract]
    public class Msg
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        /* Msg Class is the internal/public msg construct for sending messages classes with the abstract messagebase
         * 
         * - TimeStamp
         * - FromServer/ToServer
         * - MessageTimeStamp
         * - Message length
         * 
         * 
         * 
         */


        
        public byte fromServer;
        public byte toServer;


        [ProtoMember(01)]
        public ushort PublishChannel;

        [ProtoMember(02)]
        public ushort RequestChannel;

        [ProtoMember(05)]
        private bool isEncoded;

        [ProtoMember(10)]
        public DateTime msgSent { get; set; }

        [ProtoMember(15)]
        public byte[] Data;

        [ProtoMember(20)]
        public string typeName;

        [ProtoMember(25), DefaultValue(typeof(ushort), "0")]
        public ushort handShakeKey = 0;

        [ProtoMember(30), DefaultValue(typeof(ushort), "0")]
        public ushort reqreplykey = 0;

        [ProtoMember(35)]
        public bool IsRequest = false;






        //if message contains multiple servers
        public List<byte> toServers = new List<byte>();


        public DateTime msgReceived { get; set; }

        //After getting the message, store the reference message in the object
        public object msgConstruct;

        //Use time stamp?




        public Msg() { }



        public static bool TryGetUnderlyingMessage(NetMQMessage netmsg, out Msg msg)
        {
            msg = null;

            if (netmsg.FrameCount < 3)
            {
                Log.Fatal($"Networking packet too small! ({netmsg.FrameCount})");
                return false;
            }

            try
            {
                byte[] header = netmsg[0].ToByteArray();
                byte[] fromHeader = netmsg[1].ToByteArray();
                byte[] msgData = netmsg[2].ToByteArray();

                // Attempt decryption if encryption is enabled
                string encryptionKeyGuid = NetSubscriber.GetEncryptionKey();
                if (!string.IsNullOrWhiteSpace(encryptionKeyGuid) && Guid.TryParse(encryptionKeyGuid, out Guid keyGuid))
                {
                    try
                    {
                        msgData = NetUtils.Decrypt(msgData, keyGuid);
                    }
                    catch (Exception decryptEx)
                    {
                        Log.Warn($"Failed to decrypt message - encryption key mismatch or corrupted data");
                        return false;
                    }
                }

                msg = NetUtils.Deserialize<Msg>(msgData);

                if (header.Length < 3)
                {
                    Log.Error($"Networking packet header too small! ({header.Length})");
                    return false;
                }

                msg.toServer = header[0]; //Message Target 0-255

                byte[] channel = new byte[] { header[1], header[2] };
                msg.PublishChannel = BitConverter.ToUInt16(channel, 0); //Message channel 0-ushort
                msg.fromServer = fromHeader[0];

                //Date the message was Received/deserialized;
                msg.msgReceived = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                Log.Warn($"Failed to deserialize network message - data may be corrupt or encrypted with mismatched key: {ex.Message}");
                return false;

            }

            return true;
        }


        public bool GetMessage<T>(out T msg)
        {
            msg = default(T);
            
            Attribute proto = Attribute.GetCustomAttribute(typeof(T), typeof(ProtoContractAttribute));
            if (proto == null)
            {
                Log.Fatal($"Msg received from server {this.fromServer} is missing proto-contract attribute on {typeof(T).FullName}. SentType: {this.typeName}");
                return false;
            }

            try
            {
                if (NetSubscriber.debug)
                {
                    Log.Info($"Attempting to deserialize {this.typeName} into its proper class!");
                }


                msg = NetUtils.Deserialize<T>(this.Data);
            }
            catch
            {

                Log.Error($"Failed to deserialize {this.typeName} into {typeof(T).FullName}. Do these match?");

                return false;
            }


            if (NetSubscriber.debug)
            {
                Log.Info($"Successfully deserialize message structure {msg.GetType()} from server {this.fromServer}");
            }

            return true;
        }


        public static Msg CreateMessage<T>(T data, ushort targetChannel, byte toServer = 0)
        {
            Msg msg = new Msg();
            object dynamicObj = Convert.ChangeType(data, data.GetType());
            msg.Data = NetUtils.Serialize(dynamicObj);
            msg.PublishChannel = targetChannel;
            msg.toServers.Add(toServer);
            msg.fromServer = NetPublisher.thisID;
            msg.typeName = data.GetType().FullName;
            msg.msgSent = DateTime.UtcNow;
            return msg;
        }

        public void Publish()
        {
            NetPublisher.PublishMsg(this); ;
        }

        public void UpdateMessageData<T>(T data)
        {
            this.Data = NetUtils.Serialize(data);
            this.msgSent = DateTime.UtcNow;
            this.fromServer = NetPublisher.thisID;
        }

        

        public MessageType getPubSubType()
        {
            return (MessageType)PublishChannel;
        }

        // Encryption/Decryption is handled transparently in TryGetUnderlyingMessage
        // No additional decryption needed at message level
    }
}
