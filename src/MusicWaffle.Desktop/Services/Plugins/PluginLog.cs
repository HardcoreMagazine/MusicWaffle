using System;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Application log with the plugin ID in front of every line
/// </summary>
internal sealed class PluginLog : IPluginLog
{
    private readonly string _prefix;
    
    public PluginLog(string pluginID)
    {
        _prefix = $"[Plugin {pluginID}]";
    }
    
    public void Info(string message)
    {
        Log.Write(LogType.INFO, $"{_prefix} {message}");
    }
    
    public void Error(string message, Exception? exception = null)
    {
        Log.Write(LogType.ERROR, exception == null ? $"{_prefix} {message}" : $"{_prefix} {message}: {exception}");
    }
}
