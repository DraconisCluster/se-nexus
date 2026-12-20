using NetMQ;
using NetMQ.Monitoring;
using NetMQ.Sockets;
using NLog;
using System;
using System.Threading.Tasks;

namespace NexusAPI.Networking
{
    public class NetPoller : IDisposable
    {
        /*  This class is only initialized in the controller
         * 
         * 
         */

        private Logger Log = LogManager.GetCurrentClassLogger();
        private ushort subSyncPort;
        private ushort pubSyncPort;
        private Proxy Proxy;
        private NetMQPoller Poller;


        private XPublisherSocket xpubSocket;
        private XSubscriberSocket xsubSocket;


        public NetPoller(ushort subPort, ushort pubPort)
        {
            this.subSyncPort = subPort;
            this.pubSyncPort = pubPort;

            xpubSocket = new XPublisherSocket("@tcp://*:" + subSyncPort);
            xsubSocket = new XSubscriberSocket("@tcp://*:" + pubSyncPort);
            Poller = new NetMQPoller();
        }

        public void Start()
        {
            Task ProxyTast = new Task(() => InitProxy());
            ProxyTast.Start();
        }

        private void InitProxy()
        {
            try
            {

                var pubMonitor = new NetMQMonitor(xpubSocket, "inproc://foo1", SocketEvents.All);
                var subMonitor = new NetMQMonitor(xsubSocket, "inproc://foo2", SocketEvents.All);

                /*
                 * Reverse proxy for receiving then resending messages
                 * Default action is bind (if endpoint doesn't start with '@' or '>')</param>
                 * <example><code>var socket = new XPublisherSocket(">tcp://127.0.0.1:5555,>tcp://127.0.0.1:55556");</code></example>
                 * 
                 */

                // Subscribe to events for publisher side


                pubMonitor.Listening += (s, e) => Log.Warn($"Publisher socket listening on {e.SocketEvent} - {e.Address}");
                subMonitor.Listening += (s, e) => Log.Warn($"Subscriber socket listening on {e.SocketEvent} - {e.Address}");



                Poller.Add(xpubSocket);
                Poller.Add(xsubSocket);

                Proxy = new Proxy(xsubSocket, xpubSocket, poller: Poller);
                Log.Info($"Message Proxy created! Pub: {subSyncPort} Sub: {pubSyncPort}!");
                Poller.RunAsync(); // start the poller loop
                Proxy.Start();
           

            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

        }



        public void Dispose()
        {
            Poller?.Stop();             
            Proxy?.Stop();

            xsubSocket?.Close();
            xpubSocket?.Close();
        }
    }
}
