using System.IO;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;

namespace NGPlugin.Utilities
{
    public static class EntitySerializer
    {
        public static byte[] SerializeOB<T>(T instance) where T : MyObjectBuilder_Base
        {
            if (instance == null)
                return null;

            using (var m = new MemoryStream())
            {
                MyObjectBuilderSerializerKeen.SerializePB(m, instance);
                return m.ToArray();
            }
        }

        public static T DeserializeOB<T>(byte[] data) where T : MyObjectBuilder_Base
        {
            if (data == null)
                return null;

            using (var m = new MemoryStream(data))
            {
                MyObjectBuilderSerializerKeen.DeserializePB(m, out T obj);
                return obj;
            }
        }

    }
}
