using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

/// <summary>
/// Watches folders for subfolders that appear or go away (a folder added, removed, moved or renamed from outside the app):
/// the subfolders of every watched folder are listed again and again, and the lists are compared.
/// The file watchers of the system are not used: on Windows a watcher keeps the folder open, and a folder that has an open folder in it
/// cannot be renamed or moved in a file manager.
/// Folders only: files are not looked at, and nothing here reads or writes the library
/// </summary>
internal sealed class FolderMonitorService
{
    /// <summary>
    /// The watched folder whose subfolders changed (what changed is not told: the folder is read again).
    /// Raised on a background thread, also once for every folder that has just been watched (it is listed for the first time)
    /// </summary>
    public event Action<string>? Changed;
    
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static readonly StringComparer Comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    // reads that did not answer yet, by folder (the polling thread only)
    private readonly Dictionary<string, Task<HashSet<string>>> _reads = new(Comparer);
    
    // the subfolders of every watched folder as of the last check (the polling thread only)
    private readonly Dictionary<string, HashSet<string>> _known = new(Comparer);
    
    // the folders to watch: replaced as a whole and never changed after (the UI thread writes, the polling thread reads)
    private volatile IReadOnlySet<string> _watched = new HashSet<string>(Comparer);
    private bool _started = false;
    
    /// <summary>
    /// Watches exactly these folders. Call from one thread (the UI one). The checking starts with the first call (the app lifetime: nothing to stop)
    /// </summary>
    /// <returns>The folders that were not watched before: they may have changed while they were not</returns>
    public IReadOnlyList<string> SetWatched(IEnumerable<string> directories)
    {
        var wanted = directories.ToHashSet(Comparer);
        var started = wanted.Where(x => !_watched.Contains(x)).ToList();
        _watched = wanted;
        
        if (!_started)
        {
            _started = true;
            _ = Task.Run(RunAsync);
        }
        return started;
    }
    
    private async Task RunAsync()
    {
        using var timer = new PeriodicTimer(PollInterval);
        do
        {
            try
            {
                await CheckAsync();
            }
            catch (Exception ex)
            {
                // one failed check must not end the watching
                Log.Write(LogType.ERROR, $"[FolderMonitorService] Failed to check the folders: '{ex.Message}'");
            }
        }
        while (await timer.WaitForNextTickAsync());
    }
    
    private async Task CheckAsync()
    {
        var watched = _watched;
        
        foreach (var gone in _known.Keys.Where(x => !watched.Contains(x)).ToList())
        {
            _known.Remove(gone);
        }
        
        foreach (var directory in watched)
        {
            var current = await ReadAsync(directory);
            
            // a folder that does not answer is left for the next check. A folder seen for the first time counts as changed:
            // what the tree read about it before may be older than this list
            if (current != null && (!_known.TryGetValue(directory, out var previous) || !previous.SetEquals(current)))
            {
                _known[directory] = current;
                Changed?.Invoke(directory);
            }
        }
    }
    
    /// <summary>
    /// The subfolders of the folder, or null when it does not answer in time (a share that is gone): its question stays open (one thread),
    /// it is not asked again until it was answered
    /// </summary>
    private async Task<HashSet<string>?> ReadAsync(string directory)
    {
        if (!_reads.TryGetValue(directory, out var read))
        {
            read = Task.Run(() => ReadSubfolders(directory));
            _reads[directory] = read;
        }
        
        var answered = await Task.WhenAny(read, Task.Delay(ReadTimeout)) == read;
        if (answered)
        {
            _reads.Remove(directory);
        }
        return answered ? await read : null;
    }
    
    private static HashSet<string> ReadSubfolders(string directory)
    {
        try
        {
            return Directory.EnumerateDirectories(directory).ToHashSet(Comparer);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // gone (or not readable): the same as having no subfolders, the change is told again when it is back
            return new HashSet<string>(Comparer);
        }
    }
}
