using ATL;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// One entry of the picture type list in the cover art editor
/// </summary>
internal partial class CoverPictureType : ObservableObject
{
    public PictureInfo.PIC_TYPE Type { get; }
    public string Name { get; }
    
    [ObservableProperty] private bool _hasPicture = false;
    
    public CoverPictureType(PictureInfo.PIC_TYPE type)
    {
        Type = type;
        Name = LocalizationManager.Instance[$"Data_Picture_{type}"];
    }
}