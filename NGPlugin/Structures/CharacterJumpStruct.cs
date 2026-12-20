using VRageMath;

namespace NGPlugin.Structures
{
    public struct CharacterJumpStruct
    {
        public long CharacterEntityID;
        public MatrixD SpawnPosition;

        public CharacterJumpStruct(long GridEntityID, MatrixD SpawnPosition)
        {
            this.CharacterEntityID = GridEntityID;
            this.SpawnPosition = SpawnPosition;
        }


    }
}
