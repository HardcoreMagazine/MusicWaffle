namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Marks the controls added for plugins ("Tag"), so the next call of "PluginMenuExtensions" can remove them
/// </summary>
internal sealed class PluginMark
{
    public static PluginMark Instance { get; } = new();
}
