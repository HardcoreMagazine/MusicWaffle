using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MusicWaffle.Core.Search;
using MusicWaffle.Localization;

namespace MusicWaffle.Desktop.Services.GUI;

internal static class SearchOptionsService
{
    /// <summary>
    /// English field name -> localization key of its column header
    /// </summary>
    private static readonly (string Field, string Key)[] FieldKeys =
    [
        ("title", "Common_Title"),
        ("artist", "Common_SubTitle"),
        ("albumartist", "Common_AlbumArtist"),
        ("album", "Common_Album"),
        ("composer", "Common_Composer"),
        ("conductor", "Common_Conductor"),
        ("publisher", "Common_Publisher"),
        ("genre", "Common_Genre"),
        ("comment", "Common_Comment"),
        ("lyrics", "Common_Lyrics"),
        ("filename", "Common_Filename"),
        ("path", "Common_Location"),
        ("codec", "Common_Codec"),
        ("year", "Common_Year"),
        ("number", "Common_Number"),
        ("bitrate", "Common_Bitrate"),
        ("samplerate", "Common_SampleRate"),
        ("playscount", "Common_PlayCount"),
        ("rating", "Common_TrackRating"),
        ("albumrating", "Common_AlbumRating"),
        ("duration", "Common_Duration"),
        ("size", "Common_Size"),
        ("added", "Common_AddedAt"),
        ("modified", "Common_DateModified"),
        ("created", "Common_DateCreated"),
        ("lastplayed", "Common_LastPlayedAt"),
        ("favorite", "Common_IsFavorite"),
        ("items", "Common_ItemCount"),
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
        var key = FieldKeys.FirstOrDefault(x => x.Field == field).Key;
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
        
        foreach (var (field, key) in FieldKeys)
        {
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
