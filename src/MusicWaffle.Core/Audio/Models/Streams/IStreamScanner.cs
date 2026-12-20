namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// Follows the bytes of a stream as they arrive and finds the points where a decoder can start, together with the heads it needs there
/// </summary>
internal interface IStreamScanner
{
    /// <summary>
    /// Takes the next bytes of the stream. Heads that became complete are added to the list.
    /// Returns the offset of a point where a decoder can start, found in these bytes (it may begin in the bytes before them,
    /// when these bytes cut a page in two), or -1 when there is none
    /// </summary>
    public long Feed(ReadOnlySpan<byte> data, long offset, List<StreamHead> heads);
}