using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace MusicWaffle.Desktop.Models;

internal class PlayerSession
{
    public string ActiveTreeNodeFullPath = string.Empty; 
    
    public ObservableCollection<Track> Queue = [];
    public List<Track> UnshuffledQueue = [];
    public int ActiveTrackIndex = -1;
    public double ActiveTrackPlaytime = 0d; //TODO work on that long<->double connection issue between Core & Desktop
    public bool ShuffleEnabled = false;
    public Repeat RepeatMode = Repeat.OFF;
    public double PlaybackSpeed = 1d;
    public bool Muted = false;
    public double CurrentVolume = 50d;
    public double LastVolumeValue = 50d;

    public void DismissLastActive()
    {
        Queue = [];
        UnshuffledQueue = [];
        ActiveTrackIndex = -1;
        ActiveTrackPlaytime = 0d;
    }

    public void DismissLostEntries(List<Track> current)
    {
        // if item cannot be found by full path -> it was moved/removed, remove from queue
        foreach (var track in Queue
                     .ToList()
                     .ExceptBy(current.Select(c => c.FullPath), q => q.FullPath)
                     .ToList())
        {
            // if item in question was active -> reset active
            if (Queue.IndexOf(track) == ActiveTrackIndex)
            {
                ActiveTrackIndex = -1;
                ActiveTrackPlaytime = 0d;
            }
            // then remove the item (regardless)
            Queue.Remove(track);
            UnshuffledQueue.Remove(track);
        }
    }
}