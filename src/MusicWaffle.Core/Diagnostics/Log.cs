using System.Runtime.InteropServices;

namespace MusicWaffle.Core.Diagnostics;

public static class Log
{
    private static readonly object SyncLock = new();

    private static readonly string LogsFolder = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "logs");

    private static string LogFileName = string.Empty;
    
    private static string AppVersion = string.Empty;
    
    public static void Init(string appVersion)
    {
        AppVersion = !string.IsNullOrWhiteSpace(appVersion) 
            ? appVersion 
            : "DEV_FAIL_INIT_BAD_VER_STRING";
        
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
        
        LogFileName = $"{DateTime.Now:yyyy-MM-dd}.log";
        
        Write(LogType.INFO, "Initialed");
    }
    
    //TODO if this logger version prove to be too restrictive on UI
    // - it needs to be refactored into background queue worker
    public static void Write(LogType type, string msg)
    {
        return; // TODO: critical: delete this line of code when done with SETTINGS
        
        if (string.IsNullOrEmpty(LogFileName))
        {
            Init("DEV_FAIL_INIT_METHOD_NOT_CALLED");
        }
        
        lock (SyncLock)
        {
            try
            {
                var logFile = Path.Combine(LogsFolder, LogFileName);
                var isNewFile = !File.Exists(logFile);
                
                using (var writer = File.AppendText(logFile))
                {
                    if (isNewFile)
                    {
                        WriteHeader(writer);
                    }
                    
                    writer.WriteLine($"[{DateTime.Now:O}][{type}] {msg}");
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
        writer.WriteLine($"[{DateTime.Now:O}][{LogType.INFO}] MusicWaffle {AppVersion}");
        writer.WriteLine($"[{DateTime.Now:O}][{LogType.INFO}] OS: {osDescription}");
        writer.WriteLine($"=========================================================================================");
    }
}