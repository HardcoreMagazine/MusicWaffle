namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// A point of the stream where playback can start, and the time it arrived (in seconds on the buffer's clock)
/// </summary>
internal sealed class ArrivalMark
{
    public long Offset { get; }
    public double Time { get; }
    
    public ArrivalMark(long offset, double time)
    {
        Offset = offset;
        Time = time;
    }
}