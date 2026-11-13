using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Dollop.API;
using MiniAudioEx.Core.AdvancedAPI;
using MiniAudioEx.Native;
using NLayer;
using NVorbis;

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

    public float BytesPerSecond { get; private set; }

    public bool IsPaused { get; set; }

    public event Action? SongEnded;

    private IAudioDecoder Decoder;
    private readonly Lock FileLock = new();

    private readonly MaDevice Device;
    private readonly ma_device_data_proc DataCallbackDelegate; // Field needed to keep delegate alive after getting its pointer

    public PlayerInstance(IAudioDecoder file)
    {
        Channels = file.Channels;
        SampleRate = file.SampleRate;
        Decoder = file;
        DataCallbackDelegate = DataCallback;
        PositionReportInterval = file.SampleRate / 1000 * PositionReportIntervalMillis;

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
    }

    public bool IsCompatibleWith(IAudioDecoder file) => file.SampleRate == SampleRate && file.Channels == Channels;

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
            Decoder.ReadTimeout = 100;

            try
            {
                read = Decoder.ReadSamples(span);
            }
            catch (TimeoutException)
            {
                // If the read takes too long we leave early to not take the lock for too long
                read = 0;
            }

            if (read < span.Length)
            {
                span[read..].Clear();

                if (Decoder.IsEndOfStream)
                {
                    IsPaused = true;
                    SongEnded?.Invoke();
                }
            }
        }

        positionFrameCounter += frameCount;
        if (positionFrameCounter >= PositionReportInterval)
        {
            position.OnNext(Decoder.TimePosition);
            positionFrameCounter = 0;

            int samplesPerSecond = SampleRate * Channels;

            BytesPerSecond = samplesPerSecond * (float)Decoder.BytePosition / Decoder.SamplePosition;
        }
    }

    public void ReplaceFile(IAudioDecoder file)
    {
        lock (FileLock)
        {
            position.OnNext(TimeSpan.Zero);
            Decoder.Dispose();
            Decoder = file;
        }
    }

    public void Seek(TimeSpan time)
    {
        lock (FileLock)
        {
            Decoder.ReadTimeout = 0;
            Decoder.SeekTo(time);
            position.OnNext(time);
        }
    }
}
