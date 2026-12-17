namespace MusicWaffle.Core.Audio.Models.Clips;

/// <summary>
/// What RadioClip wrote
/// </summary>
public sealed class RadioClipResult
{
    /// <summary>
    /// The length of the clip, in seconds
    /// </summary>
    public double Seconds { get; }
    
    /// <summary>
    /// The bitrate of the MP3, in kilobits per second
    /// </summary>
    public int BitRate { get; }
    
    public RadioClipResult(double seconds, int bitRate)
    {
        Seconds = seconds;
        BitRate = bitRate;
    }
}