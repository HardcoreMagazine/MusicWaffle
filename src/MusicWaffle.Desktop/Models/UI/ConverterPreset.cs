using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.UI;

internal class ConverterPreset
{
    public string Name { get; set; }
    public FileFormat Format { get; set; }
    public string Extension { get; set; }
    /// <summary>
    /// Kilobits per second (MP3, Opus), null = encoder default
    /// </summary>
    public int? Bitrate { get; set; }
    /// <summary>
    /// Vorbis quality, on the scale of oggenc (-1 to 10), null = encoder default
    /// </summary>
    public float? Quality { get; set; }
    
    public ConverterPreset(string name, FileFormat format, string extension, int? bitrate = null, float? quality = null)
    {
        Name = name;
        Format = format;
        Extension = extension;
        Bitrate = bitrate;
        Quality = quality;
    }
}