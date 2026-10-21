namespace MusicWaffle.Core.Database.Library;

internal class RadioStationManager
{
    public static RadioStationManager Instance { get; } = new();
    
    private RadioStationManager()
    {
        using (var db = new CoreDbContext())
        {
            db.Database.EnsureCreated();
        }
    }
    
    public List<RadioStation> GetAll()
    {
        using (var db = new CoreDbContext())
        {
            return db.RadioStations.ToList();
        }
    }
    
    public int Merge(RadioStation radioStation)
    {
        using (var db = new CoreDbContext())
        {
            var existing = db.RadioStations.FirstOrDefault(r => r.Location == radioStation.Location);
            if (existing != null)
            {
                CopyFromTo(radioStation, existing);
                db.Update(existing);
                db.SaveChanges();
                return existing.ID;
            }
            else
            {
                db.Add(radioStation);
                db.SaveChanges();
                return radioStation.ID;
            }
        }
    }
    
    public void Delete(RadioStation radioStation)
    {
        using (var db = new CoreDbContext())
        {
            if (db.RadioStations.Any(r => r.ID == radioStation.ID))
            {
                db.RadioStations.Remove(radioStation);
                db.SaveChanges();
            }
        }
    }
    
    private static void CopyFromTo(RadioStation source, RadioStation target)
    {
        target.Location = source.Location;
        target.Title = source.Title;
        target.SubTitle = source.SubTitle;
    }
}