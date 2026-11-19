using MusicWaffle.Plugins.Models;

namespace MusicWaffle.Plugins.Services;

/// <summary>
/// Web requests of the host: shared connections, a User-Agent that names the application and the plugin,
/// a pause of one second between the requests to one server (all plugins together), 15 seconds for a request, 5 MB for an answer.
/// Permission: network
/// </summary>
public interface IPluginHTTP
{
    /// <summary>
    /// GET. Redirects are followed. Throws when there is no answer at all (no network, timeout, too big): a 404 is returned
    /// </summary>
    /// <param name="headers">Added to the request; "User-Agent" replaces the default one</param>
    public Task<HTTPResponse> GetAsync(string url, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Any request, same rules as "GetAsync"
    /// </summary>
    public Task<HTTPResponse> SendAsync(HTTPRequest request, CancellationToken cancellationToken = default);
}
