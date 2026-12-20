using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Web requests made through the host: connections are shared, and the User-Agent names the application and the plugin.
/// Requests to one server are spaced one second apart (across all plugins), a request times out after 15 seconds, and an answer can be at most 5 MB.
/// Permission: network
/// </summary>
public interface IPluginHTTP
{
    /// <summary>
    /// GET. Redirects are followed. Throws when there is no answer at all (no network, timeout, too big); a 404 is returned, not thrown
    /// </summary>
    /// <param name="headers">Added to the request. A "User-Agent" header replaces the default one</param>
    public Task<HTTPResponse> GetAsync(string url, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Any request, same rules as "GetAsync"
    /// </summary>
    public Task<HTTPResponse> SendAsync(HTTPRequest request, CancellationToken cancellationToken = default);
}
