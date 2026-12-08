using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.ViewModels.Main.FileManagement;

/// <summary>
/// Manages file system (folder) navigation
/// </summary>
internal partial class FileNodeViewModel : ViewModelBase
{
    /// <summary>
    /// This folder, or a folder below it, was expanded or collapsed
    /// </summary>
    public event Action? ExpansionChanged;
    
    public string Name { get; }
    public string FullPath { get; }
    
    public bool IsDrive { get; }
    public bool IsMusic { get; }
    public bool IsDownloads { get; }
    public bool HasIcon => IsDrive || IsMusic || IsDownloads;
    
    public ObservableCollection<FileNodeViewModel> Children { get; } = [];
    
    [ObservableProperty]
    private bool _isExpanded;
    
    private static readonly StringComparer Comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    private bool _isLoaded;
    
    // the read of the folder that is on its way (the UI thread only)
    private Task? _reading;
    
    // the folder was asked to be read again while it was read: that read may have listed it before the change
    private bool _isStale;
    
    public FileNodeViewModel(string path, string? displayName = null, bool isDrive = false, bool isMusic = false, bool isDownloads = false)
    {
        FullPath = path;
        
        if (!string.IsNullOrEmpty(displayName))
        {
            Name = displayName;
        }
        else
        {
            Name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(Name))
            {
                Name = path; // Root fallback ("/" or "C:\")
            }
        }
        
        IsDrive = isDrive;
        IsMusic = isMusic;
        IsDownloads = isDownloads;
        
        Children.Add(null!);
        Children.CollectionChanged += OnChildrenChanged;
    }
    
    partial void OnIsExpandedChanged(bool value)
    {
        ExpansionChanged?.Invoke();
        
        if (value && !_isLoaded)
        {
            _ = ReadAsync();
        }
    }
    
    public async Task EnsureChildrenLoadedAsync()
    {
        if (!_isLoaded)
        {
            await ReadAsync();
        }
    }
    
    /// <summary>
    /// Reads the folder again: the subfolders that appeared are added, the ones that are gone are dropped, the others stay as they are (expanded or not).
    /// A folder that was never opened is left alone: it is read when it is opened
    /// </summary>
    public Task SyncChildrenAsync()
    {
        return (_isLoaded || _reading is { IsCompleted: false }) ? ReadAsync() : Task.CompletedTask;
    }
    
    private Task ReadAsync()
    {
        if (_reading is { IsCompleted: false })
        {
            // a read is on its way and may have listed the folder before the change: it reads once more when it is done
            _isStale = true;
        }
        else
        {
            _reading = ReadLoopAsync();
        }
        return _reading;
    }
    
    private async Task ReadLoopAsync()
    {
        try
        {
            do
            {
                _isStale = false;
                var folders = await Task.Run(() => ReadFolders(FullPath));
                Apply(folders);
            }
            while (_isStale);
        }
        catch (DirectoryNotFoundException) when (_isLoaded)
        {
            // the folder itself is gone: the folder above it drops this node
        }
        catch (Exception ex) // access denied or invalid path
        {
            if (!_isLoaded)
            {
                Children.Clear();
            }
            Log.Write(LogType.ERROR, $"[FileNodeViewModel] Failed to load children: '{ex.Message}'");
        }
        finally
        {
            _isLoaded = true;
        }
    }
    
    /// <summary>
    /// The first read fills the node. The next ones change only what differs from the disk
    /// </summary>
    private void Apply(List<string> folders)
    {
        if (!_isLoaded)
        {
            Children.Clear();
            foreach (var folder in folders)
            {
                Children.Add(new FileNodeViewModel(folder));
            }
            _isLoaded = true;
        }
        else
        {
            var listed = folders.ToHashSet(Comparer);
            var known = Children.Select(x => x.FullPath).ToHashSet(Comparer);
            
            foreach (var node in Children.Where(x => !listed.Contains(x.FullPath)).ToList())
            {
                Children.Remove(node);
                Log.Write(LogType.INFO, $"[FileNodeViewModel] Folder lost: '{node.FullPath}'");
            }
            
            for (var i = 0; i < folders.Count; i++)
            {
                if (!known.Contains(folders[i]))
                {
                    Children.Insert(Math.Min(i, Children.Count), new FileNodeViewModel(folders[i]));
                    Log.Write(LogType.INFO, $"[FileNodeViewModel] Folder detected: '{folders[i]}'");
                }
            }
        }
    }
    
    private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var child in e.OldItems?.OfType<FileNodeViewModel>() ?? [])
        {
            child.ExpansionChanged -= OnChildExpansionChanged;
        }
        
        foreach (var child in e.NewItems?.OfType<FileNodeViewModel>() ?? [])
        {
            child.ExpansionChanged += OnChildExpansionChanged;
        }
    }
    
    private void OnChildExpansionChanged()
    {
        ExpansionChanged?.Invoke();
    }
    
    private static List<string> ReadFolders(string path)
    {
        var folders = new List<string>();
        foreach (var directory in Directory.GetDirectories(path))
        {
            // filter out hidden folders and dot-folders
            if (!Path.GetFileName(directory).StartsWith('.') && !IsHidden(directory))
            {
                folders.Add(directory);
            }
        }
        return folders;
    }
    
    private static bool IsHidden(string directory)
    {
        try
        {
            return (File.GetAttributes(directory) & FileAttributes.Hidden) != 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // gone while the folder was read (or not readable): it is not listed
            return true;
        }
    }
}