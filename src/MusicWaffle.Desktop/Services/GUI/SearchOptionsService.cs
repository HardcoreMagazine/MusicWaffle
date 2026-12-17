using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MusicWaffle.Core.Search.Models;
using MusicWaffle.Desktop.Models.UI;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Services.GUI;

internal static class SearchOptionsService
{
    /// <summary>
    /// English field name -> localization key of its column header
    /// </summary>
    private static readonly SearchFieldKey[] FieldKeys =
    [
        new("title", "Common_Title"),
        new("artist", "Common_SubTitle"),
        new("albumartist", "Common_AlbumArtist"),
        new("album", "Common_Album"),
        new("composer", "Common_Composer"),
        new("conductor", "Common_Conductor"),
        new("publisher", "Common_Publisher"),
        new("genre", "Common_Genre"),
        new("comment", "Common_Comment"),
        new("lyrics", "Common_Lyrics"),
        new("filename", "Common_Filename"),
        new("path", "Common_Location"),
        new("codec", "Common_Codec"),
        new("year", "Common_Year"),
        new("number", "Common_Number"),
        new("bitrate", "Common_Bitrate"),
        new("samplerate", "Common_SampleRate"),
        new("playcount", "Common_PlayCount"),
        new("rating", "Common_TrackRating"),
        new("albumrating", "Common_AlbumRating"),
        new("duration", "Common_Duration"),
        new("size", "Common_Size"),
        new("added", "Common_AddedAt"),
        new("modified", "Common_DateModified"),
        new("created", "Common_DateCreated"),
        new("lastplayed", "Common_LastPlayedAt"),
        new("favorite", "Common_IsFavorite"),
        new("items", "Common_ItemCount"),
    ];
    
    /// <summary>
    /// Search settings of the app locale: the culture text is compared by, and the localized field names
    /// </summary>
    public static SearchOptions Create(string localeCode)
    {
        return new SearchOptions(GetCulture(localeCode), GetAliases(localeCode));
    }
    
    /// <summary>
    /// Name of the field as the user sees it in the column headers
    /// </summary>
    public static string GetLabel(string field)
    {
        var key = FieldKeys.FirstOrDefault(x => x.Field == field)?.Key;
        return key != null ? LocalizationManager.Instance[key] : field;
    }
    
    private static CultureInfo GetCulture(string localeCode)
    {
        try
        {
            return CultureInfo.GetCultureInfo(localeCode);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentCulture;
        }
    }
    
    /// <summary>
    /// Localized column header without spaces ("Album artist" -> "Albumartist") -> English field name.
    /// Only one-word names are kept: a space or a bracket would end the word when it is typed.
    /// English needs none: the field names are English already
    /// </summary>
    private static Dictionary<string, string> GetAliases(string localeCode)
    {
        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (localeCode.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return aliases;
        }
        
        foreach (var fieldKey in FieldKeys)
        {
            var field = fieldKey.Field;
            var key = fieldKey.Key;
            var label = LocalizationManager.Instance[key];
            var alias = string.Concat(label.Where(x => !char.IsWhiteSpace(x)));
            
            if (alias.Length > 0 
                && alias != key 
                && char.IsLetter(alias[0]) 
                && alias.All(char.IsLetterOrDigit) 
                && !alias.Equals(field, StringComparison.OrdinalIgnoreCase))
            {
                aliases.TryAdd(alias, field);
            }
        }
        return aliases;
    }
}
