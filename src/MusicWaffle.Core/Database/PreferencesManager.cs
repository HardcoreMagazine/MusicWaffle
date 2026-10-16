using MusicWaffle.Core.Database.Models;
using Newtonsoft.Json;

namespace MusicWaffle.Core.Database;

public class PreferencesManager
{
    public static PreferencesManager Instance { get; } = new();
    
    private PreferencesManager()
    {
        using (var db = new CoreDbContext())
        {
            db.Database.EnsureCreated();
        }
    }
    
    public T Get<T>(string key, T fallbackValue)
    {
        using (var db = new CoreDbContext())
        {
            var pref = db.Preferences.Find(key);
            if (pref == null)
            {
                // add && save if not found
                db.Preferences.Add(new UserPreference
                {
                    Key = key,
                    Value = JsonConvert.SerializeObject(fallbackValue),
                    UpdatedAt = DateTime.UtcNow
                });
                db.SaveChanges();
                
                return fallbackValue;
            }
            else
            {
                try
                {
                    var value = JsonConvert.DeserializeObject<T>(pref.Value);
                    return value ?? fallbackValue;
                }
                catch
                {
                    return fallbackValue;
                }
            }
        }
    }

    public void Set<T>(string key, T value)
    {
        using (var db = new CoreDbContext())
        {
            var serialized = JsonConvert.SerializeObject(value);
            var pref = db.Preferences.Find(key);
            if (pref == null)
            {
                db.Preferences.Add(new UserPreference
                {
                    Key = key,
                    Value = serialized,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                pref.Value = serialized;
                pref.UpdatedAt = DateTime.UtcNow;
                db.Preferences.Update(pref);
            }
            db.SaveChanges();
        }
    }
}