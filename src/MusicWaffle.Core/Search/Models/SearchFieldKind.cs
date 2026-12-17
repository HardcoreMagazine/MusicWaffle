namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// What kind of value a field holds, and so how a typed value is read and compared
/// </summary>
public enum SearchFieldKind
{
    Text,
    /// <summary>
    /// Whole number (year, rating). May be stored as text in the database
    /// </summary>
    Whole,
    /// <summary>
    /// Sample rate, compared in kHz
    /// </summary>
    Frequency,
    /// <summary>
    /// Seconds, typed as 3:30
    /// </summary>
    Duration,
    /// <summary>
    /// Bytes, typed as 5mb
    /// </summary>
    Size,
    Date,
    YesNo,
    /// <summary>
    /// is:favorite, has:lyrics - the value picks one of a few ready-made conditions
    /// </summary>
    Flag
}
