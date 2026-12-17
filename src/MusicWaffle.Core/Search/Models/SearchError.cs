namespace MusicWaffle.Core.Search.Models;

/// <summary>
/// A mistake in the typed query. Never thrown, always returned.
/// Key is a localization key.
/// Args are values the caller writes after the localized text (the text has no placeholders)
/// </summary>
public class SearchError
{
    public string Key { get; }
    
    public IReadOnlyList<string> Args { get; }
    
    /// <summary>
    /// Where the problem starts in the typed text
    /// </summary>
    public int Position { get; }
    
    public int Length { get; }
    
    public SearchError(string key, int position, int length, params string[] args)
    {
        Key = key;
        Position = position;
        Length = length;
        Args = args;
    }
}
