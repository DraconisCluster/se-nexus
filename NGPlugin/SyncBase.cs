using Microsoft.Extensions.DependencyInjection;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NexusAPI.Attributes;
using Torch.Managers.PatchManager;
using System.Windows.Media;

namespace NGPlugin
{
    public abstract class SyncBase
    {
        private static Logger _Log = LogManager.GetCurrentClassLogger();


        /* Component Bools */
        public static byte ServerID { get; set; } = 0;
        public static bool isDebug => Main.Config?.debugMode ?? false;


        public SyncBase()
        {
            log = LogManager.GetLogger(GetType().Name);

        }


        public Logger log;

        /// <summary>
        /// Container holding every sync component (one instance per type) and the shared plugin services.
        /// For code that cannot take constructor parameters, such as static Harmony patches.
        /// </summary>
        public static IServiceProvider Services { get; private set; }

        // Lifecycle order: the order the types are declared in the assembly, as before.
        private static readonly List<SyncBase> allSyncs = new List<SyncBase>();
        private static readonly Dictionary<Type, SyncBase> syncsByType = new Dictionary<Type, SyncBase>();

        /* Virtual methods for starting/Stopping/Patching */



        /// <summary>
        /// Initializes the sync component. This is called once when the server starts. Before the server has started.
        /// </summary>
        public virtual void Initialize() { }

        /// <summary>
        /// Started is called when the server has started and all sync components have been initialized.
        /// </summary>
        public virtual void Started() { }

        /// <summary>
        /// Server is stopping, this is called before the server is stopped.
        /// </summary>
        public virtual void Stop() { }

        /// <summary>
        /// Server has loaded, this is called once the server has fully loaded.
        /// </summary>
        public virtual void Loaded() { }

        public virtual void Update60() { }

        public virtual void Update15() { }

        public virtual void Patch(PatchManager patcher) { }

        public virtual bool ShouldRun() { return true; }


        /// <summary>
        /// Finds every direct <see cref="SyncBase"/> subclass in the assembly, registers it as a singleton next to the
        /// shared services added by <paramref name="addSharedServices"/>, and creates them all. A sync component can take
        /// other sync components or shared services as constructor parameters.
        /// </summary>
        public static bool GetAllSyncClasses(Assembly myAssembly, byte thisServerID, Action<IServiceCollection> addSharedServices)
        {
            ServerID = thisServerID;
            bool success = true;
            Type baseType = typeof(SyncBase);
            int failedcount = 0;

            List<Type> syncTypes = myAssembly.GetTypes().Where(t => t.BaseType == baseType).ToList();

            ServiceCollection services = new ServiceCollection();
            addSharedServices?.Invoke(services);
            foreach (Type type in syncTypes)
                services.AddSingleton(type);

            Services = services.BuildServiceProvider();

            foreach (Type type in syncTypes)
            {
                try
                {
                    SyncBase s = (SyncBase)Services.GetRequiredService(type);
                    allSyncs.Add(s);
                    syncsByType[type] = s;

                    if(isDebug)
                        _Log.Info($"ActivatedType: {type.Name} BASE: {type.BaseType}");

                }
                catch (Exception ex)
                {
                    failedcount++;

                    _Log.Fatal(ex, $"{type.FullName} failed to load!");
                    success = false;
                }
            }

            _Log.Info($"Collected {allSyncs.Count} sync classes! {failedcount} classes failed! ");




            return success;
        }

        public static bool InitializeAll()
        {
            bool success = true;
            foreach (SyncBase sync in allSyncs)
            {
                if (!sync.ShouldRun())
                    continue;

                try
                {
                    sync.Initialize();

                    if (isDebug)
                        _Log.Info($"InitializedType: {sync.GetType()}", Brushes.Coral);

                }
                catch (Exception ex)
                {
                    success = false;
                    _Log.Fatal($"Failed to initialize {sync.GetType()}");
                }
            }

            return success;

        }


        public static bool StartAll()
        {
            bool success = true;
            foreach (SyncBase sync in allSyncs)
            {
                if (!sync.ShouldRun())
                    continue;

                try
                {
                    sync.Started();

                    if (isDebug)
                        _Log.Info($"StartedType: {sync.GetType()}", Brushes.Coral);

                }
                catch (Exception ex)
                {
                    success = false;
                    _Log.Fatal($"Failed to initialize {sync.GetType()} \n {ex}");
                }
            }

            return success;

        }

        public static bool StopAll() 
        {
            bool success = true;
            foreach (SyncBase sync in allSyncs)
            {
                try
                {
                    sync.Stop();

                    if (isDebug)
                        _Log.Info($"StoppedType: {sync.GetType()}");

                }
                catch (Exception ex)
                {
                    success = false;
                    _Log.Fatal($"Failed to stop {sync.GetType()} \n {ex}");
                }
            }

            return success;
        }

        public static bool LoadedAll()
        {
            bool success = true;
            foreach (SyncBase sync in allSyncs)
            {
                if (!sync.ShouldRun())
                    continue;

                try
                {
                    sync.Loaded();

                    if (isDebug)
                        _Log.Info($"LoadedType: {sync.GetType()}", Brushes.Coral);

                }
                catch (Exception ex)
                {
                    success = false;
                    _Log.Fatal($"Failed to call Load {sync.GetType()} \n {ex}");
                }
            }

            return success;
        }


        public static void UpdateAll60()
        {
            foreach (SyncBase sync in allSyncs)
            {
                try
                {
                    sync.Update60();
                }
                catch (Exception ex)
                {
                    _Log.Fatal(ex, $"Failed to update {sync.GetType()}");
                }
            }
        }

        public static void UpdateAll15()
        {
            foreach (SyncBase sync in allSyncs)
            {
                try
                {
                    sync.Update15();
                }
                catch (Exception ex)
                {
                    _Log.Fatal(ex, $"Failed to update {sync.GetType()} \n {ex}");
                }
            }
        }


        public static bool PatchAll(PatchManager manager)
        {
            bool success = true;



            PatchContext ctx = manager.AcquireContext();
            _Log.Info("Attempting to Patch all Classes", Brushes.Coral);

            int count = 0;
            foreach (SyncBase sync in allSyncs)
            {
                if (!sync.ShouldRun())
                    continue;

                try
                {

                    sync.Patch(manager);
                    tryPatchClass(sync.GetType(), ctx);
                    count++;

                    if (isDebug)
                        _Log.Info($"PatchedType: {sync.GetType()}", Brushes.Coral);

                }
                catch (Exception ex)
                {
                    success = false;
                    _Log.Fatal($"Failed to Patch {sync.GetType()} \n {ex}");
                }
            }


            if(success)
                _Log.Info($"Patched {count} Sync Components!", Brushes.Coral);

            return success;
        }



        public static bool tryPatchClass(Type syncType, PatchContext context)
        {

            MethodInfo[] methods = syncType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);


            int successfulPatches = 0;
            foreach (MethodInfo method in methods)
            {
                PatchPrefix prefixAtt = method.GetCustomAttribute<PatchPrefix>();
                PatchPostfix postAtt = method.GetCustomAttribute<PatchPostfix>();
                PatchAttribute patchAttribute = method.GetCustomAttribute<PatchAttribute>();

                //Skip methods
                if (patchAttribute == null || (prefixAtt == null && postAtt == null))
                    continue;


                

                bool isPrefix = prefixAtt != null;
                bool isPostfix = postAtt != null;

                if(isDebug)
                    _Log.Warn($"Found patch att for {method.Name}! Pre: {isPrefix} - Post: {isPostfix}");


                Type TargetClass = patchAttribute.declaringType;
                string TargetMethodName = patchAttribute.methodName;


                MethodInfo FoundTargetMethod;
                if (patchAttribute.argumentTypes == null || patchAttribute.argumentTypes.Length == 0)
                {
                    FoundTargetMethod = TargetClass.GetMethod(TargetMethodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                }
                else
                {
                    FoundTargetMethod = TargetClass.GetMethod(TargetMethodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, patchAttribute.argumentTypes, null);
                }


                if (FoundTargetMethod == null)
                {
                    _Log.Fatal("Unable to find patch method " + TargetClass.Name + "." + TargetMethodName);
                    return false;
                }

                MethodInfo PatchedMethod = method;
                var Arr1 = FoundTargetMethod.GetParameters().ToList();
                var Arr2 = PatchedMethod.GetParameters().ToList();

                //Remove patch parameters
                for (int i = Arr2.Count() - 1; i >= 0; i--)
                {
                    if (Arr2[i].Name == "__instance" || Arr2[i].Name == "__result")
                        Arr2.RemoveAt(i);
                }

                //Compare parameters
                bool argIssue = false;
                if (Arr1.Count == Arr2.Count)
                {
                    for (int i = 0; i < Arr1.Count(); i++)
                    {
                        if (Arr1[i].GetType() != Arr2[i].GetType())
                        {
                            argIssue = true;
                            break;
                        }
                    }
                }
                else
                {
                    argIssue = true;
                }


                if (argIssue)
                {
                    StringBuilder s = new StringBuilder();
                    s.Append($"Method {TargetClass.Name}.{TargetMethodName}: ");
                    foreach (var arg in Arr1)
                    {
                        s.Append(arg.Name + ", ");
                    }

                    s.Append($" {syncType.Name}.{PatchedMethod.Name}: ");
                    foreach (var arg in Arr2)
                    {
                        s.Append(arg.Name + ", ");
                    }

                    throw new ArgumentException($" {s.ToString()} \n Patch method arguments dont match! Was there a keen update?");
                }


                // if (Arr1 != Arr2)



                if (isPrefix)
                {
                    //Runs when we want to add a prefix;
                    context.GetPattern(FoundTargetMethod).Prefixes.Add(PatchedMethod);
                }


                if(isPostfix)
                {
                    //Runs when we want to add a suffix;
                    context.GetPattern(FoundTargetMethod).Suffixes.Add(PatchedMethod);

                }


                successfulPatches++;



            }

            if (isDebug)
                _Log.Info($"Patched {successfulPatches} methods in {syncType}");

            return true;
        }

        /// <summary>
        /// Returns the loaded instance of a sync component. Prefer a constructor parameter where the caller is itself
        /// a sync component; this is for static code such as Harmony patches.
        /// </summary>
        public static T GetSync<T>() where T : class
        {
            if (syncsByType.TryGetValue(typeof(T), out SyncBase sync))
                return (T)(object)sync;

            throw new InvalidOperationException($"Sync component {typeof(T).Name} is not loaded. Check the log for an earlier \"failed to load\" error.");
        }
    }
}
