using NLog;
using Sandbox;
using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace NGPlugin.Utilities
{
    public static class AsyncInvoke
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        public static void InvokeSync(Func<Task> action)
        {
            Task.Run(action).GetAwaiter().GetResult();
        }
        public static T InvokeSync<T>(Func<Task<T>> action)
        {
            return Task.Run(action).GetAwaiter().GetResult();
        }

        public static Task InvokeAsync(Action action, [CallerMemberName] string caller = "Nexus")
        {


            //Jimm thank you. This is the best
            var ctx = new TaskCompletionSource<object>();
           

            MySandboxGame.Static.Invoke(() =>
            {
                try
                {

                    action.Invoke();
                    ctx.SetResult(null);
                    ctx.Task.ContinueWith(task => task.Dispose());
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                    ctx.SetException(e);
                }

            }, caller);
            return ctx.Task;
        }

        public static Task<T> InvokeAsync<T>(Func<T> action, [CallerMemberName] string caller = "Nexus")
        {


            //Jimm thank you. This is the best
            var ctx = new TaskCompletionSource<T>();
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    ctx.SetResult(action.Invoke());
                    ctx.Task.ContinueWith(task => task.Dispose());
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                    ctx.SetException(e);
                }

            }, caller);
            return ctx.Task;
        }

        public static Task<T2> InvokeAsync<T1, T2>(Func<T1, T2> action, T1 arg, [CallerMemberName] string caller = "Nexus")
        {
            //Jimm thank you. This is the best
            var ctx = new TaskCompletionSource<T2>();
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    ctx.SetResult(action.Invoke(arg));
                    ctx.Task.ContinueWith(task => task.Dispose());
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                    ctx.SetException(e);
                }

            }, caller);
            return ctx.Task;
        }

        public static Task<T3> InvokeAsync<T1, T2, T3>(Func<T1, T2, T3> action, T1 arg, T2 arg2, [CallerMemberName] string caller = "Nexus")
        {
            //Jimm thank you. This is the best
            var ctx = new TaskCompletionSource<T3>();
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    ctx.SetResult(action.Invoke(arg, arg2));
                    ctx.Task.ContinueWith(task => task.Dispose());
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                    ctx.SetException(e);
                }

            }, caller);
            return ctx.Task;
        }

        public static Task<T4> InvokeAsync<T1, T2, T3, T4>(Func<T1, T2, T3, T4> action, T1 arg, T2 arg2, T3 arg3, [CallerMemberName] string caller = "Nexus")
        {
            //Jimm thank you. This is the best
            var ctx = new TaskCompletionSource<T4>();
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    ctx.SetResult(action.Invoke(arg, arg2, arg3));
                    ctx.Task.ContinueWith(task => task.Dispose());
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                    ctx.SetException(e);
                }

            }, caller);
            return ctx.Task;
        }


    }
}
