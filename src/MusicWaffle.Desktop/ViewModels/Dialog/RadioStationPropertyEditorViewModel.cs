using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Library;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class RadioStationPropertyEditorViewModel : ViewModelBase
{
    public int Id { get; }
    
    [ObservableProperty] private string _url = string.Empty;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _genre = string.Empty;
    [ObservableProperty] private bool _updateFailed = false;
    
    private readonly RadioStation _station;
    
    public RadioStationPropertyEditorViewModel(RadioStation station)
    {
        _station = station;
        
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
        
        if (success)
        {
            // on success send 'update' notification to queue
            _station.Location = Url;
            _station.Title = Title;
            _station.SubTitle = Genre;
            WeakReferenceMessenger.Default.Send(new Messages.QueueRequest(_station, TableAction.UpdateItem));
        }
        
        return success;
    }
}