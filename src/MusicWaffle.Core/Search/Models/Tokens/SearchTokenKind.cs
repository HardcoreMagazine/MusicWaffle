namespace MusicWaffle.Core.Search.Models.Tokens;

/// <summary>
/// Kind of a query text piece
/// </summary>
internal enum SearchTokenKind
{
    Word,
    Quoted,
    Operator,
    Not,
    LeftBracket,
    RightBracket
}
