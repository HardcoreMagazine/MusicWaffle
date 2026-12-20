using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Services.Files;

internal static class FileManagerService
{
    /// <summary>
    /// Opens the system file manager with the file selected. If the file is missing its folder is opened,
    /// and if the folder is missing too nothing happens
    /// </summary>
    public static async Task RevealAsync(string path)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (File.Exists(path))
            {
                if (OperatingSystem.IsWindows())
                {
                    var psi = new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"")
                    {
                        UseShellExecute = false
                    };
                    Process.Start(psi);
                }
                else
                {
                    // no file manager supports "select": open the folder without a selection
                    if (!await ShowItemsAsync(path) && directory != null)
                    {
                        OpenDirectory(directory);
                    }
                }
            }
            else
            {
                if (directory != null && Directory.Exists(directory))
                {
                    OpenDirectory(directory);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.ERROR, $"[FileManagerService] Failed to show '{path}': '{ex.Message}'");
        }
    }
    
    /// <summary>
    /// freedesktop.org "FileManager1" D-Bus interface (Nautilus, Dolphin, Nemo, Thunar, PCManFM-Qt, ...)
    /// </summary>
    private static async Task<bool> ShowItemsAsync(string path)
    {
        try
        {
            var psi = new ProcessStartInfo("dbus-send")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.ArgumentList.Add("--session");
            psi.ArgumentList.Add("--print-reply");
            psi.ArgumentList.Add("--reply-timeout=3000");
            psi.ArgumentList.Add("--dest=org.freedesktop.FileManager1");
            psi.ArgumentList.Add("/org/freedesktop/FileManager1");
            psi.ArgumentList.Add("org.freedesktop.FileManager1.ShowItems");
            // "dbus-send" splits array items on a comma
            psi.ArgumentList.Add($"array:string:{new Uri(path).AbsoluteUri.Replace(",", "%2C")}");
            psi.ArgumentList.Add("string:");
            using (var process = Process.Start(psi))
            {
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    return process.ExitCode == 0;
                }
                return false;
            }
        }
        catch (Win32Exception)
        {
            // dbus-send is not installed
            return false;
        }
    }
    
    private static void OpenDirectory(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            var psi = new ProcessStartInfo(directory)
            {
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        else
        {
            var psi = new ProcessStartInfo("xdg-open")
            {
                UseShellExecute = false
            };
            psi.ArgumentList.Add(directory);
            Process.Start(psi);
        }
    }
}