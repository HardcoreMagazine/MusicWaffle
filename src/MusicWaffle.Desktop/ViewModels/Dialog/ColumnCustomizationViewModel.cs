using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models.UI;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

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
    /// Whether the column can go into the active or the available list: it has to be in one of them, and the last active column stays (the table needs one)
    /// </summary>
    public bool CanPlace(ColumnItem item, bool toActive)
    {
        if (!toActive && ActiveColumns.Contains(item))
        {
            return ActiveColumns.Count > 1;
        }
        return ActiveColumns.Contains(item) || AvailableColumns.Contains(item);
    }
    
    /// <summary>
    /// Puts the column in front of the column at "index" of the active or the available list (at the end when it is past the last one).
    /// From the other list it leaves that one
    /// </summary>
    public void Place(ColumnItem item, bool toActive, int index)
    {
        if (CanPlace(item, toActive))
        {
            var target = toActive ? ActiveColumns : AvailableColumns;
            var source = ActiveColumns.Contains(item) ? ActiveColumns : AvailableColumns;
            if (source == target)
            {
                var from = target.IndexOf(item);
                var to = Math.Clamp(index, 0, target.Count);
                if (from < to)
                {
                    to--;
                }
                if (from != to)
                {
                    target.Move(from, to);
                }
            }
            else
            {
                source.Remove(item);
                target.Insert(Math.Clamp(index, 0, target.Count), item);
            }
            
            if (toActive)
            {
                SelectedActiveItem = item;
            }
            else
            {
                SelectedAvailableItem = item;
            }
        }
    }
    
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
}