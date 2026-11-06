using System.Diagnostics;
using System.Text;
using Dollop.API;
using MiniAudioEx.Core.AdvancedAPI;
using MiniAudioEx.Native;

using static MiniAudioEx.Native.MiniAudioNative;

namespace Dollop.Plugins.Miniaudio;

class MiniaudioPlayer : IPlayer
{
    private readonly MaDevice Device;

    public MiniaudioPlayer()
    {
        Device = new MaDevice();
    }

    public void Play(Stream stream)
    {
        Device.Stop();

        // var mem = new MemoryStream();
        // stream.CopyTo(mem);
        // Debug.WriteLine(mem.Length);

        var decoder = new MaDecoder();

        ma_result ma_decoder_read_proc(ma_decoder_ptr pDecoder, IntPtr pBufferOut, size_t bytesToRead, out size_t pBytesRead)
        {
            Span<byte> span;
            unsafe
            {
                span = new Span<byte>((void*)pBufferOut, (int)bytesToRead.ToUInt32());
            }

            pBytesRead = stream.Read(span);

            return ma_result.success;
        }
        ma_result ma_decoder_seek_proc(ma_decoder_ptr pDecoder, long byteOffset, ma_seek_origin origin)
        {
            if (origin == ma_seek_origin.end)
                return ma_result.not_implemented;

            stream.Seek(byteOffset, origin switch
            {
                ma_seek_origin.start => SeekOrigin.Begin,
                ma_seek_origin.current => SeekOrigin.Current,
                ma_seek_origin.end => SeekOrigin.End,
                _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
            });
            return ma_result.success;
        }

        void ma_device_data_proc(ma_device_ptr pDevice, IntPtr pOutput, IntPtr pInput, uint frameCount)
        {
            ma_decoder_read_pcm_frames(decoder.Handle, pOutput, frameCount, 0);
        }

        ma_decoder_config decoderConfig = new();
        decoderConfig.encodingFormat = ma_encoding_format.mp3;
        var result = ma_decoder_init(ma_decoder_read_proc, ma_decoder_seek_proc, 0, ref decoderConfig, decoder.Handle);

        ma_decoder_get_length_in_pcm_frames(decoder.Handle, out var length);
        System.Console.WriteLine("Frames: " + length);

        ma_decoder decoderData;
        unsafe
        {
            decoderData = *decoder.Handle.Get();
        }

        var deviceConfig = Device.GetConfig(ma_device_type.playback);

        deviceConfig.playback.format = decoderData.outputFormat;
        deviceConfig.playback.channels = decoderData.outputChannels;
        deviceConfig.sampleRate = decoderData.outputSampleRate;
        deviceConfig.SetDataCallback(ma_device_data_proc);

        result = Device.Initialize(deviceConfig);
        if (result != ma_result.success)
        {
            decoder.Dispose();
            return;
        }

        Device.SetMasterVolume(0.1f);
        decoder.SeekToPCMFrame(length - 50000);

        result = Device.Start();
        if (result != ma_result.success)
        {
            decoder.Dispose();
            return;
        }
    }
}
