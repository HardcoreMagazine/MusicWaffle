namespace MusicWaffle.Core.Audio.Models.Clips;

/// <summary>
/// A part of the buffer that is kept from being dropped, until it is released: the end of what was held when it was taken.
/// The head of the stream that belongs to its start (Ogg, FLAC) is kept as well: TimeShiftBuffer.HeadFor gives it
/// </summary>
internal sealed class BufferHold
{
    public long Start { get; }
    public long End { get; }
    public double Seconds { get; }
    
    /// <param name="start">Where the part starts</param>
    /// <param name="end">Where it ends: what was held when it was taken</param>
    /// <param name="seconds">How long it is</param>
    public BufferHold(long start, long end, double seconds)
    {
        Start = start;
        End = end;
        Seconds = seconds;
    }
}