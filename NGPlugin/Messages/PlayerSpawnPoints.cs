using System.Collections.Generic;

namespace NGPlugin.Messages
{
    public class PlayerSpawnPoints
    {
        public bool HasNewGrids { get; set; } = false;

        public List<RespawnPointInfo> SpawnPoints = new List<RespawnPointInfo>();

        public List<GridBuilder> SpawnableGrids = new List<GridBuilder>();
    }

}
