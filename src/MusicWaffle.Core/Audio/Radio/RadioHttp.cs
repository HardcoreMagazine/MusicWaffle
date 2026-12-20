using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using MusicWaffle.Core.Audio.Models.Streams;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// A small HTTP client for radio streams. HttpClient cannot be used here, because Shoutcast servers answer "ICY 200 OK" instead of "HTTP/1.x 200 OK".
/// The proxy settings of the system are not used
/// </summary>
internal static class RadioHttp
{
    private const int MaxRedirects = 5;
    private const int MaxHeaderBytes = 16384;
    private const int BufferSize = 8192;
    private const int TimeoutMs = 15000;
    
    /// <summary>
    /// Connects, reads the headers and follows redirects. Blocking: call it from a background thread. Cancelling the token cuts the connection.
    /// Throws when the server cannot be reached or does not answer with a 2xx status
    /// </summary>
    public static RadioResponse Open(string url, CancellationToken token)
    {
        var address = new Uri(url);
        for (var redirects = 0; redirects <= MaxRedirects; redirects++)
        {
            if (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)
            {
                throw new NotSupportedException($"'{address.Scheme}' links are not supported");
            }
            
            var response = Request(address, token);
            if (response.Status is >= 300 and < 400 && response.Headers.TryGetValue("location", out var location))
            {
                address = new Uri(address, location);
                response.Dispose();
            }
            else
            {
                if (response.Status is < 200 or >= 300)
                {
                    var status = response.Status;
                    response.Dispose();
                    throw new IOException($"The server answered with the status {status}");
                }
                
                return response;
            }
        }
        
        throw new IOException("Too many redirects");
    }
    
    private static RadioResponse Request(Uri address, CancellationToken token)
    {
        var client = new TcpClient { NoDelay = true, ReceiveTimeout = TimeoutMs, SendTimeout = TimeoutMs };
        try
        {
            // cancelling closes the connection: that also ends a read that waits for the server
            using (token.Register(client.Dispose))
            {
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(TimeoutMs);
                    client.ConnectAsync(address.DnsSafeHost, address.Port, timeout.Token).AsTask().GetAwaiter().GetResult();
                }
                
                Stream stream = client.GetStream();
                if (address.Scheme == Uri.UriSchemeHttps)
                {
                    var secure = new SslStream(stream);
                    secure.AuthenticateAsClient(address.DnsSafeHost);
                    stream = secure;
                }
                
                // the headers are read byte by byte; the buffer keeps that from costing a system call per byte
                var body = new BufferedStream(stream, BufferSize);
                
                // HTTP/1.0: the server must not answer in chunks. Icy-MetaData: asks for the titles of the songs
                var request = $"GET {address.PathAndQuery} HTTP/1.0\r\nHost: {address.Authority}\r\nUser-Agent: MusicWaffle\r\nIcy-MetaData: 1\r\nAccept: */*\r\nConnection: close\r\n\r\n";
                body.Write(Encoding.ASCII.GetBytes(request));
                body.Flush();
                
                var status = ReadHead(body, out var headers);
                return new RadioResponse(status, address, headers, body, client);
            }
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }
    
    // gives the status of the answer, and the headers that follow it
    private static int ReadHead(Stream stream, out Dictionary<string, string> headers)
    {
        var total = 0;
        var statusLine = ReadLine(stream, ref total);
        var parts = statusLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !int.TryParse(parts[1], out var status))
        {
            throw new IOException($"Not a radio server, it answered '{statusLine}'");
        }
        
        headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var line = ReadLine(stream, ref total);
        while (line.Length > 0)
        {
            var colon = line.IndexOf(':');
            if (colon > 0)
            {
                headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
            line = ReadLine(stream, ref total);
        }
        
        return status;
    }
    
    private static string ReadLine(Stream stream, ref int total)
    {
        var line = new StringBuilder();
        var value = stream.ReadByte();
        while (value != -1 && value != '\n')
        {
            if (++total > MaxHeaderBytes)
            {
                throw new IOException("The headers of the server are too long");
            }
            
            if (value != '\r')
            {
                line.Append((char)value);
            }
            value = stream.ReadByte();
        }
        
        if (value == -1)
        {
            throw new IOException("The server closed the connection");
        }
        
        return line.ToString();
    }
}