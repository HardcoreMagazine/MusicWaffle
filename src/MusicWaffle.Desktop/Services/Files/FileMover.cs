using System;
using System.IO;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Files;

namespace MusicWaffle.Desktop.Services.Files;

/// <summary>
/// Moves files into a folder, one instance per batch. A name that is already taken in the folder is put to the "resolve" callback
/// (the answer can be kept for the rest of the batch). A move that fails is logged and skipped
/// </summary>
internal sealed class FileMover
{
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private readonly Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> _resolve;
    private FileCollision? _remembered;
    
    /// <param name="resolve">Gets the file name, answers what to do with it and whether the answer is for all the next ones too</param>
    public FileMover(Func<string, Task<(FileCollision Choice, bool ApplyToAll)>> resolve)
    {
        _resolve = resolve;
    }
    
    /// <summary>
    /// The file is in the directory already
    /// </summary>
    public static bool IsInDirectory(string file, string directory)
    {
        var folder = Path.GetDirectoryName(file);
        return folder != null 
               && string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(directory), SCM);
    }
    
    /// <summary>
    /// Moves the file into the directory
    /// </summary>
    /// <param name="beforeMove">Called right before the file is touched (not called when nothing is moved)</param>
    /// <returns>New location of the file and whether it replaced a file; null when the file stayed where it was (already there, skipped, failed)</returns>
    public async Task<(string Location, bool Replaced)?> MoveAsync(string source, string directory, Action? beforeMove = null)
    {
        if (IsInDirectory(source, directory))
        {
            return null;
        }
        if (!File.Exists(source))
        {
            Log.Write(LogType.ERROR, $"[FileMover] File to move does not exist: '{source}'");
            return null;
        }
        
        var name = Path.GetFileName(source);
        var target = Path.Combine(directory, name);
        var replace = false;
        if (File.Exists(target))
        {
            switch (await ResolveAsync(name))
            {
                case FileCollision.Replace:
                    replace = true;
                    break;
                case FileCollision.KeepBoth:
                    target = GetFreeTarget(directory, name);
                    break;
                default:
                    return null;
            }
        }
        
        try
        {
            beforeMove?.Invoke();
            await Task.Run(() => File.Move(source, target, replace));
            return (target, replace);
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[FileMover] Failed to move '{source}' to '{target}', ex: '{ex.Message}'");
            return null;
        }
    }
    
    private async Task<FileCollision> ResolveAsync(string fileName)
    {
        if (_remembered is { } remembered)
        {
            return remembered;
        }
        else
        {
            var (choice, applyToAll) = await _resolve(fileName);
            if (applyToAll)
            {
                _remembered = choice;
            }
            return choice;
        }
    }
    
    /// <summary>
    /// "name.ext" -> "name (2).ext", "name (3).ext" and so on: the first one that is free
    /// </summary>
    private static string GetFreeTarget(string directory, string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var counter = 2;
        string target;
        do
        {
            target = Path.Combine(directory, $"{stem} ({counter++}){extension}");
        } 
        while (File.Exists(target) || Directory.Exists(target));
        return target;
    }
}