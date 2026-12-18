using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MusicWaffle.Desktop.Models.Plugins;
using MusicWaffle.Plugins;
using MusicWaffle.Plugins.Models;
using MusicWaffle.Plugins.Services;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Web requests for plugins: one set of connections for all of them, a User-Agent that names the application, the plugin and
/// the project page, a pause between requests to one server (all plugins together), a time limit and a size limit
/// </summary>
internal sealed class PluginHTTPService : IPluginHTTP
{
    private const string AppName = "MusicWaffle";
    private const int MaxBytes = 5 * 1024 * 1024;
    
    // services such as MusicBrainz want a way to reach the authors of a program in its User-Agent
    private const string ProjectUrl = "https://github.com/HardcoreMagazine/MusicWaffle";
    
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    
    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = true,
        UseCookies = false,
        MaxAutomaticRedirections = 5,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(10)
    })
    {
        Timeout = System.Threading.Timeout.InfiniteTimeSpan // the time limit is per request, see "SendAsync"
    };
    
    // server -> when the next request to it may start
    private static readonly ConcurrentDictionary<string, HostGate> Gates = new(StringComparer.OrdinalIgnoreCase);
    
    private readonly string _userAgent;
    private readonly PluginPermissions _permissions;
    
    static PluginHTTPService()
    {
        // pages in "windows-1251", "shift_jis"...: "HTTPResponse.Body" decodes them by the charset the server names
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }
    
    public PluginHTTPService(PluginManifest manifest, PluginPermissions permissions)
    {
        _permissions = permissions;
        _userAgent = $"{AppName}/{PluginManager.AppVersion.ToString(3)} ( {ProjectUrl}; plugin {manifest.ID}/{manifest.Version} )";
    }
    
    public Task<HTTPResponse> GetAsync(string url, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default)
    {
        return SendAsync(new HTTPRequest { URL = url, Headers = headers }, cancellationToken);
    }
    
    public async Task<HTTPResponse> SendAsync(HTTPRequest request, CancellationToken cancellationToken = default)
    {
        _permissions.Require(PluginPermission.Network);
        ArgumentNullException.ThrowIfNull(request);
        
        if (!Uri.TryCreate(request.URL, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            throw new ArgumentException($"Not a web address: '{request.URL}'", nameof(request));
        }
        
        await WaitForTurnAsync(uri.Authority, cancellationToken).ConfigureAwait(false);
        
        // the limit covers the request itself, not the wait for the turn
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Timeout);
        try
        {
            using var message = new HttpRequestMessage(ToHttpMethod(request.Method), uri);
            message.Headers.TryAddWithoutValidation("User-Agent", _userAgent);
            if (request.Method is HTTPMethod.Post or HTTPMethod.Put && request.Body != null)
            {
                message.Content = new ByteArrayContent(request.Body);
                if (!string.IsNullOrWhiteSpace(request.ContentType))
                {
                    message.Content.Headers.TryAddWithoutValidation("Content-Type", request.ContentType);
                }
            }
            if (request.Headers != null)
            {
                foreach (var header in request.Headers)
                {
                    message.Headers.Remove(header.Key); // "User-Agent" replaces the default one
                    if (!message.Headers.TryAddWithoutValidation(header.Key, header.Value))
                    {
                        message.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value); // a header of the content, e.g. "Content-Language"
                    }
                }
            }

            using (var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false))
            {
                var data = await ReadBodyAsync(response, limit.Token).ConfigureAwait(false);
                
                return new HTTPResponse
                {
                    StatusCode = (int)response.StatusCode,
                    URL = response.RequestMessage?.RequestUri?.AbsoluteUri ?? request.URL,
                    Data = data,
                    ContentType = response.Content.Headers.ContentType?.MediaType ?? string.Empty,
                    Charset = response.Content.Headers.ContentType?.CharSet?.Trim('"', ' ') ?? string.Empty,
                    Headers = response.Headers.Concat(response.Content.Headers)
                        .GroupBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(x => x.Key, x 
                            => string.Join(", ", x.SelectMany(y => y.Value)), StringComparer.OrdinalIgnoreCase)
                };
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException($"No answer in {Timeout.TotalSeconds:0} seconds");
        }
    }
    
    private static HttpMethod ToHttpMethod(HTTPMethod method) => method switch
    {
        HTTPMethod.Post => HttpMethod.Post,
        HTTPMethod.Put => HttpMethod.Put,
        HTTPMethod.Delete => HttpMethod.Delete,
        HTTPMethod.Head => HttpMethod.Head,
        _ => HttpMethod.Get
    };
    
    private static async Task WaitForTurnAsync(string host, CancellationToken cancellationToken)
    {
        var gate = Gates.GetOrAdd(host, _ => new HostGate());
        await gate.Lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var wait = gate.NextStart - Environment.TickCount64;
            if (wait > 0)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken).ConfigureAwait(false);
            }
            gate.NextStart = Environment.TickCount64 + (long)Interval.TotalMilliseconds;
        }
        finally
        {
            gate.Lock.Release();
        }
    }
    
    private static async Task<byte[]> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength > MaxBytes)
        {
            throw new HttpRequestException($"The answer is too big: {response.Content.Headers.ContentLength} bytes");
        }
        
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
            {
                throw new HttpRequestException($"The answer is too big: more than {MaxBytes} bytes");
            }
            buffer.Write(chunk, 0, read);
        }
        
        return buffer.ToArray();
    }
}
