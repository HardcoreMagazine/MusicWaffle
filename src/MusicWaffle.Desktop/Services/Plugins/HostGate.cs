using System.Threading;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The turn of one web server: the requests of all plugins to it go one after another, with a pause between them
/// </summary>
internal sealed class HostGate
{
    public SemaphoreSlim Lock { get; } = new(1, 1);
    
    /// <summary>
    /// When the next request may start, in milliseconds of "Environment.TickCount64": that clock does not jump when the
    /// date or the time of the computer is changed
    /// </summary>
    public long NextStart { get; set; }
}
