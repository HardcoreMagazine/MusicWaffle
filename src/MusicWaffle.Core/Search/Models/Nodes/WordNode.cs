namespace MusicWaffle.Core.Search.Models.Nodes;

/// <summary>
/// A word without a field: looked for in the default fields of the target
/// </summary>
internal class WordNode : SearchNodeBase
{
    public string Text { get; }
    
    public bool IsQuoted { get; }
    
    public WordNode(string text, bool isQuoted)
    {
        Text = text;
        IsQuoted = isQuoted;
    }
}
