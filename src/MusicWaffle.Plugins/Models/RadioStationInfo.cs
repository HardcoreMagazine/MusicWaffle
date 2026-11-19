namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A radio station of the library
/// </summary>
public sealed record RadioStationInfo
{
    public required int ID { get; init; }
    
    /// <summary>
    /// Address of the stream
    /// </summary>
    public required string Location { get; init; }
    
    public string Title { get; init; } = string.Empty;
    public string Genre { get; init; } = string.Empty;
}
