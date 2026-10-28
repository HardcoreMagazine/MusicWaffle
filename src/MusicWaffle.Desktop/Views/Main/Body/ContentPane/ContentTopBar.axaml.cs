using Avalonia.Controls;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Main.Body.ContentPane;

internal partial class ContentTopBar : UserControl
{
    public ContentTopBar()
    {
        InitializeComponent();
        //TODO: this text should change dynamically, depending on which navigation node is selected
        ContentText.Text = LocalizationManager.Instance["Navigation_NodeItems"];
    }
}