using System;
using System.Collections.Generic;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class AddPlaylistViewModel : ViewModelBase
{
    [ObservableProperty] private string _name = DefaultName();
    [ObservableProperty] private bool _saveFailed = false;
    
    private readonly string _directory;
    private readonly List<PlaylistEntry> _entries;
    
    public AddPlaylistViewModel(string directory, List<PlaylistEntry> entries)
    {
        _directory = directory;
        _entries = entries;
    }
    
    partial void OnNameChanged(string value)
    {
        // reset warning on name change
        SaveFailed = false;
    }
    
    public bool TrySave()
    {
        var success = false;
        
        var name = Name.Trim();
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            // use the default name when the given one is empty or not a valid file name
            name = DefaultName();
        }
        
        var path = Path.Combine(_directory, $"{name}.m3u8");
        if (!File.Exists(path))
        {
            try
            {
                PlaylistManagerService.Write(path, name, _entries);
                success = true;
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(_directory));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[AddPlaylistViewModel] Failed to save '{path}', ex: '{ex.Message}'");
            }
        }
        
        SaveFailed = !success;
        return success;
    }
    
    private static string DefaultName() => $"MusicWaffle_Playlist_{DateTime.Now:yyyy-MM-dd HH-mm-ss}";
}