using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Converters.Json;

internal sealed class GridLengthJsonConverter : JsonConverter<GridLength>
{
    /// <summary>
    /// Reads GridLength from JSON string: "Auto", "2*" or a pixel number ("380")
    /// </summary>
    public override GridLength Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (!string.IsNullOrWhiteSpace(text))
        {
            try
            {
                return GridLength.Parse(text);
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[GridLengthJsonConverter] Failed to deserialize GridLength '{text}': {ex.Message}");
            }
        }
        // fallback:
        return new GridLength(1, GridUnitType.Star);
    }
    
    /// <summary>
    /// Writes GridLength as JSON string
    /// </summary>
    public override void Write(Utf8JsonWriter writer, GridLength value, JsonSerializerOptions options)
    {
        if (value.IsAuto)
        {
            writer.WriteStringValue("Auto");
        }
        else
        {
            if (value.IsStar)
            {
                writer.WriteStringValue($"{value.Value.ToString(CultureInfo.InvariantCulture)}*");
            }
            else
            {
                writer.WriteStringValue(value.Value.ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}