using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

/// <summary>
/// Watches the drives of the system: tells which mounts appeared or went away (a removable drive plugged in or out).
/// A mount that is still listed but dead (a drive pulled without unmounting it, a network share that does not answer) counts as gone
/// </summary>
internal static class DriveMonitorService
{
    /// <summary>
    /// The mounts that appeared or went away since the last check. Raised on a background thread
    /// </summary>
    public static event Action<IReadOnlyList<string>>? Changed;
    
    private const string MountInfo = "/proc/self/mountinfo";
    private const string BlockDevices = "/sys/dev/block";
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(2);
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private static readonly StringComparer Comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
    
    // file systems that live on another machine or in a program: they are asked, a local block device is not
    private static readonly string[] RemoteFileSystems = ["nfs", "cifs", "smb", "9p", "ceph", "gluster", "davfs", "fuse"];
    
    // "mount point" in the mount info is written with octal escapes for these four characters
    private static readonly Regex MountEscape = new Regex(@"\\(040|011|012|134)");
    
    // probes that did not answer yet, by mount (the polling thread only)
    private static readonly Dictionary<string, Task<bool>> Probes = new Dictionary<string, Task<bool>>(Comparer);
    
    // mounts that were alive at some check (the polling thread only)
    private static readonly HashSet<string> Seen = new HashSet<string>(Comparer);
    
    // mounts that are listed but dead, or that were alive once and are not listed anymore, as of the last check
    private static volatile IReadOnlyList<string> _offline = [];
    private static bool _started = false;
    
    /// <summary>
    /// Starts watching in the background (the app lifetime: nothing to stop). The drives present at the start are the baseline
    /// </summary>
    public static void Start()
    {
        if (!_started)
        {
            _started = true;
            _ = Task.Run(RunAsync);
        }
    }
    
    /// <summary>
    /// Tells whether the path lives on one of the mounts (the mount point itself counts)
    /// </summary>
    public static bool IsOn(string location, IReadOnlyList<string> mounts)
    {
        return mounts.Any(mount => location.StartsWith(WithSeparator(mount), SCM) 
                                   || string.Equals(location, mount, SCM));
    }
    
    /// <summary>
    /// The path lives on a mount that is dead (listed, but the drive is gone) or gone (it was there once and is not listed any more): 
    /// the file may look to be there (the system still remembers it), it is not
    /// </summary>
    public static bool IsOffline(string location)
    {
        var offline = _offline;
        return offline.Count > 0 && IsOn(location, offline);
    }
    
    /// <summary>
    /// The file is there and its mount is alive
    /// </summary>
    public static bool IsReachable(string location)
    {
        return !IsOffline(location) && File.Exists(location);
    }
    
    private static async Task RunAsync()
    {
        HashSet<string>? known = null;
        using var timer = new PeriodicTimer(PollInterval);
        do
        {
            try
            {
                var current = await ReadLiveMountsAsync();
                var previous = known;
                known = current;
                if (previous != null)
                {
                    var changed = FindChanges(previous, current);
                    if (changed.Count > 0)
                    {
                        Log.Write(LogType.INFO, $"[DriveMonitorService] Drives changed: '{string.Join("', '", changed)}'");
                        Changed?.Invoke(changed);
                    }
                }
            }
            catch (Exception ex)
            {
                // one failed check must not end the watching
                Log.Write(LogType.ERROR, $"[DriveMonitorService] Failed to check the drives: '{ex.Message}'");
            }
        }
        while (await timer.WaitForNextTickAsync());
    }
    
    /// <summary>
    /// The mounts that are listed and alive. The dead and the gone ones are remembered for "IsOffline" before this returns
    /// </summary>
    private static async Task<HashSet<string>> ReadLiveMountsAsync()
    {
        var listed = ReadMounts();
        var details = OperatingSystem.IsLinux() ? ReadMountDetails() : [];
        var network = OperatingSystem.IsWindows() ? ReadNetworkDrives() : [];
        
        var offline = new List<string>();
        foreach (var mount in listed)
        {
            if (!await IsAliveAsync(mount, details, network))
            {
                offline.Add(mount);
            }
        }
        var live = listed.Where(x => !offline.Contains(x, Comparer)).ToHashSet(Comparer);
        
        // a mount that was alive and is not now is offline whether it is still listed or not
        Seen.UnionWith(live);
        _offline = Seen.Except(live, Comparer).Union(offline, Comparer).ToList();
        return live;
    }
    
    private static HashSet<string> ReadMounts()
    {
        // names only: nothing here touches the disks (a drive that is going away can block)
        // the root is skipped: it is never plugged out and every path would be "on" it
        var root = Path.DirectorySeparatorChar.ToString();
        return DriveInfo.GetDrives()
            .Select(x => x.Name)
            .Where(x => !string.Equals(x, root, SCM))
            .ToHashSet(Comparer);
    }
    
    private static HashSet<string> ReadNetworkDrives()
    {
        // the type is known from the drive letter: the server is not asked
        return DriveInfo.GetDrives()
            .Where(x => x.DriveType == DriveType.Network)
            .Select(x => x.Name)
            .ToHashSet(Comparer);
    }
    
    /// <summary>
    /// Linux: file system and device ("major:minor") of every mount, by mount point. Memory of the kernel, no disk is read
    /// </summary>
    private static Dictionary<string, (string FileSystem, string Device)> ReadMountDetails()
    {
        try
        {
            return ParseMountInfo(File.ReadLines(MountInfo));
        }
        catch (Exception ex)
        {
            // without the details nothing is said to be dead
            Log.Write(LogType.ERROR, $"[DriveMonitorService] Failed to read '{MountInfo}': '{ex.Message}'");
            return [];
        }
    }
    
    /// <summary>
    /// Line: "id parent major:minor root mount-point options [optional fields] - file-system source super-options"
    /// </summary>
    private static Dictionary<string, (string FileSystem, string Device)> ParseMountInfo(IEnumerable<string> lines)
    {
        var details = new Dictionary<string, (string FileSystem, string Device)>(Comparer);
        foreach (var line in lines)
        {
            var separator = line.IndexOf(" - ", StringComparison.Ordinal);
            if (separator > 0)
            {
                var head = line[..separator].Split(' ');
                var tail = line[(separator + 3)..].Split(' ');
                if (head.Length >= 5 && tail.Length >= 1)
                {
                    var mount = MountEscape.Replace(head[4], x => ((char)Convert.ToInt32(x.Groups[1].Value, 8)).ToString());
                    details[mount] = (tail[0], head[2]);
                }
            }
        }
        return details;
    }
    
    private static async Task<bool> IsAliveAsync(string mount, Dictionary<string, 
        (string FileSystem, string Device)> details, HashSet<string> network)
    {
        var alive = true;
        if (details.TryGetValue(mount, out var detail))
        {
            // a block device that is gone (a drive pulled) is seen without asking the drive
            alive = !IsDeviceGone(detail.Device);
            if (alive && IsRemote(detail.FileSystem))
            {
                alive = await ProbeAsync(mount);
            }
        }
        if (alive && network.Contains(mount))
        {
            alive = await ProbeAsync(mount);
        }
        return alive;
    }
    
    /// <summary>
    /// The system has no block device of this number any more. "0:n" is not a block device (a virtual or remote file system), 
    /// and where there is no list of the block devices at all (a container) nothing can be said
    /// </summary>
    private static bool IsDeviceGone(string device)
    {
        return !device.StartsWith("0:", StringComparison.Ordinal) 
               && Directory.Exists(BlockDevices) 
               && !Directory.Exists(Path.Combine(BlockDevices, device));
    }
    
    private static bool IsRemote(string fileSystem)
    {
        return RemoteFileSystems.Any(x => fileSystem.StartsWith(x, StringComparison.Ordinal));
    }
    
    /// <summary>
    /// Asks the mount point whether it is there. A mount that does not answer in time is dead: its question stays open (one thread), 
    /// it is not asked again until it was answered
    /// </summary>
    private static async Task<bool> ProbeAsync(string mount)
    {
        if (!Probes.TryGetValue(mount, out var probe))
        {
            probe = Task.Run(() => Directory.Exists(mount));
            Probes[mount] = probe;
        }
        
        var answered = await Task.WhenAny(probe, Task.Delay(ProbeTimeout)) == probe;
        if (answered)
        {
            Probes.Remove(mount);
        }
        return answered && await probe;
    }
    
    private static List<string> FindChanges(HashSet<string> before, HashSet<string> after)
    {
        return before.Except(after, Comparer).Concat(after.Except(before, Comparer)).ToList();
    }
    
    private static string WithSeparator(string mount)
    {
        return mount.EndsWith(Path.DirectorySeparatorChar) ? mount : mount + Path.DirectorySeparatorChar;
    }
}
