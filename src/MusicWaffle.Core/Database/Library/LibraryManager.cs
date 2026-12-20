using Microsoft.EntityFrameworkCore;
using MusicWaffle.Core.Database.Models;

namespace MusicWaffle.Core.Database.Library;

public class LibraryManager
{
    public static LibraryManager Instance { get; } = new();
    
    private static readonly StringComparer Comparer = OperatingSystem.IsLinux() 
        ? StringComparer.Ordinal 
        : StringComparer.OrdinalIgnoreCase;
    
    private LibraryManager()
    {
        using (var db = new CoreDbContext())
        {
            db.Database.EnsureCreated();
        }
    }
    
    public List<LibraryTrack> GetAll()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.ToList();
        }
    }
    
    public LibraryTrack? GetByPath(string fullPath)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.FirstOrDefault(t => t.Location == fullPath);
        }
    }
    
    public List<LibraryTrack> GetByPaths(IEnumerable<string> fullPaths)
    {
        var result = new List<LibraryTrack>();
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in fullPaths.Chunk(500))
            {
                var batch = chunk.ToList();
                foreach (var row in db.TracksLibrary.Where(t => batch.Contains(t.Location)))
                {
                    result.Add(row);
                }
            }
        }
        return result;
    }
    
    public List<LibraryTrack> GetRecentlyPlayed(int count)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary
                .Where(t => t.LastPlayedAt != null)
                .OrderByDescending(t => t.LastPlayedAt)
                .Take(count)
                .ToList();
        }
    }

    public List<LibraryTrack> GetRecentlyAdded(int count)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary
                .OrderByDescending(t => t.AddedAt)
                .Take(count)
                .ToList();
        }
    }
    
    public List<LibraryTrack> GetRecentlyModified(int count)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary
                .OrderByDescending(t => t.DateModified)
                .Take(count)
                .ToList();
        }
    }

    public List<LibraryTrack> GetMostPlayed(int count)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary
                .Where(t => t.PlayCount > 0)
                .OrderByDescending(t => t.PlayCount)
                .Take(count)
                .ToList();
        }
    }
    
    public List<LibraryTrack> GetFavorites()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary
                .Where(t => t.IsFavorite)
                .ToList();
        }
    }
    
    public void IncrementPlayCount(string fullPath)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.Location == fullPath)
                .ExecuteUpdate(s => s
                    .SetProperty(t => t.PlayCount, t => t.PlayCount + 1)
                    .SetProperty(t => t.LastPlayedAt, DateTime.Now));
        }
    }
    
    public void SetFavorite(string fullPath, bool value)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.Location == fullPath)
                .ExecuteUpdate(s => s.SetProperty(t => t.IsFavorite, value));
        }
    }
    
    public void SetFavorites(IEnumerable<string> fullPaths, bool value)
    {
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in fullPaths.Chunk(500))
            {
                var batch = chunk.ToList();
                db.TracksLibrary
                    .Where(t => batch.Contains(t.Location))
                    .ExecuteUpdate(s => s.SetProperty(t => t.IsFavorite, value));
            }
        }
    }
    
    public void SetTrackRating(string fullPath, int rating)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.Location == fullPath)
                .ExecuteUpdate(s => s.SetProperty(t => t.TrackRating, rating));
        }
    }
    
    public void SetAlbumRating(string fullPath, string albumArtist, string album, int rating)
    {
        using (var db = new CoreDbContext())
        {
            IQueryable<LibraryTrack> albumItems;
            if (string.IsNullOrWhiteSpace(album))
            {
                // no album name: the track is alone on its album, the rating belongs to this file only
                albumItems = db.TracksLibrary.Where(t => t.Location == fullPath);
            }
            else
            {
                albumItems = db.TracksLibrary.Where(t => t.AlbumArtist == albumArtist && t.Album == album);
            }
            
            albumItems.ExecuteUpdate(s => s.SetProperty(t => t.AlbumRating, rating));
        }
    }
    
    public void SetLastPlayed(string fullPath, DateTime value)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.Location == fullPath)
                .ExecuteUpdate(s => s.SetProperty(t => t.LastPlayedAt, value));
        }
    }
    
    public void Merge(IEnumerable<LibraryTrack> tracks)
    {
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in tracks.Chunk(500))
            {
                var paths = chunk.Select(t => t.Location).ToList();
                var existing = db.TracksLibrary
                    .Where(t => paths.Contains(t.Location))
                    .ToDictionary(t => t.Location, Comparer);
                
                foreach (var track in chunk)
                {
                    if (existing.TryGetValue(track.Location, out var row))
                    {
                        CopyFromTo(track, row);
                    }
                    else
                    {
                        db.TracksLibrary.Add(track);
                        existing[track.Location] = track; // guards against duplicates within the same chunk
                    }
                }
                db.SaveChanges();
                db.ChangeTracker.Clear(); // keeps tracked entities from piling up across chunks
            }
        }
    }
    
    public void Merge(LibraryTrack track)
    {
        Merge([track]);
    }
    
    public void Delete(IEnumerable<string> fullPaths)
    {
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in fullPaths.Chunk(500))
            {
                var batch = chunk.ToList();
                db.TracksLibrary
                    .Where(t => batch.Contains(t.Location))
                    .ExecuteDelete();
            }
        }
    }
    
    public void Delete(LibraryTrack track)
    {
        Delete([track.Location]);
    }
    
    /// <summary>
    /// Copies everything that comes from the file.
    /// Never touches DB-only columns.
    /// </summary>
    private static void CopyFromTo(LibraryTrack source, LibraryTrack target)
    {
        target.Filename = source.Filename;
        target.Title = source.Title;
        target.SubTitle = source.SubTitle;
        target.Album = source.Album;
        target.AlbumArtist = source.AlbumArtist;
        target.Publisher = source.Publisher;
        target.Composer = source.Composer;
        target.Conductor = source.Conductor;
        target.Genre = source.Genre;
        target.Comment = source.Comment;
        target.Number = source.Number;
        target.NumberOfTotal = source.NumberOfTotal;
        target.Year = source.Year;
        target.Lyrics = source.Lyrics;
        target.Codec = source.Codec;
        target.SampleRate = source.SampleRate;
        target.Bitrate = source.Bitrate;
        target.BitrateMode = source.BitrateMode;
        target.Encoder = source.Encoder;
        target.ChannelMode = source.ChannelMode;
        target.Duration = source.Duration;
        target.Size = source.Size;
        target.DateCreated = source.DateCreated;
        target.DateModified = source.DateModified;
    }
}