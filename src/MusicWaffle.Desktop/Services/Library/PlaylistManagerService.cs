using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services.Files;

namespace MusicWaffle.Desktop.Services.Library;

internal static class PlaylistManagerService
{
    public static readonly string DefaultDirectory = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Playlists");
    
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    public static List<Playlist> GetAll(string directory) => PlaylistManager.GetAll(directory);
    public static void Write(string path, string title, IEnumerable<PlaylistEntry> entries) => PlaylistManager.Write(path, title, entries);
    
    /// <summary>
    /// Points the entries of the playlist files in the directory to the new place of the files that were moved
    /// (old location -> new location, compared as the dictionary compares). Only a playlist that holds such an entry is written again
    /// </summary>
    /// <returns>Number of the playlists written</returns>
    public static int ReplaceLocations(string directory, IReadOnlyDictionary<string, string> moved)
    {
        var written = 0;
        foreach (var playlist in GetAll(directory))
        {
            var changed = false;
            foreach (var entry in playlist.Entries)
            {
                if (moved.TryGetValue(entry.Location, out var location))
                {
                    entry.Location = location;
                    changed = true;
                }
            }
            if (changed)
            {
                try
                {
                    Write(playlist.Location, playlist.Title, playlist.Entries);
                    written++;
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"[PlaylistManagerService] Failed to update '{playlist.Location}', ex: '{ex.Message}'");
                }
            }
        }
        return written;
    }
    
    /// <summary>
    /// Moves playlist files into the directory. Nothing else knows them by their place: the open folders are told about the change
    /// </summary>
    /// <param name="resolve">Answers what to do with a name that is taken in the folder (see "FileMover")</param>
    /// <returns>Number of the files moved</returns>
    public static async Task<int> MoveFilesAsync
    (
        IReadOnlyList<string> files, 
        string directory, 
        Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve
    )
    {
        var mover = new FileMover(resolve);
        var moved = 0;
        var folders = new HashSet<string>(PathComparer) { directory };
        try
        {
            // the folder is made with the first playlist written: before that it may not exist
            Directory.CreateDirectory(directory);
            
            // one by one: a name conflict is asked about in the middle of it
            foreach (var file in files.Distinct(PathComparer))
            {
                if (await mover.MoveAsync(file, directory) != null)
                {
                    moved++;
                    if (Path.GetDirectoryName(file) is { } folder)
                    {
                        folders.Add(folder);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[PlaylistManagerService] Failed to move playlists into '{directory}', ex: '{ex.Message}'");
        }
        
        if (moved > 0)
        {
            // an open folder shows what is in it now
            foreach (var folder in folders)
            {
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(folder));
            }
        }
        return moved;
    }
}