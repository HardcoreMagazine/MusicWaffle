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
        new("FLAC (lossless)", FileFormat.FLAC, ".flac"),
        new("AIFF (16-bit PCM)", FileFormat.AIFF, ".aiff"),
        new("WAV (16-bit PCM)", FileFormat.WAV, ".wav"),
        new("MP3 320 kbps", FileFormat.MP3, ".mp3", 320),
        new("MP3 256 kbps", FileFormat.MP3, ".mp3", 256),
        new("MP3 192 kbps", FileFormat.MP3, ".mp3", 192),
        new("MP3 128 kbps", FileFormat.MP3, ".mp3", 128),
        new("OGG Vorbis ~256 kbps", FileFormat.OGG, ".ogg", quality: 8f),
        new("OGG Vorbis ~192 kbps", FileFormat.OGG, ".ogg", quality: 6f),
        new("OGG Vorbis ~128 kbps", FileFormat.OGG, ".ogg", quality: 4f),
        new("Opus 192 kbps", FileFormat.OPUS, ".opus", 192),
        new("Opus 128 kbps", FileFormat.OPUS, ".opus", 128),
        new("Opus 96 kbps", FileFormat.OPUS, ".opus", 96),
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
    /// Blocking: call it from a background thread. Throws when the conversion fails.
    /// Start and End select the part of the source to keep, in seconds; the default is the whole file
    /// </summary>
    public static void Convert(string source, string target, ConverterPreset preset, double start = 0d, double? end = null)
    {
        try
        {
            SoundFlowConverter.Convert(source, target, preset.Format, preset.Bitrate, preset.Quality, start, end);
            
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
                // remove a half-written file if there is one
                File.Delete(target);
            }
            throw;
        }
    }
    
    /// <summary>
    /// The preset that keeps the format of the file, lossy formats get the closest bitrate.
    /// A format the app plays but has no preset for (M4A, AAC and the like) becomes FLAC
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
            ".mp3" => Find(FileFormat.MP3, bitrate >= 288 ? 320 : bitrate >= 224 ? 256 : bitrate >= 160 ? 192 : 128),
            ".ogg" => Find(FileFormat.OGG, quality: bitrate >= 224 ? 8f : bitrate >= 160 ? 6f : 4f),
            ".opus" => Find(FileFormat.OPUS, bitrate >= 160 ? 192 : bitrate >= 112 ? 128 : 96),
            ".aiff" or ".aif" => Find(FileFormat.AIFF),
            ".wav" => Find(FileFormat.WAV),
            _ => Find(FileFormat.FLAC),
        };
    }
    
    private static ConverterPreset Find(FileFormat format, int? bitrate = null, float? quality = null)
    {
        return Presets.First(x => x.Format == format && x.Bitrate == bitrate && x.Quality == quality);
    }
}