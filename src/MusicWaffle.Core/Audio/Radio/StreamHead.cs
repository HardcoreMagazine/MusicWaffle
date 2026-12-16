namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// The start of a stream that a decoder needs to make sense of the rest of it: the headers of an Ogg stream (every song of a chained one has its own),
/// or the metadata of a FLAC stream. These are the bytes from Start up to End
/// </summary>
internal sealed record StreamHead(long Start, long End, byte[] Data)
{
    /// <summary>
    /// A head that is longer is not kept: what a stream says before its sound is small
    /// </summary>
    public const int MaxBytes = 4194304;
}