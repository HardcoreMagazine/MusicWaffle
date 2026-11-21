using System.Text;

namespace MusicWaffle.Plugins.Models;

/// <summary>
/// Answer of a web server. A status like 404 is an answer, not an error
/// </summary>
public sealed class HTTPResponse
{
    /// <summary>
    /// "Data" as text: in the encoding the server named, UTF-8 when there is none; a BOM is skipped
    /// </summary>
    public string Body => _body ??= Decode();
    public bool IsSuccess => StatusCode is >= 200 and < 300;
    
    /// <summary>
    /// HTTP status code
    /// </summary>
    public required int StatusCode { get; init; }
    
    /// <summary>
    /// Where the answer came from: the address that was requested or the one it was redirected to
    /// </summary>
    public required string URL { get; init; }
    
    /// <summary>
    /// Content as it came (after decompression)
    /// </summary>
    public required byte[] Data { get; init; }
    
    /// <summary>
    /// "Content-Type" of the answer without parameters ("text/html"), empty when the server did not tell
    /// </summary>
    public string ContentType { get; init; } = string.Empty;
    
    /// <summary>
    /// Encoding named by the server ("utf-8"), empty when it did not tell
    /// </summary>
    public string Charset { get; init; } = string.Empty;
    
    /// <summary>
    /// Headers of the answer (a header that came twice is joined with ", ")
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
                // a name this system does not know: UTF-8 is what the web uses
            }
        }
        return encoding.GetString(Data).TrimStart('\uFEFF');
    }
}
