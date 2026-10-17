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

internal class LibraryManagerService
{
    private readonly LibraryManager _db = LibraryManager.Instance;
    
    public void Merge(IEnumerable<Track> tracks)
    {
        var entities = tracks.Select(ToLibraryTrack).ToList();
        _db.Merge(entities);
    }
    
    public void Merge(Track track)
    {
        Merge([track]);
    }
    
    public void Delete(IEnumerable<string> fullPaths)
    {
        _db.Delete(fullPaths);
    }
    
    // public void Hydrate(IReadOnlyCollection<Track> tracks)
    // {
    //     var rows = _db.GetByPaths(tracks.Select(t => t.FullPath));
    //     foreach (var track in tracks)
    //     {
    //         if (rows.TryGetValue(track.FullPath, out var row))
    //         {
    //             ApplyDbState(track, row);
    //         }
    //     }
    // }
    
    public void IncrementPlayCount(Track track)
    {
        _db.IncrementPlayCount(track.FullPath);
    }
    
    public void SetFavorite(Track track, bool value)
    {
        _db.SetFavorite(track.FullPath, value);
    }
    
    public void SetTrackRating(Track track, int rating)
    {
        _db.SetTrackRating(track.FullPath, Math.Clamp(rating, 0, 5));
    }
    
    public void SetAlbumRating(Track track, int rating)
    {
        _db.SetAlbumRating(track.AlbumArtist, track.Artist, track.Album, Math.Clamp(rating, 0, 5));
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
    
    private static void ApplyDbState(Track track, LibraryTrack row)
    {
        track.PlayCount = row.PlayCount;
        track.IsFavorite = row.IsFavorite;
        track.TrackRating = row.TrackRating;
        track.AlbumRating = row.AlbumRating;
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
        
        return lyrics.GetRawText(false);
    }
}