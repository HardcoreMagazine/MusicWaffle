using System;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

internal static class FileToTrashService
{
    /// <summary>
    /// Moves the file to the trash of the system
    /// </summary>
    /// <returns>False when the file is still where it was: the drive has no trash (a USB stick, a network share) or the move failed (the log tells)</returns>
    public static bool TryMove(string path)
    {
        bool moved;
        
        if (OperatingSystem.IsLinux())
        {
            moved = LinuxTrash.TryMove(path);
        }
        else
        {
            moved = TryMoveOnWindows(path);
        }
        
        return moved;
    }
    
    private static bool TryMoveOnWindows(string path)
    {
        var moved = false;
        
        // without a Recycle Bin the shell deletes the file for good, and asks nothing
        if (HasRecycleBin(path))
        {
            try
            {
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                moved = true;
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[FileToTrashService] Failed to move '{path}' to the Recycle Bin, ex: '{ex.Message}'");
            }
        }
        else
        {
            Log.Write(LogType.INFO, $"[FileToTrashService] No Recycle Bin on the drive of '{path}'");
        }
        
        return moved;
    }
    
    /// <summary>
    /// Only the fixed drives have one (a USB stick and a network share do not)
    /// </summary>
    private static bool HasRecycleBin(string path)
    {
        var hasBin = false;
        
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            hasBin = !string.IsNullOrEmpty(root) && new DriveInfo(root).DriveType == DriveType.Fixed;
        }
        catch (ArgumentException)
        {
            // a network path (\\server\share) is not a drive
        }
        
        return hasBin;
    }
}