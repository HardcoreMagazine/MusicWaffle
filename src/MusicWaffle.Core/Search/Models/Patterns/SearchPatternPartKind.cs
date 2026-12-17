namespace MusicWaffle.Core.Search.Models.Patterns;

/// <summary>
/// Kind of a wildcard pattern piece
/// </summary>
internal enum SearchPatternPartKind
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
