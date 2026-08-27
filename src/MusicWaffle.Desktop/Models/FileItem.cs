using System;

namespace MusicWaffle.Desktop.Models;

internal class FileItem
{
    public string Name { get; }
    public string SizeFormatted { get; }
    public string DateModifiedFormatted { get; }

    public FileItem(string name, long lengthInBytes, DateTime lastWriteTime)
    {
        Name = name;
        SizeFormatted = FormatFileSize(lengthInBytes);
        DateModifiedFormatted = lastWriteTime.ToString("dd/MM/yyyy HH:mm");
    }

    private static string FormatFileSize(long bytes)
    {
        string[] suffix = ["B", "KB", "MB", "GB", "TB"];
        int i;
        double doubleBytes = bytes;
        for (i = 0; i < suffix.Length && bytes >= 1024; i++, bytes /= 1024)
        {
            doubleBytes = bytes / 1024.0;
        }
        return $"{doubleBytes:0.##} {suffix[i]}";
    }
}