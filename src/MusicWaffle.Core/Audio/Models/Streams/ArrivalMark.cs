namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// A place of the stream that a sound can be started at, and the time it came (seconds of the clock of the buffer)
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