namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A web request. Only "http" and "https" addresses are accepted
/// </summary>
public sealed class HTTPRequest
{
    public required string URL { get; init; }
    public HTTPMethod Method { get; init; } = HTTPMethod.Get;
    
    /// <summary>
    /// Added to the request. A "User-Agent" header replaces the default one, which names the application and the plugin
    /// </summary>
    public IReadOnlyDictionary<string, string>? Headers { get; init; }
    
    /// <summary>
    /// Content of POST and PUT
    /// </summary>
    public byte[]? Body { get; init; }
    
    /// <summary>
    /// Media type of "Body", e.g. "application/json"
    /// </summary>
    public string? ContentType { get; init; }
}
