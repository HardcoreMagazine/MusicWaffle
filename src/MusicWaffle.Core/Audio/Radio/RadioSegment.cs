using MusicWaffle.Core.Audio.Models.Streams;
using SoundFlow.Interfaces;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// A decoder that works from one point of the buffer onward. Cancelling it makes a decoder that is waiting for bytes return, so that the session can
/// move to another point (a seek). Cancelling the session's token does the same
/// </summary>
internal sealed class RadioSegment : IDisposable
{
    public bool IsCancelled => _cancel.IsCancellationRequested;
    public CancellationToken Token => _cancel.Token;
    public int Channels => _decoder?.Channels ?? 0;
    public int SampleRate => _decoder?.SampleRate ?? 0;
    
    private readonly CancellationTokenSource _cancel;
    private readonly TimeShiftReader _reader;
    private ISoundDecoder? _decoder;
    
    /// <param name="buffer">The bytes of the stream</param>
    /// <param name="offset">Where to start. Must be a place that a decoder can start at</param>
    /// <param name="head">What the decoder needs to know first, null when there is none</param>
    /// <param name="session">Cancelling it cancels this as well</param>
    public RadioSegment(TimeShiftBuffer buffer, long offset, StreamHead? head, CancellationToken session)
    {
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(session);
        _reader = new TimeShiftReader(buffer, offset, head, _cancel.Token);
    }
    
    /// <summary>
    /// Opens the decoder. Blocks while the decoder looks into the stream, and gives up when the segment is cancelled
    /// </summary>
    public void Open(Func<Stream, Action<string>, ISoundDecoder> openDecoder, Action<string> onTags)
    {
        _decoder = openDecoder(_reader, onTags);
    }
    
    /// <summary>
    /// Fills the buffer with sound. Returns 0 when the stream is over, or when the segment is not open or was cancelled
    /// </summary>
    public int Decode(Span<float> buffer)
    {
        return _decoder?.Decode(buffer) ?? 0;
    }
    
    public void Cancel()
    {
        _cancel.Cancel();
    }
    
    public void Dispose()
    {
        _decoder?.Dispose();
        _reader.Dispose();
        _cancel.Dispose();
    }
}