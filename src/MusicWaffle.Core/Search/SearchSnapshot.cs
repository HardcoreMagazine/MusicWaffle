using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// A copy of the library taken for searching: rows are read from the database once (each target on its first
/// search), then every search runs in memory. Changes made after that are not seen.
/// </summary>
public class SearchSnapshot
{
    private readonly Lazy<List<LibraryTrack>> _tracks = new(LoadTracks);
    private readonly Lazy<List<RadioStation>> _stations = new(() => RadioStationManager.Instance.GetAll());
    private readonly Lazy<List<Playlist>> _playlists;
    
    public SearchSnapshot(string playlistsDirectory)
    {
        _playlists = new Lazy<List<Playlist>>(() => PlaylistManager.GetAll(playlistsDirectory));
    }
    
    /// <summary>
    /// The rows of the target are already read (the next search of it does not wait for the database)
    /// </summary>
    public bool IsLoaded(SearchTarget target)
    {
        return target switch
        {
            SearchTarget.Track => _tracks.IsValueCreated,
            SearchTarget.Station => _stations.IsValueCreated,
            _ => _playlists.IsValueCreated
        };
    }
    
    /// <summary>
    /// Reads the rows of the target now. Blocks until done
    /// </summary>
    public void Load(SearchTarget target)
    {
        _ = target switch
        {
            SearchTarget.Track => _tracks.Value.Count,
            SearchTarget.Station => _stations.Value.Count,
            _ => _playlists.Value.Count
        };
    }
    
    /// <summary>
    /// Runs the typed text. The type typed in the text (type:station) wins over the default one.
    /// Mistakes in the text come back in the result, they are never thrown. Throws only when the rows cannot be read
    /// or the token is canceled
    /// </summary>
    public SearchResult Search(string? text, SearchTarget defaultTarget, SearchOptions options, CancellationToken token)
    {
        var parsed = SearchParser.Parse(text, options);
        var target = parsed.Target ?? defaultTarget;
        
        return target switch
        {
            SearchTarget.Track => Run(parsed, SearchSchemas.Tracks, () => _tracks.Value, options, token),
            SearchTarget.Station => Run(parsed, SearchSchemas.Stations, () => _stations.Value, options, token),
            _ => Run(parsed, SearchSchemas.Playlists, () => _playlists.Value, options, token)
        };
    }
    
    /// <summary>
    /// The rows are search copies, not the library: their lyrics are replaced by the search form (words only).
    /// Do not write these rows back to the database
    /// </summary>
    private static List<LibraryTrack> LoadTracks()
    {
        var rows = LibraryManager.Instance.GetAll();
        Parallel.ForEach(rows, row => row.Lyrics = SearchLyrics.ToSearchText(row.Lyrics));
        return rows;
    }
    
    private static SearchResult Run<T>(ParsedSearch parsed, SearchSchema<T> schema, 
        Func<List<T>> getRows, SearchOptions options, CancellationToken token) where T : IMediaItem
    {
        var query = SearchCompiler<T>.Compile(parsed, schema, options);
        if (!query.IsValid)
        {
            return new SearchResult(schema.Target, query.Errors, [], false);
        }
        
        if (query.IsEmpty)
        {
            return new SearchResult(schema.Target, [], [], true);
        }
        
        var items = getRows()
            .AsParallel()
            .AsOrdered()
            .WithCancellation(token)
            .Where(query.Matches)
            .Select(x => (IMediaItem)x)
            .ToList();
        
        return new SearchResult(schema.Target, [], items, false);
    }
}
