using NexusAPI.Utilities;
using ProtoBuf;
using System.IO;

namespace NGController.Utils
{
    public class LocalNetUtils : NexusProtoSerializer
    {
        public byte[] Serialize<T>(T instance)
        {
            if (instance == null)
                return null;

            using (var m = new MemoryStream())
            {
                Serializer.Serialize(m, instance);
                return m.ToArray();
            }
        }


        public T Deserialize<T>(byte[] data)
        {
            if (data == null)
                return default(T);

            using (var m = new MemoryStream(data))
            {
                return Serializer.Deserialize<T>(m);
            }
        }

    }
}
