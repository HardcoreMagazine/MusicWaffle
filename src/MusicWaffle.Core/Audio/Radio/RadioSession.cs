using MusicWaffle.Core.Audio.Models.Clips;
using MusicWaffle.Core.Audio.Models.Devices;
using MusicWaffle.Core.Audio.Models.Streams;
using MusicWaffle.Core.Diagnostics;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// One listening session to one station: it connects, keeps the last minutes of the stream in memory, then decodes and plays it, on threads of its own.
/// It ends when the stream ends or when it is cancelled, and cannot be started again
/// </summary>
internal sealed class RadioSession
{
    // raised on a session thread or a pool thread, and only when the value changed
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    
    /// <summary>
    /// True while connecting, buffering or playing; false once the session has ended, by itself or by cancellation
    /// </summary>
    public bool IsActive => !_finished;
    
    /// <summary>
    /// The sound is paused: the stream is still read and kept
    /// </summary>
    public bool IsPaused => _paused;
    
    public string? NowPlaying
    {
        get
        {
            lock (_lock)
            {
                return _nowPlaying;
            }
        }
    }
    
    public string? StationName
    {
        get
        {
            lock (_lock)
            {
                return _stationName;
            }
        }
    }
    
    /// <summary>
    /// How many seconds of the stream are held in memory, from the oldest point that can be played to the live edge. Never more than the window
    /// </summary>
    public double BufferedSeconds
    {
        get
        {
            var buffer = _buffer;
            return buffer != null ? Math.Clamp(buffer.LiveTime - buffer.OldestTime, 0d, _window.TotalSeconds) : 0d;
        }
    }
    
    /// <summary>
    /// Where the heard sound is: 0 at the live edge, below 0 for the seconds it is behind it (down to minus "BufferedSeconds").
    /// A sound that nobody moved away from the live edge is at 0, however late the decoder started with it
    /// </summary>
    public double Position
    {
        get
        {
            var buffer = _buffer;
            return buffer != null && !_live ? -Math.Clamp(buffer.LiveTime - PlayTime(), 0d, BufferedSeconds) : 0d;
        }
    }
    
    /// <summary>
    /// The bitrate of the stream in kilobits per second, measured from the bytes that arrive and rounded to a multiple of 8 (the usual bitrates are).
    /// 0 until it is known, which takes a few seconds
    /// </summary>
    public int BitRate
    {
        get
        {
            var buffer = _buffer;
            return buffer != null && buffer.TryMeasureRate(out var kilobits) ? (int)Math.Round(kilobits / 8d) * 8 : 0;
        }
    }
    
    // a station may list mirrors, and a mirror may list more, so at most this many addresses are tried
    private const int MaxAttempts = 10;
    // the first bytes of the body: enough to tell a playlist from a sound
    private const int PrefixBytes = 64;
    private const int MaxPlaylistBytes = 262144;
    private const int ChunkFrames = 4096;
    // the bytes of the network are taken in pieces of this size
    private const int PumpBytes = 16384;
    // a seek within this many seconds of the live edge goes to the live edge
    private const int LiveEdgeSeconds = 1;
    // the sound starts once this much is buffered, and again after every gap
    private const int PrebufferSeconds = 1;
    // the decoder runs ahead of the sound by this much at most: what is not played yet is not read from the network
    private const int BufferSeconds = 10;
    private const int OutputCheckMs = 500;
    // when the stream ends the rest of the buffer is still played, for this long at most
    private const int PlayOutMs = 15000;
    private readonly string _url;
    private readonly TimeSpan _window;
    private readonly Func<Stream, Action<string>, ISoundDecoder> _openDecoder;
    private readonly Func<AudioFormat, ISoundDataProvider, IRadioOutput> _openOutput;
    private readonly CancellationTokenSource _cancel = new();
    private readonly object _lock = new();
    // the titles that came with the stream, with the place of the sound they belong to
    private readonly List<TitleMark> _titles = [];
    private volatile bool _finished;
    private volatile bool _paused;
    private volatile bool _live = true; // the sound follows the live edge: since the start or since a seek to it, and not paused since
    private volatile IRadioOutput? _output;
    private volatile TimeShiftBuffer? _buffer;
    private PcmRing? _ring;
    private RadioDataProvider? _provider;
    private RadioSegment? _segment;
    private RadioResponse? _response;
    private string? _nowPlaying;
    private string? _stationName;
    private double? _pending; // the time that a seek asked for, until the session got there
    private double _base; // the time of the stream at the start of the queue of sound
    private int _samplesPerSecond;
    private int _interval; // "icy-metaint": 0 = the stream has no inline titles
    
    /// <param name="url">The address of the station</param>
    /// <param name="window">How much of the stream is held in memory at least</param>
    public RadioSession(string url, TimeSpan window) : this(url, window, OpenDecoder, OpenOutput)
    {
    }
    
    // what is done with the sound is given from outside, so that the session can be tested without the native libraries
    private RadioSession(string url, TimeSpan window, Func<Stream, Action<string>, ISoundDecoder> openDecoder, Func<AudioFormat, ISoundDataProvider, IRadioOutput> openOutput)
    {
        _url = url;
        _window = window;
        _openDecoder = openDecoder;
        _openOutput = openOutput;
    }
    
    public void Start()
    {
        new Thread(Run) { IsBackground = true, Name = "RadioSession" }.Start();
    }
    
    /// <summary>
    /// Ends the session: closes the connection and stops the sound. Does not wait for that
    /// </summary>
    public void Cancel()
    {
        lock (_lock)
        {
            _cancel.Cancel();
            _response?.Dispose();
        }
    }
    
    public void ApplyVolume()
    {
        _output?.ApplyVolume();
    }
    
    /// <summary>
    /// Moves the sound to a point within what is held, given as seconds from the live edge (0 or below). A point past the live edge means the live edge,
    /// and a point older than everything held means the oldest point
    /// </summary>
    public void Seek(double seconds)
    {
        var buffer = _buffer;
        if (buffer != null)
        {
            lock (_lock)
            {
                _live = seconds > -LiveEdgeSeconds;
                RequestSeek(buffer.LiveTime + (_live ? 0d : seconds), buffer);
            }
        }
    }
    
    /// <summary>
    /// Silences the sound. The stream is still read and kept
    /// </summary>
    public void Pause()
    {
        lock (_lock)
        {
            _paused = true;
            _live = false; // the live edge keeps moving, the sound does not
            if (_provider != null)
            {
                _provider.IsPaused = true;
            }
        }
    }
    
    public void Resume()
    {
        var buffer = _buffer;
        lock (_lock)
        {
            _paused = false;
            if (_provider != null)
            {
                // paused for longer than the buffer holds: the point where it was paused is gone, so the sound continues from the oldest point
                if (buffer != null && PlayTime() < buffer.OldestTime)
                {
                    RequestSeek(buffer.OldestTime, buffer);
                }
                
                // a seek that is still in progress releases the sound itself once it is done
                if (_pending == null)
                {
                    _provider.IsPaused = false;
                }
            }
        }
    }
    
    /// <summary>
    /// Blocking: call it from a background thread. Writes the last seconds of the station that are held as an MP3 stream (see RadioClip). Throws when nothing is held yet
    /// </summary>
    public RadioClipResult WriteClip(double seconds, Stream destination, IProgress<double>? progress, CancellationToken token)
    {
        var buffer = _buffer ?? throw new InvalidOperationException("The station is not connected yet");
        return new RadioClip(_openDecoder).Write(buffer, seconds, destination, progress, token);
    }
    
    private static ISoundDecoder OpenDecoder(Stream stream, Action<string> onTags)
    {
        var decoder = new FFmpegDecoder(stream, AudioFormat.DvdHq);
        decoder.MetadataChanged += (_, tags) => onTags(tags);
        onTags(decoder.GetMetadata()); // the tags in the header of the stream
        return decoder;
    }
    
    private static IRadioOutput OpenOutput(AudioFormat format, ISoundDataProvider provider)
    {
        return new SoundFlowRadioOutput(format, provider);
    }

    private static int ReadInterval(IReadOnlyDictionary<string, string> headers)
    {
        return headers.TryGetValue("icy-metaint", out var text) && int.TryParse(text, out var interval) && interval > 0 ? interval : 0;
    }
    
    private static byte[] ReadPrefix(Stream body)
    {
        var prefix = new byte[PrefixBytes];
        var total = 0;
        var read = 1;
        while (total < prefix.Length && read > 0)
        {
            read = body.Read(prefix, total, prefix.Length - total);
            total += read;
        }
        
        return prefix[..total];
    }
    
    private static string ReadPlaylist(Stream body, byte[] prefix)
    {
        using (var memory = new MemoryStream())
        {
            memory.Write(prefix);
            var buffer = new byte[4096];
            var read = 1;
            while (read > 0 && memory.Length < MaxPlaylistBytes)
            {
                read = body.Read(buffer);
                memory.Write(buffer, 0, read);
            }
            
            return RadioTitle.Decode(memory.ToArray());
        }
    }
    
    private void Run()
    {
        try
        {
            var response = Open(out var prefix);
            if (response != null)
            {
                Listen(response, prefix);
            }
        }
        catch (Exception ex)
        {
            // a cancelled session ends with errors from the closed connection, and nobody needs to read about them
            if (!_cancel.IsCancellationRequested)
            {
                Log.Write(LogType.ERROR, $"[RadioSession] Error while playing '{_url}': '{ex.Message}'");
            }
        }
        finally
        {
            Cancel(); // closes the connection, when it is still open
            _finished = true;
        }
    }
    
    // tries the address, then the addresses its playlists list, until a station answers. Returns the answer and the first bytes of its sound (the prefix)
    private RadioResponse? Open(out byte[] prefix)
    {
        var addresses = new Queue<string>();
        addresses.Enqueue(_url);
        RadioResponse? found = null;
        prefix = [];
        var attempts = 0;
        while (found == null && addresses.Count > 0 && attempts < MaxAttempts && !_cancel.IsCancellationRequested)
        {
            var address = addresses.Dequeue();
            attempts++;
            RadioResponse? response = null;
            try
            {
                response = RadioHttp.Open(address, _cancel.Token);
                Publish(response);
                
                var first = ReadPrefix(response.Body);
                if (RadioPlaylist.IsPlaylist(first))
                {
                    var entries = RadioPlaylist.Parse(ReadPlaylist(response.Body, first), response.Address);
                    if (entries.Count == 0)
                    {
                        Log.Write(LogType.ERROR, $"[RadioSession] No station address in the playlist '{address}' (HLS streams are not supported)");
                    }
                    
                    foreach (var entry in entries)
                    {
                        addresses.Enqueue(entry);
                    }
                    response.Dispose();
                }
                else
                {
                    found = response;
                    prefix = first;
                }
            }
            catch (Exception ex)
            {
                response?.Dispose();
                if (!_cancel.IsCancellationRequested)
                {
                    Log.Write(LogType.ERROR, $"[RadioSession] Failed to open '{address}': '{ex.Message}'");
                }
            }
        }
        
        return found;
    }
    
    // Cancel() closes the connection that is published; one that arrives after the cancel is closed here
    private void Publish(RadioResponse response)
    {
        lock (_lock)
        {
            _response = response;
            if (_cancel.IsCancellationRequested)
            {
                response.Dispose();
            }
        }
    }
    
    private void Listen(RadioResponse response, byte[] prefix)
    {
        _interval = ReadInterval(response.Headers);
        SetStationName(RadioTitle.Normalize(response.Headers.GetValueOrDefault("icy-name")));
        
        var buffer = new TimeShiftBuffer(_window);
        _buffer = buffer;
        new Thread(() => Pump(response, prefix, buffer)) { IsBackground = true, Name = "RadioPump" }.Start();
        Play(buffer);
    }
    
    // reads the network on a thread of its own, so the decoder (or a pause) never makes the server wait
    private void Pump(RadioResponse response, byte[] prefix, TimeShiftBuffer buffer)
    {
        try
        {
            using (var body = new IcyStream(response.Body, prefix, _interval, text => OnIcy(text, buffer)))
            {
                var chunk = new byte[PumpBytes];
                var read = 1;
                while (read > 0 && !_cancel.IsCancellationRequested)
                {
                    read = body.Read(chunk);
                    buffer.Append(chunk.AsSpan(0, read));
                }
            }
        }
        catch (Exception ex)
        {
            // a cancelled session ends with errors from the closed connection, and nobody needs to read about them
            if (!_cancel.IsCancellationRequested)
            {
                Log.Write(LogType.ERROR, $"[RadioSession] Error while reading '{_url}': '{ex.Message}'");
            }
        }
        finally
        {
            buffer.Complete();
        }
    }
    
    private void Play(TimeShiftBuffer buffer)
    {
        var segment = NewSegment(buffer, buffer.StartOffset, null);
        try
        {
            // blocks while the decoder looks into the stream
            segment.Open(_openDecoder, OnTags);
            
            var format = new AudioFormat
            {
                Format = SampleFormat.F32,
                Channels = segment.Channels,
                Layout = AudioFormat.GetLayoutFromChannels(segment.Channels),
                SampleRate = segment.SampleRate
            };
            var samplesPerSecond = format.SampleRate * format.Channels;
            var ring = new PcmRing(samplesPerSecond * BufferSeconds);
            var provider = new RadioDataProvider(ring, format, samplesPerSecond * PrebufferSeconds);
            lock (_lock)
            {
                _base = buffer.OldestTime;
                _samplesPerSecond = samplesPerSecond;
                _ring = ring;
                _provider = provider;
                provider.IsPaused = _paused;
            }
            
            using (var output = _openOutput(format, provider))
            {
                _output = output;
                output.ApplyVolume(); // the volume may have changed while the output was opened
                try
                {
                    using (new Timer(_ => OnTimer(output), null, OutputCheckMs, OutputCheckMs))
                    {
                        Decode(buffer, ring, segment);
                        ring.Complete();
                        ring.WaitEmpty(PlayOutMs, _cancel.Token);
                    }
                }
                finally
                {
                    _output = null;
                }
            }
        }
        finally
        {
            RadioSegment? last;
            lock (_lock)
            {
                last = _segment;
                _segment = null;
            }
            last?.Dispose();
        }
    }
    
    // decodes into the sound queue until the stream is over. A seek makes it start again from another point
    private void Decode(TimeShiftBuffer buffer, PcmRing ring, RadioSegment first)
    {
        var samples = new float[ChunkFrames * first.Channels];
        var segment = first;
        var running = true;
        while (running && !_cancel.IsCancellationRequested)
        {
            if (segment.IsCancelled)
            {
                segment = Reposition(buffer, ring);
            }
            else
            {
                var read = 0;
                try
                {
                    read = segment.Decode(samples);
                }
                catch (Exception) when (segment.IsCancelled)
                {
                    // a decoder that was woken up to move (or to end) may fail on the bytes it did not get, which is not an error
                }
                
                // a decoder that gets no more bytes returns 0 as well, so only an uncancelled segment means the stream is over
                if (!segment.IsCancelled)
                {
                    if (read > 0)
                    {
                        ring.Write(samples.AsSpan(0, read), segment.Token);
                    }
                    else
                    {
                        running = false;
                    }
                }
            }
        }
    }
    
    // moves to the point that a seek asked for: unplayed sound is discarded and the decoder starts again from there
    private RadioSegment Reposition(TimeShiftBuffer buffer, PcmRing ring)
    {
        long offset;
        lock (_lock)
        {
            double time;
            if (!buffer.TryFindStart(_pending ?? buffer.LiveTime, out offset, out time))
            {
                offset = buffer.StartOffset;
                time = buffer.OldestTime;
            }
            
            ring.Clear();
            _base = time;
            _pending = null;
            if (_provider != null)
            {
                _provider.IsPaused = _paused;
            }
        }
        
        var segment = NewSegment(buffer, offset, buffer.HeadFor(offset));
        try
        {
            segment.Open(_openDecoder, OnTags);
        }
        catch (Exception) when (segment.IsCancelled)
        {
            // moved again before it was ready, or the session ended
        }
        
        return segment;
    }
    
    // the previous segment is released. A seek that came in the meantime is not lost: the new segment starts cancelled
    private RadioSegment NewSegment(TimeShiftBuffer buffer, long offset, StreamHead? head)
    {
        var segment = new RadioSegment(buffer, offset, head, _cancel.Token);
        RadioSegment? old;
        lock (_lock)
        {
            old = _segment;
            _segment = segment;
            if (_pending != null)
            {
                segment.Cancel();
            }
        }
        old?.Dispose();
        
        return segment;
    }
    
    // the caller holds the lock
    private void RequestSeek(double time, TimeShiftBuffer buffer)
    {
        if (_ring != null)
        {
            _pending = Math.Min(time, buffer.LiveTime);
            _segment?.Cancel();
        }
    }
    
    // the time of the stream that is heard now
    private double PlayTime()
    {
        lock (_lock)
        {
            return _pending ?? (_base + (_ring?.Played ?? 0L) / (double)Math.Max(_samplesPerSecond, 1));
        }
    }
    
    // raised on a thread of the pool
    private void OnTimer(IRadioOutput output)
    {
        CheckOutput(output);
        PublishTitle();
    }
    
    // raised on a thread of the pool
    private void CheckOutput(IRadioOutput output)
    {
        if (output.IsLost)
        {
            Log.Write(LogType.ERROR, "[RadioSession] Playback stopped, the output device is gone");
            Cancel();
        }
    }
    
    // raised by the stream on the thread that reads the network: a block with the song title. It belongs to the sound that comes next
    private void OnIcy(string metadata, TimeShiftBuffer buffer)
    {
        lock (_lock)
        {
            _titles.Add(new TitleMark(buffer.EndOffset, RadioTitle.FromIcy(metadata)));
            
            // titles of data that is no longer held are not needed, except the last of them: it is the title of the oldest held sound
            while (_titles.Count > 1 && _titles[1].Offset <= buffer.StartOffset)
            {
                _titles.RemoveAt(0);
            }
        }
    }
    
    // a title is shown when its sound is heard, not when it came
    private void PublishTitle()
    {
        var buffer = _buffer;
        if (_interval > 0 && buffer != null && buffer.TryFindStart(PlayTime(), out var offset, out _))
        {
            string? title = null;
            lock (_lock)
            {
                foreach (var entry in _titles)
                {
                    if (entry.Offset <= offset)
                    {
                        title = entry.Title;
                    }
                }
            }
            
            SetNowPlaying(title);
        }
    }
    
    // raised by the decoder on the session thread: the tags of an Ogg stream. The other formats deliver titles inline
    private void OnTags(string tags)
    {
        if (_interval == 0)
        {
            SetNowPlaying(RadioTitle.FromTags(tags));
        }
    }
    
    private void SetNowPlaying(string? value)
    {
        lock (_lock)
        {
            if (value != _nowPlaying)
            {
                _nowPlaying = value;
                NowPlayingChanged?.Invoke(value);
            }
        }
    }
    
    private void SetStationName(string? value)
    {
        lock (_lock)
        {
            if (value != _stationName)
            {
                _stationName = value;
                StationNameChanged?.Invoke(value);
            }
        }
    }
}