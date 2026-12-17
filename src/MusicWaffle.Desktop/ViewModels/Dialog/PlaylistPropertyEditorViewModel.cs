using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class PlaylistPropertyEditorViewModel : ViewModelBase
{
    public string Location => _playlist.Location;
    public ObservableCollection<PlaylistEntry> Entries { get; }
    
    [ObservableProperty] private string _title = string.Empty;
    
    private readonly Playlist _playlist;
    
    public PlaylistPropertyEditorViewModel(Playlist playlist)
    {
        _playlist = playlist;
        Title = playlist.Title;
        // a copy of the list: the playlist itself is only changed on "Apply"
        Entries = new ObservableCollection<PlaylistEntry>(playlist.Entries);
    }
    
    public async Task AddAsync(IReadOnlyList<string> locations)
    {
        try
        {
            var files = locations
                .Select(x => new FileInfo(x))
                .Where(x => x.Exists)
                .ToArray();
            
            // reads the files (unknown ones are added to the library): off the UI thread
            var tracks = await Task.Run(() => TrackManagerService.GetByLocations(files));
            foreach (var track in tracks)
            {
                if (track.Data != null)
                {
                    var title = string.IsNullOrWhiteSpace(track.Data.Title) ? track.Data.Filename : track.Data.Title;
                    Entries.Add(new PlaylistEntry(track.Data.Location, title, track.Data.SubTitle, track.Data.Duration));
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PlaylistPropertyEditorViewModel] Failed to add files: '{ex.Message}'");
        }
    }
    
    public void Remove(IReadOnlyList<PlaylistEntry> entries)
    {
        foreach (var entry in entries)
        {
            Entries.Remove(entry);
        }
    }
    
    /// <summary>
    /// Moves the entries as one block (in the order of the list) in front of the entry at "index" (to the end when it is past the last one)
    /// </summary>
    public void Move(IReadOnlyList<PlaylistEntry> entries, int index)
    {
        var moving = entries.Where(Entries.Contains).Distinct().OrderBy(Entries.IndexOf).ToList();
        if (moving.Count > 0)
        {
            var set = moving.ToHashSet();
            // the first entry at or after the drop place that does not move: the block goes in front of it
            var anchor = Entries.Skip(Math.Clamp(index, 0, Entries.Count)).FirstOrDefault(x => !set.Contains(x));
            foreach (var entry in moving)
            {
                var from = Entries.IndexOf(entry);
                var to = anchor != null ? Entries.IndexOf(anchor) : Entries.Count;
                if (from < to)
                {
                    to--;
                }
                if (from != to)
                {
                    Entries.Move(from, to);
                }
            }
        }
    }
    
    public void Apply()
    {
        try
        {
            // no title -> the file name is the title
            var title = string.IsNullOrWhiteSpace(Title)
                ? Path.GetFileNameWithoutExtension(Location)
                : Title.Trim();
            
            PlaylistManagerService.Write(Location, title, Entries);
            
            // the file is written: the object follows it
            _playlist.Title = title;
            _playlist.Entries.Clear();
            _playlist.Entries.AddRange(Entries);
            
            WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(Path.GetDirectoryName(Location) ?? string.Empty));
        }
        catch (Exception ex)
        {
            // silent for the user: logged only
            Log.Write(LogType.ERROR, $"[PlaylistPropertyEditorViewModel] Failed to save '{Location}': '{ex.Message}'");
        }
    }
}