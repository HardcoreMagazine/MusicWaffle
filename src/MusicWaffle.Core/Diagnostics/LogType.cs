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
    /// Warnings Messages
    /// </summary>
    WARNING,
    /// <summary>
    /// Errors
    /// </summary>
    ERROR,
    /// <summary>
    /// Critical errors that cause entire app to shut down
    /// </summary>
    FATAL,
}