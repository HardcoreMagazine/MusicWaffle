using System;
using System.IO;
using System.Linq;
using Microsoft.VisualBasic.FileIO;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

internal static class FileToTrashService
{
    public static void Move(string path)
    {
        if (OperatingSystem.IsLinux())
        {
            ToLinuxTrash(path, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        }
        else
        {
            ToWindowsTrash(path);
        }
    }

    private static void ToWindowsTrash(string path)
    {
        FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }
    
    /// <summary>
    /// freedesktop.org trash specification, home trash: "files" holds the file, "info" says where it came from
    /// </summary>
    private static void ToLinuxTrash(string path, string home)
    {
        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrWhiteSpace(dataHome))
        {
            dataHome = Path.Combine(home, ".local", "share");
        }
        
        var files = Path.Combine(dataHome, "Trash", "files");
        var info = Path.Combine(dataHome, "Trash", "info");
        Directory.CreateDirectory(files);
        Directory.CreateDirectory(info);
        
        var name = GetFreeName(Path.GetFileName(path), files, info);
        var infoFile = Path.Combine(info, name + ".trashinfo");
        var encodedPath = string.Join('/', Path.GetFullPath(path).Split('/').Select(Uri.EscapeDataString));
        
        // the specification wants the info file first
        File.WriteAllText(infoFile, $"[Trash Info]\nPath={encodedPath}\nDeletionDate={DateTime.Now:yyyy-MM-ddTHH:mm:ss}\n");
        try
        {
            File.Move(path, Path.Combine(files, name));
        }
        catch (Exception ex)
        {
            // no orphaned info file when the move failed
            File.Delete(infoFile);
            Log.Write(LogType.ERROR, $"[FileToTrashService] Failed not delete file '{path}', ex: '{ex.Message}'");
        }
    }
    
    private static string GetFreeName(string fileName, string files, string? info = null)
    {
        var name = fileName;
        var counter = 1;
        while (File.Exists(Path.Combine(files, name)) || (info != null && File.Exists(Path.Combine(info, name + ".trashinfo"))))
        {
            name = $"{Path.GetFileNameWithoutExtension(fileName)} ({counter++}){Path.GetExtension(fileName)}";
        }
        return name;
    }
}