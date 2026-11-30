using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

/// <summary>
/// freedesktop.org trash specification: "files" holds the file, "info" says where it came from.
/// A file goes to the trash of the drive it lives on ("$topdir/.Trash-$uid"), that is a rename, nothing is copied.
/// When the drive does not allow that trash, the file is copied into the home trash (when there is room for it).
/// The "$topdir/.Trash" an administrator can make is not used, the file managers list both
/// </summary>
[SupportedOSPlatform("linux")]
internal static class LinuxTrash
{
    private const string MountInfo = "/proc/self/mountinfo";
    private const string ProcessStatus = "/proc/self/status";
    
    // the home trash must not be filled up to the last byte
    private const long FreeSpaceReserve = 100L * 1024 * 1024; // 100MB buffer
    
    // "mount point" in the mount info is written with octal escapes for these four characters
    private static readonly Regex MountEscape = new Regex(@"\\(040|011|012|134)");
    
    /// <returns>False when the file is not in the trash (the reason is in the log): it is still where it was</returns>
    public static bool TryMove(string path)
    {
        var moved = false;
        
        try
        {
            var file = Path.GetFullPath(path);
            var folder = ResolveFolder(Path.GetDirectoryName(file) ?? "/");
            var homeTrash = Path.Combine(GetDataHome(), "Trash");
            
            var fileMount = FindMount(folder);
            var homeMount = FindMount(ResolveFolder(GetDataHome()));
            
            if (fileMount == null || homeMount == null || fileMount.Value.Device == homeMount.Value.Device)
            {
                // same drive as the home trash (or the drives are not known): a rename
                MoveInto(homeTrash, file, file);
                moved = true;
            }
            else
            {
                var onDrive = Path.Combine(folder, Path.GetFileName(file));
                moved = TryMoveToDriveTrash(onDrive, fileMount.Value.MountPoint) || TryCopyToHomeTrash(file, homeTrash);
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[LinuxTrash] Failed to move '{path}' to the trash, ex: '{ex.Message}'");
        }
        
        return moved;
    }
    
    private static bool TryMoveToDriveTrash(string file, string mountPoint)
    {
        var moved = false;
        var uid = GetUserId();
        
        if (uid != null)
        {
            try
            {
                // the path in the info file is relative to the drive
                MoveInto(Path.Combine(mountPoint, $".Trash-{uid}"), file, Path.GetRelativePath(mountPoint, file));
                moved = true;
            }
            catch (Exception ex)
            {
                Log.Write(LogType.INFO, $"[LinuxTrash] No trash on the drive of '{file}', ex: '{ex.Message}'");
            }
        }
        
        return moved;
    }
    
    private static bool TryCopyToHomeTrash(string file, string homeTrash)
    {
        var moved = false;
        
        try
        {
            CreateTrashFolders(homeTrash);
            var size = new FileInfo(file).Length;
            var free = new DriveInfo(homeTrash).AvailableFreeSpace;
            
            if (free - size > FreeSpaceReserve)
            {
                MoveInto(homeTrash, file, file);
                moved = true;
            }
            else
            {
                Log.Write(LogType.ERROR, $"[LinuxTrash] No room in the home trash for '{file}', size: {size}, free: {free}");
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[LinuxTrash] Failed to copy '{file}' into the home trash, ex: '{ex.Message}'");
        }
        
        return moved;
    }
    
    /// <summary>
    /// Puts the file into the trash, "recordedPath" is what the info file remembers (where to restore it)
    /// </summary>
    private static void MoveInto(string trash, string file, string recordedPath)
    {
        CreateTrashFolders(trash);
        var files = Path.Combine(trash, "files");
        var info = Path.Combine(trash, "info");
        
        var name = GetFreeName(Path.GetFileName(file), files, info);
        var infoFile = Path.Combine(info, name + ".trashinfo");
        var target = Path.Combine(files, name);
        var encodedPath = string.Join('/', recordedPath.Split('/').Select(Uri.EscapeDataString));
        
        // the specification fixes the format of the date: the ':' of a custom format is the separator of the culture
        var deletionDate = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        
        // the specification wants the info file first
        File.WriteAllText(infoFile, $"[Trash Info]\nPath={encodedPath}\nDeletionDate={deletionDate}\n");
        try
        {
            File.Move(file, target);
        }
        catch
        {
            // nothing stays behind: no info file, no half copied file (the file itself is still where it was)
            File.Delete(infoFile);
            if (File.Exists(file))
            {
                File.Delete(target);
            }
            throw;
        }
    }
    
    private static void CreateTrashFolders(string trash)
    {
        // the folders above the trash (the data folder of a new account) are made the usual way
        var parent = Path.GetDirectoryName(trash);
        if (parent != null)
        {
            Directory.CreateDirectory(parent);
        }
        
        // the trash is for its user only
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        Directory.CreateDirectory(trash, mode);
        Directory.CreateDirectory(Path.Combine(trash, "files"), mode);
        Directory.CreateDirectory(Path.Combine(trash, "info"), mode);
    }
    
    private static string GetFreeName(string fileName, string files, string info)
    {
        var name = fileName;
        var counter = 1;
        while (File.Exists(Path.Combine(files, name)) || File.Exists(Path.Combine(info, name + ".trashinfo")))
        {
            name = $"{Path.GetFileNameWithoutExtension(fileName)} ({counter++}){Path.GetExtension(fileName)}";
        }
        return name;
    }
    
    private static string GetDataHome()
    {
        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrWhiteSpace(dataHome))
        {
            dataHome = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        }
        return dataHome;
    }
    
    /// <summary>
    /// The mount the folder lives on: its device (what the file system is) and where it is mounted. The innermost mount wins,
    /// of two mounts on the same place the later one
    /// </summary>
    /// <returns>Null when the mounts can not be read</returns>
    private static (string Device, string MountPoint)? FindMount(string folder)
    {
        (string Device, string MountPoint)? found = null;
        
        try
        {
            foreach (var line in File.ReadLines(MountInfo))
            {
                var fields = line.Split(' ');
                if (fields.Length > 4)
                {
                    var mountPoint = MountEscape.Replace(fields[4], UnescapeMountPoint);
                    var prefix = mountPoint.EndsWith('/') ? mountPoint : mountPoint + "/";
                    var isInside = folder == mountPoint || folder.StartsWith(prefix, StringComparison.Ordinal);
                    if (isInside && (found == null || mountPoint.Length >= found.Value.MountPoint.Length))
                    {
                        found = (fields[2], mountPoint);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            found = null;
            Log.Write(LogType.ERROR, $"[LinuxTrash] Failed to read the mounts, ex: '{ex.Message}'");
        }
        
        return found;
    }
    
    private static string UnescapeMountPoint(Match match)
    {
        return match.Groups[1].Value switch
        {
            "040" => " ",
            "011" => "\t",
            "012" => "\n",
            _ => "\\"
        };
    }
    
    /// <returns>Null when it can not be read</returns>
    private static uint? GetUserId()
    {
        uint? uid = null;
        
        try
        {
            // "Uid:" is followed by the real, effective, saved and file system id
            var line = File.ReadLines(ProcessStatus).FirstOrDefault(x => x.StartsWith("Uid:", StringComparison.Ordinal));
            var parts = line?.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts is { Length: > 1 } && uint.TryParse(parts[1], out var id))
            {
                uid = id;
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[LinuxTrash] Failed to read the user id, ex: '{ex.Message}'");
        }
        
        return uid;
    }
    
    /// <summary>
    /// The folder without its links: a music folder can be a link to another drive
    /// </summary>
    private static string ResolveFolder(string folder)
    {
        var resolved = folder;
        
        try
        {
            var pointer = RealPath(folder, IntPtr.Zero);
            if (pointer != IntPtr.Zero)
            {
                resolved = Marshal.PtrToStringUTF8(pointer) ?? folder;
                Free(pointer);
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // no C library to ask: the folder stays as it is
        }
        
        return resolved;
    }
    
    [DllImport("libc", EntryPoint = "realpath")]
    private static extern IntPtr RealPath(string path, IntPtr resolved);
    
    [DllImport("libc", EntryPoint = "free")]
    private static extern void Free(IntPtr pointer);
}
