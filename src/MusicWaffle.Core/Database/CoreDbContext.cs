using Microsoft.EntityFrameworkCore;
using MusicWaffle.Core.Database.Models;

namespace MusicWaffle.Core.Database;

public class CoreDbContext : DbContext
{
    public DbSet<UserPreference> Preferences { get; set; } = null!;
    public DbSet<LibraryTrack> TracksLibrary { get; set; } = null!;
    
    public CoreDbContext() { }
    
    public CoreDbContext(DbContextOptions<CoreDbContext> options) : base(options) { }
    
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var mwAppData = 
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "config");
            
            Directory.CreateDirectory(mwAppData);
            
            var dbPath = Path.Combine(mwAppData, "data.sqlite");
            optionsBuilder
                .UseSqlite($"Data Source={dbPath}")
                .AddInterceptors(new PathCollationInterceptor());
        }
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var pref = modelBuilder.Entity<UserPreference>();
        pref.HasKey(p => p.Key);
        pref.ToTable("Preferences");
        
        //TODO: crit: bump version when feature is ready
        var tracksLib = modelBuilder.Entity<LibraryTrack>();
        tracksLib.ToTable("TracksLibrary");
        tracksLib.Property(x => x.FullPath).UseCollation(OperatingSystem.IsLinux() ? "BINARY" : PathCollationInterceptor.Name);
        
        // --- Indexes --- //
        
        // Used by the surface scan to find a row by fingerprint
        tracksLib.HasIndex(x => x.FileFingerprint);
        
        // Used by the "last played" sub-menu
        // tracksLib.HasIndex(x => x.LastPlayedAt);
        
        // Used by the "recently added" sub-menu
        // tracksLib.HasIndex(x => x.AddedAt);
    }
}