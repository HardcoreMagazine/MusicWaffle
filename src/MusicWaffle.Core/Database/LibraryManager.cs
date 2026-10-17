using Microsoft.EntityFrameworkCore;
using MusicWaffle.Core.Database.Models;

namespace MusicWaffle.Core.Database;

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
    
    public int GetTotalCount()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.Count();
        }
    }
    
    public double GetTotalDuration()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.Sum(x => x.Duration);
        }
    }
    
    public long GetTotalSizeBytes()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.Sum(x => x.Size);
        }
    }
    
    public List<LibraryTrack> GetAll()
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.ToList();
        }
    }
    
    public LibraryTrack? GetByFingerprint(string fingerprint)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.FirstOrDefault(t => t.FileFingerprint == fingerprint);
        }
    }
    
    public List<LibraryTrack> GetByFingerprints(IEnumerable<string> fingerprints)
    {
        var result = new List<LibraryTrack>();
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in fingerprints.Distinct().Chunk(500))
            {
                var batch = chunk.ToList();
                result.AddRange(db.TracksLibrary.Where(t => batch.Contains(t.FileFingerprint)));
            }
        }
        return result;
    }
    
    public LibraryTrack? GetByPath(string fullPath)
    {
        using (var db = new CoreDbContext())
        {
            return db.TracksLibrary.FirstOrDefault(t => t.FullPath == fullPath);
        }
    }
    
    public Dictionary<string, LibraryTrack> GetByPaths(IEnumerable<string> fullPaths)
    {
        var result = new Dictionary<string, LibraryTrack>(Comparer);
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in fullPaths.Chunk(500))
            {
                var batch = chunk.ToList();
                foreach (var row in db.TracksLibrary.Where(t => batch.Contains(t.FullPath)))
                {
                    result[row.FullPath] = row;
                }
            }
        }
        return result;
    }
    
    public void IncrementPlayCount(string fullPath)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.FullPath == fullPath)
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
                .Where(t => t.FullPath == fullPath)
                .ExecuteUpdate(s => s.SetProperty(t => t.IsFavorite, value));
        }
    }
    
    public void SetTrackRating(string fullPath, int rating)
    {
        using (var db = new CoreDbContext())
        {
            db.TracksLibrary
                .Where(t => t.FullPath == fullPath)
                .ExecuteUpdate(s => s.SetProperty(t => t.TrackRating, rating));
        }
    }
    
    public void SetAlbumRating(string albumArtist, string artist, string album, int rating)
    {
        if (!string.IsNullOrWhiteSpace(album)) // empty album name -> don't bother
        {
            using (var db = new CoreDbContext())
            {
                var albumItems = db.TracksLibrary.Where(t => t.Album == album);
                
                // 'album artist' field could be missing, use 'artist' instead
                albumItems = !string.IsNullOrWhiteSpace(albumArtist)
                    ? albumItems.Where(t => t.AlbumArtist == albumArtist)
                    : albumItems.Where(t => t.AlbumArtist == string.Empty && t.Artist == artist);
                
                albumItems.ExecuteUpdate(s => s.SetProperty(t => t.AlbumRating, rating));
            }
        }
    }
    
    public void Merge(IEnumerable<LibraryTrack> tracks)
    {
        using (var db = new CoreDbContext())
        {
            foreach (var chunk in tracks.Chunk(500))
            {
                var paths = chunk.Select(t => t.FullPath).ToList();
                var existing = db.TracksLibrary
                    .Where(t => paths.Contains(t.FullPath))
                    .ToDictionary(t => t.FullPath, Comparer);
                
                foreach (var track in chunk)
                {
                    if (existing.TryGetValue(track.FullPath, out var row))
                    {
                        CopyFromTo(track, row);
                    }
                    else
                    {
                        db.TracksLibrary.Add(track);
                        existing[track.FullPath] = track; // guards against duplicates within the same chunk
                    }
                }
                db.SaveChanges();
                db.ChangeTracker.Clear(); // don't let tracked entities pile up across chunks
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
                    .Where(t => batch.Contains(t.FullPath))
                    .ExecuteDelete();
            }
        }
    }
    
    public void Delete(LibraryTrack track)
    {
        Delete([track.FullPath]);
    }
    
    /// <summary>
    /// Copies everything that comes from the file.
    /// Never touches DB-only columns.
    /// </summary>
    private static void CopyFromTo(LibraryTrack source, LibraryTrack target)
    {
        target.FileFingerprint = source.FileFingerprint;
        target.Filename = source.Filename;
        target.Title = source.Title;
        target.Artist = source.Artist;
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