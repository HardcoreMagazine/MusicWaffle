namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// The sound of a Shoutcast / Icecast stream, without the titles that the server mixes into it: after every "interval" bytes of sound
/// comes a block of text (one byte for its length in 16-byte units, then the text). The text goes to the callback and the rest to the reader.
/// An interval of 0 means the stream has no such blocks
/// </summary>
internal sealed class IcyStream : Stream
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
    
    private readonly Stream _inner;
    private readonly byte[] _prefix;
    private readonly int _interval;
    private readonly Action<string> _onMetadata;
    private int _prefixOffset;
    private int _untilBlock;
    private bool _ended;
    
    /// <param name="inner">The connection, after the headers</param>
    /// <param name="prefix">The bytes already taken from the connection; they come first</param>
    /// <param name="interval">The "icy-metaint" header of the server</param>
    /// <param name="onMetadata">Gets the text of every block, on the thread that reads</param>
    public IcyStream(Stream inner, byte[] prefix, int interval, Action<string> onMetadata)
    {
        _inner = inner;
        _prefix = prefix;
        _interval = interval;
        _untilBlock = interval;
        _onMetadata = onMetadata;
    }
    
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
    
    public override int Read(Span<byte> buffer)
    {
        var read = 0;
        if (!_ended && !buffer.IsEmpty)
        {
            if (_interval > 0 && _untilBlock == 0)
            {
                _ended = !ReadBlock();
                _untilBlock = _interval;
            }
            
            if (!_ended)
            {
                var wanted = _interval > 0 ? Math.Min(buffer.Length, _untilBlock) : buffer.Length;
                read = ReadSource(buffer[..wanted]);
                _untilBlock -= read;
                _ended = read == 0;
            }
        }
        
        return read;
    }
    
    public override void Flush() { }
    
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    
    public override void SetLength(long value) => throw new NotSupportedException();
    
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    
    // false when the stream ended before the block did
    private bool ReadBlock()
    {
        var length = new byte[1];
        var complete = ReadFully(length);
        if (complete && length[0] > 0)
        {
            var text = new byte[length[0] * 16];
            complete = ReadFully(text);
            if (complete)
            {
                _onMetadata(RadioTitle.Decode(text));
            }
        }
        
        return complete;
    }
    
    private bool ReadFully(byte[] target)
    {
        var total = 0;
        var read = 1;
        while (total < target.Length && read > 0)
        {
            read = ReadSource(target.AsSpan(total));
            total += read;
        }
        
        return total == target.Length;
    }
    
    private int ReadSource(Span<byte> buffer)
    {
        int count;
        if (_prefixOffset < _prefix.Length)
        {
            count = Math.Min(buffer.Length, _prefix.Length - _prefixOffset);
            _prefix.AsSpan(_prefixOffset, count).CopyTo(buffer);
            _prefixOffset += count;
        }
        else
        {
            count = _inner.Read(buffer);
        }
        
        return count;
    }
}