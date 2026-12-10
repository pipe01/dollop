using System.Diagnostics;
using Dollop.API;
using Serilog;

namespace Dollop.Utils;

public class FileCachedStream : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => Inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    public override bool CanTimeout => true;
    public override int ReadTimeout { get; set; }

    public override long Position { get => Reader.Position; set => Seek(value, SeekOrigin.Begin); }

    private volatile bool DownloadEnded;
    private bool DownloadCompleted, RenamedFile;
    // Number of bytes that have been written *and flushed* to the cache file, so the reader can actually see them
    private long AvailableBytes;
    private Exception? DownloadException;
    private readonly Lock CompletionLock = new(), ReadLock = new();

    private readonly Stream Inner;
    private readonly FileStream Reader, Writer;
    private readonly CachedMediaFile CachedFileName;

    private FileCachedStream(Stream inner, FileStream reader, FileStream writer, CachedMediaFile cachedFileName)
    {
        Inner = inner;
        Reader = reader;
        Writer = writer;
        CachedFileName = cachedFileName;

        new Thread(Download)
        {
            Name = $"{nameof(FileCachedStream)} download thread",
            IsBackground = true,
        }.Start();
    }

    public static FileCachedStream Create(Stream inner, CachedMediaFile cachedFile)
    {
        var writer = File.Open(cachedFile.PartPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        var reader = File.Open(cachedFile.PartPath, FileMode.Open, FileAccess.Read, FileShare.Write);

        return new(inner, reader, writer, cachedFile);
    }

    private bool IsDisposed;
    protected override void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref IsDisposed, true))
            return;

        Inner.Dispose();

        lock (CompletionLock)
        {
            Reader.Dispose();
            Writer.Dispose();

            try
            {
                if (!DownloadCompleted)
                    File.Delete(CachedFileName.PartPath);
                else if (!RenamedFile)
                    File.Move(CachedFileName.PartPath, CachedFileName.FinalPath, true);
            }
            catch (Exception e)
            {
                Log.Warning(e, "Failed to dispose file cached stream");
            }
        }

        base.Dispose(disposing);
    }

    private void Download()
    {
        try
        {
            byte[] readBuffer = new byte[32 * 1024];
            while (true)
            {
                int read = Inner.Read(readBuffer);
                if (read == 0)
                {
                    lock (CompletionLock)
                    {
                        DownloadCompleted = true;
                        DownloadEnded = true;

                        try
                        {
                            File.Move(CachedFileName.PartPath, CachedFileName.FinalPath);
                            RenamedFile = true;
                        }
                        catch (Exception)
                        {
                            // Moving the file will fail on Windows because it's still open by the reader,
                            // so we instead defer the move to when the stream is disposed.
                        }
                    }
                    break;
                }

                Writer.Write(readBuffer, 0, read);
                // The writer is buffered, data must be flushed to the file before the reader can see it
                Writer.Flush();
                Interlocked.Add(ref AvailableBytes, read);
            }
        }
        catch (OperationCanceledException)
        {
            DownloadEnded = true;
        }
        catch (Exception e)
        {
            DownloadException = e;
            DownloadEnded = true;
        }
    }

    public override void Flush()
    {
        Inner.Flush();
    }

    private void ThrowIfDownloadFailed()
    {
        if (DownloadException != null)
            throw new StreamDownloadException(DownloadException);
    }

    private long WaitUntilAvailable(long position, bool checkTimeout)
    {
        // Fast path
        if (Interlocked.Read(ref AvailableBytes) >= position)
            return position;

        long start = Stopwatch.GetTimestamp();
        while (true)
        {
            // Read DownloadEnded before AvailableBytes so we don't miss the last write
            bool ended = DownloadEnded;
            long available = Interlocked.Read(ref AvailableBytes);
            if (available >= position)
                return position;

            ThrowIfDownloadFailed();

            if (ended)
                return available;

            if (checkTimeout && ReadTimeout > 0 && Stopwatch.GetElapsedTime(start).TotalMilliseconds >= ReadTimeout)
                throw new TimeoutException();

            Thread.Sleep(10);
        }
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        lock (ReadLock)
        {
            long position = Position;
            long actual = WaitUntilAvailable(position + count, true);
            count = (int)Math.Max(0, actual - position);

            Reader.ReadExactly(buffer.AsSpan(offset, count));

            return count;
        }
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        lock (ReadLock)
        {
            long newPosition = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                SeekOrigin.End => throw new NotSupportedException(),
                _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
            };
            WaitUntilAvailable(newPosition, false);

            Reader.Position = newPosition;
            return newPosition;
        }
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
