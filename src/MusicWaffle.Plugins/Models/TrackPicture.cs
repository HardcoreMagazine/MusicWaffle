namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A picture of a track file
/// </summary>
public sealed record TrackPicture
{
    public required PictureType Type { get; init; }
    
    /// <summary>
    /// The image file as it is stored (JPEG, PNG)
    /// </summary>
    public required byte[] Data { get; init; }
}
