using System.Text.Json.Serialization;

namespace MusicWaffle.Desktop.Models.App;

/// <summary>
/// The part of GitHub's "latest release" answer that is used (the rest of the fields is ignored)
/// </summary>
internal sealed class GitHubRelease
{
    [JsonPropertyName("tag_name")]
    public string TagName { get; init; } = string.Empty;
}
