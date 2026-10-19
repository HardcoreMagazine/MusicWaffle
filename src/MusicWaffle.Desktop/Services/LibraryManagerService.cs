using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MusicWaffle.Core.Database;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;

namespace MusicWaffle.Desktop.Services;

internal static class LibraryManagerService
{
    private static readonly LibraryManager Db = LibraryManager.Instance;

    public static List<Track> Hydrate(List<Track> tracks)
    {
        var data = Db.GetByPaths(tracks.Select(t => t.FullPath));
        foreach (var track in tracks)
        {
            var libraryTrack = data.FirstOrDefault(t => t.FullPath == track.FullPath);
            if (libraryTrack != null)
            {
                track.IsFavorite = libraryTrack.IsFavorite;
                track.TrackRating = libraryTrack.TrackRating;
                track.AlbumRating = libraryTrack.AlbumRating;
                track.PlayCount = libraryTrack.PlayCount;
            }
        }
        return tracks;
    }
    
    public static void Merge(IEnumerable<Track> tracks)
    {
        var entities = tracks.Select(ToLibraryTrack).ToList();
        Db.Merge(entities);
    }
    
    public static void Merge(Track track)
    {
        Merge([track]);
    }
    
    public static void Delete(IEnumerable<string> fullPaths)
    {
        Db.Delete(fullPaths);
    }
    
    public static void IncrementPlayCount(Track track)
    {
        Db.IncrementPlayCount(track.FullPath);
    }
    
    public static void SetFavorite(Track track, bool value)
    {
        Db.SetFavorite(track.FullPath, value);
    }
    
    public static void SetTrackRating(Track track, int rating)
    {
        Db.SetTrackRating(track.FullPath, Math.Clamp(rating, 0, 5));
    }
    
    public static void SetAlbumRating(Track track, int rating)
    {
        Db.SetAlbumRating(track.AlbumArtist, track.Artist, track.Album, Math.Clamp(rating, 0, 5));
    }
    
    private static LibraryTrack ToLibraryTrack(Track track)
    {
        return new LibraryTrack
        {
            FullPath = track.FullPath,
            FileFingerprint = ComputeFingerprint(track.FullPath, track.Size, track.DateModified),
            
            Filename = track.Filename,
            Title = track.Title,
            Artist = track.Artist,
            Album = track.Album,
            AlbumArtist = track.AlbumArtist,
            Publisher = track.Publisher,
            Composer = track.Composer,
            Conductor = track.Conductor,
            Genre = track.Genre,
            Comment = track.Comment,
            Number = track.Number,
            NumberOfTotal = track.NumberOfTotal,
            Year = track.Year,
            Lyrics = FlattenLyrics(track.Lyrics),
            Codec = track.Codec,
            SampleRate = track.SampleRate,
            Bitrate = track.Bitrate,
            BitrateMode = track.BitrateMode,
            Encoder = track.Encoder,
            ChannelMode = track.ChannelMode,
            Duration = track.Duration,
            Size = track.Size,
            DateCreated = track.DateCreated,
            DateModified = track.DateModified,
        };
    }
    
    private static string ComputeFingerprint(string fullPath, long size, string lastModify)
    {
        var path = OperatingSystem.IsLinux() 
            ? fullPath 
            : fullPath.ToUpperInvariant();
        
        var bytes = Encoding.UTF8.GetBytes($"{path}|{size}|{lastModify}");
        return Convert.ToHexString(MD5.HashData(bytes));
    }
    
    private static string FlattenLyrics(TrackLyrics lyrics)
    {
        var sync = lyrics.GetRawText(true);
        if (!string.IsNullOrWhiteSpace(sync))
        {
            return sync;
        }
        // default / returns string.Empty on null
        return lyrics.GetRawText(false);
    }
}