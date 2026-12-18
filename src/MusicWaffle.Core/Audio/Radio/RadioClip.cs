using MusicWaffle.Core.Audio.Models.Clips;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;
using SoundFlow.Utils;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Writes the last part of what a station buffer holds as an MP3 stream. A station that sends MP3 gets its bytes copied as they came (nothing is encoded twice),
/// any other (and an MP3 that has no bitrate in its frames) is decoded and encoded again, at the bitrate that the bytes of the clip tell
/// </summary>
internal sealed class RadioClip
{
    // the bitrate is the bytes divided by the seconds: for less than this many seconds that is no measure
    private const double MinSeconds = 1d;
    // the first bytes of the clip tell whether it is MP3
    private const int ProbeBytes = 8192;
    private const int CopyBytes = 65536;
    private const int ChunkFrames = 4096;
    // the MP3 encoder takes mono or stereo sound only
    private const int Mp3Channels = 2;
    // the bitrates of MP3 (kilobits per second): the one that is nearest to the measured one is the bitrate of the clip
    private static readonly int[] StandardRates = [32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320];
    // a clip that is encoded again gets the highest of these that its measured bitrate reaches (below the last one: as it is)
    private static readonly int[] Presets = [320, 256, 192, 128];
    private readonly Func<Stream, Action<string>, ISoundDecoder> _openDecoder;
    private readonly Func<Stream, AudioFormat, int, IClipEncoder> _openEncoder;
    
    /// <param name="openDecoder">Opens the decoder for the bytes of the station</param>
    public RadioClip(Func<Stream, Action<string>, ISoundDecoder> openDecoder)
        : this(openDecoder, (output, format, bitRate) => new Mp3ClipEncoder(output, format, bitRate))
    {
    }
    
    // what is done with the sound is given from outside, so that the clip can be tested without the native libraries
    private RadioClip(Func<Stream, Action<string>, ISoundDecoder> openDecoder, Func<Stream, AudioFormat, int, IClipEncoder> openEncoder)
    {
        _openDecoder = openDecoder;
        _openEncoder = openEncoder;
    }
    
    /// <summary>
    /// Blocking, call from a background thread. Writes the last seconds that are held (all of them, when there are less) to the destination, and does not close it.
    /// Gives the length that was written (a little more than asked for, up to a second: the clip starts at a place that can be decoded) and its bitrate in kilobits per second.
    /// Progress: 0 to 1, until the last bytes are written. Throws OperationCanceledException when cancelled (what was written is not complete then)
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
                // a decoder that starts in the middle of an MP3 stream skips to its first frame: a player that opens the clip does the same, but here it is cut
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
            // a decoder that got no more bytes may fail on them: that is not an error
            throw new OperationCanceledException(token);
        }
        finally
        {
            buffer.Release(hold);
        }
    }
    
    // bytes divided by seconds, in kilobits per second: the nearest bitrate that MP3 has (a stream above the highest one gets the highest)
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
    
    // a stream that is encoded again does not get more than 320, and falls to the step below its bitrate (a 224 gets 192)
    private static int Flatten(int rate)
    {
        var step = Array.Find(Presets, preset => rate >= preset);
        return step != 0 ? step : rate;
    }
    
    // the place of the first frame of MP3 in the clip. Null when the clip is not MP3
    private static long? FindFrame(TimeShiftBuffer buffer, long start, long end, CancellationToken token)
    {
        using (var probe = new MemoryStream())
        {
            Copy(buffer, start, Math.Min(start + ProbeBytes, end), probe, null, token);
            var place = Mp3FrameFinder.FindStart(probe.GetBuffer().AsSpan(0, (int)probe.Length));
            return place != null ? start + place.Value : null;
        }
    }
    
    // copies the bytes of the buffer from one offset to another one. They are held: the buffer does not drop them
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
    
    // decodes the frames and encodes them, until the decoder has no more. Gives the count of the frames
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
    
    // tells the progress when the percent changed (not for every piece). Never 100: the end is told by the caller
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