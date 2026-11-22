using ManagedBass;

namespace MusicWaffle.Core.Audio.Players;

/// <summary>
/// Plays a part of a file on its own stream, independent of the main player.
/// Relies on the player: BASS has to be initialized and its decoder plugins loaded
/// </summary>
public sealed class BassPreviewPlayer : IDisposable
{
    public bool IsPlaying => _stream != 0 && Bass.ChannelIsActive(_stream) == PlaybackState.Playing;
    public double Position => _stream == 0 ? 0d : Bass.ChannelBytes2Seconds(_stream, Bass.ChannelGetPosition(_stream));
    
    private int _stream;
    private int _endSync;
    private SyncProcedure? _endProcedure; // BASS keeps only a pointer: the delegate must stay alive
    
    private BassPreviewPlayer(int stream)
    {
        _stream = stream;
    }
    
    /// <summary>
    /// Null when the file cannot be opened.
    /// The pre-scan of a long file takes a moment: call from a background thread
    /// </summary>
    public static BassPreviewPlayer? Open(string path)
    {
        // pre-scan: the positions match the ones the trimmer cuts at
        var stream = Bass.CreateStream(path, 0, 0, BassFlags.Prescan);
        return stream == 0 ? null : new BassPreviewPlayer(stream);
    }
    
    public void Play(double start, double end)
    {
        Stop();
        if (_stream != 0)
        {
            Bass.ChannelSetPosition(_stream, Bass.ChannelSeconds2Bytes(_stream, start));
            
            _endProcedure = (_, channel, _, _) => Bass.ChannelPause(channel);
            _endSync = Bass.ChannelSetSync(_stream, SyncFlags.Position | SyncFlags.Onetime, Bass.ChannelSeconds2Bytes(_stream, end), _endProcedure);
            
            Bass.ChannelPlay(_stream, Restart: false);
        }
    }
    
    public void Stop()
    {
        if (_stream != 0)
        {
            if (_endSync != 0)
            {
                Bass.ChannelRemoveSync(_stream, _endSync);
                _endSync = 0;
            }
            Bass.ChannelStop(_stream);
        }
    }
    
    public void Seek(double position)
    {
        if (_stream != 0)
        {
            Bass.ChannelSetPosition(_stream, Bass.ChannelSeconds2Bytes(_stream, position));
        }
    }
    
    public void Dispose()
    {
        if (_stream != 0)
        {
            Stop();
            Bass.StreamFree(_stream);
            _stream = 0;
        }
    }
}