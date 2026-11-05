using System;
using Avalonia.Data;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Desktop.Converters;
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
        NavigationTarget.RecentlyModified
    ];
    
    public static ReflectionBinding Create(string key, NavigationTarget target)
    {
        // if target is Track -> use "Data." prefix, otherwise [target is IMediaItem's child] -> no prefix
        var prefix = TrackDataGroup.Contains(target) 
            ? $"{nameof(Track.Data)}." 
            : string.Empty;
        
        switch (key)
        {
            case nameof(Track.Artist):
                return new ReflectionBinding($"{prefix}{nameof(Track.Artist)}");
            case nameof(Track.Data.Duration):
                return new ReflectionBinding($"{prefix}{nameof(Track.Data.Duration)}")
                {
                    Converter = TimeSpanConverter.Instance
                };
            case nameof(Track.Data.Size):
                return new ReflectionBinding($"{nameof(Track.Data)}.{nameof(Track.Data.Size)}")
                {
                    Converter = BytesConverter.Instance
                };
            case nameof(Track.Lyrics.HasLyrics):
            case nameof(Track.Data.Lyrics):
                return new ReflectionBinding($"{nameof(Track.Lyrics)}.{nameof(Track.Lyrics.HasLyrics)}");
            case nameof(Track.Data.DateModified):
            case nameof(Track.Data.DateCreated):
            case nameof(Track.Data.AddedAt):
            case nameof(Track.Data.LastPlayedAt):
                return new ReflectionBinding($"{prefix}{key}")
                {
                    StringFormat = "dd/MM/yyyy HH:mm",
                    TargetNullValue = string.Empty, // LastPlayedAt is nullable
                };
            default:
                return new ReflectionBinding($"{prefix}{key}");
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