using System;
using System.IO;
using System.Threading;

namespace MusicWaffle.Desktop.Services.App;

/// <summary>
/// Allows one running instance per user. The lock lives as long as the process does:
/// the OS releases it on exit or crash, so there is nothing to clean up.
/// No logging here on purpose, it runs before Log.Init.
/// </summary>
internal static class SingleInstanceGuard
{
    // a restart starts the new process before the old one has exited, so the new one has to wait
    private const int RetryCount = 20;
    private const int RetryDelayMs = 250;
    
    private static readonly string LockFolder = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle");
    
    // held in a static field: if it were garbage-collected the lock would be gone
    private static FileStream? _lock;
    
    /// <summary>
    /// False only when another instance is running. If the guard itself can't work
    /// (no write access, odd file system) the app starts anyway.
    /// </summary>
    public static bool TryAcquire()
    {
        var acquired = true;
        
        try
        {
            Directory.CreateDirectory(LockFolder);
            acquired = TryAcquireWithRetry();
        }
        catch
        {
            // guard unavailable, run without it
        }
        
        return acquired;
    }
    
    private static bool TryAcquireWithRetry()
    {
        var acquired = false;
        
        for (var attempt = 0; attempt < RetryCount && !acquired; attempt++)
        {
            if (attempt > 0)
            {
                Thread.Sleep(RetryDelayMs);
            }
            
            acquired = TryOpenLock();
        }
        
        return acquired;
    }
    
    private static bool TryOpenLock()
    {
        var opened = false;
        
        try
        {
            _lock = new FileStream(Path.Combine(LockFolder, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            opened = true;
        }
        catch (IOException ex) when (IsLockedByOtherProcess(ex))
        {
            // somebody else holds it
        }
        
        return opened;
    }
    
    private static bool IsLockedByOtherProcess(IOException ex)
    {
        bool locked;
        
        if (OperatingSystem.IsWindows())
        {
            // ERROR_SHARING_VIOLATION, ERROR_LOCK_VIOLATION
            var code = ex.HResult & 0xFFFF;
            locked = code == 32 || code == 33;
        }
        else
        {
            // EWOULDBLOCK, what the advisory lock gives on Linux
            locked = ex.HResult == 11;
        }
        
        return locked;
    }
}
