using System;
using System.Collections.Generic;
using System.IO.Compression;
using System.IO;
using System.Linq;

namespace NexusAPI.Utilities
{
    public static class Extensions
    {
        
        public static bool TryFind<T>(this IEnumerable<T> collection, Func<T, bool> predicate, out T foundItem)
        {
            foundItem = collection.FirstOrDefault(predicate);
            return foundItem != null;
        }

        public static T AddFlag<T>(T enumValue, T flag) where T : Enum
        {
            int enumInt = Convert.ToInt32(enumValue);
            int flagInt = Convert.ToInt32(flag);
            int resultInt = enumInt | flagInt;
            return (T)Enum.ToObject(typeof(T), resultInt);
        }

        public static T RemoveFlag<T>(T enumValue, T flag) where T : Enum
        {
            int enumInt = Convert.ToInt32(enumValue);
            int flagInt = Convert.ToInt32(flag);
            int resultInt = enumInt & ~flagInt;
            return (T)Enum.ToObject(typeof(T), resultInt);
        }


        public static byte[] Compress(this byte[] data)
        {
            MemoryStream output = new MemoryStream();
            using (DeflateStream dstream = new DeflateStream(output, CompressionLevel.Optimal))
            {
                dstream.Write(data, 0, data.Length);
            }
            
            return output.ToArray();
        }

        public static byte[] Decompress(this byte[] data)
        {
            MemoryStream input = new MemoryStream(data);
            MemoryStream output = new MemoryStream();
            using (DeflateStream dstream = new DeflateStream(input, CompressionMode.Decompress))
            {
                dstream.CopyTo(output);
            }
            return output.ToArray();
        }





    }




}
