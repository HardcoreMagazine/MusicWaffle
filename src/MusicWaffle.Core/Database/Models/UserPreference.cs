using System.ComponentModel.DataAnnotations;

namespace MusicWaffle.Core.Database.Models;

public class UserPreference
{
    [Key]
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}