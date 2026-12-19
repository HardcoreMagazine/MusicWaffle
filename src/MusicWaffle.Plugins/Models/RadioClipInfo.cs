namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What IPluginRadio.GetClipAsync wrote
/// </summary>
public sealed class RadioClipInfo
{
    /// <summary>
    /// The length of the clip in seconds: the length that was asked for plus up to one second more (the clip starts at a point of the stream
    /// where playback can begin), or less if the station held less. For an MP3 station, which is copied unchanged, it is measured by the time
    /// the bytes arrived, not by the audio
    /// </summary>
    public required double Seconds { get; init; }
    
    /// <summary>
    /// The bitrate of the MP3 in kilobits per second, always one that MP3 defines (32, 40, ... 320)
    /// </summary>
    public required int BitRate { get; init; }
}
