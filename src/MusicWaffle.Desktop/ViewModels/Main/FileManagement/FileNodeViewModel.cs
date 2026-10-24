using System;
using System.Collections.ObjectModel;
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
    private bool _isLoaded;
    
    public string Name { get; }
    public string FullPath { get; }
    
    public bool IsDrive { get; }
    public bool IsMusic { get; }
    public bool IsDownloads { get; }
    public bool HasIcon => IsDrive || IsMusic || IsDownloads;
    
    public ObservableCollection<FileNodeViewModel> Children { get; } = [];
    
    [ObservableProperty]
    private bool _isExpanded;
    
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
    }
    
    public async Task EnsureChildrenLoadedAsync()
    {
        if (!_isLoaded)
        {
            await LoadChildrenAsync();
        }
    }
    
    partial void OnIsExpandedChanged(bool value)
    {
        if (value && !_isLoaded)
        {
            _ = LoadChildrenAsync();
        }
    }
    
    private async Task LoadChildrenAsync()
    {
        try
        {
            var directories = await Task.Run(() => 
                Directory.GetDirectories(FullPath)
                    .Select(d => new { Path = d, Name = Path.GetFileName(d) })
                    // Filter out hidden folders on Windows and dot-folders on Linux
                    .Where(d => !d.Name.StartsWith('.') && (File.GetAttributes(d.Path) & FileAttributes.Hidden) == 0)
                    .Select(d => new FileNodeViewModel(d.Path))
                    .ToList()
            );
            
            Children.Clear();
            foreach (var dir in directories)
            {
                Children.Add(dir);
            }
        }
        catch (Exception ex) // access denied or invalid path
        {
            Children.Clear();
            
            Log.Write(LogType.ERROR, $"[FileNodeViewModel] Failed to load children: '{ex.Message}'");
        }
        finally
        {
            _isLoaded = true;
        }
    }
}