using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Content of plugin.json (the names are not case-sensitive in the file).
/// Platforms: runtime identifiers (linux-x64, win-x64) or only the OS (linux, win), empty = any
/// </summary>
internal sealed partial class PluginManifest
{
    public const string FileName = "plugin.json";
    
    public string ID { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int APIVersion { get; init; }
    
    /// <summary>
    /// File name of the main assembly (inside the plugin folder)
    /// </summary>
    public string Entry { get; init; } = string.Empty;
    public List<string> Platforms { get; init; } = [];
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
    
    /// <summary>
    /// Reads and validates plugin.json, throws InvalidDataException with the reason when it is not usable
    /// </summary>
    public static PluginManifest Read(string path)
    {
        PluginManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<PluginManifest>(File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Not a valid JSON: {ex.Message}", ex);
        }
        
        if (manifest == null)
        {
            throw new InvalidDataException("The file is empty");
        }
        
        manifest.Validate();
        return manifest;
    }
    
    /// <summary>
    /// Flag: the plugin is built for the OS and the CPU we run on
    /// </summary>
    public bool SupportsCurrentPlatform()
    {
        return Platforms is not { Count: > 0 }
               || Platforms.Any(x => string.Equals(x, PluginPlatform.RID, StringComparison.OrdinalIgnoreCase) 
                                     || string.Equals(x, PluginPlatform.OS, StringComparison.OrdinalIgnoreCase));
    }
    
    public PluginInfo ToInfo()
    {
        return new PluginInfo(ID, Name, Version, Author, Description);
    }
    
    [GeneratedRegex("^[a-z0-9]+([._-][a-z0-9]+)*$")]
    private static partial Regex IDPattern();
    
    private void Validate()
    {
        if (string.IsNullOrEmpty(ID) || ID.Length > 64 || !IDPattern().IsMatch(ID))
        {
            throw new InvalidDataException("\"id\" must be 1-64 characters: lowercase letters, digits, '.', '-', '_' (not first, not last)");
        }
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new InvalidDataException("\"name\" is missing");
        }
        if (string.IsNullOrWhiteSpace(Version))
        {
            throw new InvalidDataException("\"version\" is missing");
        }
        if (APIVersion < 1)
        {
            throw new InvalidDataException("\"apiVersion\" is missing");
        }
        if (string.IsNullOrWhiteSpace(Entry) 
            || Path.GetFileName(Entry) != Entry 
            || !Entry.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("\"entry\" must be a file name of an assembly, e.g. \"MyPlugin.dll\"");
        }
    }
}
