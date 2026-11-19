using System;
using System.Threading;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// The turn of one web server: the requests of all plugins to it go one after another, with a pause between them
/// </summary>
internal sealed class HostGate
{
    public SemaphoreSlim Lock { get; } = new(1, 1);
    public DateTime NextStart { get; set; } = DateTime.MinValue;
}
