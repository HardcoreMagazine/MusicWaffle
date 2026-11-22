namespace MusicWaffle.Core.Search;

/// <summary>
/// How a text is compared in the query builder
/// </summary>
public enum SearchTextCondition
{
    Contains,
    Is,
    StartsWith,
    EndsWith
}
