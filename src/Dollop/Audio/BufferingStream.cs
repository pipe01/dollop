using System.Buffers;
using System.Diagnostics;

namespace Dollop.Audio;

class BufferingStream : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => Inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    public override bool CanTimeout => true;
    public override int ReadTimeout { get; set; }

    private long _position;
    public override long Position { get => _position; set => Seek(value, SeekOrigin.Begin); }

    public bool IsCaughtUp => _position >= Buffer.WrittenCount - 1;

    private bool DoneDownloading;

    private readonly ArrayBufferWriter<byte> Buffer = new();
    private readonly Stream Inner;

    public BufferingStream(Stream inner)
    {
        Inner = inner;

        new Thread(Download) { IsBackground = true }.Start();
    }

    protected override void Dispose(bool disposing)
    {
        Inner.Dispose();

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
                    DoneDownloading = true;
                    break;
                }

                lock (Buffer)
                {
                    var span = Buffer.GetSpan(read);
                    readBuffer.AsSpan()[..read].CopyTo(span);

                    Buffer.Advance(read);
                }
            }
        }
        catch (Exception)
        {
            DoneDownloading = true;
        }
    }

    public override void Flush()
    {
        Inner.Flush();
    }

    private long ReadUntil(long position, bool checkTimeout)
    {
        // Fast path
        if (Buffer.WrittenCount >= position + 1)
            return position;

        long start = Stopwatch.GetTimestamp();
        while (Buffer.WrittenCount < position + 1)
        {
            if (DoneDownloading)
                return Buffer.WrittenCount - 1;

            if (checkTimeout && ReadTimeout > 0 && Stopwatch.GetElapsedTime(start).TotalMilliseconds >= ReadTimeout)
                throw new TimeoutException();

            Thread.Sleep(10);
        }

        return position;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        long target = Position + count;
        long actual = ReadUntil(target, true);
        count = (int)(actual - Position);

        lock (Buffer)
        {
            ReadOnlySpan<byte> data = Buffer.WrittenSpan[(int)_position..((int)_position + count)];
            data.CopyTo(buffer.AsSpan()[offset..(offset + count)]);
        }

        _position += count;
        return count;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        long newPosition = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => Position + offset,
            SeekOrigin.End => throw new NotSupportedException(),
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
        };
        ReadUntil(newPosition, false);

        _position = newPosition;
        return newPosition;
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
