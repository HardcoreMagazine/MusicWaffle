using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace MusicWaffle.Desktop.Views.Dialog;

/// <summary>
/// The window behind "IPluginUI": a message, a question, or a question answered with a text. The texts are shown as they are
/// </summary>
public partial class PluginDialog : Window
{
    /// <summary>
    /// True when the user chose the confirming button (the only button of a message counts as confirming)
    /// </summary>
    public bool IsConfirmed { get; private set; }
    
    /// <summary>
    /// The typed text of a prompt; null when it was not a prompt or the user canceled
    /// </summary>
    public string? Input { get; private set; }
    
    private bool _isPrompt;
    
    private PluginDialog()
    {
        InitializeComponent();
    }
    
    /// <param name="noText">Null = no second button (a message)</param>
    /// <param name="isPrompt">The window asks for a text</param>
    /// <param name="defaultInput">The text the box starts with (prompt only)</param>
    public PluginDialog(string title, string message, string yesText, string? noText, bool isPrompt, string? defaultInput) : this()
    {
        _isPrompt = isPrompt;
        
        Title = title;
        Message.Text = message;
        OptionYes.Content = yesText;
        
        OptionNo.IsVisible = noText != null;
        OptionNo.Content = noText;
        
        InputBox.IsVisible = isPrompt;
        if (isPrompt)
        {
            InputBox.Text = defaultInput ?? string.Empty;
        }
    }
    
    /// <summary>
    /// Shows the window on top of the owner (or alone, when the application has no window yet) and waits for it to be closed
    /// </summary>
    public Task ShowAsync(Window? owner)
    {
        if (owner != null)
        {
            return ShowDialog(owner);
        }
        
        var completion = new TaskCompletionSource();
        Closed += (_, _) => completion.TrySetResult();
        Show();
        return completion.Task;
    }
    
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        
        if (_isPrompt)
        {
            InputBox.Focus();
            InputBox.SelectAll();
        }
    }
    
    private void OptionYesBtnOnClick(object? sender, RoutedEventArgs e)
    {
        IsConfirmed = true;
        Input = _isPrompt ? InputBox.Text ?? string.Empty : null;
        Close();
    }
    
    private void OptionNoBtnOnClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
