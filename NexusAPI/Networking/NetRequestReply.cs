using NetMQ;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NexusAPI.Networking
{
    public class NetRequestReply : IDisposable
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private static Random randomGen = new Random();

        private bool dispose = false;
        private bool debug = false;
        private byte ServerId = 0;



        private static TimeSpan msgTimeout;
        private NetSubscriber subscriber;


        private static Dictionary<ushort, RequestReplyMsg> MessageQueue = new Dictionary<ushort, RequestReplyMsg>();
        private static Dictionary<ushort, Func<Msg, Task<bool>>> ReqRep = new Dictionary<ushort, Func<Msg, Task<bool>>>();



        public NetRequestReply(NetSubscriber subscriber, NetPublisher publisher, byte ServerID) 
        {
            this.ServerId = ServerID;
            this.subscriber = subscriber;
            Init();
        }

        private void Init()
        {
            msgTimeout = TimeSpan.FromSeconds(10);

            NetSubscriber.TrySubscribe(MessageType.RequestReplyChannel, RequestReceived);
        }

        private async void RequestReceived(Msg received)
        {
            //We dont know if this after we have a reply, or if this is the reply request
            if (received.IsRequest)
            {
                /* We need to process this request on this server then re-publish a reply */
                received.IsRequest = false;

                if(!ReqRep.TryGetValue(received.RequestChannel, out Func<Msg, Task<bool>> func))
                {
                    //No Channel defined
                    return;
                }

                bool Success = false;
                byte fromServerID = received.fromServer;
                ushort reqrepkey = received.reqreplykey;

                try
                {
                    //Gets the processed message from the function
                    Success = await func(received);

                }
                catch (Exception ex)
                {
                    Log.Fatal(ex, $"Failed to validate message function {nameof(func)}");
                    return;
                }

                if (Success == false)
                {
                    Log.Error($"Failed to Process Req-Rep on {received.RequestChannel}");
                    return;
                }

                //Send to server that this message came from
                received.toServer = fromServerID;
                received.fromServer = this.ServerId;
                received.reqreplykey = reqrepkey;

                received.Publish();




            }
            else
            {
                /* We have our response back */
                if (!MessageQueue.TryGetValue(received.reqreplykey, out RequestReplyMsg result))
                    return;



                MessageQueue.Remove(received.reqreplykey);
                result.ReceivedMsg = received;
                result.ProcessAction(true);
                

            }


          

        }



        private async void Socket_ReceiveReady(object sender, NetMQSocketEventArgs e)
        {
            NetMQMessage received = null;
            e.Socket.TryReceiveMultipartMessage(msgTimeout, ref received);

            if (!Msg.TryGetUnderlyingMessage(received, out Msg msg))
                return;


            if (!ReqRep.TryGetValue(msg.PublishChannel, out Func<Msg, Task<bool>> func))
            {
                Log.Fatal($"No ReqRep functions defined for channel {msg.PublishChannel}");
                return;
            }

            bool Success = false;
            try
            {
                //Gets the processed message from the function
                Success = await func(msg);

            }catch(Exception ex)
            {
                Log.Fatal(ex, $"Failed to validate message function {nameof(func)}");
                return;
            }

            if(Success == false)
            {
                Log.Error($"Failed to Process Req-Rep on {msg.PublishChannel}");
                return;
            }

            if (msg.toServers.Count > 1)
            {
                Log.Fatal($"Cannot send reply to more than one server on channel {msg.PublishChannel}");
            }else if(msg.toServers.Count == 0)
            {
            }



            //Send repy
            e.Socket.TrySendMultipartMessage(msgTimeout, NetUtils.getMultipartMsg(msg, msg.fromServer));
        }



        //How requests should be sent to other servers


        public static bool TrySubscribe(DirectMsgType channel, Func<Msg, Task<bool>> actionMsg)
        {
            return TrySubscribe((ushort)channel, actionMsg);
        }




        public static bool TrySubscribe(ushort channel, Func<Msg, Task<bool>> actionMsg)
        {
            if (actionMsg is null)
                return false;

            try
            {
                if (!ReqRep.TryGetValue(channel, out Func<Msg, Task<bool>> value))
                {
                    ReqRep.Add(channel, actionMsg);
                }
                else
                {
                    value += actionMsg;
                    Log.Warn("There are more than one actions assigned to this channel! Is this intended?");
                }
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, $"Failed to subscribe to channel {channel}!");
                return false;
            }

            return true;
        }

        public static Task<T> SendMsg<T>(Msg message, Func<Msg, bool, T> received)
        {




            RequestReplyMsg reply = new RequestReplyMsg();
            reply.targetID = message.toServer;
            reply.reqreplykey = GetRandomID();

            message.reqreplykey = reply.reqreplykey;


            Func<Msg, bool, object> objectDelegate = (msg, flag) =>
            {
                // Call the original delegate and box the result as an object
                return (object)received(msg, flag);
            };

            reply.ReceivedAction = objectDelegate;


            MessageQueue.Add(message.reqreplykey, reply);
           

            NetPublisher.PublishMsg(message);


            return reply.RunWithTimeout(reply.completionSource, msgTimeout).ContinueWith(t => (T)t.Result);
        }


        public void SetDebug(bool state = false)
        {
            this.debug = state;
        }

        public static ushort GetRandomID()
        {
            return (ushort)randomGen.Next(ushort.MinValue, ushort.MaxValue);
        }
        



        public void Dispose()
        {
            dispose = true;
           
        }

        public class RequestReplyMsg
        {
            public Msg ReceivedMsg { get; set; }

            public Func<Msg, bool, object> ReceivedAction { get; set; }

            public TaskCompletionSource<dynamic> completionSource = new TaskCompletionSource<dynamic>();

            public byte targetID { get; set; }
            public ushort reqreplykey { get; set; }


            public void ProcessAction(bool receivedSuccess)
            {
                MessageQueue.Remove(reqreplykey);

                object result = ReceivedAction.Invoke(ReceivedMsg, receivedSuccess);
                completionSource.SetResult(result);
            }


            public async Task<T> RunWithTimeout<T>(TaskCompletionSource<T> completionSource, TimeSpan timeout)
            {
                // Create a timeout task
                var timeoutTask = Task.Delay(timeout);

                // Create a task that runs when the TaskCompletionSource is completed
                var userTask = completionSource.Task.ContinueWith(t =>
                {
                    if (t.IsFaulted)
                    {
                        return default(T);
                    }
                    else if (t.IsCanceled)
                    {
                        Log.Fatal("Task was cancelled");
                        return default(T);
                    }
                    return t.Result;
                });


                // Wait for either the userTask or the timeoutTask to complete
                var completedTask = await Task.WhenAny(userTask, timeoutTask);

                // If the completed task is the timeoutTask, throw a TimeoutException
                if (completedTask == timeoutTask)
                {
                    ProcessAction(false);
                    
                }

                // Otherwise, await the userTask to propagate any exceptions and get the result
                return await userTask;
            }
        }
    }
}
