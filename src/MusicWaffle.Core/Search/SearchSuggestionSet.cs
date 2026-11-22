namespace MusicWaffle.Core.Search;

/// <summary>
/// Field names offered for the word being typed. Accepting one replaces Length characters from Start
/// with "name:"
/// </summary>
public class SearchSuggestionSet
{
    /// <summary>
    /// Where the typed part of the field name starts in the text
    /// </summary>
    public int Start { get; }
    
    public int Length { get; }
    
    public IReadOnlyList<string> Names { get; }
    
    public SearchSuggestionSet(int start, int length, IReadOnlyList<string> names)
    {
        Start = start;
        Length = length;
        Names = names;
    }
    
    /// <summary>
    /// The text with the name accepted, and where the caret goes
    /// </summary>
    public string Accept(string text, int index, out int caret)
    {
        var insert = Names[index] + ":";
        caret = Start + insert.Length;
        return text.Remove(Start, Length).Insert(Start, insert);
    }
}
