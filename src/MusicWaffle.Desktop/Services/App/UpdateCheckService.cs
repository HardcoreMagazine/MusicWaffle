using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.App;

namespace MusicWaffle.Desktop.Services.App;

/// <summary>
/// Asks GitHub whether a newer release of the app exists. Nothing is downloaded or installed:
/// the user is sent to the download page and runs the installer on their own
/// </summary>
internal static class UpdateCheckService
{
    /// <summary>
    /// Link to latest GitHub release
    /// </summary>
    public const string ReleasePageUrl = "https://github.com/HardcoreMagazine/MusicWaffle/releases/latest";
    
    // latest only, no 'pre-release' builds
    private const string LatestReleaseUrl = "https://api.github.com/repos/HardcoreMagazine/MusicWaffle/releases/latest";
    
    private const string ProjectUrl = "https://github.com/HardcoreMagazine/MusicWaffle";
    
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };
    
    /// <returns>
    /// True when the latest release is newer than this build.
    /// Any failure (no network, rate limit, unexpected answer) is "no": it is logged and not shown to the user
    /// </returns>
    public static async Task<bool> CheckForUpdatesAsync()
    {
        try
        {
            var current = typeof(Desktop.App).Assembly.GetName().Version!;
            
            using (var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUrl))
            {
                request.Headers.UserAgent.ParseAdd($"MusicWaffle/{current.ToString(3)} ( {ProjectUrl} )");
                request.Headers.Accept.ParseAdd("application/vnd.github+json");
                
                using (var response = await Client.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                    
                    await using (var stream = await response.Content.ReadAsStreamAsync())
                    {
                        var release = await JsonSerializer.DeserializeAsync<GitHubRelease>(stream);
                        return IsNewer(release?.TagName, current);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Write(LogType.INFO, $"[UpdateCheckService] Update check failed: '{ex.Message}'");
            return false;
        }
    }
    
    /// <summary>
    /// Release tags are "Major.Minor.Patch" (no prefix): a tag with a prefix ("v1.0.10") or any other text is not a version and not an update.
    /// Compared as numbers, so "1.0.9" is older than "1.0.10"
    /// </summary>
    private static bool IsNewer(string? releaseTag, Version current)
    {
        return Version.TryParse(releaseTag, out var release) 
               && Normalize(release) > Normalize(current);
    }
    
    // the assembly version has 4 parts (1.0.10.0), the tag has 3: only the first three count
    private static Version Normalize(Version version)
    {
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }
}
