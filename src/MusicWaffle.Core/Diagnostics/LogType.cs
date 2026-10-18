namespace MusicWaffle.Core.Diagnostics;

public enum LogType
{
    /// <summary>
    /// Debug Messages (dev/pre-release builds only)
    /// </summary>
    DEBUG,
    /// <summary>
    /// General information messages
    /// </summary>
    INFO,
    /// <summary>
    /// Warning messages
    /// </summary>
    WARNING,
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