using System;
using System.Collections.Generic;
using System.Linq;

namespace MusicWaffle.Desktop.Models;

internal class PlayerSession
{
    public string ActiveTreeNodeFullPath = string.Empty; 
    
    public List<string> Queue = [];
    public List<string> UnshuffledQueue = [];
    
    public string ActiveTrackFilePath = string.Empty;
    public int ActiveTrackIndex = -1;
    public double ActiveTrackPlaytime = 0d;
    
    public double PlaybackSpeed = 1d;
    
    public bool ShuffleEnabled = false;
    public Repeat RepeatMode = Repeat.OFF;
    public bool Muted = false;
    
    public double CurrentVolume = 50d;
    public double LastVolumeValue = 50d;

    public void DismissActive()
    {
        Queue.Clear();
        UnshuffledQueue.Clear();
        
        ActiveTrackFilePath = string.Empty;
        ActiveTrackIndex = -1;
        ActiveTrackPlaytime = 0d;
    }
    
    /// <summary>
    /// Validates and reconciles the saved queue and active track state against the freshly loaded directory tracks.
    /// Resets active track and queue properties to defaults if no matching tracks exist.
    /// </summary>
    public void ReconcileState(List<Track> current)
    {
        // if current has no items -> dismiss last active & queue
        if (current.Count == 0)
        {
            DismissActive();
        }
        else
        {
            var scm = OperatingSystem.IsWindows() 
                ? StringComparison.OrdinalIgnoreCase 
                : StringComparison.Ordinal;
            
            // filter queues down to files that actually exist in current
            var validPaths = current
                .Select(x => x.FullPath)
                .ToHashSet(scm == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

            Queue.RemoveAll(path => !validPaths.Contains(path));
            UnshuffledQueue.RemoveAll(path => !validPaths.Contains(path));

            if (!validPaths.Contains(ActiveTrackFilePath))
            {
                // reset active track if missing by PATH from the filtered queue
                ActiveTrackFilePath = string.Empty;
                ActiveTrackIndex = -1;
            }
            else
            {
                // otherwise (last active track is still present) -> validate ActiveTrackIndex
                if (!(ActiveTrackIndex >= 0 
                      && ActiveTrackIndex < Queue.Count
                      && string.Equals(Queue[ActiveTrackIndex], ActiveTrackFilePath, scm)))
                {
                    // index is invalid -> pick FIRST MATCH as a new index 
                    ActiveTrackIndex = Queue.FindIndex(p => string.Equals(p, ActiveTrackFilePath, scm));
                }
            }
        }
    }
}