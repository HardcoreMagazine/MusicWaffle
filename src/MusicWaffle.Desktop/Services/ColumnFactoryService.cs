using System.Collections.Generic;
using System.Linq;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Services;

internal static class ColumnFactoryService
{
    /// <summary>
    /// Every column a Track row can show
    /// </summary>
    private static readonly string[] TrackColumnKeys =
    [
        nameof(Track.Data.Filename),
        nameof(Track.Data.Title),
        nameof(Track.Data.SubTitle),
        nameof(Track.Data.Album),
        nameof(Track.Data.PlayCount),
        nameof(Track.Lyrics.HasLyrics),
        nameof(Track.Data.Duration),
        nameof(Track.Data.DateModified),
        nameof(Track.Data.Location),
        nameof(Track.Data.AlbumArtist),
        nameof(Track.Data.Publisher),
        nameof(Track.Data.Composer),
        nameof(Track.Data.Conductor),
        nameof(Track.Data.Genre),
        nameof(Track.Data.Comment),
        nameof(Track.Data.Number),
        nameof(Track.Data.NumberOfTotal),
        nameof(Track.Data.Year),
        nameof(Track.Data.Lyrics),
        nameof(Track.Data.Codec),
        nameof(Track.Data.SampleRate),
        nameof(Track.Data.Bitrate),
        nameof(Track.Data.BitrateMode),
        nameof(Track.Data.Encoder),
        nameof(Track.Data.ChannelMode),
        nameof(Track.Data.Size),
        nameof(Track.Data.DateCreated),
        nameof(Track.Data.TrackRating),
        nameof(Track.Data.AlbumRating),
        nameof(Track.Data.IsFavorite),
        nameof(Track.Data.LastPlayedAt),
        nameof(Track.Data.AddedAt)
    ];
    
    public static ColumnGroup CreateTrackGroup(NavigationTarget target, params string[] displayed)
    {
        return new ColumnGroup(target)
        {
            //TODO adding another tab group will require partial refactor 
            Displayed = Create(target, displayed),
            Available = Create(target, TrackColumnKeys.Except(displayed).ToArray()),
        };
    }
    
    private static List<ColumnItem> Create(NavigationTarget target, params string[] keys)
    {
        return keys.Select(x => new ColumnItem(target, x)).ToList();
    }
}