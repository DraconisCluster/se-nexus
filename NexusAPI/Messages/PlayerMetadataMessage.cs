using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class PlayerMetadataMessage : MessageBase
    {
        public PlayerMetadataMessage() { }

        [ProtoMember(10)]
        public byte OnCluster;

        [ProtoMember(1)]
        public long IdentityId;

        [ProtoMember(2)]
        public ulong SteamID;

        [ProtoMember(3)]
        public byte[] SavedGPSCollection;

        [ProtoMember(4)]
        public byte[] BuildColorSlots;

        [ProtoMember(5)]
        public string BuildArmorSkin;

        [ProtoMember(6)]
        public byte[] SelectedBuildColor;

        [ProtoMember(7)]
        public int SelectedBuildColorSlot;

        [ProtoMember(8)]
        public byte[] ToolBar;

        [ProtoMember(9)]
        public int PlayerAdminSettings;

        [ProtoMember(11)]
        public bool CreativeToolsEnabled;


        public PlayerBinaryData GetBinarySQLData()
        {
            return new PlayerBinaryData(this);
        }

        public void ApplyBinaryData(PlayerBinaryData data)
        {
            SavedGPSCollection = data.SavedGPSCollection;
            BuildColorSlots = data.BuildColorSlots;
            BuildArmorSkin = data.BuildArmorSkin;
            SelectedBuildColor = data.SelectedBuildColor;
            SelectedBuildColorSlot = data.SelectedBuildColorSlot;
            ToolBar = data.ToolBar;
        }



        [ProtoContract]
        public class PlayerBinaryData
        {
            [ProtoMember(10)]
            public byte OnCluster;

            [ProtoMember(3)]
            public byte[] SavedGPSCollection;

            [ProtoMember(4)]
            public byte[] BuildColorSlots;

            [ProtoMember(5)]
            public string BuildArmorSkin;

            [ProtoMember(6)]
            public byte[] SelectedBuildColor;

            [ProtoMember(7)]
            public int SelectedBuildColorSlot;

            [ProtoMember(8)]
            public byte[] ToolBar;

            public PlayerBinaryData(PlayerMetadataMessage msg)
            {
                OnCluster = msg.OnCluster;
                SavedGPSCollection = msg.SavedGPSCollection;
                BuildColorSlots = msg.BuildColorSlots;
                BuildArmorSkin = msg.BuildArmorSkin;
                SelectedBuildColorSlot = msg.SelectedBuildColorSlot;
                SelectedBuildColor = msg.SelectedBuildColor;
                ToolBar = msg.ToolBar;
            }

            public PlayerBinaryData() { }
        }

    }
}
