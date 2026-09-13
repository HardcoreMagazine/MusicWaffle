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
    }
    
    public static void Write(LogType type, string msg)
    {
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

                if (isNewFile)
                {
                    File.Create(logFile);
                }
                
                using (var writer = File.AppendText(logFile))
                {
                    if (isNewFile)
                    {
                        WriteHeader(writer);
                    }
                    
                    writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd hh:mm:ss}][{type}] {msg}");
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
        
        writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd hh:mm:ss}][{LogType.INFO}] MusicWaffle - v{AppVersion}");
        writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd hh:mm:ss}][{LogType.INFO}] OS: {osDescription}");
        writer.WriteLine($"===============================================================");
    }
}