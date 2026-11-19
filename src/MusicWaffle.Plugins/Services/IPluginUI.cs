namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Windows of a plugin: they belong to the main window of the application. All texts are shown as they are:
/// the plugin translates them. The task ends when the user closes the window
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
    /// A question that is answered with a text. Null = the user cancelled
    /// </summary>
    public Task<string?> PromptAsync(string title, string message, string? defaultValue = null);
}
