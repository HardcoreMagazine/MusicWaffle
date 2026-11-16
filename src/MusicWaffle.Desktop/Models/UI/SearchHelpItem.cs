using System;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Models.UI;

/// <summary>
/// One line of the search help: what to type, and what it does. Examples can be put into the query box
/// </summary>
internal class SearchHelpItem
{
    public string Syntax { get; }
    public string Description { get; }
    public IRelayCommand UseCommand { get; }
    
    public SearchHelpItem(string syntax, string descriptionKey, Action<string>? use = null)
    {
        Syntax = syntax;
        Description = LocalizationManager.Instance[descriptionKey];
        UseCommand = new RelayCommand(() => use?.Invoke(syntax));
    }
}
