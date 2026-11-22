using System.Runtime.InteropServices;

namespace MusicWaffle.Core.Diagnostics;

public static class Log
{
    private static readonly object SyncLock = new();
    private static readonly string LogsFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Logs");
    
    private static string _logFileName = string.Empty;
    private static string _appVersion = string.Empty;
    
    public static void Init(string appVersion)
    {
        _appVersion = !string.IsNullOrWhiteSpace(appVersion) 
            ? appVersion 
            : "DEV_FAIL_INIT_BAD_VER_STRING";
        
        _logFileName = $"{DateTime.Now:yyyy-MM-dd}_{_appVersion}.log";
        
        try
        {
            // ensure the log folder exists
            Directory.CreateDirectory(LogsFolder);
            
            // delete logs older than 14 days
            var cutoffDate = DateTime.Now.AddDays(-14);
            foreach (var file in Directory.EnumerateFiles(LogsFolder, "*.log"))
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.LastWriteTime < cutoffDate)
                {
                    try
                    {
                        fileInfo.Delete();
                    }
                    catch
                    {
                        // ignored
                    }
                }
            }
        }
        catch
        {
            // ignored
        }
        
        // initialize / write OS name, version
        WriteInternal(LogType.INFO, string.Empty, true);
    }
    
    public static void Write(LogType type, string msg)
    {
        WriteInternal(type, msg);
    }
    
    //TODO: low: if this logger version prove to be too restrictive on UI
    // - it needs to be refactored into background queue worker
    private static void WriteInternal(LogType type, string msg, bool init = false)
    {
        if (string.IsNullOrEmpty(_logFileName))
        {
            Init("DEV_FAIL_INIT_METHOD_NOT_CALLED");
        }
        
        lock (SyncLock)
        {
            try
            {
                var logFile = Path.Combine(LogsFolder, _logFileName);
                var isNewFile = !File.Exists(logFile);
                
                using (var writer = File.AppendText(logFile))
                {
                    if (isNewFile)
                    {
                        WriteHeader(writer);
                    }
                    if (!init)
                    {
                        writer.WriteLine($"[{DateTime.Now:O}][{type}] {msg}");
                    }
                }
            }
            catch
            {
                // ignored
            }
        }
    }
    
    private static void WriteHeader(StreamWriter writer)
    {
        var osDescription = RuntimeInformation.OSDescription;
        
        writer.WriteLine($"=========================================================================================");
        writer.WriteLine($"[{DateTime.Now:O}][{LogType.INFO}] MusicWaffle {_appVersion}");
        writer.WriteLine($"[{DateTime.Now:O}][{LogType.INFO}] OS: {osDescription}");
        writer.WriteLine($"=========================================================================================");
    }
}