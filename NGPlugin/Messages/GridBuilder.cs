using NLog;
using ProtoBuf;
using System.Collections.Generic;
using VRage.Game;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public class GridBuilder
    {
        [ProtoIgnore]
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [ProtoMember(1, IsRequired = true)]
        public List<MyObjectBuilder_CubeGrid> Grids { get; set; } = new List<MyObjectBuilder_CubeGrid>();


        [ProtoMember(2)]
        public bool New;


        [ProtoMember(3, IsRequired = true)]
        public List<long> ContainedEntitys { get; private set; } = new List<long>();


        public GridBuilder() { }

        public void AddGrid(MyObjectBuilder_CubeGrid grid)
        {
            if (ContainedEntitys.Contains(grid.EntityId))
                return;


            ContainedEntitys.Add(grid.EntityId);
            Grids.Add(grid); 
        }
    }

}
