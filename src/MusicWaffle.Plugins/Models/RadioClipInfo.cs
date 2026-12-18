namespace MusicWaffle.Plugins.Models;

/// <summary>
/// What IPluginRadio.GetClipAsync wrote
/// </summary>
public sealed class RadioClipInfo
{
    /// <summary>
    /// The length of the clip, in seconds: the length that was asked for and up to a second more (the clip starts at a place of the stream that can be played),
    /// or less than that when the station held less. For an MP3 station (that is copied as it came) it is measured by the time the bytes came, not by the sound
    /// </summary>
    public required double Seconds { get; init; }
    
    /// <summary>
    /// The bitrate of the MP3, in kilobits per second: one that MP3 has (32, 40, ... 320)
    /// </summary>
    public required int BitRate { get; init; }
}
