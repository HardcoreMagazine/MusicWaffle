namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// A queue of samples between the thread that decodes (writes, and waits when the queue is full) and the audio thread (reads, never waits)
/// </summary>
internal sealed class PcmRing
{
    /// <summary>
    /// No more samples will come
    /// </summary>
    public bool IsCompleted => _completed;
    
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _count;
            }
        }
    }
    
    // a waiting writer looks at its token this often
    private const int WaitMs = 100;
    private readonly float[] _data;
    private readonly object _sync = new();
    private volatile bool _completed;
    private int _head;
    private int _count;
    
    public PcmRing(int capacity)
    {
        _data = new float[capacity];
    }
    
    /// <summary>
    /// Waits for room when the queue is full. False when the token was cancelled before everything was written
    /// </summary>
    public bool Write(ReadOnlySpan<float> samples, CancellationToken token)
    {
        var offset = 0;
        lock (_sync)
        {
            while (offset < samples.Length && !token.IsCancellationRequested)
            {
                var space = _data.Length - _count;
                if (space == 0)
                {
                    Monitor.Wait(_sync, WaitMs);
                }
                else
                {
                    var count = Math.Min(space, samples.Length - offset);
                    var tail = (_head + _count) % _data.Length;
                    var first = Math.Min(count, _data.Length - tail);
                    samples.Slice(offset, first).CopyTo(_data.AsSpan(tail));
                    samples.Slice(offset + first, count - first).CopyTo(_data);
                    _count += count;
                    offset += count;
                }
            }
        }
        
        return !token.IsCancellationRequested;
    }
    
    /// <summary>
    /// Takes what is there, up to the size of the destination. Never waits
    /// </summary>
    public int Read(Span<float> destination)
    {
        int count;
        lock (_sync)
        {
            count = Math.Min(destination.Length, _count);
            var first = Math.Min(count, _data.Length - _head);
            _data.AsSpan(_head, first).CopyTo(destination);
            _data.AsSpan(0, count - first).CopyTo(destination[first..]);
            _head = (_head + count) % _data.Length;
            _count -= count;
            
            if (count > 0)
            {
                Monitor.PulseAll(_sync);
            }
        }
        
        return count;
    }
    
    public void Complete()
    {
        _completed = true;
    }
    
    /// <summary>
    /// Waits until the queue is empty (it was played), for the time given at most
    /// </summary>
    public void WaitEmpty(int timeoutMs, CancellationToken token)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        lock (_sync)
        {
            while (_count > 0 && !token.IsCancellationRequested && Environment.TickCount64 < deadline)
            {
                Monitor.Wait(_sync, WaitMs);
            }
        }
    }
}