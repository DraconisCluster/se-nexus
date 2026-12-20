
namespace NexusAPI.Structures
{
    public enum ServerStatus
    {
        //
        // Summary:
        //     The game is currently being created.
        Creating = 0,
        //
        // Summary:
        //     The game has been created and is ready to begin loading.
        Created = 1,
        //
        // Summary:
        //     The game is currently loading.
        Loading = 2,
        //
        // Summary:
        //     The game is fully loaded and ready to start sessions
        Running = 3,
        //
        // Summary:
        //     The game is beginning the unload sequence
        Unloading = 4,
        //
        // Summary:
        //     The game has been shutdown and is no longer active
        Unloaded = 5,


        Stopped = 6,
    }
}
