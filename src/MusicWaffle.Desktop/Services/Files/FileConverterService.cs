using System.Collections.Generic;
using System.IO;
using System.Linq;
using MusicWaffle.Core.Audio.Converters;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Services.Files;

internal static class FileConverterService
{
    public static readonly IReadOnlyList<ConverterPreset> Presets =
    [
        new("FLAC (lossless)", FileFormat.FLAC, ".flac", null),
        new("AIFF (16-bit PCM)", FileFormat.AIFF, ".aiff", null),
        new("WAV (16-bit PCM)", FileFormat.WAV, ".wav", null),
        new("MP3 320 kbps", FileFormat.MP3, ".mp3", "-b 320"),
        new("MP3 256 kbps", FileFormat.MP3, ".mp3", "-b 256"),
        new("MP3 192 kbps", FileFormat.MP3, ".mp3", "-b 192"),
        new("MP3 128 kbps", FileFormat.MP3, ".mp3", "-b 128"),
        new("OGG Vorbis ~256 kbps", FileFormat.OGG, ".ogg", "-q 8"),
        new("OGG Vorbis ~192 kbps", FileFormat.OGG, ".ogg", "-q 6"),
        new("OGG Vorbis ~128 kbps", FileFormat.OGG, ".ogg", "-q 4"),
        new("Opus 192 kbps", FileFormat.OPUS, ".opus", "--bitrate 192"),
        new("Opus 128 kbps", FileFormat.OPUS, ".opus", "--bitrate 128"),
        new("Opus 96 kbps", FileFormat.OPUS, ".opus", "--bitrate 96"),
    ];
    
    public static bool IsValidDirectory(string? path)
    {
        return !string.IsNullOrWhiteSpace(path) 
               && Path.IsPathFullyQualified(path) 
               && Directory.Exists(path);
    }
    
    /// <summary>
    /// Never overwrites: "name.mp3" -> "name (1).mp3" -> "name (2).mp3" ...
    /// </summary>
    public static string GetFreePath(string directory, string name, string extension)
    {
        var path = Path.Combine(directory, name + extension);
        var counter = 1;
        while (File.Exists(path))
        {
            path = Path.Combine(directory, $"{name} ({counter++}){extension}");
        }
        return path;
    }
    
    /// <summary>
    /// Blocking, call from a background thread. Throws when the conversion failed.
    /// Start/End: the part of the source to keep in seconds, the whole file by default
    /// </summary>
    public static void Convert(string source, string target, ConverterPreset preset, double start = 0d, double? end = null)
    {
        try
        {
            BassConverter.Convert(source, target, preset.Format, preset.Options, start, end);
            
            // the encoder writes audio only: tags, cover and lyrics follow the source
            var destination = new ATL.Track(target);
            new ATL.Track(source).CopyMetadataTo(destination);
            if (!destination.Save())
            {
                throw new IOException("Failed to write meta-tags into file");
            }
        }
        catch
        {
            if (File.Exists(target))
            {
                // remove half-written file when exists
                File.Delete(target);
            }
            throw;
        }
    }
    
    /// <summary>
    /// The preset that keeps the format of the file, lossy formats get the closest bitrate
    /// </summary>
    public static ConverterPreset GetSourcePreset(string source)
    {
        var bitrate = new ATL.Track(source).Bitrate;
        if (bitrate <= 0)
        {
            bitrate = 320;
        }
        
        return Path.GetExtension(source).ToLowerInvariant() switch
        {
            ".mp3" => Find(FileFormat.MP3, bitrate >= 288 ? "-b 320" : bitrate >= 224 ? "-b 256" : bitrate >= 160 ? "-b 192" : "-b 128"),
            ".ogg" => Find(FileFormat.OGG, bitrate >= 224 ? "-q 8" : bitrate >= 160 ? "-q 6" : "-q 4"),
            ".opus" => Find(FileFormat.OPUS, bitrate >= 160 ? "--bitrate 192" : bitrate >= 112 ? "--bitrate 128" : "--bitrate 96"),
            ".aiff" or ".aif" => Find(FileFormat.AIFF, null),
            ".wav" => Find(FileFormat.WAV, null),
            _ => Find(FileFormat.FLAC, null),
        };
    }
    
    private static ConverterPreset Find(FileFormat format, string? options)
    {
        return Presets.First(x => x.Format == format && x.Options == options);
    }
}