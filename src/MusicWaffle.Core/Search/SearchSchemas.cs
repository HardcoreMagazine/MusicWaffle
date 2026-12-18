using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Search.Models;

namespace MusicWaffle.Core.Search;

/// <summary>
/// The searchable fields of tracks, stations and playlists
/// </summary>
public static class SearchSchemas
{
    public static SearchSchema<LibraryTrack> Tracks { get; }
    
    public static SearchSchema<RadioStation> Stations { get; }
    
    public static SearchSchema<Playlist> Playlists { get; }
    
    /// <summary>
    /// English names of all fields -> kind. The same name always has the same kind in every target
    /// </summary>
    private static readonly Dictionary<string, SearchFieldKind> Kinds = new(StringComparer.OrdinalIgnoreCase);
    
    static SearchSchemas()
    {
        Tracks = new SearchSchema<LibraryTrack>
        (
            SearchTarget.Track,
            [
                SearchField<LibraryTrack>.Text("title", x => x.Title),
                SearchField<LibraryTrack>.Text("artist", x => x.SubTitle),
                SearchField<LibraryTrack>.Text("albumartist", x => x.AlbumArtist),
                SearchField<LibraryTrack>.Text("album", x => x.Album),
                SearchField<LibraryTrack>.Text("composer", x => x.Composer),
                SearchField<LibraryTrack>.Text("conductor", x => x.Conductor),
                SearchField<LibraryTrack>.Text("publisher", x => x.Publisher),
                SearchField<LibraryTrack>.Text("genre", x => x.Genre),
                SearchField<LibraryTrack>.Text("comment", x => x.Comment),
                SearchField<LibraryTrack>.Text("lyrics", x => x.Lyrics).WithValueConverter(SearchLyrics.ToSearchText),
                SearchField<LibraryTrack>.Text("filename", x => x.Filename),
                SearchField<LibraryTrack>.Text("path", x => x.Location),
                SearchField<LibraryTrack>.Text("codec", x => x.Codec),
                SearchField<LibraryTrack>.Whole("year", x => SearchValueParser.ReadYear(x.Year), "2000"),
                SearchField<LibraryTrack>.Whole("number", x => SearchValueParser.ReadWhole(x.Number), "3"),
                SearchField<LibraryTrack>.Whole("bitrate", x => SearchValueParser.ReadWhole(x.Bitrate), "320", unit: "kbps"),
                SearchField<LibraryTrack>.Frequency("samplerate", x => SearchValueParser.ReadDecimal(x.SampleRate)),
                SearchField<LibraryTrack>.Whole("playcount", x => x.PlayCount, "10"),
                SearchField<LibraryTrack>.Whole("rating", x => x.TrackRating, "4", min: 0, max: 5),
                SearchField<LibraryTrack>.Whole("albumrating", x => x.AlbumRating, "4", min: 0, max: 5),
                SearchField<LibraryTrack>.Duration("duration", x => x.Duration),
                SearchField<LibraryTrack>.Size("size", x => x.Size),
                SearchField<LibraryTrack>.Date("added", x => x.AddedAt),
                SearchField<LibraryTrack>.Date("modified", x => x.DateModified),
                SearchField<LibraryTrack>.Date("created", x => x.DateCreated),
                SearchField<LibraryTrack>.Date("lastplayed", x => x.LastPlayedAt),
                SearchField<LibraryTrack>.YesNo("favorite", x => x.IsFavorite),
                SearchField<LibraryTrack>.Flag("is", new Dictionary<string, Func<LibraryTrack, bool>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["favorite"] = x => x.IsFavorite
                }),
                SearchField<LibraryTrack>.Flag("has", new Dictionary<string, Func<LibraryTrack, bool>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["lyrics"] = x => !string.IsNullOrWhiteSpace(x.Lyrics)
                })
            ],
            [
                x => x.Title,
                x => x.SubTitle,
                x => x.AlbumArtist,
                x => x.Album,
                x => x.Genre,
                x => Path.GetFileNameWithoutExtension(x.Filename) // the extension is not searched by plain words
            ],
            x => SearchValueParser.ReadYear(x.Year)
        );
        
        Stations = new SearchSchema<RadioStation>
        (
            SearchTarget.Station,
            [
                SearchField<RadioStation>.Text("title", x => x.Title, "name"),
                SearchField<RadioStation>.Text("genre", x => x.SubTitle),
                SearchField<RadioStation>.Text("path", x => x.Location, "url")
            ],
            [
                x => x.Title,
                x => x.SubTitle,
                x => x.Location
            ]
        );
        
        Playlists = new SearchSchema<Playlist>
        (
            SearchTarget.Playlist,
            [
                SearchField<Playlist>.Text("title", x => x.Title),
                SearchField<Playlist>.Whole("items", x => x.ItemCount, "10"),
                SearchField<Playlist>.Duration("duration", x => x.Duration),
                SearchField<Playlist>.Date("modified", x => x.DateModified)
            ],
            [
                x => x.Title
            ]
        );
        
        Register(Tracks.Fields);
        Register(Stations.Fields);
        Register(Playlists.Fields);
    }
    
    /// <summary>
    /// type:track / song, station / radio, playlist
    /// </summary>
    public static bool TryParseTarget(string text, out SearchTarget target)
    {
        var parsed = text.Trim().ToLowerInvariant() switch
        {
            "track" or "song" => SearchTarget.Track,
            "station" or "radio" => SearchTarget.Station,
            "playlist" => SearchTarget.Playlist,
            _ => (SearchTarget?)null
        };
        
        target = parsed ?? default;
        return parsed.HasValue;
    }
    
    /// <summary>
    /// Kind of a field by name in any target. False for a name no target has
    /// </summary>
    public static bool TryGetKind(string name, SearchOptions options, out SearchFieldKind kind)
    {
        var english = options.FieldAliases.TryGetValue(name, out var mapped) ? mapped : name;
        return Kinds.TryGetValue(english, out kind);
    }
    
    private static void Register<T>(IReadOnlyList<SearchField<T>> fields)
    {
        foreach (var field in fields)
        {
            Kinds[field.Name] = field.Kind;
            foreach (var alias in field.Aliases)
            {
                Kinds[alias] = field.Kind;
            }
        }
    }
}
