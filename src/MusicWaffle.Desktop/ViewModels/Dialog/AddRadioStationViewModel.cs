using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class AddRadioStationViewModel : ViewModelBase
{
    [ObservableProperty] private string _url = string.Empty;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _genre = string.Empty;
    [ObservableProperty] private bool _insertFailed = false;
    
    partial void OnUrlChanged(string value)
    {
        // reset warning on URL text change
        InsertFailed = false;
    }
    
    public bool TryAdd()
    {
        var success = RadioStationManagerService.Add(Url, Title, Genre);
        InsertFailed = !success;
        return success;
    }
}