
namespace NexusAPI.ConfigAPI
{
    public interface ServerNet
    {
        string Name { get; }
        byte ServerID { get; }
        string GameIPAddress { get; }
        ushort GamePort { get; }

        ServerType SectorType { get; }
    }
}
