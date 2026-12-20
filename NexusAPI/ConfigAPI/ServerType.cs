using ProtoBuf;

namespace NexusAPI.ConfigAPI
{
    [ProtoContract]
    public enum ServerType
    {
        //Default Synced Sectored instance
        SyncedSectored,

        //Synced Non-Sectored Instance (Similar to existing plugins. Pure sync, no boundaries)
        SyncedNonSectored,

        //Non-Synced, Non-Sectored Instance. Basically no nexus features. Pure event server type. Still
        //accessible via lobby spawn script system.
        NonSyncedNonSectored,

        //Starts the server synced, then disables sync, be-coming a nonsynced, nonsectored instance
        StartSyncedNonSectored
    }
}
