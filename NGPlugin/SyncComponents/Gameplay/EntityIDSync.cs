using HarmonyLib;
using NexusAPI.Attributes;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Networking;
using System;
using System.Diagnostics;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage;
using VRage.Game;
using VRage.ObjectBuilders;
using static VRage.MyEntityIdentifier;

namespace NGPlugin.SyncComponents.Gameplay
{
    public class EntityIDSync : SyncBase
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private MyObjectBuilderType gridType;
        static long lastID = 1;

        public override void Initialize()
        {
            gridType = MyObjectBuilderType.Parse("MyObjectBuilder_CubeGrid");
            base.Initialize();
        }

        public override void Patch(PatchManager patcher)
        {

            base.Patch(patcher);
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyEntityIdentifier), "ConstructId")]
        private static bool ConstructId_Prefix(ref long __result, ID_OBJECT_TYPE type, long uniqueNumber)
        {
            return ConstructID(ref __result, type, uniqueNumber, Main.Config.ServerID);
        }



        [PatchPrefix]
        [PatchAttribute(typeof(MyEntityIdentifier), "GetIdObjectType")]
        private static bool GetIDObjectType_Prefix(ref ID_OBJECT_TYPE __result, long id)
        {
            return GetIDObjectType(ref __result, id);
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MyLocalCache), "LoadSector", new Type[] { typeof(string), typeof(bool), typeof(ulong), typeof(bool) }, new ArgumentType[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Out })]
        private static void LoadSector_Postfix(ref MyObjectBuilder_Sector __result, string path, bool allowXml, ulong sizeInBytes, bool needsXml)
        {
            if (SyncBase.isDebug)
                Log.Info("Started loading Sector");


            NexusEntityRemapHelper nexusMapper = new NexusEntityRemapHelper();
            Stopwatch sw = new Stopwatch();
            sw.Start();


            try
            {
                foreach (MyObjectBuilder_EntityBase objectBuilder in __result.SectorObjects)
                {
                    if (objectBuilder is MyObjectBuilder_CubeGrid || objectBuilder is MyObjectBuilder_Character)
                        objectBuilder.Remap(nexusMapper);
                }

                nexusMapper.Clear();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }

            sw.Stop();

            Log.Info($"Sector Remapping took {sw.ElapsedMilliseconds}ms. Total Remapped: {nexusMapper.totalEntitiesRemaped}", Brushes.SpringGreen);
        }




        public static bool ConstructID(ref long __result, ID_OBJECT_TYPE type, long uniqueNumber, byte ServerID)
        {
            if (type != ID_OBJECT_TYPE.ENTITY)
                return true;


            __result = (uniqueNumber & 0xFFFFFFFFFFFFFFL) | (long)((ulong)(32 + ServerID) << 56);
            return false;
        }

        public static bool GetIDObjectType(ref ID_OBJECT_TYPE __result, long id)
        {
            byte type = (byte)(id >> 56);

            if (type > 32)
                __result = ID_OBJECT_TYPE.ENTITY;
            else
                __result = (ID_OBJECT_TYPE)type;

            return false;
        }

        public static bool IsMappedCorrectly(long id)
        {
            byte type = (byte)(id >> 56);

            //Check to see if entity is mapped properly
            if ((type != 1 && type < 32) || type > 32)
                return true;

            return false;
        }
    }
}
