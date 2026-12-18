namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// Follows the bytes of a stream as they arrive: finds the places where a decoder can start, and the heads it needs there
/// </summary>
internal interface IStreamScanner
{
    /// <summary>
    /// Takes the next bytes of the stream. The heads that became complete are added to the list.
    /// Returns the offset of a place where a decoder can start, that was found in these bytes (it can begin in the bytes before them: a page that
    /// they cut in two). -1 when there is none
    /// </summary>
    public long Feed(ReadOnlySpan<byte> data, long offset, List<StreamHead> heads);
}