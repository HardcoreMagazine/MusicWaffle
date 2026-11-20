using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Views.Dialog;

/// <summary>
/// A question with three answers and, when asked for, a box "do the same for the rest".
/// The answer is the index (0-2) of the pressed button. Closing the window (or Escape) answers with "cancelIndex"
/// </summary>
public partial class Choice : Window
{
    /// <summary>
    /// Index (0-2) of the chosen option
    /// </summary>
    public int Selected { get; private set; }
    
    /// <summary>
    /// The box is shown and was checked
    /// </summary>
    public bool ApplyToAll => ApplyToAllBox.IsVisible && ApplyToAllBox.IsChecked == true;
    
    private readonly Button[] _options;
    
    private Choice()
    {
        InitializeComponent();
        _options = [Option1, Option2, Option3];
    }
    
    /// <param name="detail">Shown as it is (a file name, say), not looked up as a key</param>
    /// <param name="applyToAllKey">Text of the box; no key - no box</param>
    public Choice(string titleKey, string messageKey, string option1Key, string option2Key, string option3Key, 
        int cancelIndex, string? detail = null, string? applyToAllKey = null) : this()
    {
        Title = LocalizationManager.Instance[titleKey];
        Message.Text = LocalizationManager.Instance[messageKey];
        Detail.Text = detail;
        Detail.IsVisible = !string.IsNullOrEmpty(detail);
        Option1.Content = LocalizationManager.Instance[option1Key];
        Option2.Content = LocalizationManager.Instance[option2Key];
        Option3.Content = LocalizationManager.Instance[option3Key];
        
        Selected = Math.Clamp(cancelIndex, 0, _options.Length - 1);
        _options[Selected].IsCancel = true;
        
        ApplyToAllBox.IsVisible = applyToAllKey != null;
        if (applyToAllKey != null)
        {
            ApplyToAllBox.Content = LocalizationManager.Instance[applyToAllKey];
        }
    }
    
    private void OptionBtnOnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            Selected = Array.IndexOf(_options, button);
            Close();
        }
    }
}