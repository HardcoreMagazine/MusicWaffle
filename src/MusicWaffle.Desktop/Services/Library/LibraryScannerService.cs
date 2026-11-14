using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Services.Library;

internal static class LibraryScannerService
{
    private const int BatchSize = 250;
    private static readonly HashSet<string> SupportedExtensions = new(Core.Audio.SupportedFormats.Audio, StringComparer.OrdinalIgnoreCase);
    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    public static async Task DeepScanDirectories(string[] paths, int maxDepth = 5)
    {
        await Task.Run(() =>
        {
            try
            {
                var roots = paths
                    .Where(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                    .Select(Path.GetFullPath)
                    .Distinct(PathComparer)
                    .ToList();
                var files = GetFiles(roots, maxDepth);
                foreach (var chunk in files.Chunk(BatchSize))
                {
                    var tracks = new List<Track>();
                    foreach (var file in chunk)
                    {
                        try
                        {
                            tracks.Add(new Track(file));
                        }
                        catch (Exception ex)
                        {
                            Log.Write(LogType.ERROR, $"[LibraryScannerService] Skipped '{file.FullName}': '{ex.Message}'");
                        }
                    }
                    TrackManagerService.Merge(tracks);
                }
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[LibraryScannerService] Scan stopped: '{ex.Message}'");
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