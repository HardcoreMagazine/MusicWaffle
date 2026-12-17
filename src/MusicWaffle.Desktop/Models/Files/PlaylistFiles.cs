using System.Collections.Generic;

namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// A playlist and the places of its files, copied from its entries: the entries belong to the UI thread, the files are looked at off it
/// </summary>
internal sealed class PlaylistFiles
{
    public string Location { get; }
    public IReadOnlyList<string> Files { get; }
    
    public PlaylistFiles(string location, IReadOnlyList<string> files)
    {
        Location = location;
        Files = files;
    }
}