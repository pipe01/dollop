using System.Buffers;

namespace Dollop.Audio;

class BufferingStream(Stream Inner) : Stream
{
    public override bool CanRead => true;

    public override bool CanSeek => true;

    public override bool CanWrite => Inner.CanWrite;

    public override long Length => throw new NotSupportedException();

    private long _position;
    public override long Position { get => _position; set => Seek(value, SeekOrigin.Begin); }

    private readonly ArrayBufferWriter<byte> Buffer = new();

    public override void Flush()
    {
        Inner.Flush();
    }

    private void ReadUntil(long position)
    {
        long difference = position - Buffer.WrittenCount + 1;

        while (difference > 0)
        {
            Span<byte> span = Buffer.GetSpan(32 * 1024);

            int read = Inner.Read(span);

            difference -= read;
            Buffer.Advance(read);
        }
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        ReadUntil(Position + count);

        // int read = Inner.Read(buffer, offset, count);
        ReadOnlySpan<byte> data = Buffer.WrittenSpan[(int)_position..((int)_position + count)];
        data.CopyTo(buffer.AsSpan()[offset..(offset + count)]);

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
        ReadUntil(newPosition);

        _position = newPosition;
        return newPosition;
    }

    public override void SetLength(long value)
    {
        Inner.SetLength(value);
    }

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
