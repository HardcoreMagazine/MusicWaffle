using System.Net.Sockets;

namespace MusicWaffle.Core.Audio.Models.Streams;

/// <summary>
/// The answer of a radio server: its headers, and the body that follows them (the sound)
/// </summary>
internal sealed class RadioResponse : IDisposable
{
    public int Status { get; }
    public Uri Address { get; }
    public IReadOnlyDictionary<string, string> Headers { get; }
    public Stream Body { get; }
    
    private readonly TcpClient _client;
    
    public RadioResponse(int status, Uri address, IReadOnlyDictionary<string, string> headers, Stream body, TcpClient client)
    {
        Status = status;
        Address = address;
        Headers = headers;
        Body = body;
        _client = client;
    }
    
    /// <summary>
    /// Closes the connection. A read that waits for the server ends with an error
    /// </summary>
    public void Dispose()
    {
        Body.Dispose();
        _client.Dispose();
    }
}