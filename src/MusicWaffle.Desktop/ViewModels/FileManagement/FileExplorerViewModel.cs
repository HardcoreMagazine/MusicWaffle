using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.ViewModels.FileManagement;

/// <summary>
/// Manages files for the selected FileExplorer node 
/// </summary>
internal partial class FileExplorerViewModel : ObservableObject
{
    //TODO expand 'supported files' filter
    //TODO this should be a global (solution-wide) filter
    private readonly string[] _supportedExt = [".mp3", ".flac", ".wav", ".ogg"];
    
    public event Action<IEnumerable<Track>>? FilesLoaded;
    
    public ObservableCollection<FileNodeViewModel> DirectoryTree { get; } = new();
    public ObservableCollection<Track> CurrentNodeFiles { get; } = new();

    [ObservableProperty]
    private FileNodeViewModel? _selectedNode;

    public FileExplorerViewModel()
    {
        LoadNavigationTree();
    }
    
    partial void OnSelectedNodeChanged(FileNodeViewModel? value)
    {
        _ = LoadFilesForFolderAsync(value?.FullPath);
    }
    
    private async Task LoadFilesForFolderAsync(string? folderPath)
    {
        if (!string.IsNullOrEmpty(folderPath) && Directory.Exists(folderPath))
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
                        .Where(f => _supportedExt.Contains(f.Extension))
                        .Select(f => new Track
                        {
                            //TODO file metadata
                            //TODO local DB to store PlayCount (and other settings)
                            Album = "Album",
                            Artist = "Artist",
                            DateCreated = f.CreationTime.ToString("dd/MM/yyyy hh:mm"),
                            Duration = 90d,
                            Filename = f.Name,
                            FullPath = f.FullName,
                            HasLyrics = "",
                            IsActive = false,
                            PlayCount = 0,
                            Size = f.Length
                        })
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

        AddFolderIfExists(Path.Combine(userProfile, "Music"), "Music");
        AddFolderIfExists(Path.Combine(userProfile, "Downloads"), "Downloads");

        //TODO: this validation should be only rewritten if some OS-strict library is introduced,
        // i.e. something that targets only windows|linux machines at the time.
        //#if WINDOWS #endif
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
    
    private void AddFolderIfExists(string path, string displayName)
    {
        if (Directory.Exists(path))
        {
            DirectoryTree.Add(new FileNodeViewModel(path, displayName));
        }
    }

    private void LoadWindowsDrives()
    {
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.IsReady)
            {
                var volLetter = drive.Name.TrimEnd('\\');
                var volLabel = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel;
                DirectoryTree.Add(new FileNodeViewModel(drive.RootDirectory.FullName, $"{volLabel} ({volLetter})"));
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
            var node = new FileNodeViewModel(drive.Name, displayName);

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

    private bool IsSystemOrSnapDrive(DriveInfo drive)
    {
        var path = drive.Name;
        var format = drive.DriveFormat.ToLowerInvariant();

        if (format is "squashfs" or "tmpfs" or "devtmpfs" or "sysfs" or "proc" or "cgroup" or "overlay")
        {
            return true;
        }

        return path.StartsWith("/snap") 
               || path.StartsWith("/proc") 
               || path.StartsWith("/sys") 
               || path.StartsWith("/dev");
    }

    private bool IsNetworkDrive(DriveInfo drive)
    {
        var format = drive.DriveFormat.ToLowerInvariant();
        return drive.DriveType == DriveType.Network 
               || format is "cifs" or "nfs" or "nfs4" or "smbfs" or "sshfs" 
               || drive.Name.StartsWith("//") 
               || drive.Name.StartsWith("\\\\");
    }

    private bool IsRemovableDrive(DriveInfo drive)
    {
        return drive.DriveType == DriveType.Removable 
               || drive.Name.StartsWith("/media/") 
               || drive.Name.StartsWith("/run/media/");
    }

    private string GetLinuxDriveDisplayName(DriveInfo drive)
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
}