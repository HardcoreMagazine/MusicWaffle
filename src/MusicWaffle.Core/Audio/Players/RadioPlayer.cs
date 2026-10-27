using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Core.Audio.Players;

public class RadioPlayer : IPlayer
{
    public PlaybackState State { get; set; }
    public double Duration { get; private set; }
    public double Position { get; set; }

    public RadioPlayer()
    {
        //
    }
    
    public void Play(IMediaItem mediaItem)
    {
        //
    }
    
    public void Pause() => Stop();
    
    public void Resume() {}
    
    public void Stop()
    {
        //
    }
    
    public void SetVolume(double value)
    {
        //
    }
}