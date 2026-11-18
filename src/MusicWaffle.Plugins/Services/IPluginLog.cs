namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Application log, as seen by a plugin
/// </summary>
public interface IPluginLog
{
    public void Info(string message);
    
    public void Error(string message, Exception? exception = null);
}
