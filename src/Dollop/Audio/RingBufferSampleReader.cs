using System.Runtime.ExceptionServices;
using Dollop.API;

namespace Dollop.Audio;

class RingBufferSampleReader : ISampleReader
{
    private const int BufferSizeSeconds = 6;

    public int Channels => Inner.Channels;
    public int SampleRate => Inner.SampleRate;

    public bool IsEndOfStream => Inner.IsEndOfStream && Size == 0;

    public long SamplePosition { get; private set; }
    public TimeSpan TimePosition => TimeSpan.FromSeconds((double)SamplePosition / SampleRate);

    public int ReadTimeout { get => 0; set { } }

    private readonly float[] Buffer;
    private readonly ISampleReader Inner;
    private readonly int WakeThreshold;

    private readonly Lock Lock = new(), InnerLock = new();
    private readonly AutoResetEvent ReadEvent = new(false);

    private int ReadPointer, WritePointer, Size;
    private volatile bool IsDisposed, IsInnerEnded;
    private ExceptionDispatchInfo? DecodeError;

    public RingBufferSampleReader(ISampleReader inner)
    {
        Inner = inner;
        Inner.ReadTimeout = 100;

        Buffer = new float[BufferSizeSeconds * inner.Channels * inner.SampleRate];
        WakeThreshold = Buffer.Length / 4;

        new Thread(DecodeLoop)
        {
            IsBackground = true,
            Name = "Ring buffer decoder thread",
        }.Start();
    }

    public void Dispose()
    {
        if (!Interlocked.Exchange(ref IsDisposed, true))
            ReadEvent.Set();
    }

    private void DecodeLoop()
    {
        try
        {
            while (!IsDisposed)
            {
                int start, length, free, read;

                lock (Lock)
                    free = Buffer.Length - Size;
                if (free < WakeThreshold)
                {
                    // The ring buffer is full (or not empty enough), wait until a read call makes some room and try again

                    ReadEvent.WaitOne();
                    continue;
                }

                lock (InnerLock)
                {
                    lock (Lock)
                    {
                        // Wrapped part is handled next iteration

                        start = WritePointer;
                        length = Math.Min(free, Buffer.Length - WritePointer);
                    }

                    try
                    {
                        read = Inner.ReadSamples(Buffer.AsSpan(start, length));
                    }
                    catch (TimeoutException)
                    {
                        continue;
                    }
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

                IsInnerEnded = read == 0 && Inner.IsEndOfStream;
                if (read == 0)
                {
                    // The inner stream has reached the end
                    ReadEvent.WaitOne();
                }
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
            int read = Math.Min(Size, output.Length);
            if (read == 0)
            {
                // Only surface decoding errors once the samples decoded before the error have been played
                if (DecodeError is { } e)
                    e.Throw();

                ReadEvent.Set(); // Ask the decoding thread to buffer some data
                return 0;
            }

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

            if (Buffer.Length - Size >= WakeThreshold && !IsInnerEnded)
            {
                // There's enough space in the ring buffer, wake up the decoding thread to fill it unless the
                // inner stream is already at the end
                ReadEvent.Set();
            }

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

            ReadEvent.Set();
        }
    }
}
