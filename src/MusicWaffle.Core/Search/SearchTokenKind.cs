namespace MusicWaffle.Core.Search;

/// <summary>
/// Kind of a query text piece
/// </summary>
public enum SearchTokenKind
{
    Word,
    Quoted,
    Operator,
    Not,
    LeftBracket,
    RightBracket
}
