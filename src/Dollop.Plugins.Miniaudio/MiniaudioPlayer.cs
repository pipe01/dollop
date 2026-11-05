using System;
using System.Diagnostics;
using Dollop.API;
using MiniAudioEx.Native;

using static MiniAudioEx.Native.MiniAudioNative;

namespace Dollop.Plugins.Miniaudio;

class MiniaudioPlayer : IPlayer
{
    public MiniaudioPlayer()
    {

    }

    public void Play(Stream stream)
    {
        var mem = new MemoryStream();
        stream.CopyTo(mem);

        Debug.WriteLine(mem.Length);

        var decoder = new ma_decoder_ptr(true);
        var decoderConfig = new ma_decoder_config();

        ma_result ma_decoder_read_proc(ma_decoder_ptr pDecoder, IntPtr pBufferOut, size_t bytesToRead, out size_t pBytesRead)
        {
            Span<byte> span;
            unsafe
            {
                span = new Span<byte>((void*)pBufferOut, (int)bytesToRead.ToUInt32());
            }

            pBytesRead = mem.Read(span);

            return ma_result.success;
        }
        ma_result ma_decoder_seek_proc(ma_decoder_ptr pDecoder, long byteOffset, ma_seek_origin origin)
        {
            mem.Seek(byteOffset, origin switch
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
            ma_decoder_read_pcm_frames(decoder, pOutput, frameCount, 0);
        }

        var result = ma_decoder_init(ma_decoder_read_proc, ma_decoder_seek_proc, 0, ref decoderConfig, decoder);

        ma_decoder decoderData;
        unsafe
        {
            decoderData = *decoder.Get();
        }

        var deviceConfig = ma_device_config_init(ma_device_type.playback);
        var device = new ma_device_ptr(true);

        deviceConfig.playback.format = decoderData.outputFormat;
        deviceConfig.playback.channels = decoderData.outputChannels;
        deviceConfig.sampleRate = decoderData.outputSampleRate;
        deviceConfig.SetDataCallback(ma_device_data_proc);

        result = ma_device_init(default, ref deviceConfig, device);
        if (result != ma_result.success)
        {
            ma_decoder_uninit(decoder);
            return;
        }

        ma_device_set_master_volume(device, 0.1f);

        result = ma_device_start(device);
        if (result != ma_result.success)
        {
            ma_decoder_uninit(decoder);
            ma_device_uninit(device);
            return;
        }
    }
}
