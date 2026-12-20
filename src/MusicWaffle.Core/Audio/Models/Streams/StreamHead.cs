namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// The start of a stream that a decoder needs in order to make sense of the rest: the headers of an Ogg stream (every song of a chained
/// stream has its own) or the metadata of a FLAC stream. These are the bytes from Start up to End
/// </summary>
internal sealed class StreamHead
{
    /// <summary>
    /// A longer head is not kept, because what a stream says before its sound is small
    /// </summary>
    public const int MaxBytes = 4194304; // 4 MB
    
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