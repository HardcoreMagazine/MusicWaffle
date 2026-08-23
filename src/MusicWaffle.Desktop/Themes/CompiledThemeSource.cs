using System;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using MusicWaffle.Desktop.Models;

namespace MusicWaffle.Desktop.Themes;

internal sealed class CompiledThemeSource(Uri resourceUri) : IThemeSource
{
    public ResourceDictionary Load(ResourceDictionary fallback) 
        => (ResourceDictionary)AvaloniaXamlLoader.Load(resourceUri);
}