namespace MusicWaffle.Desktop.Models.UI;

//TODO this is a temporary measure, these are just the defaults, and defaults are stored in GUI settings (to be added later)
internal static class ColumnSets
{
    public static readonly ColumnItem[] Folder = [new("Title"), new("Artist"), new("Album"), new("Duration")];
    public static readonly ColumnItem[] Music = [new("Title"), new("Artist"), new("Album"), new("Duration"), new("PlayCount")];
    public static readonly ColumnItem[] PlaybackHistory = [new("Title"), new("Artist"), new("LastPlayedAt"), new("Duration")];
    public static readonly ColumnItem[] RecentlyAdded = [new("Title"), new("Artist"), new("AddedAt"), new("Duration")];
    public static readonly ColumnItem[] RecentlyModified = [new("Title"), new("Artist"), new("DateModified"), new("Duration")];
    public static readonly ColumnItem[] MostPlayed = [new("Title"), new("Artist"), new("PlayCount"), new("Duration")];
    
    public static ColumnItem[] GetForTarget(NavigationTarget target) => target switch
    {
        NavigationTarget.Music => Music,
        // NavigationTarget.Podcasts => expr,
        // NavigationTarget.Audiobooks => expr,
        // NavigationTarget.OnlineRadio => expr,
        NavigationTarget.PlaybackHistory => PlaybackHistory,
        // NavigationTarget.PlaylistExplorer => expr,
        NavigationTarget.RecentlyAdded => RecentlyAdded,
        NavigationTarget.RecentlyModified => RecentlyModified,
        NavigationTarget.MostPlayed => MostPlayed,
        // NavigationTarget.SoundCloudSearch => expr,
        // NavigationTarget.SpotifySearch => expr,
        NavigationTarget.LocalComputer => Folder,
        _ => []
    };
}