using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Scripts;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Utilities;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Media;
using NGPlugin.SyncComponents.Gameplay;

namespace NGPlugin.Config
{
    /// <summary>
    /// Centralized configuration management for the entire plugin.
    /// Retrieves all server configurations from the controller and applies them to the plugin.
    /// ApplyServerConfigs is implemented per server host: ControllerConfig.Torch.cs here, and
    /// ControllerConfig.Magnetar.cs in the NgPlugin.Magnetar project.
    /// </summary>
    public static partial class ControllerConfig
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        #region Static Fields

        // Server Configuration
        private static ServerAPI thisServer;
        private static ConfigGroupData thisConfig;

        // Global Configuration Lists
        public static List<ClusterAPI> clusterAPIs = new List<ClusterAPI>();
        public static List<ServerAPI> serverAPIs = new List<ServerAPI>();
        public static List<SectorAPI> sectorAPIs = new List<SectorAPI>();
        public static List<ConfigGroupData> configGroupAPIs = new List<ConfigGroupData>();
        public static AllScriptsMsg allScripts;
        private static List<GateAPI> GateAPIs = new List<GateAPI>();
        private static List<WarpData> WarpAPIs = new List<WarpData>();

        // Server Properties
        public static ServerType ThisServerType { get; private set; }

        #endregion

        #region Main Entry Point

        /// <summary>
        /// Main method to request and apply all configs from controller
        /// </summary>
        public static bool RequestConfigs()
        {
            Log.Info("Requesting Configs from Controller...", Brushes.DarkOrange);
            ConfigRequest request = new ConfigRequest();
            while (true)
            {
                try
                {
                    bool result = AsyncInvoke.InvokeSync(() => request.DirectSendToController(DirectMsgType.ConfigsRequest, ProcessConfigResponse));
                    if (!result)
                        continue;

                    // Apply received configurations
                    if (thisConfig != null)
                    {
                        OrganizeConfigs();
                        ApplyPluginConfigs();
                        ApplyServerConfigs();
                    }
                    else
                    {
                        Log.Info("Server is not configured using config groups... Skipping Torch Configs!", Brushes.DarkOrange);
                    }

                    // Setup world regions and gates
                    RegionHandler.SetupRegions();

                    WarpSync.SetupWarps(WarpAPIs);
                    // Setup gates from config
                    GateSync.SetupGates(GateAPIs);

                    return true;
                }
                catch (Exception ex)
                {
                    Log.Fatal(ex);
                }
                finally
                {
                    Thread.Sleep(2000);
                }
            }
        }

        public static AllScriptsMsg GetAllScripts()
        {
            return allScripts;
        }

        #endregion

        #region Config Processing

        /// <summary>
        /// Process the response from controller and deserialize all configurations
        /// </summary>
        private static bool ProcessConfigResponse(Msg msg, bool success)
        {
            if (!success)
            {
                Log.Fatal("FAILED TO COMMUNICATE WITH CONTROLLER! CHECK CONFIGS AND NETWORKING");
                return false;
            }

            if (!msg.GetMessage(out ConfigRequest allConfigs))
                return false;

            if (DeserializeConfigs(allConfigs))
            {
                Log.Warn("CONTROLLER HAS NOT BEEN CONFIGURED");
                return false;
            }

            // Validate server configuration
            if (!serverAPIs.TryFind(x => x.ServerID == Main.Config.ServerID, out thisServer))
            {
                Log.Fatal($"FAILED TO FIND A SERVER THAT HAS BEEN CONFIGURED WITH ID {Main.Config.ServerID}");
                return false;
            }

            if (thisServer.SelectedConfigGroup != 1 && !configGroupAPIs.TryFind(x => x.ID == thisServer.SelectedConfigGroup, out thisConfig))
            {
                Log.Fatal($"FAILED TO FIND A CONFIG GROUP THAT HAS ID {thisServer.SelectedConfigGroup}! IS THIS SERVER MISSING A CONFIG GROUP?");
                return false;
            }

            if (serverAPIs.TryFind(x => x.SectorType == ServerType.SyncedSectored && x.OnClusterID == 0, out ServerAPI failure))
            {
                Log.Fatal($"SERVER ID {failure.ServerID} IS SECTORED BUT IS UNASSIGNED TO A CONFIGURED CLUSTER");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Deserialize all configurations from controller response
        /// </summary>
        public static bool DeserializeConfigs(ConfigRequest configs)
        {
            clusterAPIs = configs._clusterAPIs.Select(x => new ClusterAPI(x)).ToList();
            serverAPIs = configs._serverAPIs.Select(x => new ServerAPI(x)).ToList();
            sectorAPIs = GetSectorData(configs._sectorAPIs);
            configGroupAPIs = configs._configGroupAPIs.ToList();
            allScripts = configs._allScripts;
            GateAPIs = configs._gateAPIs.Select(x => new GateAPI(x)).ToList();
            WarpAPIs = configs._warpAPIs.ToList();

            configs = null;

            return serverAPIs.Count == 0 || configGroupAPIs.Count == 0;
        }

        #endregion

        #region Configuration Application

        /// <summary>
        /// Organize server-specific configurations
        /// </summary>
        private static void OrganizeConfigs()
        {
            ThisServerType = thisServer.SectorType;
        }

        /// <summary>
        /// Apply plugin-specific configurations
        /// </summary>
        private static void ApplyPluginConfigs()
        {
            Main.Config.AllowInboundNPCs = thisConfig.AllowInboundNPCs;
            Main.Config.AllowOutBoundNPCs = thisConfig.AllowOutboundNPCs;

            Main.Config.EnableGridJumpWithSuits = thisConfig.JumpWithSuits;
            Main.Config.EnableRespawnShare = thisConfig.RespawnShare;
            Main.Config.EnableRespawnSync = thisConfig.RespawnSyncEnabled;
            Main.Config.EnableChatSync = thisConfig.ChatSyncEnabled;
            Main.Config.EnableServerAbbreviations = thisConfig.UseServerAbbreviations;
            Main.Config.ClientBorderRaycastDistance = thisConfig.ClientBorderRaycastDistance;

            Main.Config.Motd = thisConfig.Motd;
            Main.Config.MotdTitle = thisConfig.MotdTitle;
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Convert sector data array to appropriate sector API types
        /// </summary>
        private static List<SectorAPI> GetSectorData(SectorData[] data)
        {
            List<SectorAPI> sectorAPIs = new List<SectorAPI>();
            foreach (SectorData sectorData in data)
            {
                switch (sectorData.SectorShape)
                {
                    case SectorShapeEnum.Sphere:
                        sectorAPIs.Add(new SphereSector(sectorData));
                        break;

                    case SectorShapeEnum.Cuboid:
                        sectorAPIs.Add(new BoxSector(sectorData));
                        break;

                    case SectorShapeEnum.Torus:
                        sectorAPIs.Add(new TorusSector(sectorData));
                        break;

                    default:
                        break;
                }
            }

            return sectorAPIs;
        }

        /// <summary>
        /// Move properties and fields from source object to destination object with type matching
        /// </summary>
        private static void MovePropertiesAndFields(object source, object destination)
        {
            Type sourceType = source.GetType();
            Type destinationType = destination.GetType();

            PropertyInfo[] sourceProperties = sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            FieldInfo[] sourceFields = sourceType.GetFields(BindingFlags.Public | BindingFlags.Instance);

            // Copy properties
            foreach (PropertyInfo sourceProperty in sourceProperties)
            {
                PropertyInfo destinationProperty = destinationType.GetProperty(sourceProperty.Name, BindingFlags.Public | BindingFlags.Instance);
                FieldInfo destinationField = destinationType.GetField(sourceProperty.Name, BindingFlags.Public | BindingFlags.Instance);

                object value = sourceProperty.GetValue(source);

                if (destinationProperty != null)
                {
                    if (DoesTypeMatch(destinationProperty.PropertyType, sourceProperty.PropertyType, ref value))
                    {
                        destinationProperty.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceProperty.PropertyType.FullName} does not match {destinationProperty.PropertyType.FullName} ");
                    }
                }

                if (destinationField != null)
                {
                    if (DoesTypeMatch(destinationField.FieldType, sourceProperty.PropertyType, ref value))
                    {
                        destinationField.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceProperty.PropertyType.FullName} does not match {destinationField.FieldType.FullName} ");
                    }
                }
            }

            // Copy fields
            foreach (FieldInfo sourceField in sourceFields)
            {
                FieldInfo destinationField = destinationType.GetField(sourceField.Name, BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo destinationProperty = destinationType.GetProperty(sourceField.Name, BindingFlags.Public | BindingFlags.Instance);
                object value = sourceField.GetValue(source);

                if (destinationField != null)
                {
                    if (DoesTypeMatch(destinationField.FieldType, sourceField.FieldType, ref value))
                    {
                        destinationField.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceField.FieldType.FullName} does not match {destinationProperty.PropertyType.FullName} ");
                    }
                }

                if (destinationProperty != null)
                {
                    if (DoesTypeMatch(destinationProperty.PropertyType, sourceField.FieldType, ref value))
                    {
                        destinationProperty.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceField.FieldType.FullName} does not match {destinationField.FieldType.FullName} ");
                    }
                }
            }
        }

        /// <summary>
        /// Check if source type can be converted to destination type
        /// </summary>
        private static bool DoesTypeMatch(Type destination, Type source, ref object sourceValue)
        {
            if (source == destination)
                return true;

            if (destination.IsEnum)
            {
                Type destinationUnderlying = Enum.GetUnderlyingType(destination);

                Type sourceUnderlying;
                object underlyingValue;
                if (source.IsEnum)
                {
                    sourceUnderlying = Enum.GetUnderlyingType(source);
                    underlyingValue = Convert.ChangeType(sourceValue, sourceUnderlying);
                }
                else
                {
                    sourceUnderlying = source;
                    underlyingValue = sourceValue;
                }

                if (destinationUnderlying == sourceUnderlying && destination.IsEnumDefined(underlyingValue))
                {
                    sourceValue = Enum.ToObject(destination, underlyingValue);
                    return true;
                }
                return false;
            }

            if (source.IsGenericType && source.GetGenericTypeDefinition() == typeof(SerializableDictionary<,>))
            {
                Type dictTargetType = typeof(VRage.Serialization.SerializableDictionary<,>).MakeGenericType(source.GetGenericArguments());
                if (dictTargetType == destination)
                {
                    try
                    {
                        object sourceDictionary = source.GetProperty("Dictionary").GetValue(sourceValue);
                        sourceValue = Activator.CreateInstance(dictTargetType, sourceDictionary);
                        return true;
                    }
                    catch (Exception e)
                    {
                        Log.Error(e, "Cannot set config value of type SerializableDictionary because of an error");
                    }
                    return false;
                }
            }

            return destination.IsAssignableFrom(source);
        }

        #endregion
    }
}
