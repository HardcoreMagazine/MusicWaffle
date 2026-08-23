using Avalonia.Controls;

namespace MusicWaffle.Desktop.Models;

/// <summary>
/// Resolves a theme's color resources. Abstracts compiled (AXAML) vs
/// dynamic (JSON file) origin so Theme itself doesn't need to know which.
/// </summary>
public interface IThemeSource
{
    ResourceDictionary Load(ResourceDictionary fallback);
}