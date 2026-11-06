using System.Diagnostics;
using Dollop.API;
using MiniAudioEx.Core.AdvancedAPI;
using MiniAudioEx.Native;
using NLayer;

namespace Dollop.Plugins.Miniaudio;

class MiniaudioPlayer : IPlayer
{
    private record Context(Stream Stream, MpegFile MP3);

    public bool IsPaused { get; set; }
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
        get => Current?.MP3.Time ?? TimeSpan.MinValue;
        set => Current?.MP3.Time = value;
    }

    private readonly MaDevice Device;
    private Context? Current;

    public MiniaudioPlayer()
    {
        Device = new MaDevice();
    }

    public void Play(Stream stream)
    {
        Device.Stop();

        var mp3 = new MpegFile(stream);

        void ma_device_data_proc(ma_device_ptr pDevice, IntPtr pOutput, IntPtr pInput, uint frameCount)
        {
            Span<float> span;
            unsafe
            {
                span = new Span<float>((void*)pOutput, (int)frameCount * mp3.Channels);
            }

            if (IsPaused)
                span.Clear();
            else
                mp3.ReadSamples(span);
        }

        var deviceConfig = Device.GetConfig(ma_device_type.playback);

        deviceConfig.playback.format = ma_format.f32;
        deviceConfig.playback.channels = (uint)mp3.Channels;
        deviceConfig.sampleRate = (uint)mp3.SampleRate;
        deviceConfig.SetDataCallback(ma_device_data_proc);

        var result = Device.Initialize(deviceConfig);
        if (result != ma_result.success)
            goto failed;

        Device.SetMasterVolume(0.1f);

        result = Device.Start();
        if (result != ma_result.success)
            goto failed;

        Current = new(stream, mp3);
        return;

    failed:
        stream.Dispose();
    }
}
