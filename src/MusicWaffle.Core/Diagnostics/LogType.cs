namespace MusicWaffle.Core.Diagnostics;

public enum LogType
{
    /// <summary>
    /// Debug Messages (dev/pre-release builds only)
    /// </summary>
    DEBUG,
    /// <summary>
    /// General Information Messages
    /// </summary>
    INFO,
    /// <summary>
    /// Warning Messages
    /// </summary>
    WARNING,
    /// <summary>
    /// Errors
    /// </summary>
    ERROR,
    /// <summary>
    /// Critical errors that could limit app functionality, e.g. core component initialization failure
    /// </summary>
    FATAL,
}