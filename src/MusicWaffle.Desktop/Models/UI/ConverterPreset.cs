using MusicWaffle.Core.Audio.Models;

namespace MusicWaffle.Desktop.Models.UI;

internal class ConverterPreset
{
    public string Name { get; set; }
    public FileFormat Format { get; set; }
    public string Extension { get; set; }
    /// <summary>
    /// Encoder options, null = defaults
    /// </summary>
    public string? Options { get; set; }
    
    public ConverterPreset(string name, FileFormat format, string extension, string? options)
    {
        Name = name;
        Format = format;
        Extension = extension;
        Options = options;
    }
}