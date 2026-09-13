using Microsoft.EntityFrameworkCore;
using MusicWaffle.Core.Database.Models;

namespace MusicWaffle.Core.Database;

public class CoreDbContext : DbContext
{
    public DbSet<UserPreference> Preferences { get; set; } = null!;

    public CoreDbContext() { }

    public CoreDbContext(DbContextOptions<CoreDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var mwAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
                "MusicWaffle", "config");

            Directory.CreateDirectory(mwAppData);

            var dbPath = Path.Combine(mwAppData, "preferences.sqlite");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserPreference>().HasKey(p => p.Key);
    }
}