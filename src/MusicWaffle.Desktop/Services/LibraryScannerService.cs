using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Services;

internal static class LibraryScannerService
{
    // Tracks are read and stored in batches, so memory and DB writes stay small
    private const int BatchSize = 500;

    // Case-insensitive, unlike Supported.Contains(...). ".MP3" files would otherwise be missed.
    private static readonly HashSet<string> SupportedExtensions = new(Core.Audio.Formats.Supported, StringComparer.OrdinalIgnoreCase);
    
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux()
        ? StringComparer.Ordinal
        : StringComparer.OrdinalIgnoreCase;
    
    public static async Task DeepScanDirectories(string[] paths, int maxDepth = 5)
    {
        await Task.Run(() =>
        {
            // only folders that exist right now
            var roots = paths
                .Where(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                .Select(Path.GetFullPath)
                .Distinct(PathComparer)
                .ToList();
            
            var files = GetFiles(roots, maxDepth);
            foreach (var chunk in files.Chunk(BatchSize))
            {
                var tracks = chunk.Select(file => new Track(file)).ToList();
                
                LibraryManagerService.Merge(tracks);
            }
        });
    }
    
    private static List<FileInfo> GetFiles(List<string> roots, int maxDepth)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = Math.Abs(maxDepth),
            IgnoreInaccessible = true,
        };
        
        var seen = new HashSet<string>(PathComparer); // overlapping roots: never add a file twice
        return 
        (
            from root in roots 
            from file in new DirectoryInfo(root).EnumerateFiles("*", options) 
            where SupportedExtensions.Contains(file.Extension) && seen.Add(file.FullName) 
            select file
        ).ToList();
    }
}
