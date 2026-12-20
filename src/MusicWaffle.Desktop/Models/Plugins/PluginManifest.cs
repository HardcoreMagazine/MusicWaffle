using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using MusicWaffle.Desktop.Services.Plugins;
using MusicWaffle.Plugins;

namespace MusicWaffle.Desktop.Models.Plugins;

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
    
    /// <summary>
    /// Version of the plugin API the plugin is built for
    /// </summary>
    public int APIVersion { get; init; }
    
    /// <summary>
    /// The oldest application the plugin works with, e.g. "0.77.1". Empty = any application of the API version
    /// </summary>
    public string MinAppVersion { get; init; } = string.Empty;
    
    /// <summary>
    /// File name of the main assembly (inside the plugin folder)
    /// </summary>
    public string Entry { get; init; } = string.Empty;
    public List<string> Platforms { get; init; } = [];
    
    /// <summary>
    /// What the plugin uses, see "PluginPermission"
    /// </summary>
    public List<string> Permissions { get; init; } = [];
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };
    
    [GeneratedRegex("^[a-z0-9]+([._-][a-z0-9]+)*$")]
    private static partial Regex IDPattern();
    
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
    /// Whether the plugin is built for the OS and the CPU the app runs on
    /// </summary>
    public bool SupportsCurrentPlatform()
    {
        return Platforms is not { Count: > 0 } 
               || Platforms.Any(x => string.Equals(x, PluginPlatform.RID, StringComparison.OrdinalIgnoreCase) 
                                     || string.Equals(x, PluginPlatform.OS, StringComparison.OrdinalIgnoreCase));
    }
    
    /// <summary>
    /// Null when the plugin does not name one
    /// </summary>
    public Version? GetMinAppVersion()
    {
        return string.IsNullOrWhiteSpace(MinAppVersion) 
            ? null 
            : System.Version.Parse(MinAppVersion);
    }
    
    /// <summary>
    /// The first permission this version of the application does not know (a plugin of a newer application), null when all are known
    /// </summary>
    public string? FindUnknownPermission()
    {
        return Permissions.FirstOrDefault(x => !PluginPermission.All.Contains(x));
    }
    
    public PluginInfo ToInfo()
    {
        return new PluginInfo(ID, Name, Version, Author, Description);
    }
    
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
        if (!string.IsNullOrWhiteSpace(MinAppVersion) && !System.Version.TryParse(MinAppVersion, out _))
        {
            throw new InvalidDataException("\"minAppVersion\" must look like \"0.77.1\"");
        }
        if (string.IsNullOrWhiteSpace(Entry) 
            || Path.GetFileName(Entry) != Entry 
            || !Entry.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("\"entry\" must be a file name of an assembly, e.g. \"MyPlugin.dll\"");
        }
        if (Permissions is null)
        {
            throw new InvalidDataException("\"permissions\" must be a list, e.g. [\"network\"]");
        }
        
        // the list is read as it is typed: "Network" is "network", a duplicate means nothing
        // (the property is "init": the list is changed, not replaced)
        var permissions = Permissions
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();
        Permissions.Clear();
        Permissions.AddRange(permissions);
    }
}
