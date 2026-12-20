using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Services.Library;

/// <summary>
/// Wrapper/API for DB exchanges
/// </summary>
internal static class TrackManagerService
{
    /// <summary>
    /// Pulls count * N items instead of count: not fool-proof, but a basic safety net
    /// </summary>
    private const int OverFetch = 2;
    private static readonly StringComparison SCM = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private static readonly LibraryManager Db = LibraryManager.Instance;
    
    public static List<Track> GetAll() => Open(Db.GetAll(), int.MaxValue);
    
    public static List<Track> GetFavorites() => Open(Db.GetFavorites(), int.MaxValue);
    
    public static List<Track> GetByLocations(FileInfo[] files)
    {
        // one lookup per file instead of a search through all rows
        var existing = new Dictionary<string, LibraryTrack>(StringComparer.FromComparison(SCM));
        foreach (var row in Db.GetByPaths(files.Select(f => f.FullName)))
        {
            existing.TryAdd(row.Location, row);
        }
        var result = new List<Track>();
        var toUpdate = new List<Track>();
        foreach (var fileInfo in files)
        {
            try
            {
                existing.TryGetValue(fileInfo.FullName, out var row);
                if (row != null && row.DateModified == fileInfo.LastWriteTime && row.Size == fileInfo.Length)
                {
                    // the row matches the file: no update needed
                    result.Add(new Track(row, fileInfo.FullName));
                }
                else
                {
                    // the row exists but the file was modified outside the app
                    var track = new Track(fileInfo);
                    track.Hydrate(row);
                    toUpdate.Add(track);
                    result.Add(track);
                }
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[TrackManagerService.GetByLocations] Skipping file '{fileInfo.FullName}': '{ex.Message}'");
            }
        }
        if (toUpdate.Count > 0)
        {
            Merge(toUpdate);
        }
        return result;
    }
    
    public static Track? GetByLocation(FileInfo file) => GetByLocations([file]).FirstOrDefault();
    
    /// <summary>
    /// The tracks of the files the library holds a row of (location -> track). A file that is not in the library, that is gone
    /// or can not be read is not in the result
    /// </summary>
    public static Dictionary<string, Track> GetKnown(IEnumerable<string> locations)
    {
        var result = new Dictionary<string, Track>(StringComparer.FromComparison(SCM));
        foreach (var row in Db.GetByPaths(locations))
        {
            if (!result.ContainsKey(row.Location))
            {
                var track = new Track(row, row.Location);
                if (!track.Inaccessible)
                {
                    result.Add(row.Location, track);
                }
            }
        }
        return result;
    }
    
    public static List<Track> GetRecentlyPlayed(int count = 100) => Open(Db.GetRecentlyPlayed(count), count * OverFetch);
    public static List<Track> GetRecentlyAdded(int count = 100) => Open(Db.GetRecentlyAdded(count), count * OverFetch);
    public static List<Track> GetRecentlyModified(int count = 100) => Open(Db.GetRecentlyModified(count), count * OverFetch);
    public static List<Track> GetMostPlayed(int count = 25) => Open(Db.GetMostPlayed(count), count * OverFetch);
    
    public static void Merge(IEnumerable<Track> tracks) => Db.Merge(tracks.Where(x=>x.Data != null).Select(t => t.Data!));
    public static void Merge(Track track)
    {
        if (track.Data != null)
        {
            Db.Merge(track.Data);
        }
    }
    
    public static void Delete(IEnumerable<string> locations) => Db.Delete(locations);
    
    public static void Delete(string location) => Db.Delete([location]);
    
    public static void IncrementPlayCount(Track track)
    {
        if (track.Data != null)
        {
            Db.IncrementPlayCount(track.Data.Location);
            track.Data.PlayCount += 1;
            track.Data.LastPlayedAt = DateTime.Now;
        }
    }
    
    public static void SetFavorite(Track track, bool value)
    {
        if (track.Data != null)
        {
            Db.SetFavorite(track.Data.Location, value);
            track.Data.IsFavorite = value;
        }
    }
    
    public static void SetTrackRating(Track track, int rating)
    {
        if (track.Data != null)
        {
            rating = Math.Clamp(rating, 0, 5);
            Db.SetTrackRating(track.Data.Location, rating);
            track.Data.TrackRating = rating;
        }
    }

    public static void SetAlbumRating(Track track, int rating)
    {
        if (track.Data != null)
        {
            rating = Math.Clamp(rating, 0, 5);
            Db.SetAlbumRating(track.Data.Location, track.Data.AlbumArtist, track.Data.Album, rating);
            track.Data.AlbumRating = rating;
        }
    }
    
    public static void SetLastPlayed(Track track)
    {
        if (track.Data != null)
        {
            var timestamp = DateTime.Now;
            Db.SetLastPlayed(track.Data.Location, timestamp);
            track.Data.LastPlayedAt = timestamp;
        }
    }
    
    private static List<Track> Open(List<LibraryTrack> rows, int limit)
    {
        var tracks = new List<Track>();
        var missing = new List<string>();
        
        foreach (var row in rows)
        {
            if (tracks.Count >= limit)
            {
                break;
            }
            var track = new Track(row, row.Location);
            
            if (!track.Inaccessible)
            {
                tracks.Add(track);
            }
            else
            {
                // file is inaccessible: check if folder exists
                if (Directory.Exists(Path.GetDirectoryName(row.Location)))
                {
                    // the folder exists but the file does not: the file is gone, so delete its DB record
                    missing.Add(row.Location);
                }
                else
                {
                    // the folder is not there either: its drive can be disconnected
                    // the row stays (shown dimmed) until the drive is back, or the user removes it from the library
                    tracks.Add(track);
                }
            }
        }
        
        if (missing.Count > 0)
        {
            Db.Delete(missing);
        }
        
        return tracks;
    }
}