using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels.FileManagement;

/// <summary>
/// Manages files for the selected FileExplorer node 
/// </summary>
internal partial class FileExplorerViewModel : ObservableObject
{
    public event Action<IEnumerable<Track>>? FilesLoaded;
    
    public ObservableCollection<FileNodeViewModel> DirectoryTree { get; } = [];
    public ObservableCollection<Track> CurrentNodeFiles { get; } = [];

    [ObservableProperty]
    private FileNodeViewModel? _selectedNode;

    public FileExplorerViewModel()
    {
        LoadNavigationTree();
    }
    
    public bool TrySetActiveNode(string fullPath)
    {
        if (Directory.Exists(fullPath))
        {
            var scm = OperatingSystem.IsWindows() 
                ? StringComparison.OrdinalIgnoreCase 
                : StringComparison.Ordinal;
            
            // get root ("Music"/"Downloads" take priority over drives)
            var rootNode = DirectoryTree.FirstOrDefault(r => 
                string.Equals(fullPath, r.FullPath, scm) 
                || fullPath.StartsWith(r.FullPath.TrimEnd('\\', '/') + Path.DirectorySeparatorChar, scm));
            
            var dir = new DirectoryInfo(fullPath);
            
            var breadcrumbs = new List<string>();
            while (dir != null)
            {
                breadcrumbs.Add(Path.TrimEndingDirectorySeparator(dir.FullName));
                
                // stop collecting breadcrumbs once top-level (root) node is reached ("Music"/"Downloads")
                if (rootNode != null && string.Equals(dir.FullName, rootNode.FullPath, scm))
                {
                    break;
                }
                
                dir = dir.Parent;
            }
            
            breadcrumbs.Reverse();
            
            var level = DirectoryTree.ToList();
            foreach (var targetSegment in breadcrumbs)
            {
                var matchedNode = level.FirstOrDefault(n => 
                    string.Equals(Path.TrimEndingDirectorySeparator(n.FullPath), targetSegment, scm));

                // no match -> node was moved/removed/renamed
                if (matchedNode == null)
                {
                    return false;
                }
                else
                {
                    // node found -> select and exit
                    if (string.Equals(targetSegment, breadcrumbs.Last(), scm))
                    {
                        SelectedNode = matchedNode;
                        return true;
                    }
                    else // node not found
                    {
                        // trigger LoadChildrenAsync via property setter
                        matchedNode.IsExpanded = true;
                        
                        // wait for LoadChildrenAsync
                        while (matchedNode.Children is [null])
                        {
                            Dispatcher.UIThread.RunJobs();
                        }
                        
                        // directory has no subfolders -> exit
                        if (matchedNode.Children.Count == 0)
                        {
                            return false;
                        }
                        
                        // go 1 level down
                        level = matchedNode.Children.ToList();
                    }
                }
            }
        }
        // general return value on failure
        return false;
    }
    
    partial void OnSelectedNodeChanged(FileNodeViewModel? value)
    {
        _ = LoadFilesForFolderAsync(value?.FullPath);
    }
    
    private async Task LoadFilesForFolderAsync(string? folderPath)
    {
        if (Directory.Exists(folderPath))
        {
            try
            {
                var tracks = await Task.Run(() =>
                {
                    var dirInfo = new DirectoryInfo(folderPath);
                    return dirInfo.GetFiles()
                        // Not hidden && not special dot-files
                        .Where(f => !f.Name.StartsWith('.') && (f.Attributes & FileAttributes.Hidden) == 0)
                        // Only supported file formats
                        .Where(f => Core.Audio.Formats.Supported.Contains(f.Extension))
                        .Select(f => new Track(f))
                        .ToList();
                });
                
                Dispatcher.UIThread.Post(() =>
                {
                    CurrentNodeFiles.Clear();
                    
                    foreach (var t in tracks)
                    {
                        CurrentNodeFiles.Add(t);
                    }
                    
                    FilesLoaded?.Invoke(CurrentNodeFiles);
                });
            }
            catch (Exception ex)
            {
                Core.Diagnostics.Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to access path='{folderPath}', ex: '{ex.Message}'");
            }
        }
    }

    private void LoadNavigationTree()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        var musicFolder = Path.Combine(userProfile, "Music");
        if (Directory.Exists(musicFolder))
        {
            DirectoryTree.Add(new FileNodeViewModel(musicFolder, LocalizationManager.Instance["Music"], isMusic: true));
        }
        
        var downloadsFolder = Path.Combine(userProfile, "Downloads");
        if (Directory.Exists(downloadsFolder))
        {
            DirectoryTree.Add(new FileNodeViewModel(downloadsFolder, LocalizationManager.Instance["Downloads"], isDownloads: true));
        }
        
        if (OperatingSystem.IsWindows())
        {
            LoadWindowsDrives();
        }
        else
        {
            if (OperatingSystem.IsLinux())
            {
                LoadLinuxDrives();
            }
            else
            {
                Core.Diagnostics.Log.Write(LogType.FATAL, $"[FileExplorerViewModel] Unsupported OS");
            }
        }
    }
    
    private void LoadWindowsDrives()
    {
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.IsReady)
                {
                    var volLetter = drive.Name.TrimEnd('\\');

                    var volLabel = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                        ? "Local Disk"
                        : drive.VolumeLabel;

                    DirectoryTree.Add(new FileNodeViewModel(drive.RootDirectory.FullName, $"{volLabel} ({volLetter})",
                        isDrive: true));
                }
            }
        }
        catch (Exception ex)
        {
            Core.Diagnostics.Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to enumerate Windows drives: '{ex.Message}'");
        }
    }
    
    private void LoadLinuxDrives()
    {
        try
        {
            var allDrives = DriveInfo.GetDrives()
                .Where(d => d.IsReady && d.Name != "/" && !IsSystemOrSnapDrive(d))
                .ToList();

            var permanentDrives = new List<FileNodeViewModel>();
            var networkDrives = new List<FileNodeViewModel>();
            var removableDrives = new List<FileNodeViewModel>();

            foreach (var drive in allDrives)
            {
                var displayName = GetLinuxDriveDisplayName(drive);
                var node = new FileNodeViewModel(drive.Name, displayName, isDrive: true);

                if (IsNetworkDrive(drive))
                {
                    networkDrives.Add(node);
                }
                else
                {
                    if (IsRemovableDrive(drive))
                    {
                        removableDrives.Add(node);
                    }
                    else
                    {
                        permanentDrives.Add(node);
                    }
                }
            }

            foreach (var node in permanentDrives)
            {
                DirectoryTree.Add(node);
            }

            foreach (var node in networkDrives)
            {
                DirectoryTree.Add(node);
            }

            foreach (var node in removableDrives)
            {
                DirectoryTree.Add(node);
            }
        }
        catch (Exception ex)
        {
            Core.Diagnostics.Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to enumerate Linux drives: '{ex.Message}'");
        }
    }
    
    private static string GetLinuxDriveDisplayName(DriveInfo drive)
    {
        if (!string.IsNullOrWhiteSpace(drive.VolumeLabel))
        {
            return drive.VolumeLabel;
        }

        var folderName = Path.GetFileName(drive.Name.TrimEnd('/'));
        return !string.IsNullOrEmpty(folderName) 
            ? folderName 
            : drive.Name;
    }

    private static bool IsSystemOrSnapDrive(DriveInfo drive)
    {
        var path = drive.Name;
        var format = drive.DriveFormat.ToLowerInvariant();
        if (format is "squashfs" or "tmpfs" or "devtmpfs" or "sysfs" or "proc" or "cgroup" or "overlay")
        {
            return true;
        }
        else
        {
            return path.StartsWith("/snap") 
                   || path.StartsWith("/proc") 
                   || path.StartsWith("/sys") 
                   || path.StartsWith("/dev");
        }
    }

    private static bool IsNetworkDrive(DriveInfo drive)
    {
        var format = drive.DriveFormat.ToLowerInvariant();
        return drive.DriveType == DriveType.Network 
               || format is "cifs" or "nfs" or "nfs4" or "smbfs" or "sshfs" 
               || drive.Name.StartsWith("//") 
               || drive.Name.StartsWith("\\\\");
    }

    private static bool IsRemovableDrive(DriveInfo drive)
    {
        return drive.DriveType == DriveType.Removable 
               || drive.Name.StartsWith("/media/") 
               || drive.Name.StartsWith("/run/media/");
    }
}