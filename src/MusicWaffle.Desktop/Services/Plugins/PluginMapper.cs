using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ATL;
using MusicWaffle.Core.Audio.Models.Playback;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Plugins.Models;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.Services.Plugins;

/// <summary>
/// Application objects -> what a plugin may know about them (and back, for pictures)
/// </summary>
internal static class PluginMapper
{
    public static TrackInfo ToTrackInfo(LibraryTrack data)
    {
        return new TrackInfo
        {
            Location = data.Location,
            FileName = string.IsNullOrEmpty(data.Filename) ? Path.GetFileName(data.Location) : data.Filename,
            Title = data.Title,
            Artist = data.SubTitle,
            Album = data.Album,
            AlbumArtist = data.AlbumArtist,
            Publisher = data.Publisher,
            Composer = data.Composer,
            Conductor = data.Conductor,
            Genre = data.Genre,
            Comment = data.Comment,
            Number = data.Number,
            NumberOfTotal = data.NumberOfTotal,
            Year = data.Year,
            Duration = data.Duration,
            HasLyrics = !string.IsNullOrWhiteSpace(data.Lyrics),
            Codec = data.Codec,
            SampleRate = data.SampleRate,
            Bitrate = data.Bitrate,
            BitrateMode = data.BitrateMode,
            Encoder = data.Encoder,
            ChannelMode = data.ChannelMode,
            Size = data.Size,
            DateCreated = data.DateCreated,
            DateModified = data.DateModified,
            TrackRating = data.TrackRating,
            AlbumRating = data.AlbumRating,
            IsFavorite = data.IsFavorite,
            PlayCount = data.PlayCount,
            LastPlayedAt = data.LastPlayedAt,
            AddedAt = data.AddedAt
        };
    }
    
    /// <summary>
    /// Null when there is no track, or it has no library data
    /// </summary>
    public static TrackInfo? ToTrackInfo(Track? track)
    {
        return track?.Data != null 
            ? ToTrackInfo(track.Data) 
            : null;
    }
    
    /// <summary>
    /// Null when there is no item, or it is not one a plugin knows about
    /// </summary>
    public static MediaItemInfo? ToMediaItemInfo(IMediaItem? item)
    {
        return item switch
        {
            Track { Data: { } data } => ToMediaItemInfo(data),
            LibraryTrack data => new MediaItemInfo
            {
                Kind = MediaKind.Track, Location = data.Location, Title = data.Title, SubTitle = data.SubTitle, Duration = data.Duration
            },
            PlaylistEntry entry => new MediaItemInfo
            {
                Kind = MediaKind.Track, Location = entry.Location, Title = entry.Title, SubTitle = entry.SubTitle, Duration = entry.Duration
            },
            RadioStation station => new MediaItemInfo
            {
                Kind = MediaKind.RadioStation, Location = station.Location, Title = station.Title, SubTitle = station.SubTitle
            },
            Playlist playlist => new MediaItemInfo
            {
                Kind = MediaKind.Playlist, Location = playlist.Location, Title = playlist.Title, Duration = playlist.Duration
            },
            _ => null
        };
    }
    
    /// <summary>
    /// What a menu opened on one item tells the plugins ("MenuContext.Items" holds the item, "Tracks" its library data when it is a track)
    /// </summary>
    public static MenuContext ToMenuContext(MenuSlot slot, IMediaItem? item)
    {
        var info = ToMediaItemInfo(item);
        var track = item is Track trackItem 
            ? ToTrackInfo(trackItem) 
            : null;
        
        return new MenuContext
        {
            Slot = slot,
            Items = info != null ? [info] : [],
            Tracks = track != null ? [track] : []
        };
    }
    
    /// <summary>
    /// What a menu opened on several items tells the plugins ("MenuContext.Items" holds all of them, "Tracks" the library data
    /// of the tracks among them, in the same order)
    /// </summary>
    public static MenuContext ToMenuContext(MenuSlot slot, IReadOnlyList<IMediaItem> items)
    {
        return new MenuContext
        {
            Slot = slot,
            Items = items.Select(x => ToMediaItemInfo(x)).OfType<MediaItemInfo>().ToList(),
            Tracks = items.OfType<Track>().Select(x => ToTrackInfo(x)).OfType<TrackInfo>().ToList()
        };
    }
    
    public static RadioStationInfo ToRadioStationInfo(RadioStation station)
    {
        return new RadioStationInfo
        {
            ID = station.ID,
            Location = station.Location,
            Title = station.Title,
            Genre = station.SubTitle
        };
    }
    
    public static PlaylistInfo ToPlaylistInfo(Playlist playlist)
    {
        return new PlaylistInfo
        {
            Location = playlist.Location,
            Title = playlist.Title,
            Entries = playlist.Entries.Select(ToMediaItemInfo).OfType<MediaItemInfo>().ToList()
        };
    }
    
    /// <summary>
    /// Null for a type ATL could not classify
    /// </summary>
    public static PictureType? ToPictureType(PictureInfo.PIC_TYPE type)
    {
        return Enum.TryParse<PictureType>(type.ToString(), out var result) 
            ? result 
            : null;
    }
    
    /// <summary>
    /// The enums have the same names
    /// </summary>
    public static PictureInfo.PIC_TYPE ToATLPictureType(PictureType type)
    {
        return Enum.TryParse<PictureInfo.PIC_TYPE>(type.ToString(), out var result) 
            ? result 
            : PictureInfo.PIC_TYPE.Unsupported;
    }
    
    public static Dictionary<PictureInfo.PIC_TYPE, byte[]?>? ToATLPictureChanges(IReadOnlyDictionary<PictureType, byte[]?>? pictures)
    {
        if (pictures == null || pictures.Count == 0)
        {
            return null;
        }
        
        var result = new Dictionary<PictureInfo.PIC_TYPE, byte[]?>();
        foreach (var picture in pictures)
        {
            var atlType = ToATLPictureType(picture.Key);
            if (atlType != PictureInfo.PIC_TYPE.Unsupported)
            {
                result[atlType] = picture.Value;
            }
        }
        return result;
    }
}
