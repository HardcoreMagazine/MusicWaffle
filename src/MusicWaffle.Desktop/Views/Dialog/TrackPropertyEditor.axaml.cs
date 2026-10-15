using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.ViewModels;
using MusicWaffle.Localization;
using Track = MusicWaffle.Desktop.Models.Player.Track;
using TrackPropertyEditorViewModel = MusicWaffle.Desktop.ViewModels.Popup.TrackPropertyEditorViewModel;

namespace MusicWaffle.Desktop.Views.Dialog;

internal partial class TrackPropertyEditor : Window
{
    private TrackPropertyEditor()
    {
        InitializeComponent();
    }
    
    public TrackPropertyEditor(Track[] albumTracks, Track targetTrack) : this()
    {
        DataContext = new TrackPropertyEditorViewModel(albumTracks, targetTrack);
    }
    
    private async void ModifyCoverOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            var options = new FilePickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectCoverArt"],
                AllowMultiple = false,
                FileTypeFilter = 
                [
                    FilePickerFileTypes.ImageJpg, 
                    FilePickerFileTypes.ImagePng, 
                ]
            };
            
            var files = await StorageProvider.OpenFilePickerAsync(options);
            if (files.Count > 0)
            {
                try
                {
                    await using var stream = await files[0].OpenReadAsync();
                    using var memoryStream = new MemoryStream();
                    await stream.CopyToAsync(memoryStream);
                    vm.Track.CoverArt = memoryStream.ToArray();
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR, $"[TrackPropertyEditor] Failed to access cover image, exception: '{ex.Message}'");
                }
            }
        }
    }
    
    private void PreviousTrackBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            // save changes
            vm.UpdateTrackCommand.Execute(null);
            // shift index
            vm.PreviousTrackCommand.Execute(null);
        }
    }
    
    private void NextTrackBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            // save changes
            vm.UpdateTrackCommand.Execute(null);
            // shift index
            vm.NextTrackCommand.Execute(null);
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            vm.UpdateTrackCommand.Execute(null);
        }
        Close();
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}