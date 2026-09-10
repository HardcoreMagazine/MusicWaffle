using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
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
            var dir = new DirectoryInfo(fullPath);
            
            var breadcrumbs = new List<string>();
            while (dir != null)
            {
                // rebuild navigation / breadcrumbs, e.g. <"F:\Audio\MyAlbum", "F:\Audio", "F:">
                breadcrumbs.Add(Path.TrimEndingDirectorySeparator(dir.FullName));
                dir = dir.Parent;
            }

            breadcrumbs.Reverse();

            var scm = OperatingSystem.IsWindows() 
                ? StringComparison.OrdinalIgnoreCase 
                : StringComparison.Ordinal;

            var level = DirectoryTree.ToList();
            foreach (var targetSegment in breadcrumbs)
            {
                var matchedNode = level.FirstOrDefault(node => 
                    string.Equals(Path.TrimEndingDirectorySeparator(node.FullPath), targetSegment, scm));

                if (matchedNode == null)
                {
                    // Ignore top-level root shortcut mismatches (e.g. Music/Downloads), fail on deeper paths
                    if (targetSegment == breadcrumbs[0])
                    {
                        continue;
                    }

                    return false;
                }

                // If current segment is the target leaf folder -> select and exit
                if (string.Equals(targetSegment, breadcrumbs.Last(),scm))
                {
                    SelectedNode = matchedNode;
                    return true;
                }

                // Trigger background LoadChildrenAsync via property setter
                matchedNode.IsExpanded = true;

                // Wait for LoadChildrenAsync to clear the dummy null placeholder
                while (matchedNode.Children is [null])
                {
                    Dispatcher.UIThread.RunJobs();
                }

                // If directory has no subfolders, target path cannot be reached deeper
                if (matchedNode.Children.Count == 0)
                {
                    return false;
                }

                level = matchedNode.Children.ToList();
            }
        }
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
            catch (UnauthorizedAccessException)
            {
                //permissions
            }
            catch (Exception)
            {
                //other IO errors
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
            //else log error
        }
    }
    
    private void LoadWindowsDrives()
    {
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.IsReady)
            {
                var volLetter = drive.Name.TrimEnd('\\');
                
                var volLabel = string.IsNullOrWhiteSpace(drive.VolumeLabel) 
                    ? "Local Disk" 
                    : drive.VolumeLabel;
                
                DirectoryTree.Add(new FileNodeViewModel(drive.RootDirectory.FullName, $"{volLabel} ({volLetter})", isDrive: true));
            }
        }
    }
    
    private void LoadLinuxDrives()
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