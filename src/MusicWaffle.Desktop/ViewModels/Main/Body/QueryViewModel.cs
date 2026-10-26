using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models.Queue;

namespace MusicWaffle.Desktop.ViewModels.Main.Body;

internal partial class QueryViewModel : ViewModelBase
{
    public ObservableCollection<QueueItem> Items { get; } = [];
    public int ActiveIndex => Active != null ? Items.IndexOf(Active) : -1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveIndex))]
    private QueueItem? _active;

    public QueryViewModel()
    {
        Items.CollectionChanged += (sender, args) =>
        {
            OnPropertyChanged(nameof(ActiveIndex));
        };
    }
}