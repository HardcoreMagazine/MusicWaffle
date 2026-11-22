using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Controls;
using MusicWaffle.Core.Diagnostics;

namespace MusicWaffle.Desktop.Converters.Json;

internal sealed class DataGridLengthJsonConverter : JsonConverter<DataGridLength>
{
    public override DataGridLength Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (!string.IsNullOrWhiteSpace(text))
        {
            try
            {
                if (text == "Auto")
                {
                    return DataGridLength.Auto;
                }
                else
                {
                    if (text.EndsWith('*'))
                    {
                        var factor = 1d;
                        if (text.Length > 1)
                        {
                            factor = double.Parse(text[..^1], CultureInfo.InvariantCulture);
                        }
                        return new DataGridLength(factor, DataGridLengthUnitType.Star);
                    }
                    else
                    {
                        // pixel/absolute
                        return new DataGridLength(double.Parse(text, CultureInfo.InvariantCulture));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write(LogType.ERROR, $"[DataGridLengthJsonConverter] Failed to deserialize '{text}': {ex.Message}");
            }
        }
        // fallback:
        return new DataGridLength(1, DataGridLengthUnitType.Star);
    }

    public override void Write(Utf8JsonWriter writer, DataGridLength value, JsonSerializerOptions options)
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