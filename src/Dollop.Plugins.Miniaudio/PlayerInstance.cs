using MiniAudioEx.Core.AdvancedAPI;
using MiniAudioEx.Native;
using NLayer;
using NVorbis;

namespace Dollop.Plugins.Miniaudio;

public class MiniaudioException(string when, ma_result result) : Exception($"Miniaudio error when {when}: {result}");

class PlayerInstance : IDisposable
{
    public int Channels { get; }
    public int SampleRate { get; }

    public float Volume
    {
        get
        {
            Device.GetMasterVolume(out var vol);
            return vol;
        }
        set => Device.SetMasterVolume(value);
    }

    public TimeSpan Position
    {
        get => File.TimePosition;
        set => File.TimePosition = value;
    }

    public bool IsPaused { get; set; }
    public VorbisReader File { get; set; }

    private readonly MaDevice Device;
    private readonly ma_device_data_proc DataCallbackDelegate; // Field needed to keep delegate alive after getting its pointer

    public PlayerInstance(VorbisReader file)
    {
        Channels = file.Channels;
        SampleRate = file.SampleRate;
        File = file;
        DataCallbackDelegate = DataCallback;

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
    }

    public void Start()
    {
        var result = Device.Start();
        if (result != ma_result.success)
            throw new MiniaudioException("starting device", result);
    }

    public void Dispose()
    {
        Device.Stop();
        Device.Dispose();
    }

    public bool IsCompatibleWith(VorbisReader file) => file.SampleRate == SampleRate && file.Channels == Channels;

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
        lock (File)
        {
            read = File.ReadSamples(span);
        }
        if (read < span.Length)
        {
            span[read..].Clear();

            if (read == 0)
                IsPaused = true;
        }
    }
}
