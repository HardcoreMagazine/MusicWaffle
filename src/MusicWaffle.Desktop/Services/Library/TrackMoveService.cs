using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Services.Files;

namespace MusicWaffle.Desktop.Services.Library;

/// <summary>
/// Moves the files of tracks into another folder and takes along everything that knows them:
/// the track objects, the library, the queue, the playlist files and the player
/// </summary>
internal static class TrackMoveService
{
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    /// <param name="resolve">Answers what to do with a name that is taken in the folder (see "FileMover")</param>
    /// <returns>Number of the tracks moved</returns>
    public static Task<int> MoveAsync(IReadOnlyList<Track> tracks, string directory, 
        string playlistsDirectory, Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        var items = tracks
            .Where(x => x.Data != null && !x.Inaccessible)
            .Select(x => (Location: x.Data!.Location, Track: (Track?)x))
            .ToList();
        return RunAsync(items, directory, playlistsDirectory, resolve);
    }
    
    /// <summary>
    /// Moves files dropped from outside. The ones the library knows are tracks the queue and the player may hold too:
    /// they are taken along as the tracks of the table are. The others are only moved (and the playlists that name them follow)
    /// </summary>
    /// <param name="resolve">Answers what to do with a name that is taken in the folder (see "FileMover")</param>
    /// <returns>Number of the files moved</returns>
    public static async Task<int> MoveFilesAsync
    (
        IReadOnlyList<string> files, 
        string directory, 
        string playlistsDirectory, 
        Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve
    )
    {
        var known = new Dictionary<string, Track>(PathComparer);
        try
        {
            // reads the tags of the files: off the UI thread
            known = await Task.Run(() => TrackManagerService.GetKnown(files));
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[TrackMoveService] Failed to look the dropped files up in the library, ex: '{ex.Message}'");
        }
        
        var items = files
            .Distinct(PathComparer)
            .Select(x => (Location: x, Track: (Track?)known.GetValueOrDefault(x)))
            .ToList();
        return await RunAsync(items, directory, playlistsDirectory, resolve);
    }
    
    /// <param name="items">Where the file is and, when there is one, the track that is the file</param>
    private static async Task<int> RunAsync(IReadOnlyList<(string Location, Track? Track)> items, 
        string directory, string playlistsDirectory, Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        var mover = new FileMover(resolve);
        var moved = new List<Track>();
        var places = new Dictionary<string, string>(PathComparer);
        var replaced = new List<string>();
        var folders = new HashSet<string>(PathComparer) { directory };
        
        // whatever happens in the loop (a dialog that fails, say), what was moved is taken along in the end
        try
        {
            // one by one: a name conflict is asked about in the middle of it
            foreach (var (old, track) in items)
            {
                var released = false;
                var result = await mover.MoveAsync(old, directory, () =>
                {
                    // the player keeps the file open: it lets go of it for the time of the move
                    if (track != null)
                    {
                        released = true;
                        WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, true));
                    }
                });
                
                if (result is { } move)
                {
                    places[old] = move.Location;
                    if (move.Replaced)
                    {
                        replaced.Add(move.Location);
                    }
                    if (Path.GetDirectoryName(old) is { } folder)
                    {
                        folders.Add(folder);
                    }
                    
                    if (track != null)
                    {
                        track.MoveTo(new FileInfo(move.Location));
                        moved.Add(track);
                        
                        // the queue follows before the player starts again: it starts from the place the queue holds
                        WeakReferenceMessenger.Default.Send(new Messages.TrackMoved(old, track));
                    }
                }
                
                if (released && track != null)
                {
                    WeakReferenceMessenger.Default.Send(new Messages.TrackTwoStageUpdate(track, false));
                }
            }
        }
        finally
        {
            if (places.Count > 0)
            {
                await Task.Run(() =>
                {
                    try
                    {
                        // the playlists first: their entries still find the library rows by the old place
                        PlaylistManagerService.ReplaceLocations(playlistsDirectory, places);
                        
                        // a file that was replaced had a row of its own: the row of the moved track takes its place
                        TrackManagerService.Delete(replaced);
                        if (moved.Count > 0)
                        {
                            TrackManagerService.Merge(moved);
                        }
                        TrackManagerService.Delete(places.Keys);
                    }
                    catch (Exception ex)
                    {
                        Log.Write(LogType.ERROR, $"[TrackMoveService] Failed to update the library or the playlists, ex: '{ex.Message}'");
                    }
                });
                
                // an open folder shows what is in it now
                foreach (var folder in folders)
                {
                    WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(folder));
                }
            }
        }
        return places.Count;
    }
}