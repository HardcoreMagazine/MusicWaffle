using MusicWaffle.Core.Audio.Models.Clips;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;
using SoundFlow.Utils;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Writes the last part of what a station buffer holds as an MP3 stream. A station that sends MP3 gets its bytes copied unchanged (nothing is encoded twice).
/// Any other station (and an MP3 with no bitrate in its frames) is decoded and encoded again, at the bitrate that the bytes of the clip show
/// </summary>
internal sealed class RadioClip
{
    // the bitrate is measured as bytes divided by seconds, which says nothing for a clip shorter than this many seconds
    private const double MinSeconds = 1d;
    // the first bytes of the clip tell whether it is MP3
    private const int ProbeBytes = 8192;
    private const int CopyBytes = 65536;
    private const int ChunkFrames = 4096;
    // the MP3 encoder takes mono or stereo sound only
    private const int Mp3Channels = 2;
    // the bitrates MP3 defines (kilobits per second); the one nearest to the measured bitrate becomes the bitrate of the clip
    private static readonly int[] StandardRates =
    [
        32,
        40,
        48,
        56,
        64,
        80,
        96,
        112,
        128,
        160,
        192,
        224,
        256,
        320
    ];
    // a clip that is encoded again gets the highest of these that its measured bitrate reaches; below the last one it keeps the measured bitrate
    private static readonly int[] Presets =
    [
        320,
        256,
        192,
        128
    ];
    private readonly Func<Stream, Action<string>, ISoundDecoder> _openDecoder;
    private readonly Func<Stream, AudioFormat, int, IClipEncoder> _openEncoder;
    
    /// <param name="openDecoder">Opens the decoder for the bytes of the station</param>
    public RadioClip(Func<Stream, Action<string>, ISoundDecoder> openDecoder)
        : this(openDecoder, (output, format, bitRate) => new Mp3ClipEncoder(output, format, bitRate))
    {
    }
    
    // the sound handling is passed in so that the clip can be tested without the native libraries
    private RadioClip(Func<Stream, Action<string>, ISoundDecoder> openDecoder, Func<Stream, AudioFormat, int, IClipEncoder> openEncoder)
    {
        _openDecoder = openDecoder;
        _openEncoder = openEncoder;
    }
    
    /// <summary>
    /// Blocking: call it from a background thread. Writes the last seconds held (all of them if fewer) to the destination, which stays open.
    /// Returns the length written and the bitrate in kilobits per second. The length can be up to a second more than asked for, because the clip starts at a point that can be decoded.
    /// Progress runs from 0 to 1 until the last bytes are written. Throws OperationCanceledException when cancelled (what was written is incomplete)
    /// </summary>
    public RadioClipResult Write(TimeShiftBuffer buffer, double seconds, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        if (seconds <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "The length of the clip must be above 0");
        }
        
        var hold = buffer.TryHoldLast(seconds) ?? throw new InvalidOperationException("Nothing of the station is held yet");
        try
        {
            if (hold.Seconds < MinSeconds)
            {
                throw new InvalidOperationException("Less than a second of the station is held");
            }
            
            var rate = Measure(hold.End - hold.Start, hold.Seconds);
            var head = buffer.HeadFor(hold.Start);
            var frame = head == null ? FindFrame(buffer, hold.Start, hold.End, token) : null;
            RadioClipResult result;
            if (frame != null)
            {
                // a decoder that starts in the middle of an MP3 stream skips to its first frame, and so does a player that opens the clip; here the part before it is cut off
                Copy(buffer, frame.Value, hold.End, destination, progress, token);
                result = new RadioClipResult(hold.Seconds, rate);
            }
            else
            {
                using (var reader = new TimeShiftReader(buffer, hold.Start, head, token, hold.End))
                {
                    result = Transcode(reader, hold.Seconds, Flatten(rate), destination, progress, token);
                }
            }
            
            progress?.Report(1d);
            return result;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            // a decoder that gets no more bytes may fail on them, which is not an error
            throw new OperationCanceledException(token);
        }
        finally
        {
            buffer.Release(hold);
        }
    }
    
    // bytes divided by seconds, in kilobits per second, mapped to the nearest MP3 bitrate (a stream above the highest one gets the highest)
    private static int Measure(long bytes, double seconds)
    {
        var measured = bytes * 8d / 1000d / seconds;
        var nearest = StandardRates[0];
        foreach (var rate in StandardRates)
        {
            if (Math.Abs(rate - measured) < Math.Abs(nearest - measured))
            {
                nearest = rate;
            }
        }
        
        return nearest;
    }
    
    // a stream that is encoded again never gets more than 320 and falls to the step below its bitrate (224 gives 192)
    private static int Flatten(int rate)
    {
        var step = Array.Find(Presets, preset => rate >= preset);
        return step != 0 ? step : rate;
    }
    
    // the offset of the first MP3 frame in the clip, or null when the clip is not MP3
    private static long? FindFrame(TimeShiftBuffer buffer, long start, long end, CancellationToken token)
    {
        using (var probe = new MemoryStream())
        {
            Copy(buffer, start, Math.Min(start + ProbeBytes, end), probe, null, token);
            var place = Mp3FrameFinder.FindStart(probe.GetBuffer().AsSpan(0, (int)probe.Length));
            return place != null ? start + place.Value : null;
        }
    }
    
    // copies the bytes of the buffer between two offsets; they are held, so the buffer does not drop them
    private static void Copy(TimeShiftBuffer buffer, long start, long stop, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        var chunk = new byte[CopyBytes];
        var offset = start;
        var last = -1;
        var read = 1;
        while (offset < stop && read > 0)
        {
            token.ThrowIfCancellationRequested();
            read = buffer.Read(ref offset, chunk.AsSpan(0, (int)Math.Min(chunk.Length, stop - offset)), token);
            destination.Write(chunk, 0, read);
            Report(progress, (offset - start) / (double)(stop - start), ref last);
        }
        
        token.ThrowIfCancellationRequested();
    }
    
    private RadioClipResult Transcode(Stream source, double length, int bitRate, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        using (var decoder = _openDecoder(source, _ => { }))
        {
            var channels = Math.Min(decoder.Channels, Mp3Channels);
            var format = new AudioFormat
            {
                Format = SampleFormat.F32,
                Channels = channels,
                Layout = AudioFormat.GetLayoutFromChannels(channels),
                SampleRate = decoder.SampleRate
            };
            using (var encoder = _openEncoder(destination, format, bitRate))
            {
                var frames = Transfer(decoder, encoder, channels, length * decoder.SampleRate, progress, token);
                encoder.Finish();
                return new RadioClipResult(frames / (double)decoder.SampleRate, bitRate);
            }
        }
    }
    
    // decodes and encodes the frames until the decoder has no more, and returns the number of frames
    private static long Transfer(ISoundDecoder decoder, IClipEncoder encoder, int encoderChannels, double expectedFrames, IProgress<double>? progress, CancellationToken token)
    {
        var channels = decoder.Channels;
        var buffer = new float[ChunkFrames * channels];
        var frames = 0L;
        var last = -1;
        var read = 1;
        while (read > 0)
        {
            token.ThrowIfCancellationRequested();
            read = decoder.Decode(buffer);
            if (read > 0)
            {
                frames += read / channels;
                if (encoderChannels == channels)
                {
                    encoder.Encode(buffer.AsSpan(0, read));
                }
                else
                {
                    encoder.Encode(ChannelMixer.Mix(buffer.AsSpan(0, read).ToArray(), channels, encoderChannels));
                }
                
                Report(progress, frames / expectedFrames, ref last);
            }
        }
        
        token.ThrowIfCancellationRequested();
        return frames;
    }
    
    // reports the progress only when the percentage changed, not for every piece. It never reports 100; the caller reports the end
    private static void Report(IProgress<double>? progress, double fraction, ref int last)
    {
        var percent = (int)(Math.Clamp(fraction, 0d, 0.99d) * 100d);
        if (progress != null && percent != last)
        {
            last = percent;
            progress.Report(percent / 100d);
        }
    }
}