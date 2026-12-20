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
    /// Anything that can cripple or limit app functionality, for example a core component failing to initialize
    /// </summary>
    CRIT,
    /// <summary>
    /// Anything unhandled that crashes the app
    /// </summary>
    FATAL,
}