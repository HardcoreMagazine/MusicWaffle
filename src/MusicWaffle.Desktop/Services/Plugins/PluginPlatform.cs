using System;
using System.Runtime.InteropServices;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Platform names as plugin.json and "runtimes/[RID]/native" spell them
/// </summary>
internal static class PluginPlatform
{
    /// <summary>
    /// "linux" or "win"
    /// </summary>
    public static string OS { get; } = OperatingSystem.IsLinux() ? "linux" : "win";
    
    /// <summary>
    /// Runtime identifier: "linux-x64", "win-x64", "linux-arm64"...
    /// </summary>
    public static string RID { get; } = $"{OS}-{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}";
}
