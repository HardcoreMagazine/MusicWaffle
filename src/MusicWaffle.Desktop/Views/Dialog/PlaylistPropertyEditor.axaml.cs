using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using MusicWaffle.Core.Audio;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.ViewModels.Dialog;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

public partial class PlaylistPropertyEditor : Window
{
    public PlaylistPropertyEditor()
    {
        InitializeComponent();
    }

    private async void AddBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm)
        {
            var options = new FilePickerOpenOptions
            {
                Title = LocalizationManager.Instance["Dialog_SelectAudioFile"],
                AllowMultiple = true,
                FileTypeFilter = 
                [
                    new FilePickerFileType(LocalizationManager.Instance["Setting_SupportedFormats"])
                    {
                        Patterns = SupportedFormats.Audio.Select(x => $"*{x}").ToArray()
                    }
                ]
            };
            
            var files = await StorageProvider.OpenFilePickerAsync(options);
            await vm.AddAsync(files.Select(x => x.Path.LocalPath).ToList());
        }
    }
    
    private void RemoveBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm && EntriesList.SelectedItems != null)
        {
            vm.Remove(EntriesList.SelectedItems.OfType<PlaylistEntry>().ToList());
        }
    }
    
    private void ApplyBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PlaylistPropertyEditorViewModel vm)
        {
            vm.Apply();
        }
        Close();
    }
    
    private void CancelBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}