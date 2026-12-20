using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class TrackPropertyEditor : Window
{
    private TrackPropertyEditorViewModel? _editor;
    
    public TrackPropertyEditor()
    {
        InitializeComponent();
    }
    
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        
        // another track list can be shown in the same window: the previous view model is done
        _editor?.Release();
        _editor = DataContext as TrackPropertyEditorViewModel;
    }
    
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        
        _editor?.Release();
        _editor = null;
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
                    vm.SetPicture(memoryStream.ToArray());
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
            // save changes (if any)
            if (vm.HasChanged)
            {
                vm.UpdateTrackCommand.Execute(null);
            }
            // move to the previous track in the list
            vm.PreviousTrackCommand.Execute(null);
        }
    }

    private void NextTrackBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            // save changes (if any)
            if (vm.HasChanged)
            {
                vm.UpdateTrackCommand.Execute(null);
            }
            // move to the next track in the list
            vm.NextTrackCommand.Execute(null);
        }
    }

    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is TrackPropertyEditorViewModel vm)
        {
            // save changes (if any)
            if (vm.HasChanged)
            {
                vm.UpdateTrackCommand.Execute(null);
            }
        }
        Close();
    }

    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}