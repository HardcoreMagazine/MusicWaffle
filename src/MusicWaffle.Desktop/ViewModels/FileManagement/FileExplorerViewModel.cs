using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Localization;
using Track = MusicWaffle.Desktop.Models.Player.Track;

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
    
    private Task _activeLoadTask = Task.CompletedTask;
    
    public FileExplorerViewModel()
    {
        LoadNavigationTree();
    }
    
    public List<DynamicTreeNode> ExportActiveNodes()
    {
        var expandedNodes = new List<DynamicTreeNode>();
        
        var scm = OperatingSystem.IsWindows() 
            ? StringComparison.OrdinalIgnoreCase 
            : StringComparison.Ordinal;
        
        var selectedPath = SelectedNode != null 
            ? Path.TrimEndingDirectorySeparator(SelectedNode.FullPath) 
            : null;
        
        SaveScan(DirectoryTree);
        
        return expandedNodes;
        
        void SaveScan(IEnumerable<FileNodeViewModel> nodes)
        {
            foreach (var node in nodes)
            {
                var currentPath = Path.TrimEndingDirectorySeparator(node.FullPath);
                
                var isSelected = selectedPath != null 
                                 && string.Equals(currentPath, selectedPath, scm);
                
                var isAncestor = selectedPath != null 
                                 && selectedPath.StartsWith($"{currentPath}{Path.DirectorySeparatorChar}", scm);
                
                if (node.IsExpanded || isSelected || isAncestor)
                {
                    expandedNodes.Add(new DynamicTreeNode(node.FullPath, isSelected));
                    
                    if (node.Children != null && node.Children.Count > 0 && node.Children is not [null])
                    {
                        SaveScan(node.Children);
                    }
                }
            }
        }
    }
    
    public IEnumerable<FileNodeViewModel> GetVisibleNodes(IEnumerable<FileNodeViewModel> nodes)
    {
        foreach (var node in nodes)
        {
            if (node != null)
            {
                yield return node;
                if (node.IsExpanded)
                {
                    foreach (var child in GetVisibleNodes(node.Children))
                    {
                        yield return child;
                    }
                }
            }
        }
    }
    
    public bool TryRestoreActiveNodes(DynamicTreeNode[] nodes)
    {
        var restoredLastActive = false;
        
        var scm = OperatingSystem.IsWindows() 
            ? StringComparison.OrdinalIgnoreCase 
            : StringComparison.Ordinal;
        
        foreach (var node in nodes)
        {
            if (RestoreNode(node))
            {
                if (node.IsSelected)
                {
                    restoredLastActive = true;
                }
            }
            else
            {
                // we can log an error here, but I think we wont
            }
        }
        
        return restoredLastActive;
        
        bool RestoreNode(DynamicTreeNode node)
        {
            var targetPath = Path.TrimEndingDirectorySeparator(node.FullPath);
            var match = FindNode(DirectoryTree, targetPath);
            
            if (match == null)
            {
                return false;
            }
            
            if (node.IsSelected)
            {
                SelectedNode = match;
            }
            
            match.IsExpanded = true;
            
            while (match.Children is [null])
            {
                Dispatcher.UIThread.RunJobs();
            }
            
            return true;
        }
        
        FileNodeViewModel? FindNode(IEnumerable<FileNodeViewModel> levelNodes, string targetPath)
        {
            foreach (var current in levelNodes)
            {
                if (string.Equals(Path.TrimEndingDirectorySeparator(current.FullPath), targetPath, scm))
                {
                    return current;
                }
                
                if (current.Children != null && current.Children.Count > 0 && current.Children is not [null])
                {
                    var match = FindNode(current.Children, targetPath);
                    if (match != null)
                    {
                        return match;
                    }
                }
            }
            
            return null;
        }
    }
    
    public async Task<bool> TryLocateAsync(Track track)
    {
        var targetDirectory = Path.GetDirectoryName(track.FullPath);
        
        var scm = OperatingSystem.IsWindows() 
            ? StringComparison.OrdinalIgnoreCase 
            : StringComparison.Ordinal;
        
        if (SelectedNode != null && string.Equals(SelectedNode.FullPath, targetDirectory, scm))
        {
            // current node contains the item user seeks
            return true;
        }
        else
        {
            var chain = await ResolveNodeChainAsync(DirectoryTree, targetDirectory, scm);
            if (chain != null && chain.Count > 0)
            {
                for (var i = 0; i < chain.Count - 1; i++)
                {
                    chain[i].IsExpanded = true;
                }
                
                SelectedNode = chain[^1];
                
                // wait for disk I/O to complete before returning value
                await _activeLoadTask; 
                
                return true;
            }
            
            Log.Write(LogType.INFO, $"[FileExplorerViewModel] Failed to locate folder: '{targetDirectory}'");
            return false;
        }
    }
    
    private async Task<List<FileNodeViewModel>?> ResolveNodeChainAsync(IEnumerable<FileNodeViewModel> nodes, string dir, StringComparison scm)
    {
        foreach (var node in nodes)
        {
            if (node != null)
            {
                if (string.Equals(node.FullPath, dir, scm))
                {
                    return new List<FileNodeViewModel> { node };
                }
                else
                {
                    var prefix = node.FullPath.EndsWith(Path.DirectorySeparatorChar) || node.FullPath.EndsWith(Path.AltDirectorySeparatorChar) 
                        ? node.FullPath 
                        : node.FullPath + Path.DirectorySeparatorChar;
                    
                    if (dir.StartsWith(prefix, scm))
                    {
                        await node.EnsureChildrenLoadedAsync();
                        
                        var subChain = await ResolveNodeChainAsync(node.Children, dir, scm);
                        if (subChain != null)
                        {
                            subChain.Insert(0, node);
                            return subChain;
                        }
                    }
                }
            }
        }
        
        return null;
    }
    
    partial void OnSelectedNodeChanged(FileNodeViewModel? value)
    {
        _activeLoadTask = LoadFilesForFolderAsync(value?.FullPath);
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
                
                CurrentNodeFiles.Clear();
                
                foreach (var t in tracks)
                {
                    CurrentNodeFiles.Add(t);
                }
                
                FilesLoaded?.Invoke(CurrentNodeFiles);
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to access path='{folderPath}', ex: '{ex.Message}'");
            }
        }
    }
    
    private void LoadNavigationTree()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        var musicFolder = Path.Combine(userProfile, "Music");
        if (Directory.Exists(musicFolder))
        {
            DirectoryTree.Add(new FileNodeViewModel(musicFolder, LocalizationManager.Instance["Common_Music"], isMusic: true));
        }
        
        var downloadsFolder = Path.Combine(userProfile, "Downloads");
        if (Directory.Exists(downloadsFolder))
        {
            DirectoryTree.Add(new FileNodeViewModel(downloadsFolder, LocalizationManager.Instance["Common_Downloads"], isDownloads: true));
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
                Log.Write(LogType.FATAL, $"[FileExplorerViewModel] Unsupported OS");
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
            Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to enumerate Windows drives: '{ex.Message}'");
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
            Log.Write(LogType.ERROR, $"[FileExplorerViewModel] Failed to enumerate Linux drives: '{ex.Message}'");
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