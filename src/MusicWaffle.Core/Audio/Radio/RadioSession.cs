using MusicWaffle.Core.Diagnostics;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Structs;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// One listening to one station: connects, decodes the stream and plays it, on a thread of its own. It ends when the stream does or when cancelled,
/// and can not be started again
/// </summary>
internal sealed class RadioSession
{
    // raised on the thread of the session, only when the value changed
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    
    /// <summary>
    /// Connecting, buffering and playing all count: false once the session ended, by itself or cancelled
    /// </summary>
    public bool IsActive => !_finished;
    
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
    
    // a station may list mirrors, and a mirror may list more: so many addresses are tried at most
    private const int MaxAttempts = 10;
    // the first bytes of the body: enough to tell a playlist from a sound
    private const int PrefixBytes = 64;
    private const int MaxPlaylistBytes = 262144;
    private const int ChunkFrames = 4096;
    // the sound starts when this much is buffered, and after every gap as well
    private const int PrebufferSeconds = 1;
    // the decoder runs ahead of the sound by this much at most: what is not played yet is not read from the network
    private const int BufferSeconds = 10;
    private const int OutputCheckMs = 500;
    // when the stream ends the rest of the buffer is still played, for this long at most
    private const int PlayOutMs = 15000;
    private readonly string _url;
    private readonly Func<Stream, Action<string>, ISoundDecoder> _openDecoder;
    private readonly Func<AudioFormat, ISoundDataProvider, IRadioOutput> _openOutput;
    private readonly CancellationTokenSource _cancel = new();
    private readonly object _lock = new();
    private volatile bool _finished;
    private volatile IRadioOutput? _output;
    private RadioResponse? _response;
    private string? _nowPlaying;
    private string? _stationName;
    private int _interval; // "icy-metaint": 0 = the stream has no inline titles
    
    public RadioSession(string url) : this(url, OpenDecoder, OpenOutput)
    {
    }
    
    // what is done with the sound is given from outside, so that the session can be tested without the native libraries
    private RadioSession(string url, Func<Stream, Action<string>, ISoundDecoder> openDecoder, Func<AudioFormat, ISoundDataProvider, IRadioOutput> openOutput)
    {
        _url = url;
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
            var found = Open();
            if (found != null)
            {
                Listen(found.Value.Response, found.Value.Prefix);
            }
        }
        catch (Exception ex)
        {
            // a cancelled session ends with errors of the closed connection: nobody needs to read about them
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
    
    // tries the address, then the ones its playlists list, until a station answers. The sound is not read yet
    private (RadioResponse Response, byte[] Prefix)? Open()
    {
        var addresses = new Queue<string>();
        addresses.Enqueue(_url);
        (RadioResponse Response, byte[] Prefix)? found = null;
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
                
                var prefix = ReadPrefix(response.Body);
                if (RadioPlaylist.IsPlaylist(prefix))
                {
                    var entries = RadioPlaylist.Parse(ReadPlaylist(response.Body, prefix), response.Address);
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
                    found = (response, prefix);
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
        
        using (var body = new IcyStream(response.Body, prefix, _interval, OnIcy))
        {
            // blocks while the decoder looks into the stream
            using (var decoder = _openDecoder(body, OnTags))
            {
                Play(decoder);
            }
        }
    }
    
    private void Play(ISoundDecoder decoder)
    {
        var format = new AudioFormat
        {
            Format = SampleFormat.F32,
            Channels = decoder.Channels,
            Layout = AudioFormat.GetLayoutFromChannels(decoder.Channels),
            SampleRate = decoder.SampleRate
        };
        var samplesPerSecond = format.SampleRate * format.Channels;
        var ring = new PcmRing(samplesPerSecond * BufferSeconds);
        var provider = new RadioDataProvider(ring, format, samplesPerSecond * PrebufferSeconds);
        
        using (var output = _openOutput(format, provider))
        {
            _output = output;
            output.ApplyVolume(); // the volume may have changed while the output was opened
            try
            {
                using (new Timer(_ => CheckOutput(output), null, OutputCheckMs, OutputCheckMs))
                {
                    var buffer = new float[ChunkFrames * format.Channels];
                    var writing = true;
                    while (writing)
                    {
                        var read = decoder.Decode(buffer);
                        writing = read > 0 && ring.Write(buffer.AsSpan(0, read), _cancel.Token);
                    }
                    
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
    
    // raised on a thread of the pool
    private void CheckOutput(IRadioOutput output)
    {
        if (output.IsLost)
        {
            Log.Write(LogType.ERROR, "[RadioSession] Playback stopped, the output device is gone");
            Cancel();
        }
    }
    
    // raised on the thread of the session, by the stream: a block with the title of the song
    private void OnIcy(string metadata)
    {
        SetNowPlaying(RadioTitle.FromIcy(metadata));
    }
    
    // raised on the thread of the session, by the decoder: the tags of an Ogg stream. The titles of the others come inline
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