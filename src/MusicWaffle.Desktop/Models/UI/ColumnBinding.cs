using System;
using Avalonia.Data;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Desktop.Converters.Binding;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Models.UI;

internal static class ColumnBinding
{
    /// <summary>
    /// List of targets that use exact same data type (MusicWaffle.Desktop.Models.Player.Track)
    /// </summary>
    private static readonly NavigationTarget[] TrackDataGroup = 
    [
        NavigationTarget.LocalComputer,
        NavigationTarget.Music,
        NavigationTarget.MostPlayed,
        NavigationTarget.PlaybackHistory,
        NavigationTarget.RecentlyAdded,
        NavigationTarget.RecentlyModified,
        NavigationTarget.FavoriteMusic
    ];
    
    public static ReflectionBinding Create(string key, NavigationTarget target)
    {
        // if target is Track -> use "Data." prefix, otherwise [target is IMediaItem's child] -> no prefix
        var prefix = TrackDataGroup.Contains(target) 
            ? $"{nameof(Track.Data)}." // e.g. "Data.Filename"
            : string.Empty;
    
        // one-way everywhere: the cells are read-only, a two-way binding writes the cell text back into the data
        switch (key)
        {
            case nameof(Track.Data.Duration):
                return new ReflectionBinding($"{prefix}{nameof(Track.Data.Duration)}")
                {
                    Mode = BindingMode.OneWay,
                    Converter = TimeSpanConverter.Instance
                };
            case nameof(Track.Data.Size):
                return new ReflectionBinding($"{nameof(Track.Data)}.{nameof(Track.Data.Size)}")
                {
                    Mode = BindingMode.OneWay,
                    Converter = BytesConverter.Instance
                };
            case nameof(Track.Lyrics.HasLyrics):
            case nameof(Track.Data.Lyrics):
                return new ReflectionBinding($"{nameof(Track.Lyrics)}.{nameof(Track.Lyrics.HasLyrics)}")
                {
                    Mode = BindingMode.OneWay
                };
            case nameof(Track.Data.DateModified):
            case nameof(Track.Data.DateCreated):
            case nameof(Track.Data.AddedAt):
            case nameof(Track.Data.LastPlayedAt):
                return new ReflectionBinding($"{prefix}{key}")
                {
                    Mode = BindingMode.OneWay,
                    StringFormat = "dd/MM/yyyy HH:mm",
                    TargetNullValue = string.Empty, // LastPlayedAt is nullable
                };
            default:
                return new ReflectionBinding($"{prefix}{key}")
                {
                    Mode = BindingMode.OneWay
                };
        }
    }
    
    /// <summary>
    /// Raw text of the cell: walks the binding path (e.g. "Data.Title") over the item
    /// </summary>
    public static string? GetText(IMediaItem item, ReflectionBinding binding)
    {
        object? value = item;
        foreach (var part in binding.Path.Split('.'))
        {
            value = value?.GetType().GetProperty(part)?.GetValue(value);
        }
        return value?.ToString();
    }
}