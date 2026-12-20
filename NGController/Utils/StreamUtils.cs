using System;
using System.Buffers;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace NGController.Utils
{
    internal class StreamUtils
    {
        //Reference : Stream class



        private static int GetCopyBufferSize(Stream stream)
        {
            // This value was originally picked to be the largest multiple of 4096 that is still smaller than the large object heap threshold (85K).
            // The CopyTo{Async} buffer is short-lived and is likely to be collected at Gen0, and it offers a significant improvement in Copy
            // performance.  Since then, the base implementations of CopyTo{Async} have been updated to use ArrayPool, which will end up rounding
            // this size up to the next power of two (131,072), which will by default be on the large object heap.  However, most of the time
            // the buffer should be pooled, the LOH threshold is now configurable and thus may be different than 85K, and there are measurable
            // benefits to using the larger buffer size.  So, for now, this value remains.
            const int DefaultCopyBufferSize = 81920;

            int bufferSize = DefaultCopyBufferSize;

            if (stream.CanSeek)
            {
                long length = stream.Length;
                long position = stream.Position;
                if (length <= position) // Handles negative overflows
                {
                    // There are no bytes left in the stream to copy.
                    // However, because CopyTo{Async} is virtual, we need to
                    // ensure that any override is still invoked to provide its
                    // own validation, so we use the smallest legal buffer size here.
                    bufferSize = 1;
                }
                else
                {
                    long remaining = length - position;
                    if (remaining > 0)
                    {
                        // In the case of a positive overflow, stick to the default size
                        bufferSize = (int)Math.Min(bufferSize, remaining);
                    }
                }
            }

            return bufferSize;
        }

        private static void ValidateCopyToArguments(Stream destination, int bufferSize)
        {
            ArgumentNullException.ThrowIfNull(destination, "destination");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bufferSize, "bufferSize");
            if (!destination.CanWrite)
            {
                if (destination.CanRead)
                    throw new NotSupportedException("Unwritable stream");
                throw new ObjectDisposedException(destination.GetType().Name, "Stream closed");
            }
        }

        public static void CopyTo(Stream source, Stream destination, CancellationToken cancellationToken, IProgress<double> progress = null, long streamLength = 0)
        {
            int bufferSize = GetCopyBufferSize(source);
            ValidateCopyToArguments(destination, bufferSize);
            if (!source.CanRead)
            {
                if (source.CanWrite)
                    throw new NotSupportedException("Unreadable stream");
                throw new ObjectDisposedException(source.GetType().Name, "Stream closed");
            }
            byte[] buffer = ArrayPool<byte>.Shared.Rent(bufferSize);

            if (streamLength <= 0 && source.CanSeek)
                streamLength = source.Length;
            bool reportProgress = streamLength > 0 && progress != null;
            if (reportProgress)
                progress.Report(0);

            try
            {
                double totalRead = 0;
                int count;
                while ((count = source.Read(buffer, 0, buffer.Length)) != 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    destination.Write(buffer, 0, count);

                    if (reportProgress)
                    {
                        totalRead += count;
                        progress.Report(totalRead / streamLength);
                    }
                }

                if (reportProgress)
                    progress.Report(1);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
            
        }

        public static Task CopyToAsync(Stream source, Stream destination, int bufferSize, CancellationToken cancellationToken, IProgress<double> progress = null, long streamLength = 0)
        {
            ValidateCopyToArguments(destination, bufferSize);
            if (!source.CanRead)
            {
                if (source.CanWrite)
                    throw new NotSupportedException("Unreadable stream");
                throw new ObjectDisposedException(source.GetType().Name, "Stream closed");
            }

            if (streamLength <= 0 && source.CanSeek)
                streamLength = source.Length;

            return Core(source, destination, bufferSize, cancellationToken, progress, streamLength);

            static async Task Core(Stream source, Stream destination, int bufferSize, CancellationToken cancellationToken, IProgress<double> progress, long streamLength)
            {
                bool reportProgress = streamLength > 0 && progress != null;
                if (reportProgress)
                    progress.Report(0);

                byte[] buffer = ArrayPool<byte>.Shared.Rent(bufferSize);
                try
                {
                    double totalRead = 0;
                    int bytesRead;
                    while ((bytesRead = await source.ReadAsync(new Memory<byte>(buffer), cancellationToken).ConfigureAwait(false)) != 0)
                    {
                        await destination.WriteAsync(new ReadOnlyMemory<byte>(buffer, 0, bytesRead), cancellationToken).ConfigureAwait(false);

                        if (reportProgress)
                        {
                            totalRead += bytesRead;
                            progress.Report(totalRead / streamLength);
                        }
                    }

                    if (reportProgress)
                        progress.Report(1);
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }
            }
        }
    }
}
