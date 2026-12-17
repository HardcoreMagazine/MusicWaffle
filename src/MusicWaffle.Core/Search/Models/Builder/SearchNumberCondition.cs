namespace MusicWaffle.Core.Search.Models.Builder;

/// <summary>
/// How a number, size, duration or date is compared in the query builder
/// </summary>
public enum SearchNumberCondition
{
    Is,
    GreaterThan,
    AtLeast,
    LessThan,
    AtMost,
    Between
}
