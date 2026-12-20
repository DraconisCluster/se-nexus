using HarmonyLib;
using NGPlugin.Config;
using NexusAPI.Attributes;
using NLog;
using ParallelTasks;
using Sandbox;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.Gui;
using Sandbox.Game.Localization;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Torch.Managers.PatchManager;
using VRage.Game.Components;
using VRage.Game;
using VRage;
using VRage.ObjectBuilders;
using VRage.Profiler;
using VRage.Utils;
using static Sandbox.Game.Entities.MyEntities;
using System.Reflection;
using Sandbox.Graphics.GUI;

namespace NGPlugin.GameFixes
{
    public class EntityYeeter : SyncBase
    {
        private readonly Configs config;

        public EntityYeeter(Configs config)
        {
            this.config = config;
        }

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static MethodInfo LoadEntity;


        public override void Initialize()
        {
            base.Initialize();
        }

        public override bool ShouldRun()
        {
            return config.AutoYeetCorruptedEntities;
        }

        public override void Patch(PatchManager patcher)
        {
            LoadEntity = AccessTools.Method(typeof(MyEntities), "LoadEntity");


   


            base.Patch(patcher);
        }



        [PatchPrefix]
        [PatchAttribute(typeof(MyEntities), "Load")]
        private static bool InitEntityPrefix(ref bool __result, List<MyObjectBuilder_EntityBase> objectBuilders, out MyStringId? errorMessage)
        {
            errorMessage = null;
            MyGuiScreenLoading loading = MyScreenManager.GetFirstScreenOfType<MyGuiScreenLoading>();
            MyEntityIdentifier.AllocationSuspended = true;
            __result = true;
            try
            {
                if (objectBuilders != null)
                {
                    ConcurrentQueue<InitEntityData> results = new ConcurrentQueue<InitEntityData>();
                    if (MySandboxGame.Config.SyncRendering)
                    {
                        MyEntityIdentifier.PrepareSwapData();
                        MyEntityIdentifier.SwapPerThreadData();
                    }
                    MyEntityContainerEventExtensions.SkipProcessingEvents(state: true);
                    int entitiesLoaded = 0;
                    ParallelTasks.Task task = default(ParallelTasks.Task);
                    if (MyPlatformGameSettings.SYNCHRONIZED_PLANET_LOADING)
                    {
                        task = ParallelTasks.Parallel.Start(delegate
                        {
                            foreach (MyObjectBuilder_EntityBase objectBuilder in objectBuilders)
                            {
                                if (objectBuilder is MyObjectBuilder_Planet)
                                {
                                    bool success2 = true;
                                    object[] Inputs = new object[] { objectBuilder, success2 };
                                    InitEntityData initEntityData4 = (InitEntityData)LoadEntity.Invoke(null, Inputs);
                                    success2 = (bool)Inputs[1];
                                    if (success2)
                                    {
                                        Interlocked.Increment(ref entitiesLoaded);
                                        if (initEntityData4 != null)
                                        {
                                            results.Enqueue(initEntityData4);
                                        }
                                    }
                                }
                            }
                        }, ParallelTasks.Parallel.DefaultOptions.WithDebugInfo(MyProfiler.TaskType.Loading, "LoadPlanets"), WorkPriority.VeryHigh);
                    }
                    ParallelTasks.Parallel.For(0, objectBuilders.Count, delegate (int i)
                    {
                        MyObjectBuilder_EntityBase myObjectBuilder_EntityBase = objectBuilders[i];
                        if (!MyPlatformGameSettings.SYNCHRONIZED_PLANET_LOADING || !(myObjectBuilder_EntityBase is MyObjectBuilder_Planet))
                        {
                            bool success = true;
                            object[] Inputs = new object[] { myObjectBuilder_EntityBase, success };
                            InitEntityData initEntityData2 = (InitEntityData)LoadEntity.Invoke(null, Inputs);
                            success = (bool)Inputs[1];
                            if (success)
                            {
                                Interlocked.Increment(ref entitiesLoaded);
                                if (initEntityData2 != null)
                                {
                                    results.Enqueue(initEntityData2);
                                }
                            }
                        }
                        if (MyUtils.MainThread == Thread.CurrentThread)
                        {
                            InitEntityData initEntityData3 = default(InitEntityData);
                            while (results.TryDequeue(out initEntityData3))
                            {
                                initEntityData3?.OnEntityInitialized();
                            }
                            loading?.DrawLoading();
                        }
                    }, WorkPriority.Normal, ParallelTasks.Parallel.DefaultOptions.WithDebugInfo(MyProfiler.TaskType.Loading, "LoadEntities"));
                    if (task.valid)
                    {
                        task.WaitOrExecute();
                    }
                    MyEntityContainerEventExtensions.SkipProcessingEvents(state: false);
                    InitEntityData initEntityData = default(InitEntityData);
                    while (results.TryDequeue(out initEntityData))
                    {
                        initEntityData?.OnEntityInitialized();
                    }
                    __result = entitiesLoaded == objectBuilders.Count;
                    if (MySandboxGame.Config.SyncRendering)
                    {
                        MyEntityIdentifier.ClearSwapDataAndRestore();
                    }
                }
                loading?.DrawLoading();
            }
            catch (Exception ex)
            {
                Log.Error($"Exceptions during entities load: \n {ex}");

                TaskException ex2;
                if ((ex2 = ex as TaskException) != null && Enumerable.All<Exception>((IEnumerable<Exception>)ex2.InnerExceptions, (Func<Exception, bool>)((Exception x) => x is MyPlanetWhitelistException)))
                {
                    errorMessage = MySpaceTexts.Notification_TooManyPlanets;
                }
                else
                {
                    errorMessage = null;
                }

                __result = false;
            }
            finally
            {
                MyEntityIdentifier.InEntityCreationBlock = false;
                MyEntityIdentifier.AllocationSuspended = false;
            }

            Log.Warn("Entities succesfully finished loaded & initializing... Successfull: " + __result);

            if (__result == false)
            {
                Log.Error("Not all entities successfully loaded into the world! Some may have been corrupt! Check keen logs for more information... Continuing server operations!");
            }

            errorMessage = null;
            __result = true;
            return false;

        }


    }
}
