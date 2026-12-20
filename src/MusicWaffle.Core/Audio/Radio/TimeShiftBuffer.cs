using System.Diagnostics;
using MusicWaffle.Core.Audio.Models.Clips;
using MusicWaffle.Core.Audio.Models.Streams;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// The last minutes of a radio stream as they came from the server, not decoded: one thread appends, others read and wait for more.
/// Time is the time the bytes arrived. A point to start decoding at is remembered for every second of it
/// </summary>
internal sealed class TimeShiftBuffer
{
    /// <summary>
    /// The first byte that is still held
    /// </summary>
    public long StartOffset
    {
        get
        {
            lock (_sync)
            {
                return _firstChunk * ChunkBytes;
            }
        }
    }
    
    /// <summary>
    /// The number of bytes that have arrived; the next byte gets this offset
    /// </summary>
    public long EndOffset
    {
        get
        {
            lock (_sync)
            {
                return _end;
            }
        }
    }
    
    /// <summary>
    /// The time (in seconds) of the oldest point a decoder can start at
    /// </summary>
    public double OldestTime
    {
        get
        {
            lock (_sync)
            {
                return _index.Count > 0 ? _index[0].Time : GetLiveTime();
            }
        }
    }
    
    /// <summary>
    /// The current time, or the time the last bytes arrived once the stream is over
    /// </summary>
    public double LiveTime
    {
        get
        {
            lock (_sync)
            {
                return GetLiveTime();
            }
        }
    }
    
    private const int ChunkBytes = 65536;
    private const double IndexSeconds = 1d;
    // the rate is measured over this many of the last seconds (the buffer holds a minute at least, so the points of that time are still there)
    private const double RateSeconds = 30d;
    // a server may send the start of a stream faster than it plays, so the first seconds are not measured
    private const double RateSkipSeconds = 2d;
    // a shorter time says too little about the rate
    private const double RateMinSeconds = 5d;
    // a reader that waits for bytes looks at its token this often
    private const int WaitMs = 100;
    private readonly object _sync = new();
    private readonly Dictionary<long, byte[]> _chunks = [];
    private readonly List<ArrivalMark> _index = [];
    private readonly List<StreamHead> _heads = [];
    private readonly List<long> _holds = []; // the points that clips start at; the bytes from there on are kept until the clip is done
    private readonly double _windowSeconds;
    private readonly Func<double> _clock;
    private IStreamScanner? _scanner;
    private bool _scannerChosen;
    private byte[]? _spare; // the chunk dropped last, reused so the next chunk need not be allocated
    private long _firstChunk;
    private long _end;
    private bool _completed;
    private double _lastArrival;
    private double _lastEntry = double.NegativeInfinity;
    
    /// <param name="window">How much of the stream is held at least</param>
    public TimeShiftBuffer(TimeSpan window) : this(window, StopwatchClock())
    {
    }
    
    // the clock is passed in so that the buffer can be tested without waiting
    private TimeShiftBuffer(TimeSpan window, Func<double> clock)
    {
        _windowSeconds = window.TotalSeconds;
        _clock = clock;
    }
    
    /// <summary>
    /// Adds bytes that came from the server. Drops what is older than the window
    /// </summary>
    public void Append(ReadOnlySpan<byte> data)
    {
        if (!data.IsEmpty)
        {
            lock (_sync)
            {
                var now = _clock();
                var start = _end;
                var copied = 0;
                while (copied < data.Length)
                {
                    var number = _end / ChunkBytes;
                    var inChunk = (int)(_end % ChunkBytes);
                    if (!_chunks.TryGetValue(number, out var chunk))
                    {
                        chunk = _spare ?? new byte[ChunkBytes];
                        _spare = null;
                        _chunks[number] = chunk;
                    }
                    
                    var count = Math.Min(ChunkBytes - inChunk, data.Length - copied);
                    data.Slice(copied, count).CopyTo(chunk.AsSpan(inChunk));
                    copied += count;
                    _end += count;
                }
                
                if (!_scannerChosen)
                {
                    _scanner = ChooseScanner(data);
                    _scannerChosen = true;
                }
                
                var place = _scanner?.Feed(data, start, _heads) ?? start;
                _lastArrival = now;
                if (place >= 0 && now - _lastEntry >= IndexSeconds)
                {
                    _index.Add(new ArrivalMark(place, now));
                    _lastEntry = now;
                }
                
                Trim(now);
                Monitor.PulseAll(_sync);
            }
        }
    }
    
    /// <summary>
    /// No more bytes will come
    /// </summary>
    public void Complete()
    {
        lock (_sync)
        {
            _completed = true;
            Monitor.PulseAll(_sync);
        }
    }
    
    /// <summary>
    /// Copies the bytes that follow the offset, and moves the offset past them. Waits when there are none yet.
    /// Returns 0 when the stream is over, or when the token was cancelled
    /// </summary>
    public int Read(ref long offset, Span<byte> destination, CancellationToken token)
    {
        var count = 0;
        lock (_sync)
        {
            var waiting = !destination.IsEmpty;
            while (waiting && !token.IsCancellationRequested)
            {
                // the data at the offset is gone: continue with the oldest byte
                offset = Math.Max(offset, _firstChunk * ChunkBytes);
                if (offset < _end)
                {
                    var inChunk = (int)(offset % ChunkBytes);
                    count = (int)Math.Min(Math.Min(destination.Length, ChunkBytes - inChunk), _end - offset);
                    _chunks[offset / ChunkBytes].AsSpan(inChunk, count).CopyTo(destination);
                    offset += count;
                    waiting = false;
                }
                else
                {
                    if (_completed)
                    {
                        waiting = false;
                    }
                    else
                    {
                        Monitor.Wait(_sync, WaitMs);
                    }
                }
            }
        }
        
        return count;
    }
    
    /// <summary>
    /// Finds the point to start decoding at for a time: the last one that is not later (the oldest one when the time is older than all of them).
    /// Returns false when there is none yet
    /// </summary>
    public bool TryFindStart(double time, out long offset, out double found)
    {
        lock (_sync)
        {
            var any = _index.Count > 0;
            offset = 0;
            found = 0d;
            if (any)
            {
                var low = 0;
                var high = _index.Count - 1;
                while (low < high)
                {
                    var middle = (low + high + 1) / 2;
                    if (_index[middle].Time <= time)
                    {
                        low = middle;
                    }
                    else
                    {
                        high = middle - 1;
                    }
                }
                
                offset = _index[low].Offset;
                found = _index[low].Time;
            }
            
            return any;
        }
    }
    
    /// <summary>
    /// The head that belongs to the offset: the last one that starts at or before it. Null when there is none (yet)
    /// </summary>
    public StreamHead? HeadFor(long offset)
    {
        lock (_sync)
        {
            StreamHead? found = null;
            for (var i = _heads.Count - 1; i >= 0 && found == null; i--)
            {
                if (_heads[i].Start <= offset)
                {
                    found = _heads[i];
                }
            }
            
            return found;
        }
    }
    
    /// <summary>
    /// Takes the last seconds of what is held (all of it, if less is held) and keeps them, together with the head of the stream that belongs to their start,
    /// from being dropped until the hold is released. Null when there is nothing yet
    /// </summary>
    public BufferHold? TryHoldLast(double seconds)
    {
        lock (_sync)
        {
            BufferHold? held = null;
            var live = GetLiveTime();
            if (TryFindStart(live - seconds, out var start, out var found))
            {
                _holds.Add(start);
                held = new BufferHold(start, _end, live - found);
            }
            
            return held;
        }
    }
    
    /// <summary>
    /// Releases what TryHoldLast kept. The next Append drops it if it is older than the window
    /// </summary>
    public void Release(BufferHold hold)
    {
        lock (_sync)
        {
            _holds.Remove(hold.Start);
        }
    }
    
    /// <summary>
    /// The bitrate of the stream in kilobits per second. It is worked out from what arrived, not from the audio or from the headers of the server.
    /// About once per second the index notes how many bytes have arrived so far and when. The rate is the bytes between the newest point
    /// and the oldest one within the last 30 seconds, divided by the seconds between them. The first 2 seconds are left out,
    /// because a server may send the start of a stream faster than it plays.
    /// False while the two points are less than 5 seconds apart, which is the case in the first seconds of a station
    /// </summary>
    public bool TryMeasureRate(out double kilobits)
    {
        lock (_sync)
        {
            var measured = false;
            kilobits = 0d;
            if (_index.Count > 1)
            {
                var last = _index[^1];
                
                // the first point is the start of the stream until it is dropped after the window, and by then the other limit is the later one
                var from = Math.Max(_index[0].Time + RateSkipSeconds, last.Time - RateSeconds);
                
                // walks back from the newest point, so only the points of the measured seconds are visited
                var first = last;
                for (var i = _index.Count - 2; i >= 0 && _index[i].Time >= from; i--)
                {
                    first = _index[i];
                }
                
                if (last.Time - first.Time >= RateMinSeconds)
                {
                    kilobits = (last.Offset - first.Offset) * 8d / 1000d / (last.Time - first.Time);
                    measured = true;
                }
            }
            
            return measured;
        }
    }
    
    private static Func<double> StopwatchClock()
    {
        var started = Stopwatch.GetTimestamp();
        return () => Stopwatch.GetElapsedTime(started).TotalSeconds;
    }
    
    // the scanner of a format that needs one: its first bytes tell which
    private static IStreamScanner? ChooseScanner(ReadOnlySpan<byte> data)
    {
        IStreamScanner? scanner = null;
        if (data.Length >= 4)
        {
            if (data[..4].SequenceEqual("OggS"u8))
            {
                scanner = new OggScanner();
            }
            else
            {
                if (data[..4].SequenceEqual("fLaC"u8))
                {
                    scanner = new FlacScanner();
                }
            }
        }
        
        return scanner;
    }
    
    private double GetLiveTime()
    {
        return _completed ? _lastArrival : _clock();
    }
    
    // keeps the points that are not older than the window, plus the one before them, so that the window is not shorter than it should be
    private void Trim(double now)
    {
        var limit = now - _windowSeconds;
        var keep = 0;
        while (keep + 1 < _index.Count && _index[keep + 1].Time <= limit)
        {
            keep++;
        }
        
        if (keep > 0)
        {
            _index.RemoveRange(0, keep);
        }
        
        if (_index.Count > 0)
        {
            var oldest = _index[0].Offset;
            var needed = _holds.Count > 0 ? Math.Min(oldest, _holds.Min()) : oldest;
            while (_firstChunk < needed / ChunkBytes)
            {
                _spare = _chunks[_firstChunk];
                _chunks.Remove(_firstChunk);
                _firstChunk++;
            }
            
            // the head of the oldest song that is kept is needed; the heads before it are not
            var firstHead = 0;
            while (firstHead + 1 < _heads.Count && _heads[firstHead + 1].Start <= needed)
            {
                firstHead++;
            }
            if (firstHead > 0)
            {
                _heads.RemoveRange(0, firstHead);
            }
        }
    }
}