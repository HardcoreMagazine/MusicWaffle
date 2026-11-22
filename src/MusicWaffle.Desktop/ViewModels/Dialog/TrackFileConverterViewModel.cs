using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messages;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.Services.Files;

namespace MusicWaffle.Desktop.ViewModels.Dialog;

internal partial class TrackFileConverterViewModel : ViewModelBase
{
    public IReadOnlyList<ConverterPreset> Presets => FileConverterService.Presets;
    public string SourceName { get; }
    
    [ObservableProperty] private ConverterPreset _selectedPreset = FileConverterService.Presets.First(x=> x.Format == FileFormat.MP3);
    [ObservableProperty] private string _outputDirectory = string.Empty;
    [ObservableProperty] private bool _isBusy = false;
    [ObservableProperty] private bool _badPath = false;
    [ObservableProperty] private bool _failed = false;
    
    private readonly string _source;
    
    public TrackFileConverterViewModel(Track track)
    {
        _source = track.Data.Location;
        SourceName = Path.GetFileName(_source);
        OutputDirectory = Path.GetDirectoryName(_source) ?? string.Empty;
    }
    
    /// <summary>
    /// Returns true when the file was converted
    /// </summary>
    public async Task<bool> ConvertAsync()
    {
        var converted = false;
        
        Failed = false;
        BadPath = !FileConverterService.IsValidDirectory(OutputDirectory);
        if (!BadPath)
        {
            IsBusy = true;
            
            var preset = SelectedPreset;
            var target = FileConverterService.GetFreePath(OutputDirectory, Path.GetFileNameWithoutExtension(_source), preset.Extension);
            try
            {
                await Task.Run(() => FileConverterService.Convert(_source, target, preset));
                converted = true;
                WeakReferenceMessenger.Default.Send(new Messages.FolderContentChanged(OutputDirectory));
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[FileConverterViewModel] Failed to convert '{_source}' into '{target}', exception: '{ex.Message}'");
                Failed = true;
            }
            
            IsBusy = false;
        }
        
        return converted;
    }
}