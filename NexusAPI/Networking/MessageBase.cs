using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace NexusAPI.Networking
{

    public abstract class MessageBase
    {
        /*  Message base is the underlying class type for any sync message. It can provide the following:
         *  
         *  - Utility functions to send
         *  - Extra Configs for any message base to access
         *  - Any message metadata that needs to be sent along with the base message
         * 
         * 
         * 
         */


        public MessageBase() 
        { 
        }


        private static Logger _Log = LogManager.GetCurrentClassLogger();

        private Type GetDerivedType()
        {
            Type baseType = GetType();
            Assembly assembly = Assembly.GetAssembly(baseType);
            Type[] derivedTypes = assembly.GetTypes().Where(type => type.IsSubclassOf(baseType)).ToArray();
            if (derivedTypes.Length == 1)
            {
                return derivedTypes[0];
            }
            else
            {
                throw new InvalidOperationException("Multiple or no derived types found.");
            }
        }



        public void Publish(ushort channel, byte toServer = 0)
        {
            try
            {

                Msg msg = new Msg();
                object dynamicObj = Convert.ChangeType(this, this.GetType());
                msg.Data = NetUtils.Serialize(dynamicObj);
                msg.PublishChannel = channel;
                msg.toServers.Add(toServer);
                msg.fromServer = NetPublisher.thisID;
                msg.typeName = this.GetType().FullName;
                msg.msgSent = DateTime.UtcNow;

                NetPublisher.PublishMsg(msg);

            }catch(Exception ex)
            {
                _Log.Fatal(ex);
            }
        }

        /// <summary>
        /// Server 0 is ALL servers. 1 is Controller
        /// </summary>
        /// <param name="type"></param>
        /// <param name="toServer"></param>
        public void Publish(MessageType type, byte toServer = 0)
        {
            this.Publish((ushort)type, toServer);
        }


        public void Publish(ushort channel, IEnumerable<byte> toServers)
        {
            try
            {
                Msg msg = new Msg();
                object dynamicObj = Convert.ChangeType(this, this.GetType());
                
                
                msg.Data = NetUtils.Serialize(dynamicObj);

                msg.PublishChannel = channel;
                msg.toServers.AddRange(toServers);
                msg.fromServer = NetPublisher.thisID;
                msg.typeName = this.GetType().FullName;
                msg.msgSent = DateTime.UtcNow;

                NetPublisher.PublishMsg(msg);

            }catch(Exception ex) 
            {
                _Log.Fatal(ex);
            }
            
        }

        public void Publish(MessageType type, IEnumerable<byte> toServers)
        {
            this.Publish(type, toServers);
        }





        public void Subscribe(MessageType type, Action<Msg> onReceive)
        {
            Subscribe((ushort)type, onReceive);
        }

        public bool Subscribe(ushort type, Action<Msg> onReceive)
        {
            return NetSubscriber.TrySubscribe(type, onReceive);
        }

        /// <summary>
        /// Sends a message to the controller and awaits a reply
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="type">Direct Message Type</param>
        /// <param name="onReply">Function that happens when we received our message from the controller</param>
        /// <returns></returns>
        public Task<T> DirectSendToController<T>(DirectMsgType type, Func<Msg, bool, T> onReply)
        {
            Msg msg = new Msg();


            object dynamicObj = Convert.ChangeType(this, this.GetType());


            msg.Data = NetUtils.Serialize(dynamicObj);
            msg.fromServer = NetPublisher.thisID;
            msg.typeName = this.GetType().FullName;
            msg.PublishChannel = (ushort)MessageType.RequestReplyChannel;
            msg.RequestChannel = (ushort)type;
            msg.toServer = 1;
            msg.msgSent = DateTime.UtcNow;
            msg.IsRequest = true;
           

            return NetRequestReply.SendMsg(msg, onReply);
        }

        public byte[] Serialize()
        {
            object dynamicObj = Convert.ChangeType(this, this.GetType());
            return NetUtils.Serialize(dynamicObj);
        }

        public Task<T> DirectSendToServer<T>(DirectMsgType type, Func<Msg, bool, T> onReply, ServerNet server) where T : class
        {

            Msg msg = new Msg();

            object dynamicObj = Convert.ChangeType(this, this.GetType());


            msg.Data = NetUtils.Serialize(dynamicObj);
            msg.fromServer = NetPublisher.thisID;
            msg.typeName = this.GetType().FullName;
            msg.PublishChannel = (ushort)MessageType.RequestReplyChannel;
            msg.RequestChannel = (ushort)type;
            msg.toServer = server.ServerID;
            msg.msgSent = DateTime.UtcNow;
            msg.IsRequest = true;

            

            return NetRequestReply.SendMsg(msg, onReply);
        }

        public Task<T> DirectSendToServer<T>(DirectMsgType type, Func<Msg, bool, T> onReply, byte toServerID) where T : class
        {

            Msg msg = new Msg();

            object dynamicObj = Convert.ChangeType(this, this.GetType());


            msg.Data = NetUtils.Serialize(dynamicObj);
            msg.fromServer = NetPublisher.thisID;
            msg.typeName = this.GetType().FullName;
            msg.PublishChannel = (ushort)MessageType.RequestReplyChannel;
            msg.RequestChannel = (ushort)type;
            msg.toServer = toServerID;
            msg.msgSent = DateTime.UtcNow;
            msg.IsRequest = true;



            return NetRequestReply.SendMsg(msg, onReply);
        }


        /* For req / Reply */
        public Msg getMsg(ushort channel, byte toServer)
        {
            Msg msg = new Msg();

            msg.Data = NetUtils.Serialize(this);
            msg.PublishChannel = channel;
            msg.toServers.Add(toServer);
            msg.fromServer = NetPublisher.thisID;
            msg.typeName = this.GetType().FullName;

            return msg;
        }



        
    }
}
