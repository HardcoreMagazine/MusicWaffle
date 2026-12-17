using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Services.Files;

namespace MusicWaffle.Desktop.Services.GUI;

/// <summary>
/// Files dragged onto the app from outside (a file manager): what they are, where they may go and what the drop is answered with
/// </summary>
internal static class DroppedFilesService
{
    // one reading per drag: the pointer moving over the app asks again and again
    private static readonly ConditionalWeakTable<IDataTransfer, DroppedFiles> Readings = new();
    
    /// <summary>
    /// The local files of the drag and what they are. A folder, a file that is neither a track nor a playlist and a mix of
    /// tracks and playlists refuse the whole drop: the kind is "None" then
    /// </summary>
    public static DroppedFiles Read(IDataTransfer data)
    {
        return Readings.GetValue(data, source =>
        {
            try
            {
                var items = source.TryGetFiles() ?? [];
                return Classify(items.Select(x => new DroppedItem(x.TryGetLocalPath(), x is IStorageFolder)).ToList());
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[DroppedFilesService] Failed to read the dropped files, ex: '{ex.Message}'");
                return DroppedFiles.None;
            }
        });
    }
    
    /// <param name="items">Local path (null when it is not a local item) and whether the item is a folder</param>
    public static DroppedFiles Classify(IReadOnlyList<DroppedItem> items)
    {
        var kind = DroppedFileKind.None;
        var paths = new List<string>(items.Count);
        foreach (var item in items)
        {
            var path = item.Path;
            var itemKind = path != null && !item.IsFolder ? GetKind(path) : DroppedFileKind.None;
            if (itemKind == DroppedFileKind.None || (kind != DroppedFileKind.None && kind != itemKind))
            {
                // one item that does not fit refuses all of them
                Log.Write(LogType.INFO, $"[DroppedFilesService] Drop refused: '{path}' is not a track or a playlist, or does not go with the other files");
                return DroppedFiles.None;
            }
            kind = itemKind;
            paths.Add(path!);
        }
        return paths.Count > 0 ? new DroppedFiles(kind, paths) : DroppedFiles.None;
    }
    
    /// <summary>
    /// The files can go into the directory: they are of the kind it takes and at least one of them is not in it yet
    /// </summary>
    public static bool Accepts(DroppedFiles files, DroppedFileKind kind, string directory)
    {
        return kind != DroppedFileKind.None
               && files.Kind == kind
               && files.Paths.Any(x => !FileMover.IsInDirectory(x, directory));
    }
    
    /// <summary>
    /// What the drop is answered with. The app moves the files itself, so the file manager must not be told "move":
    /// it could delete the originals on its own, the ones that were skipped or failed too. It is "copy" whatever the file
    /// manager proposed (the drop is refused only when it allows nothing)
    /// </summary>
    public static DragDropEffects GetEffect(DragDropEffects allowed)
    {
        return allowed == DragDropEffects.None ? DragDropEffects.None : DragDropEffects.Copy;
    }
    
    private static DroppedFileKind GetKind(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (SupportedFormats.Audio.Contains(extension))
        {
            return DroppedFileKind.Tracks;
        }
        else
        {
            return SupportedFormats.Playlist.Contains(extension) ? DroppedFileKind.Playlists : DroppedFileKind.None;
        }
    }
}