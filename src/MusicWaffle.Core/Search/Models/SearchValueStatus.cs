namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// Result of reading a typed date
/// </summary>
internal enum SearchValueStatus
{
    Ok,
    /// <summary>
    /// The text is not written the way this kind of value is written
    /// </summary>
    BadFormat,
    /// <summary>
    /// Written correctly, but does not exist
    /// </summary>
    Invalid
}
