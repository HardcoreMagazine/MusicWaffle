using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Models.Player;

internal class PlayerSession
{
    public DynamicTreeNode[] ActiveNodes = [];
    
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
    public void ReconcileState()
    {
        // if current has no items -> dismiss last active & queue
        if (Queue.Count == 0)
        {
            // how did we get here?!
            DismissActive();
        }
        else
        {
            var scm = OperatingSystem.IsWindows() 
                ? StringComparison.OrdinalIgnoreCase 
                : StringComparison.Ordinal;
            
            var comparer = scm == StringComparison.OrdinalIgnoreCase 
                ? StringComparer.OrdinalIgnoreCase 
                : StringComparer.Ordinal;
            
            var validPaths = Queue
                .Distinct(comparer)
                .Where(File.Exists)
                .ToHashSet(comparer);
            
            Queue.RemoveAll(path => !validPaths.Contains(path));
            UnshuffledQueue.RemoveAll(path => !validPaths.Contains(path));
            
            if (Queue.Count == 0)
            {
                DismissActive();
            }
            else
            {
                if (string.IsNullOrWhiteSpace(ActiveTrackFilePath) || !validPaths.Contains(ActiveTrackFilePath))
                {
                    ActiveTrackFilePath = string.Empty;
                    ActiveTrackIndex = -1;
                }
                else
                {
                    if (!(ActiveTrackIndex >= 0 
                          && ActiveTrackIndex < Queue.Count 
                          && string.Equals(Queue[ActiveTrackIndex], ActiveTrackFilePath, scm)))
                    {
                        ActiveTrackIndex = Queue.FindIndex(p => string.Equals(p, ActiveTrackFilePath, scm));
                    }
                }
            }
        }
    }
}