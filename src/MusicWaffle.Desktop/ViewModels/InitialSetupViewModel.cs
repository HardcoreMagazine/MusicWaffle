using System;
using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Desktop.Models.Settings;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class InitialSetupViewModel : ObservableObject
{
    public readonly AppSettings Settings;
    
    public bool IsFirstStep => _currentStep == 1;
    public bool IsSecondStep => _currentStep == 2;
    public bool IsThirdStep => _currentStep == 3;
    
    public string NextButtonText => IsThirdStep 
        ? LocalizationManager.Instance["Action_Finish"] 
        : LocalizationManager.Instance["Action_Next"];
    
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFirstStep))]
    [NotifyPropertyChangedFor(nameof(IsSecondStep))]
    [NotifyPropertyChangedFor(nameof(IsThirdStep))]
    [NotifyPropertyChangedFor(nameof(NextButtonText))]
    private int _currentStep = 1;
    
    [ObservableProperty]
    private int _selectedIndex = 0;
    
    [ObservableProperty]
    private ObservableCollection<string> _directories = [];
    
    public InitialSetupViewModel(AppSettings appSettings)
    {
        Settings = appSettings;
        
        Directories.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
        Directories.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));
        
        if (Directories.Count > 0)
        {
            SelectedIndex = 0;
        }
    }
}