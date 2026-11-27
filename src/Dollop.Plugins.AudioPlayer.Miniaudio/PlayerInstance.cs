using System.Reactive.Subjects;
using Dollop.API;
using MiniAudioEx.Core.AdvancedAPI;
using MiniAudioEx.Native;

namespace Dollop.Plugins.AudioPlayer.Miniaudio;

public class MiniaudioException(string when, ma_result result) : Exception($"Miniaudio error when {when}: {result}");

class PlayerInstance : IDisposable
{
    public int Channels { get; }
    public int SampleRate { get; }

    private const int PositionReportIntervalMillis = 200;
    private readonly int PositionReportInterval;

    public float Volume
    {
        get;
        set
        {
            // https://www.dr-lex.be/info-stuff/implement-a-volume-control.html

            const float a = 1e-3f;
            const float b = 6.908f;

            float amplitude = a * (float)Math.Exp(b * value);
            if (value < 0.1)
                amplitude *= value * 10;

            Device.SetMasterVolume(amplitude);

            field = value;
        }
    }

    private readonly BehaviorSubject<TimeSpan> position = new(TimeSpan.Zero);
    public IObservable<TimeSpan> Position => position;

    public event Action<Exception>? ReadErrored;

    public float BytesPerSecond { get; private set; }

    public bool IsPaused { get; set; } = true;

    public event Action? SongEnded;

    private ISampleReader Reader;
    private readonly Lock FileLock = new();

    private readonly MaDevice Device;
    private readonly ma_device_data_proc DataCallbackDelegate; // Field needed to keep delegate alive after getting its pointer

    public PlayerInstance(ISampleReader reader)
    {
        Channels = reader.Channels;
        SampleRate = reader.SampleRate;
        Reader = reader;
        DataCallbackDelegate = DataCallback;
        PositionReportInterval = reader.SampleRate / 1000 * PositionReportIntervalMillis;

        Device = new();

        var deviceConfig = Device.GetConfig(ma_device_type.playback);
        deviceConfig.playback.format = ma_format.f32;
        deviceConfig.playback.channels = (uint)Channels;
        deviceConfig.sampleRate = (uint)SampleRate;
        deviceConfig.SetDataCallback(DataCallbackDelegate);

        var result = Device.Initialize(deviceConfig);
        if (result != ma_result.success)
        {
            Device.Dispose();
            throw new MiniaudioException("initializing device", result);
        }

        Device.SetMasterVolume(0);

        result = Device.Start();
        if (result != ma_result.success)
        {
            Device.Dispose();
            throw new MiniaudioException("starting device", result);
        }
    }

    public void Dispose()
    {
        Device.Stop();
        Device.Dispose();
        Reader.Dispose();
    }

    public bool IsCompatibleWith(ISampleReader reader) => reader.SampleRate == SampleRate && reader.Channels == Channels;

    private uint positionFrameCounter;
    private void DataCallback(ma_device_ptr _pDevice, nint pOutput, nint _pInput, uint frameCount)
    {
        Span<float> span;
        unsafe { span = new Span<float>((void*)pOutput, (int)frameCount * Channels); }

        if (IsPaused)
        {
            span.Clear();
            return;
        }

        int read;
        lock (FileLock)
        {
            Reader.ReadTimeout = 100;

            try
            {
                read = Reader.ReadSamples(span);
            }
            catch (TimeoutException)
            {
                // If the read takes too long we leave early to not take the lock for too long
                read = 0;
            }
            catch (Exception e)
            {
                ReadErrored?.Invoke(e);
                IsPaused = true;
                return;
            }

            if (read < span.Length)
            {
                span[read..].Clear();

                if (Reader.IsEndOfStream)
                {
                    IsPaused = true;
                    SongEnded?.Invoke();
                }
            }
        }

        positionFrameCounter += frameCount;
        if (positionFrameCounter >= PositionReportInterval)
        {
            position.OnNext(Reader.TimePosition);
            positionFrameCounter = 0;

            int samplesPerSecond = SampleRate * Channels;

            BytesPerSecond = samplesPerSecond * (float)Reader.BytePosition / Reader.SamplePosition;
        }
    }

    public void ReplaceFile(ISampleReader file)
    {
        lock (FileLock)
        {
            IsPaused = true;
            position.OnNext(TimeSpan.Zero);
            Reader.Dispose();
            Reader = file;
        }
    }

    public void Seek(TimeSpan time)
    {
        lock (FileLock)
        {
            Reader.ReadTimeout = 0;
            Reader.SeekTo(time);
            position.OnNext(time);
        }
    }
}
