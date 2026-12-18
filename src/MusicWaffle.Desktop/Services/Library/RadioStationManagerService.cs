using System.Collections.Generic;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Database.Models;
using MusicWaffle.Desktop.Models.Messages;

namespace MusicWaffle.Desktop.Services.Library;

internal static class RadioStationManagerService
{
    private static readonly RadioStationManager Db = RadioStationManager.Instance;
    
    public static List<RadioStation> GetAll() => Db.GetAll();
    
    public static bool Add(string? location, string? title, string? genre) 
        => Notify(Db.Insert(new RadioStation(location ?? string.Empty, title ?? string.Empty, genre ?? string.Empty)));
    
    public static bool Update(int id, string? location, string? title, string? genre) 
        => Notify(Db.Update(id, location ?? string.Empty, title ?? string.Empty, genre ?? string.Empty));
    
    public static void Delete(RadioStation station)
    {
        Db.Delete(station);
        Notify(true);
    }
    
    private static bool Notify(bool changed)
    {
        if (changed)
        {
            // the list on screen is a snapshot: ask it to reload
            WeakReferenceMessenger.Default.Send(new Messages.RadioStationsChanged());
        }
        return changed;
    }
}