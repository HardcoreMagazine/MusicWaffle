namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// Operator between a field and its value
/// </summary>
internal enum SearchOperator
{
    /// <summary>
    /// ':' or the word "contains"
    /// </summary>
    Contains,
    /// <summary>
    /// '='
    /// </summary>
    Equal,
    /// <summary>
    /// The word "like": the whole value must match the pattern
    /// </summary>
    Like,
    Greater,
    GreaterOrEqual,
    Less,
    LessOrEqual
}
