using System.Text;

namespace MusicWaffle.Plugins.Models;

/// <summary>
/// The answer of a web server. A status such as 404 is still an answer, not an error
/// </summary>
public sealed class HTTPResponse
{
    /// <summary>
    /// "Data" decoded as text, using the encoding the server named, or UTF-8 if it named none. A BOM is skipped
    /// </summary>
    public string Body => _body ??= Decode();
    public bool IsSuccess => StatusCode is >= 200 and < 300;
    
    /// <summary>
    /// HTTP status code
    /// </summary>
    public required int StatusCode { get; init; }
    
    /// <summary>
    /// The address the answer came from: the requested one, or the one it was redirected to
    /// </summary>
    public required string URL { get; init; }
    
    /// <summary>
    /// The content as received, after decompression
    /// </summary>
    public required byte[] Data { get; init; }
    
    /// <summary>
    /// The "Content-Type" of the answer without its parameters ("text/html"). Empty if the server sent none
    /// </summary>
    public string ContentType { get; init; } = string.Empty;
    
    /// <summary>
    /// The encoding the server named ("utf-8"). Empty if it named none
    /// </summary>
    public string Charset { get; init; } = string.Empty;
    
    /// <summary>
    /// The headers of the answer. A header that was sent twice is joined with ", "
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
    
    private string? _body;
    
    private string Decode()
    {
        var encoding = Encoding.UTF8;
        if (!string.IsNullOrWhiteSpace(Charset))
        {
            try
            {
                encoding = Encoding.GetEncoding(Charset);
            }
            catch (ArgumentException)
            {
                // an encoding name this system does not know falls back to UTF-8, which is what the web uses
            }
        }
        return encoding.GetString(Data).TrimStart('\uFEFF');
    }
}
