using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;
using MusicWaffle.Core.Search;
using MusicWaffle.Desktop.Converters.Binding;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services.Files;
using MusicWaffle.Desktop.ViewModels.Dialog;
using TimeSpanConverter = MusicWaffle.Desktop.Converters.Binding.TimeSpanConverter;

namespace MusicWaffle.Desktop.Views.Dialog;

/// <summary>
/// Search results in a window of their own (it stays open next to the main window)
/// </summary>
internal partial class Search : Window
{
    /// <summary>
    /// Opening this many files at once takes a while: ask first
    /// </summary>
    private const int ManyItems = 250;
    
    /// <summary>
    /// Editors are shown over the main window, not over this one
    /// </summary>
    private Window EditorParent => Owner as Window ?? this;
    private SearchViewModel? _vm;
    private TrackPropertyEditor? _trackPropertyEditor;
    private RadioStationPropertyEditor? _radioStationPropertyEditor;
    private PlaylistPropertyEditor? _playlistPropertyEditor;
    
    public Search()
    {
        InitializeComponent();
        ResultsTable.AddHandler(ContextRequestedEvent, TableOnContextRequested, RoutingStrategies.Tunnel);
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        
        _vm?.PropertyChanged -= VmOnPropertyChanged;
        _vm?.AvailabilityChanged -= UpdateInaccessibleRows;
        
        _vm = DataContext as SearchViewModel;
        
        _vm?.PropertyChanged += VmOnPropertyChanged;
        _vm?.AvailabilityChanged += UpdateInaccessibleRows;
        UpdateColumns();
    }
    
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        QueryBox.FocusAndSelectAll();
    }
    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        
        // the query box closes its own suggestions on Esc first, only a free Esc gets here
        if (e.Key == Key.Escape && !e.Handled)
        {
            e.Handled = true;
            Close();
        }
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _vm?.PropertyChanged -= VmOnPropertyChanged;
        _vm?.AvailabilityChanged -= UpdateInaccessibleRows;
        _vm?.Dispose();
    }
    
    private void VmOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SearchViewModel.RowsTarget))
        {
            UpdateColumns();
        }
    }
    
    private void QueryBoxOnSubmitted(object? sender, EventArgs e)
    {
        _vm?.SearchNow();
    }
    
    private void BuilderOnClick(object? sender, RoutedEventArgs e)
    {
        _vm?.IsBuilderOpen = !_vm.IsBuilderOpen;
    }

    private void HelpOnClick(object? sender, RoutedEventArgs e)
    {
        _vm?.IsHelpOpen = !_vm.IsHelpOpen;
    }
    
    private async void ResultsTableOnDoubleClick(object? sender, TappedEventArgs e)
    {
        if (_vm != null && (e.Source as Visual)?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { DataContext: IMediaItem clicked })
        {
            if (_vm.IsUnreachable(clicked) && !_vm.TryRestore(clicked))
            {
                // the file is out of reach: only asks what to do with the row, plays nothing
                await ResolveMissingAsync(clicked);
            }
            else
            {
                await _vm.PlayAsync([clicked]);
            }
        }
    }
    
    private void ResultsTableOnLoadingRow(object? sender, DataGridRowEventArgs e)
    {
        // rows are recycled: every load sets the mark, whichever way
        UpdateInaccessibleRow(e.Row);
    }
    
    private async void PlayNowOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { DataContext: IMediaItem clicked })
        {
            var targets = GetTargets(clicked);
            if (await ConfirmManyAsync(targets))
            {
                await _vm.PlayAsync(targets);
            }
        }
    }
    
    private async void AddOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { Tag: TableAction action, DataContext: IMediaItem clicked })
        {
            var targets = GetTargets(clicked);
            if (await ConfirmManyAsync(targets))
            {
                await _vm.AddAsync(targets, action);
            }
        }
    }
    
    private async void LocateOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { DataContext: IMediaItem clicked })
        {
            await _vm.LocateAsync(clicked);
            
            // the main window shows the item: bring it up-front
            Owner?.Activate();
        }
    }
    
    private async void RevealOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: IMediaItem clicked })
        {
            await FileManagerService.RevealAsync(clicked.Location);
        }
    }
    
    private async void PropertiesOnClick(object? sender, RoutedEventArgs e)
    {
        if (_vm != null && sender is MenuItem { DataContext: IMediaItem clicked })
        {
            switch (clicked)
            {
                case LibraryTrack:
                    var targets = GetTargets(clicked);
                    if (await ConfirmManyAsync(targets))
                    {
                        await ShowTrackEditorAsync(targets, clicked);
                    }
                    break;
                case RadioStation station:
                    ShowStationEditor(station);
                    break;
                case Playlist playlist:
                    ShowPlaylistEditor(playlist);
                    break;
                default:
                    break;
            }
        }
    }
    
    private void TableOnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if ((e.Source as Visual)
            ?.FindAncestorOfType<DataGridRow>(includeSelf: true) is { ContextMenu: { } menu, DataContext: IMediaItem item })
        {
            var isTrack = item is LibraryTrack;
            var isStation = item is RadioStation;
            var isUnreachable = _vm?.IsUnreachable(item) == true;
            var isFavorite = item is LibraryTrack { IsFavorite: true };
            
            foreach (var control in menu.Items.OfType<Control>())
            {
                // stations have no file to show, playlists are not placed in the main window, only tracks are queued
                control.IsVisible = control.Name switch
                {
                    "ItemPlayNow" => !isUnreachable,
                    "ItemAddNext" or "ItemAddLast" => isTrack && !isUnreachable,
                    "ItemLocateSeparator" or "ItemLocate" => isTrack || isStation,
                    "ItemReveal" => !isStation,
                    "ItemAddFavorite" => isTrack && !isFavorite,
                    "ItemRemoveFavorite" => isFavorite,
                    _ => true
                };
            }
        }
    }
    
    private async void AddFavoriteOnClick(object? sender, RoutedEventArgs e)
    {
        await SetFavoriteAsync(sender, true);
    }
    
    private async void RemoveFavoriteOnClick(object? sender, RoutedEventArgs e)
    {
        await SetFavoriteAsync(sender, false);
    }
    
    private async Task SetFavoriteAsync(object? sender, bool value)
    {
        if (_vm != null && sender is MenuItem { DataContext: LibraryTrack clicked })
        {
            // several rows selected: all of them get the value
            await _vm.SetFavoriteAsync(GetTargets(clicked), value);
        }
    }
    
    private void UpdateInaccessibleRows()
    {
        // the rows on screen only: the others are marked when they load
        foreach (var row in ResultsTable.GetVisualDescendants().OfType<DataGridRow>())
        {
            UpdateInaccessibleRow(row);
        }
    }
    
    private void UpdateInaccessibleRow(DataGridRow row)
    {
        if (_vm != null && row.DataContext is IMediaItem item && _vm.IsUnreachable(item))
        {
            row.Classes.Add("inaccessible-table-row");
        }
        else
        {
            row.Classes.Remove("inaccessible-table-row");
        }
    }
    
    private async Task ResolveMissingAsync(IMediaItem item)
    {
        switch (item)
        {
            case LibraryTrack track:
                // "yes" removes the row from the library, anything else keeps it
                var dialog = new Confirm("Dialog_FileMissing", "Message_FileMissing", "Action_RemoveFromLibrary", "Action_Keep");
                if (await dialog.ShowDialog<bool>(this))
                {
                    _vm?.RemoveFromLibrary(track);
                }
                break;
            case Playlist:
                // none of its files is there: a notice only (either button just closes it), the playlist file is not in the library
                await new Confirm("Dialog_FileMissing", "Message_PlaylistFilesMissing").ShowDialog<bool>(this);
                break;
            default:
                break;
        }
    }
    
    private void UpdateColumns()
    {
        ResultsTable.Columns.Clear();
        if (_vm != null)
        {
            switch (_vm.RowsTarget)
            {
                case SearchTarget.Station:
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.OnlineRadio, nameof(RadioStation.Title),
                        Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.OnlineRadio, nameof(RadioStation.SubTitle),
                        Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.OnlineRadio, nameof(RadioStation.Location),
                        Stars(2)));
                    break;
                case SearchTarget.Playlist:
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.PlaylistExplorer, nameof(Playlist.Title),
                        Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.PlaylistExplorer, nameof(Playlist.ItemCount),
                        Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.PlaylistExplorer, nameof(Playlist.Duration),
                        Stars(1), new ReflectionBinding(nameof(Playlist.Duration))
                        {
                            Mode = BindingMode.OneWay,
                            Converter = TimeSpanConverter.Instance
                        }));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.PlaylistExplorer,
                        nameof(Playlist.DateModified), Stars(1), new ReflectionBinding(nameof(Playlist.DateModified))
                        {
                            Mode = BindingMode.OneWay,
                            StringFormat = "dd/MM/yyyy HH:mm"
                        }));
                    break;
                default:
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.Music, nameof(LibraryTrack.Title), Stars(1)));
                    ResultsTable.Columns.Add(
                        CreateText(NavigationTarget.Music, nameof(LibraryTrack.SubTitle), Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.Music, nameof(LibraryTrack.Album), Stars(1)));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.Music, nameof(LibraryTrack.Year), Stars(1),
                        new ReflectionBinding(nameof(LibraryTrack.Year))
                        {
                            Mode = BindingMode.OneWay,
                            Converter = YearConverter.Instance
                        }));
                    ResultsTable.Columns.Add(CreateText(NavigationTarget.Music, nameof(LibraryTrack.Duration), Stars(1),
                        new ReflectionBinding(nameof(LibraryTrack.Duration))
                        {
                            Mode = BindingMode.OneWay,
                            Converter = TimeSpanConverter.Instance
                        }));
                    ResultsTable.Columns.Add(
                        CreateText(NavigationTarget.Music, nameof(LibraryTrack.Location), Stars(2)));
                    break;
            }
        }
    }
    
    private async Task ShowTrackEditorAsync(IReadOnlyList<IMediaItem> targets, IMediaItem clicked)
    {
        if (_vm != null)
        {
            // the editor goes "previous | next" over the tracks it is given: the ones selected, in the order on screen
            var copies = await _vm.OpenCopiesAsync(targets);
            if (copies.Count > 0)
            {
                var current = copies.FirstOrDefault(x => x.Data?.Location == clicked.Location) ?? copies[0];
                var teVm = new TrackPropertyEditorViewModel(copies.ToArray(), current);
                
                // only 1 property editor window can exist at the time
                if (_trackPropertyEditor == null)
                {
                    _trackPropertyEditor = new TrackPropertyEditor
                    {
                        DataContext = teVm
                    };
                    _trackPropertyEditor.Closed += (_, _) => _trackPropertyEditor = null;
                    _trackPropertyEditor.Show(EditorParent);
                }
                else
                {
                    _trackPropertyEditor.DataContext = teVm;
                    _trackPropertyEditor.Activate();
                }
            }
        }
    }
    
    private void ShowStationEditor(RadioStation station)
    {
        var peVm = new RadioStationPropertyEditorViewModel(station);
        
        // only 1 station editor window can exist at the time
        if (_radioStationPropertyEditor == null)
        {
            _radioStationPropertyEditor = new RadioStationPropertyEditor
            {
                DataContext = peVm
            };
            _radioStationPropertyEditor.Closed += (_, _) => _radioStationPropertyEditor = null;
            _radioStationPropertyEditor.Show(EditorParent);
        }
        else
        {
            _radioStationPropertyEditor.DataContext = peVm;
            _radioStationPropertyEditor.Activate();
        }
    }
    
    private void ShowPlaylistEditor(Playlist playlist)
    {
        var peVm = new PlaylistPropertyEditorViewModel(playlist);
        
        // only 1 playlist editor window can exist at the time
        if (_playlistPropertyEditor == null)
        {
            _playlistPropertyEditor = new PlaylistPropertyEditor
            {
                DataContext = peVm
            };
            _playlistPropertyEditor.Closed += (_, _) => _playlistPropertyEditor = null;
            _playlistPropertyEditor.Show(EditorParent);
        }
        else
        {
            _playlistPropertyEditor.DataContext = peVm;
            _playlistPropertyEditor.Activate();
        }
    }
    
    /// <summary>
    /// What a menu action applies to: the selected rows when the clicked row is one of them (in the order on screen),
    /// otherwise only the clicked row
    /// </summary>
    private IReadOnlyList<IMediaItem> GetTargets(IMediaItem clicked)
    {
        var selected = ResultsTable.SelectedItems.OfType<IMediaItem>().ToList();
        if (!selected.Any(x => ReferenceEquals(x, clicked)))
        {
            return [clicked];
        }
        
        var set = new HashSet<IMediaItem>(selected, ReferenceEqualityComparer.Instance);
        return ResultsTable.CollectionView?.OfType<IMediaItem>().Where(set.Contains).ToList() ?? selected;
    }
    
    private async Task<bool> ConfirmManyAsync(IReadOnlyList<IMediaItem> targets)
    {
        return targets.Count <= ManyItems 
               || await new Confirm("Dialog_ConfirmAction", "Message_SearchOpenManyItems").ShowDialog<bool>(this);
    }
    
    private static DataGridTextColumn CreateText(NavigationTarget target, string key, DataGridLength width, ReflectionBinding? binding = null)
    {
        return new DataGridTextColumn
        {
            Header = new ColumnItem(target, key).Header,
            Binding = binding ?? new ReflectionBinding(key)
            {
                Mode = BindingMode.OneWay
            },
            Width = width
        };
    }
    
    private static DataGridLength Stars(double value) => new(value, DataGridLengthUnitType.Star);
}
