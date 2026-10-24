using System;
using Avalonia.Data;
using MusicWaffle.Desktop.Converters;
using MusicWaffle.Desktop.Models.Player;

namespace MusicWaffle.Desktop.Models.UI;

internal static class ColumnBinding
{
    public static ReflectionBinding Create(string key, Type rowType)
    {
        // if target is Track -> use "Data." prefix,
        // otherwise [implies: target is IMediaItem child] -> no prefix
        var prefix = rowType == typeof(Track) ? $"{nameof(Track.Data)}." : string.Empty;
        switch (key)
        {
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
}