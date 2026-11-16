namespace MusicWaffle.Core.Search;

/// <summary>
/// Kind of a wildcard pattern piece
/// </summary>
public enum SearchPatternPartKind
{
    Literal,
    /// <summary>
    /// '?' - exactly one character
    /// </summary>
    One,
    /// <summary>
    /// '*' - any amount of characters, also none
    /// </summary>
    Many
}
