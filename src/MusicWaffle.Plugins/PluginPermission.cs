namespace MusicWaffle.Plugins;

/// <summary>
/// What a plugin may ask for in "permissions" of plugin.json. The user sees the list in the Plugins tab before enabling the plugin.
/// A call to a service the plugin has no permission for throws "PluginPermissionException".
/// The permissions are an agreement between the plugin and the user that the API enforces; they do not sandbox the plugin's own code
/// </summary>
public static class PluginPermission
{
    /// <summary>
    /// "network": web requests (IPluginHTTP), addresses of the local network included
    /// </summary>
    public const string Network = "network";
    
    /// <summary>
    /// "library.read": tracks, playlists and radio stations of the library (IPluginLibrary)
    /// </summary>
    public const string LibraryRead = "library.read";
    
    /// <summary>
    /// "tracks.read": content of track files (IPluginTracks.ReadAsync, ReadPicturesAsync) and the lyrics preview
    /// </summary>
    public const string TracksRead = "tracks.read";
    
    /// <summary>
    /// "tracks.write": changes tags, lyrics, pictures, rating and favorite flag of track files (IPluginTracks.WriteAsync)
    /// </summary>
    public const string TracksWrite = "tracks.write";
    
    /// <summary>
    /// "playback.read": the active item, the playback state, the queue and the events about them (IPluginPlayback, IPluginEvents)
    /// </summary>
    public const string PlaybackRead = "playback.read";
    
    /// <summary>
    /// "playback.control": play, pause, stop, seek, volume, previous, next (IPluginPlayback)
    /// </summary>
    public const string PlaybackControl = "playback.control";
    
    /// <summary>
    /// "queue.control": changes the queue (IPluginQueue)
    /// </summary>
    public const string QueueControl = "queue.control";
    
    /// <summary>
    /// "radio.buffer": the part of the radio station that the player holds in memory: its length and a copy of it as MP3 (IPluginRadio)
    /// </summary>
    public const string RadioBuffer = "radio.buffer";
    
    /// <summary>
    /// All permissions of this version of the API
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Network,
        LibraryRead,
        TracksRead,
        TracksWrite,
        PlaybackRead,
        PlaybackControl,
        QueueControl,
        RadioBuffer
    ];
}
