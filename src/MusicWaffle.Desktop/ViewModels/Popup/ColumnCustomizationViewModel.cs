using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.ViewModels.Popup;

internal partial class ColumnCustomizationViewModel : ViewModelBase
{
    public ObservableCollection<ColumnItem> AvailableColumns { get; }
    public ObservableCollection<ColumnItem> ActiveColumns { get; }
    
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveToActiveCommand))]
    private ColumnItem? _selectedAvailableItem;
    
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveToAvailableCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    private ColumnItem? _selectedActiveItem;
    
    public ColumnCustomizationViewModel(IEnumerable<ColumnItem> availableKeys, IEnumerable<ColumnItem> activeKeys)
    {
        AvailableColumns = new ObservableCollection<ColumnItem>(availableKeys);
        ActiveColumns = new ObservableCollection<ColumnItem>(activeKeys);
        
        ActiveColumns.CollectionChanged += (_, _) => RefreshActiveCommandStates();
    }
    
    /// <summary>
    /// Returns currently active items
    /// </summary>
    public ColumnItem[] GetActive() => ActiveColumns.ToArray();
    
    /// <summary>
    /// Returns currently available items, resetting their width to default
    /// </summary>
    public ColumnItem[] GetAvailable() => AvailableColumns.Select(x => new ColumnItem(x.Key)).ToArray();
    
    private void RefreshActiveCommandStates()
    {
        MoveToAvailableCommand.NotifyCanExecuteChanged();
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
    
    private bool CanMoveUp() => SelectedActiveItem != null 
                                && ActiveColumns.Count > 1 
                                && ActiveColumns.IndexOf(SelectedActiveItem) > 0;

    private bool CanMoveDown() => SelectedActiveItem != null 
                                  && ActiveColumns.Count > 1 
                                  && ActiveColumns.IndexOf(SelectedActiveItem) < ActiveColumns.Count - 1;
    
    private bool CanMoveToActive() => SelectedAvailableItem != null;
    
    private bool CanMoveToAvailable() => SelectedActiveItem != null 
                                         && ActiveColumns.Count > 1;
    
    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp()
    {
        if (SelectedActiveItem != null)
        {
            var index = ActiveColumns.IndexOf(SelectedActiveItem);
            if (index > 0)
            {
                ActiveColumns.Move(index, index - 1);
                RefreshActiveCommandStates();
            }
        }
    }
    
    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown()
    {
        if (SelectedActiveItem != null)
        {
            var index = ActiveColumns.IndexOf(SelectedActiveItem);
            if (index >= 0 && index < ActiveColumns.Count - 1)
            {
                ActiveColumns.Move(index, index + 1);
                RefreshActiveCommandStates();
            }
        }
    }
    
    [RelayCommand(CanExecute = nameof(CanMoveToActive))]
    private void MoveToActive()
    {
        if (SelectedAvailableItem != null)
        {
            var item = SelectedAvailableItem;
            
            AvailableColumns.Remove(item);
            ActiveColumns.Add(item);
            SelectedActiveItem = item;
        }
    }
    
    [RelayCommand(CanExecute = nameof(CanMoveToAvailable))]
    private void MoveToAvailable()
    {
        if (SelectedActiveItem != null && ActiveColumns.Count > 1)
        {
            var item = SelectedActiveItem;
            
            ActiveColumns.Remove(item);
            AvailableColumns.Add(item);
            SelectedAvailableItem = item;
        }
    }
}