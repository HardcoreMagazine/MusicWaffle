namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// The start of a stream that a decoder needs to make sense of the rest of it: the headers of an Ogg stream (every song of a chained one has its own),
/// or the metadata of a FLAC stream. These are the bytes from Start up to End
/// </summary>
internal sealed class StreamHead
{
    /// <summary>
    /// A head that is longer is not kept: what a stream says before its sound is small
    /// </summary>
    public const int MaxBytes = 4194304;
    
    public long Start { get; }
    public long End { get; }
    public byte[] Data { get; }
    
    /// <param name="start">Where the head starts in the stream</param>
    /// <param name="end">Where it ends: the bytes of the head are the ones from start up to here</param>
    /// <param name="data">The bytes of the head</param>
    public StreamHead(long start, long end, byte[] data)
    {
        Start = start;
        End = end;
        Data = data;
    }
}