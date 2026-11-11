using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Services;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class RadioStationPropertyEditorViewModel : ViewModelBase
{
    public int Id { get; }
    
    [ObservableProperty] private string _url;
    [ObservableProperty] private string _title;
    [ObservableProperty] private string _genre;
    [ObservableProperty] private bool _updateFailed;
    
    public RadioStationPropertyEditorViewModel(RadioStation station)
    {
        Id = station.ID;
        Url = station.Location;
        Title = station.Title;
        Genre = station.SubTitle;
    }
    
    partial void OnUrlChanged(string value)
    {
        // reset warning on URL text change
        UpdateFailed = false;
    }
    
    public bool TryUpdate()
    {
        var success = RadioStationManagerService.Update(Id, Url, Title, Genre);
        UpdateFailed = !success;
        return success;
    }
}