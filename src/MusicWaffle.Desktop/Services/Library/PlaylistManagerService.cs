using System;
using System.Collections.Generic;
using System.IO;
using MusicWaffle.Core.Audio.Models;
using MusicWaffle.Core.Database.Library;

namespace MusicWaffle.Desktop.Services.Library;

internal static class PlaylistManagerService
{
    public static readonly string DefaultDirectory = 
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MusicWaffle", "Playlists");
    
    public static List<Playlist> GetAll(string directory) => PlaylistManager.GetAll(directory);
    public static void Write(string path, string title, IEnumerable<PlaylistEntry> entries) => PlaylistManager.Write(path, title, entries);
}