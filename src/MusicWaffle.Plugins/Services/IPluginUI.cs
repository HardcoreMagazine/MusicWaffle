namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Windows a plugin can open; they belong to the application's main window. All texts are shown as given, so the plugin translates them itself.
/// Each task ends when the user closes the window
/// </summary>
public interface IPluginUI
{
    /// <summary>
    /// A message with one button
    /// </summary>
    public Task ShowMessageAsync(string title, string message);
    
    /// <summary>
    /// A question. True = the user chose "yes"
    /// </summary>
    /// <param name="yes">Text of the confirming button; null = the application's own</param>
    /// <param name="no">Text of the declining button; null = the application's own</param>
    public Task<bool> ConfirmAsync(string title, string message, string? yes = null, string? no = null);
    
    /// <summary>
    /// Asks for a text. Returns null when the user cancelled
    /// </summary>
    public Task<string?> PromptAsync(string title, string message, string? defaultValue = null);
}
