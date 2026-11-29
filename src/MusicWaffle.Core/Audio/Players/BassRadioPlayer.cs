using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using ManagedBass;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using PlaybackState = MusicWaffle.Core.Audio.Models.PlaybackState;

namespace MusicWaffle.Core.Audio.Players;

public class BassRadioPlayer : IPlayer
{
    // raised on BASS side
    public event Action<string?>? NowPlayingChanged;
    public event Action<string?>? StationNameChanged;
    public PlaybackState State
    {
        get
        {
            bool connecting;
            int stream;
            lock (_lock)
            {
                connecting = _connecting;
                stream = _stream;
            }
            
            if (connecting)
            {
                return PlaybackState.Playing; // "still connecting" must not look like "stopped" to the owner
            }
            
            if (stream == 0)
            {
                return PlaybackState.Stopped;
            }
            
            return Bass.ChannelIsActive(stream) switch
            {
                ManagedBass.PlaybackState.Playing or ManagedBass.PlaybackState.Stalled => PlaybackState.Playing, // stalled = buffering, connection alive
                ManagedBass.PlaybackState.Paused => PlaybackState.Paused,
                _ => PlaybackState.Stopped // server closed the connection / stream died
            };
        }
    }
    public double Duration => 0d; // livestream has no duration
    public double Position
    {
        get => 0d; 
        set {} // temporarily empty, in the future "seek" MAY be added
    }
    
    private const string StationNameKey = "icy-name:";
    private static readonly Regex TitleRegex = new Regex(@"StreamTitle='(.*?)'(?:;|$)", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly BassPlayer _bassDependency;
    private readonly object _lock = new();
    private readonly SyncProcedure _onMetadata; // field: BASS keeps calling it, the GC must not collect it
    private int _stream;
    private bool _connecting;
    private int _generation; // bumped by every Play()/Stop(): a connection finishing under an old number is discarded
    private string? _nowPlaying;
    private string? _stationName;

    public BassRadioPlayer(BassPlayer bassPlayer)
    {
        _bassDependency = bassPlayer;
        _onMetadata = OnMetadata;
        
        // ENABLE PLS, M3U, WPL, ASX playlists == online radio streams
        Bass.NetPlaylist = 1;
        Bass.NetTimeOut = 15000; // in ms
    }
    
    public void Play(IMediaItem item)
    {
        Stop(); // one station at a time; also cancels a connection still in flight
        
        int generation;
        lock (_lock)
        {
            generation = ++_generation;
            _connecting = true;
        }
        
        // CreateStream blocks while connecting (seconds on slow stations): never on the UI thread
        var url = item.Location;
        _ = Task.Run(() => Connect(url, generation));
    }

    public void Pause() => Stop(); // live: no buffer to pause into (yet)

    public void Resume() { }

    public void Stop()
    {
        int stream;
        lock (_lock)
        {
            _generation++;
            _connecting = false;
            stream = _stream;
            _stream = 0;

            // live data belongs to the stream that is gone
            if (_nowPlaying != null)
            {
                _nowPlaying = null;
                NowPlayingChanged?.Invoke(null);
            }
            if (_stationName != null)
            {
                _stationName = null;
                StationNameChanged?.Invoke(null);
            }
        }
        
        if (stream != 0)
        {
            Bass.ChannelStop(stream);
            Bass.StreamFree(stream);
        }
    }
    
    public void SetVolume(double value) => _bassDependency.SetVolume(value);
    
    private void Connect(string url, int generation)
    {
        try
        {
            // 4th argument = DownloadProcedure: this is where the RAM ring buffer taps in later
            var stream = Bass.CreateStream(url, 0, BassFlags.Default, null);
            if (stream == 0)
            {
                var error = Bass.LastError; // per-thread: read before anything else
                lock (_lock)
                {
                    if (generation != _generation)
                    {
                        return; // user moved on: not an error worth reporting
                    }
                    _connecting = false;
                }
                Log.Write(LogType.ERROR, $"[BassRadioPlayer] Failed to open '{url}': '{error}'");
                return;
            }
            
            Bass.ChannelSetSync(stream, SyncFlags.MetadataReceived, 0, _onMetadata);
            Bass.ChannelSetSync(stream, SyncFlags.OggChange, 0, _onMetadata);
            Bass.ChannelPlay(stream);
            
            bool current;
            lock (_lock)
            {
                current = generation == _generation;
                if (current)
                {
                    _stream = stream;
                    _connecting = false;
                }
            }
            
            if (!current)
            {
                Bass.StreamFree(stream); // Stop() / another Play() came while connecting
                return;
            }
            
            // whatever arrived before the syncs were published
            UpdateStationName(stream);
            UpdateNowPlaying(stream);
        }
        catch (Exception ex)
        {
            lock (_lock)
            {
                if (generation == _generation)
                {
                    _connecting = false;
                }
            }
            Log.Write(LogType.ERROR, $"[BassRadioPlayer] Error while connecting to '{url}': '{ex.Message}'");
        }
    }
    
    private void OnMetadata(int handle, int channel, int data, IntPtr user)
    {
        try
        {
            if (IsCurrent(channel)) // stale stream (stopped / replaced) is ignored
            {
                UpdateNowPlaying(channel);
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[BassRadioPlayer] Error while reading stream metadata: '{ex.Message}'");
        }
    }
    
    private bool IsCurrent(int stream)
    {
        lock (_lock)
        {
            return stream == _stream;
        }
    }
    
    private void UpdateNowPlaying(int stream)
    {
        var value = ReadNowPlaying(stream);
        lock (_lock)
        {
            if (stream == _stream && value != _nowPlaying)
            {
                _nowPlaying = value;
                NowPlayingChanged?.Invoke(value);
            }
        }
    }
    
    private void UpdateStationName(int stream)
    {
        var value = ReadStationName(stream);
        lock (_lock)
        {
            if (stream == _stream && value != _stationName)
            {
                _stationName = value;
                StationNameChanged?.Invoke(value);
            }
        }
    }
    
    private static string? ReadStationName(int stream)
    {
        var header = ReadStrings(Bass.ChannelGetTags(stream, TagType.ICY))
            .Concat(ReadStrings(Bass.ChannelGetTags(stream, TagType.HTTP)))
            .FirstOrDefault(x => x.StartsWith(StationNameKey, StringComparison.OrdinalIgnoreCase));
        return header == null ? null : Normalize(header[StationNameKey.Length..]);
    }
    
    private static string? ReadNowPlaying(int stream)
    {
        // Shoutcast / Icecast inline metadata: StreamTitle='artist - title';StreamUrl='...';
        if (ReadString(Bass.ChannelGetTags(stream, TagType.META)) is { } meta 
            && TitleRegex.Match(meta) is { Success: true } match)
        {
            return Normalize(match.Groups[1].Value);
        }
        
        // Ogg streams: Vorbis comments
        var ogg = ReadStrings(Bass.ChannelGetTags(stream, TagType.OGG));
        var title = FindTag(ogg, "TITLE");
        var artist = FindTag(ogg, "ARTIST");
        return title == null ? null : artist == null ? title : $"{artist} - {title}";
    }
    
    private static string? FindTag(List<string> tags, string key)
    {
        var tag = tags.FirstOrDefault(x => x.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase));
        return tag == null ? null : Normalize(tag[(key.Length + 1)..]);
    }
    
    private static string? Normalize(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim(); 
    
    // single null-terminated string (META)
    private static string? ReadString(IntPtr ptr) => ptr == IntPtr.Zero ? null : Decode(ReadBytes(ptr, 0));
    
    // list of null-terminated strings, ended by an extra null (ICY, HTTP, OGG)
    private static List<string> ReadStrings(IntPtr ptr)
    {
        var result = new List<string>();
        if (ptr == IntPtr.Zero)
        {
            return result;
        }
        var offset = 0;
        while (true)
        {
            var bytes = ReadBytes(ptr, offset);
            if (bytes.Length == 0)
            {
                break;
            }
            result.Add(Decode(bytes));
            offset += bytes.Length + 1;
        }
        return result;
    }
    
    private static byte[] ReadBytes(IntPtr ptr, int offset)
    {
        var length = 0;
        while (Marshal.ReadByte(ptr, offset + length) != 0)
        {
            length++;
        }
        var bytes = new byte[length];
        Marshal.Copy(ptr + offset, bytes, 0, length);
        return bytes;
    }
    
    // ICY / META encoding is not specified: UTF-8 when valid, else Latin-1
    private static string Decode(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }
}