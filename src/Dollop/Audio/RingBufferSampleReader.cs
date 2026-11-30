using System.Runtime.ExceptionServices;
using Dollop.API;

namespace Dollop.Audio;

class RingBufferSampleReader : ISampleReader
{
    private const int BufferSizeSeconds = 4;

    public int Channels => Inner.Channels;
    public int SampleRate => Inner.SampleRate;

    public bool IsEndOfStream => Inner.IsEndOfStream && Size == 0;

    public long SamplePosition { get; private set; }
    public TimeSpan TimePosition => TimeSpan.FromSeconds((double)SamplePosition / SampleRate);

    public int ReadTimeout { get => 0; set { } }

    private readonly float[] Buffer;
    private readonly ISampleReader Inner;

    private readonly Lock Lock = new(), InnerLock = new();

    private int ReadPointer, WritePointer, Size;
    private volatile bool IsDisposed;
    private ExceptionDispatchInfo? DecodeError;

    public RingBufferSampleReader(ISampleReader inner)
    {
        Inner = inner;
        Inner.ReadTimeout = 100;

        Buffer = new float[BufferSizeSeconds * inner.Channels * inner.SampleRate];

        new Thread(DecodeLoop)
        {
            IsBackground = true,
            Name = "Ring buffer decoder thread",
        }.Start();
    }

    public void Dispose()
    {
        IsDisposed = true;
    }

    private void DecodeLoop()
    {
        try
        {
            while (!IsDisposed)
            {
                int start, length;
                lock (Lock)
                {
                    // Wrapped part is handled next iteration
                    start = WritePointer;
                    length = Math.Min(Buffer.Length - Size, Buffer.Length - WritePointer);
                }

                if (length == 0)
                {
                    Thread.Sleep(25);
                    continue;
                }

                int read = 0;
                lock (InnerLock)
                {
                    try
                    {
                        read = Inner.ReadSamples(Buffer.AsSpan(start, length));
                    }
                    catch (TimeoutException) { }
                    catch (Exception e)
                    {
                        lock (Lock)
                            DecodeError = ExceptionDispatchInfo.Capture(e);
                        return;
                    }

                    if (read > 0)
                    {
                        lock (Lock)
                        {
                            WritePointer = (WritePointer + read) % Buffer.Length;
                            Size += read;
                        }
                    }
                }

                if (read == 0)
                    Thread.Sleep(25);
            }
        }
        finally
        {
            lock (InnerLock)
                Inner.Dispose();
        }
    }

    public int ReadSamples(Span<float> output)
    {
        lock (Lock)
        {
            if (DecodeError is { } e)
                e.Throw();

            int read = Math.Min(Size, output.Length);
            if (read == 0)
                return 0;

            int readEnd = ReadPointer + read;

            if (readEnd < Buffer.Length)
            {
                Buffer.AsSpan(ReadPointer, read).CopyTo(output);
            }
            else
            {
                Buffer.AsSpan(ReadPointer).CopyTo(output);

                int remainder = readEnd - Buffer.Length;
                Buffer.AsSpan(0, remainder).CopyTo(output[(Buffer.Length - ReadPointer)..]);
            }

            ReadPointer = (ReadPointer + read) % Buffer.Length;
            Size -= read;
            SamplePosition += read / Channels;

            return read;
        }
    }

    public void SeekTo(TimeSpan time)
    {
        lock (InnerLock)
        {
            lock (Lock)
            {
                if (DecodeError is { } e)
                    e.Throw();

                Size = 0;
                WritePointer = ReadPointer = 0;
                SamplePosition = (long)(time.TotalSeconds * SampleRate);
            }

            var timeoutBefore = Inner.ReadTimeout;
            Inner.ReadTimeout = 0;
            try
            {
                Inner.SeekTo(time);
            }
            finally
            {
                Inner.ReadTimeout = timeoutBefore;
            }
        }
    }
}
