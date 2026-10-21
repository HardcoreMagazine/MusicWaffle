using Microsoft.EntityFrameworkCore;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Preferences;

namespace MusicWaffle.Core.Database;

public class CoreDbContext : DbContext
{
    public DbSet<UserPreference> Preferences { get; private set; } = null!;
    public DbSet<LibraryTrack> TracksLibrary { get; private set; } = null!;
    public DbSet<RadioStation> RadioStations { get; private set; } = null!;
    
    public CoreDbContext() {}
    
    public CoreDbContext(DbContextOptions<CoreDbContext> options) : base(options) {}
    
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var mwAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Data");
            
            Directory.CreateDirectory(mwAppData);
            
            var dbPath = Path.Combine(mwAppData, "everything.sqlite");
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
        
        var tracksLib = modelBuilder.Entity<LibraryTrack>();
        tracksLib.ToTable("TracksLibrary");
        tracksLib.Property(x => x.Location).UseCollation(OperatingSystem.IsLinux() ? "BINARY" : PathCollationInterceptor.Name);
        
        var radios = modelBuilder.Entity<RadioStation>();
        radios.ToTable("RadioStations");
        
        // --- Indexes --- //
        
        // Used by the surface scan to find a row by fingerprint
        tracksLib.HasIndex(x => x.FileFingerprint);
        
        // Used by the "last played" sub-menu
        tracksLib.HasIndex(x => x.LastPlayedAt);
        
        // Used by the "recently added" sub-menu
        tracksLib.HasIndex(x => x.AddedAt);
    }
}