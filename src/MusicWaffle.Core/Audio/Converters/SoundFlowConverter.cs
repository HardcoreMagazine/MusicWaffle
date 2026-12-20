using MusicWaffle.Core.Audio.Models;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;
using SoundFlow.Utils;

namespace MusicWaffle.Core.Audio.Converters;

/// <summary>
/// Converts audio files with the FFmpeg decoder and encoder of SoundFlow.
/// </summary>
public static class SoundFlowConverter
{
    // the frames decoded and encoded at a time
    private const int ChunkFrames = 4096;
    // the MP3 encoder takes mono or stereo sound only
    private const int Mp3Channels = 2;
    
    /// <summary>
    /// Blocking: call it from a background thread. Throws when the conversion fails, so handle it with care.
    /// Bitrate is in kilobits per second, for MP3 and Opus. Quality is on the oggenc scale (-1 to 10), for Vorbis.
    /// Null means the encoder defaults. Start and End select the part of the source to encode, in seconds; the default is the whole file
    /// </summary>
    public static void Convert(string source, string target, FileFormat format, int? bitrate, float? quality, double start = 0d, double? end = null)
    {
        using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
        {
            using (var decoder = new FFmpegDecoder(input, AudioFormat.DvdHq))
            {
                var firstFrame = (long)Math.Round(Math.Max(start, 0d) * decoder.SampleRate);
                var endFrame = end == null ? long.MaxValue : (long)Math.Round(end.Value * decoder.SampleRate);
                if (endFrame <= firstFrame)
                {
                    throw new ArgumentException("The range to encode is empty");
                }

                if (firstFrame > 0 && !decoder.Seek((int)Math.Min(firstFrame * decoder.Channels, int.MaxValue)))
                {
                    throw new InvalidOperationException("Cannot seek in the source");
                }

                var channels = format == FileFormat.MP3 ? Math.Min(decoder.Channels, Mp3Channels) : decoder.Channels;
                var encoderFormat = new AudioFormat
                {
                    Format = SampleFormat.F32,
                    Channels = channels,
                    Layout = AudioFormat.GetLayoutFromChannels(channels),
                    SampleRate = decoder.SampleRate
                };
                var options = new FFmpegEncoderOptions
                {
                    BitRate = bitrate * 1000,
                    Quality = quality
                };

                // a stream that can seek lets the encoder write the length into the header of WAV, AIFF, FLAC and MP3 files
                using (var output = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, 65536))
                {
                    using (var encoder = new FFmpegEncoder(output, format.ToString().ToLowerInvariant(), encoderFormat, options))
                    {
                        Transfer(decoder, encoder, endFrame - firstFrame, channels);
                        encoder.Finish();
                    }
                }
            }
        }
    }
    
    // decodes the frames and encodes them, until the end of the range or of the file
    private static void Transfer(ISoundDecoder decoder, ISoundEncoder encoder, long frames, int encoderChannels)
    {
        var channels = decoder.Channels;
        var buffer = new float[ChunkFrames * channels];
        var left = frames;
        while (left > 0)
        {
            var read = decoder.Decode(buffer.AsSpan(0, (int)Math.Min(ChunkFrames, left) * channels));
            if (read <= 0)
            {
                break;
            }
            
            left -= read / channels;
            if (encoderChannels == channels)
            {
                encoder.Encode(buffer.AsSpan(0, read));
            }
            else
            {
                encoder.Encode(ChannelMixer.Mix(buffer.AsSpan(0, read).ToArray(), channels, encoderChannels));
            }
        }
    }
}