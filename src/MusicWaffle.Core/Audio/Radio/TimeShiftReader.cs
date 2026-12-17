using MusicWaffle.Core.Audio.Models.Streams;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// The bytes of a time shift buffer from an offset on, as a stream for a decoder. Waits at the end of the buffer for what comes next.
/// Reads 0 bytes when the stream is over, when the end that was given is reached, or when the token was cancelled (that is how a decoder that waits here is made to give up)
/// </summary>
internal sealed class TimeShiftReader : Stream
{
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }
    
    private readonly TimeShiftBuffer _buffer;
    private readonly CancellationToken _token;
    private readonly long _end;
    private readonly byte[]? _head;
    private int _headOffset;
    private long _offset;
    
    /// <param name="buffer">The bytes of the stream</param>
    /// <param name="offset">Where in the stream to start. Must be a place that a decoder can start at</param>
    /// <param name="head">What the decoder needs to know before it can make sense of the bytes: it comes first. Null when there is none</param>
    /// <param name="token">Cancelling it ends the reading</param>
    /// <param name="end">The offset where the reading ends, whatever follows it: by default it goes on with the stream</param>
    public TimeShiftReader(TimeShiftBuffer buffer, long offset, StreamHead? head, CancellationToken token, long end = long.MaxValue)
    {
        _buffer = buffer;
        _token = token;
        _end = end;
        _head = head?.Data;
        _offset = head != null ? Math.Max(offset, head.End) : offset;
    }
    
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
    
    public override int Read(Span<byte> buffer)
    {
        int read;
        if (_head != null && _headOffset < _head.Length)
        {
            read = Math.Min(buffer.Length, _head.Length - _headOffset);
            _head.AsSpan(_headOffset, read).CopyTo(buffer);
            _headOffset += read;
        }
        else
        {
            read = _offset < _end
                ? _buffer.Read(ref _offset, buffer[..(int)Math.Min(buffer.Length, _end - _offset)], _token)
                : 0;
        }
        
        return read;
    }
    
    public override void Flush() { }
    
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    
    public override void SetLength(long value) => throw new NotSupportedException();
    
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}