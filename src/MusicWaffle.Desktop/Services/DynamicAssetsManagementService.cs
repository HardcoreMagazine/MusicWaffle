using System;
using System.IO;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services;

internal static class DynamicAssetsManagementService
{
    private static readonly string TargetRootDir = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle");
    
    public static void SeedDefaultAssets()
    {
        CopyAsset("Themes");
        CopyAsset("Translations");
    }
    
    private static void CopyAsset(string folderName)
    {
        try
        {
            //TODO: med: write current version in Themes & Translations,
            // when current version is higher than saved inside folder mark -> reset/update
            
            var targetDir = Path.Combine(TargetRootDir, folderName);
            if (Directory.Exists(targetDir)) // if target already exists -> do not copy
            {
                return;
            }

            var sourceDir = Path.Combine(AppContext.BaseDirectory, folderName);
            if (Directory.Exists(sourceDir)) // user somehow managed to delete source folders
            {
                // create target (it doesn't exist)
                Directory.CreateDirectory(targetDir);

                // copy each file from source to target [if file doesn't exist already]
                foreach (var sourceFile in Directory.EnumerateFiles(sourceDir, "*.json"))
                {
                    var targetFile = Path.Combine(targetDir, Path.GetFileName(sourceFile));

                    if (!File.Exists(targetFile))
                    {
                        File.Copy(sourceFile, targetFile);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Core.Diagnostics.Log.Write(LogType.ERROR, $"[DynamicAssetsManagementService] Failed to copy asset: '{ex.Message}'");
        }
    }
}