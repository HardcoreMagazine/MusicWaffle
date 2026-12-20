using System;
using System.IO;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Services.Plugins;

namespace MusicWaffle.Desktop.Services.App;

internal static class DynamicAssetsManagementService
{
    private static readonly string TargetRootDir = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle");
    
    public static void SeedDefaultAssets()
    {
        CopyAsset("Themes");
        CopyAsset("Translations");
        
        var playlistsDir = Path.Combine(TargetRootDir, "Playlists");
        if (!Directory.Exists(playlistsDir))
        {
            Directory.CreateDirectory(playlistsDir);
        }
        
        if (!Directory.Exists(PluginManager.PluginsFolder))
        {
            Directory.CreateDirectory(PluginManager.PluginsFolder);
        }
    }
    
    private static void CopyAsset(string folderName)
    {
        try
        {
            // find the source folder; without it the assets cannot be copied
            var sourceDir = Path.Combine(AppContext.BaseDirectory, folderName);
            if (!Directory.Exists(sourceDir))
            {
                throw new Exception($"Source directory not found: '{sourceDir}'");
            }
            
            // find the target folder, creating it if it is missing
            var targetDir = Path.Combine(TargetRootDir, folderName);
            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }
            
            // copy files from source to the target
            // - when file was not found
            // OR
            // - when file in target is older
            foreach (var sourceFile in Directory.EnumerateFiles(sourceDir, "*.json"))
            {
                var fileName = Path.GetFileName(sourceFile);
                var targetFile = Path.Combine(targetDir, fileName);
                
                if (!File.Exists(targetFile))
                {
                    File.Copy(sourceFile, targetFile);
                }
                else
                {
                    var sourceInfo = new FileInfo(sourceFile);
                    var targetInfo = new FileInfo(targetFile);
                    
                    if (sourceInfo.LastWriteTime > targetInfo.LastWriteTime)
                    {
                        File.Copy(sourceFile, targetFile, true);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[DynamicAssetsManagementService] Failed to copy asset: '{ex.Message}'");
        }
    }
}