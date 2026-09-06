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
            var appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle");

            if (!Directory.Exists(appDataFolder))
            {
                Directory.CreateDirectory(appDataFolder);
            }

            var dbPath = Path.Combine(appDataFolder, "preferences.sqlite");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserPreference>().HasKey(p => p.Key);
    }
}