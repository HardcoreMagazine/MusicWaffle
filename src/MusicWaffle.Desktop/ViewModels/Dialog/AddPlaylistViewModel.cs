using System;
using System.Collections.Generic;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class AddPlaylistViewModel : ViewModelBase
{
    [ObservableProperty] private string _name = FallbackName;
    [ObservableProperty] private bool _saveFailed = false;
    
    private static readonly string FallbackName = $"MusicWaffle_Playlist_{DateTime.Now:yyyy-MM-dd HH-mm-ss.fff}";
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
        if (name.Length > 0 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
        {
            name = FallbackName;
        }
        
        var path = Path.Combine(_directory, $"{name}.m3u8");
        if (!File.Exists(path))
        {
            try
            {
                PlaylistManagerService.Write(path, Name, _entries);
                success = true;
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(_directory));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[SavePlaylistViewModel] Failed to save '{path}', ex: '{ex.Message}'");
            }
        }
        
        SaveFailed = !success;
        return success;
    }
}