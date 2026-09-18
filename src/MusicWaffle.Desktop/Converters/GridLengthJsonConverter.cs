using System;
using System.Globalization;
using Avalonia.Controls;
using MusicWaffle.Core.Diagnostics;
using Newtonsoft.Json;

namespace MusicWaffle.Desktop.Converters;

internal class GridLengthJsonConverter : JsonConverter<GridLength>
{
    /// <summary>
    /// Converts GridLength to JSON string.
    /// Method is 'flattened' to work only with 'Star' and 'Absolute' ('Pixel') values.
    /// </summary>
    public override void WriteJson(JsonWriter writer, GridLength value, JsonSerializer serializer)
    {
        if (value.IsStar)
        {
            writer.WriteValue($"{value.Value}*");
        }
        else
        {
            writer.WriteValue(value.Value.ToString(CultureInfo.InvariantCulture));
        }
    }

    public override GridLength ReadJson(JsonReader reader, Type objectType, GridLength existingValue, bool hasExistingValue, JsonSerializer serializer)
    {
        var str = reader.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(str))
        {
            try
            {
                return GridLength.Parse(str);
            }
            catch (Exception ex)
            {
                Core.Diagnostics.Log.Write(LogType.ERROR, $"[GridLengthJsonConverter] Failed to do deserialize GridLength: {ex.Message}");
                return new GridLength(380d, GridUnitType.Pixel);
            }
        }
        
        return new GridLength(380d, GridUnitType.Star);
    }
}