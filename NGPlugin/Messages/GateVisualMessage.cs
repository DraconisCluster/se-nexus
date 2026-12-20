using ProtoBuf;
using System.Collections.Generic;
using VRageMath;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public class GateVisualMessage
    {
        [ProtoContract]
        public class GateVisual
        {
            [ProtoMember(10)]
            public Vector3D Center;

            [ProtoMember(20)]
            public Vector3D Direction;

            [ProtoMember(40)]
            public float radius;

            [ProtoMember(50)]
            public string ParticleEffect;

            public GateVisual(Vector3D Center, Vector3D Direction, string ParticleEffect, float radius = 800)
            {
                this.Center = Center;
                this.Direction = Direction;
                this.radius = radius;
                this.ParticleEffect = ParticleEffect;
            }

            public GateVisual() { }

        }

        [ProtoMember(10, IsRequired = true)]
        public List<GateVisual> AllGates = new List<GateVisual>();


        public GateVisualMessage(List<GateVisual> Gates)
        {
            AllGates = Gates;
        }

        public GateVisualMessage() { }
    }
}
