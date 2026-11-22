namespace MusicWaffle.Desktop.Services.Formatting;

internal static class BytesConverterService
{
    private static readonly string[] ByteSuffix = ["B", "KB", "MB", "GB", "TB"];
    
    public static string BytesToNamedString(long bytes)
    {
        int i;
        double doubleBytes = bytes;
        for (i = 0; i < ByteSuffix.Length && bytes >= 1024; i++, bytes /= 1024)
        {
            doubleBytes = bytes / 1024.0;
        }

        return $"{doubleBytes:0.##} {ByteSuffix[i]}";
    }
}