using MusicWaffle.Core.Audio.Models.Clips;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Encodes the sound of a clip as MP3, with FFmpeg
/// </summary>
internal sealed class Mp3ClipEncoder : IClipEncoder
{
    private readonly FFmpegEncoder _encoder;
    
    /// <param name="output">Where the MP3 is written. A stream that can seek gets the length written into the file</param>
    /// <param name="format">The sound that comes: mono or stereo</param>
    /// <param name="bitRate">Kilobits per second</param>
    public Mp3ClipEncoder(Stream output, AudioFormat format, int bitRate)
    {
        _encoder = new FFmpegEncoder(output, "mp3", format, new FFmpegEncoderOptions { BitRate = bitRate * 1000 });
    }
    
    public void Encode(Span<float> samples) => _encoder.Encode(samples);
    
    public void Finish() => _encoder.Finish();
    
    public void Dispose() => _encoder.Dispose();
}