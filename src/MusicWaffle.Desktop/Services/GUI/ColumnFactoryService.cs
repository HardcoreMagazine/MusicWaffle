using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.Services.GUI;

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
        // nameof(Track.Data.Lyrics), // keep commented: causes column duplication; binds to "HasLyrics"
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
        nameof(Track.Data.AddedAt),
    ];
    
    /// <summary>
    /// Every column a RadioStation row can show (ID is internal use only)
    /// </summary>
    private static readonly string[] RadioColumnKeys =
    [
        nameof(RadioStation.Location),
        nameof(RadioStation.Title),
        nameof(RadioStation.SubTitle), // genre: the header is switched in ColumnItem
    ];
    
    private static readonly string[] PlaylistColumnKeys =
    [
        nameof(Playlist.Title),
        nameof(Playlist.ItemCount),
        nameof(Playlist.Duration),
        nameof(Playlist.DateModified),
        nameof(Playlist.Location),
    ];
    
    public static ColumnGroup CreateColumnGroup(NavigationTarget target, params string[] displayed)
    {
        return CreateColumnGroup(target, ListSortDirection.Ascending, displayed);
    }
    
    /// <param name="sortDirection">Order of the first column until the user picks another sort</param>
    public static ColumnGroup CreateColumnGroup(NavigationTarget target, ListSortDirection sortDirection, params string[] displayed)
    {
        return new ColumnGroup(target, sortDirection: sortDirection)
        {
            Displayed = Create(target, displayed),
            Available = Create(target, GetKeys(target).Except(displayed).ToArray()),
        };
    }
    
    private static string[] GetKeys(NavigationTarget target)
    {
        return target switch
        {
            NavigationTarget.OnlineRadio => RadioColumnKeys,
            NavigationTarget.PlaylistExplorer => PlaylistColumnKeys,
            _ => TrackColumnKeys
        };
    }
    
    private static List<ColumnItem> Create(NavigationTarget target, params string[] keys)
    {
        return keys.Select(x => new ColumnItem(target, x)).ToList();
    }
}