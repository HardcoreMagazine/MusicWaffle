namespace MusicWaffle.Core.Diagnostics;

public enum LogType
{
    /// <summary>
    /// General information messages
    /// </summary>
    INFO,
    /// <summary>
    /// General errors
    /// </summary>
    ERROR,
    /// <summary>
    /// Anything that can cripple/limit app functionality, e.g. core component initialization failure
    /// </summary>
    CRIT,
    /// <summary>
    /// Anything unhandled that crashes the app
    /// </summary>
    FATAL,
}