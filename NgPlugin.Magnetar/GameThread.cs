using System;
using System.Threading;
using Sandbox;

namespace NGPlugin.Utilities
{
    internal static class GameThread
    {
        /// <summary>Runs the action now if this is the game thread, and queues it there otherwise.</summary>
        public static void Run(Action action)
        {
            if (Thread.CurrentThread == MySandboxGame.Static.UpdateThread)
                action();
            else
                MySandboxGame.Static.Invoke(action, "Nexus");
        }

        /// <summary>Like <see cref="Run"/>, but waits. Returns false if the action did not finish in time.</summary>
        public static bool RunBlocking(Action action, TimeSpan timeout)
        {
            if (Thread.CurrentThread == MySandboxGame.Static.UpdateThread)
            {
                action();
                return true;
            }

            Exception error = null;
            // Not disposed: after a timeout the action still sets it
            var done = new ManualResetEventSlim();
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
                finally
                {
                    done.Set();
                }
            }, "Nexus");

            if (!done.Wait(timeout))
                return false;

            if (error != null)
                throw new InvalidOperationException(error.Message, error);

            return true;
        }
    }
}
