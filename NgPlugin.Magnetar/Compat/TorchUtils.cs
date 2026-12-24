using System.IO;

namespace Torch.Utils
{
    internal static class StreamExtensions
    {
        /// <summary>Reads the rest of the stream. The length is only a hint for the buffer size.</summary>
        public static byte[] ReadToEnd(this Stream stream, int length = 0)
        {
            using (var buffer = new MemoryStream(length))
            {
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }
    }
}
