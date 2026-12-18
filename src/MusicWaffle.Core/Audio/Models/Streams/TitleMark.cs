namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// The title of the song whose sound starts at a place of the stream
/// </summary>
internal sealed class TitleMark
{
    public long Offset { get; }
    public string? Title { get; }
    
    public TitleMark(long offset, string? title)
    {
        Offset = offset;
        Title = title;
    }
}