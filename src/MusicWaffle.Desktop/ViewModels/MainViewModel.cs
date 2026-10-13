using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ATL;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MusicWaffle.Core.Diagnostics;
using MusicWaffle.Desktop.Models.Messaging;
using MusicWaffle.Desktop.Models.Player;
using MusicWaffle.Desktop.Models.Player.Lyrics;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Playback;
using AppSettings = MusicWaffle.Desktop.Models.Settings.AppSettings;
using Track = MusicWaffle.Desktop.Models.Player.Track;

namespace MusicWaffle.Desktop.ViewModels;

internal partial class MainViewModel : ViewModelBase
{
    //CODE STRUCTURE:
    //PUBLIC PROP
    //PRIVATE PROP
    //CTOR (secondary ctor)
    //PUBLIC METHOD
    //'RelayCommand' METHOD (normally 'private')
    //PRIVATE METHOD
    
    public FileExplorerViewModel Explorer { get; } = new();
    public TrackListViewModel TrackList { get; }
    public PlayerViewModel Player { get; }

    public readonly AppSettingsService AppSettingsService;
    public AppSettings.GUISettings GraphicSettings => AppSettingsService.Current.GUI;
    
    [ObservableProperty]
    private string _windowTitle = DefaultTitle;
    
    private const string DefaultTitle = "MusicWaffle";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditableLyricsText))]
    private bool _lyricEditMode = false;
    
    public string EditableLyricsText { get; set; } = string.Empty;
    
    /// <summary>
    /// Flag: if last session was successfully loaded; once set to 'TRUE' must not be modified within current session.
    /// </summary>
    private static bool SessionRestored { get; set; } = false;
    
    public MainViewModel(PlayerSession session, AppSettingsService appSettings)
    {
        AppSettingsService = appSettings;
        TrackList = new TrackListViewModel(appSettings);
        
        // initialize with defaults
        Player = new PlayerViewModel(new PlayerSession(), appSettings.Current);
        
        // try to load last active nodes
        // on success it will also trigger 'Explorer.FilesLoaded' event
        if (!Explorer.TryRestoreActiveNodes(session.ActiveNodes))
        {
            // on failure: manually dismiss last selected - that also includes all queue items and ActiveTrack
            SessionRestored = true;
            session.DismissActive();
            Player.LoadSession(session);
        }
        
        Player.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Player.ActiveTrack) && Player.ActiveTrack != null)
            {
                TrackList.SyncActiveTrack(Player.ActiveTrack);
            }
        };
        
        // update table when files finish loading and pass them along the pipeline
        Explorer.FilesLoaded += tracks =>
        {
            var list = tracks.ToList();
            
            if (!SessionRestored)
            {
                SessionRestored = true;
                
                session.ReconcileState();
                
                if (!string.IsNullOrWhiteSpace(session.ActiveTrackFilePath))
                {
                    var idx = list.FindIndex(x => x.FullPath == session.ActiveTrackFilePath);
                    if (idx >= 0)
                    {
                        list[idx].IsActive = true;
                    }
                }
                
                Player.LoadSession(session);
                SetMainWindowTitle(Explorer.SelectedNode?.Name);
            }
            
            // populate main table
            TrackList.PopulateMainTable(list);
            
            if (Player.ActiveTrack != null)
            {
                TrackList.SyncActiveTrack(Player.ActiveTrack);
            }
        };
        
        WeakReferenceMessenger.Default.Register<TrackNotificationMessage>(this, (r, m) =>
        {
            switch (m.Action)
            {
                case TrackAction.TwoStageUpdateBegin:
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        Explorer.CurrentNodeFiles.FirstOrDefault(x => x.FullPath == m.Value.FullPath)?.CopyFrom(m.Value);
                        TrackList.ActiveAlbum.FirstOrDefault(x => x.FullPath == m.Value.FullPath)?.CopyFrom(m.Value);
                        
                        // queue allows duplicates, update all matching items
                        foreach (var track in Player.Queue.Where(x => x.FullPath == m.Value.FullPath))
                        {
                            track.CopyFrom(m.Value);
                        }
                    });
                    
                    // interrupt-update only when target matches active track in player
                    if (Player?.ActiveTrack?.FullPath == m.Value.FullPath)
                    {
                        Player.Interrupt();
                    }
                    break;
                }
                case TrackAction.TwoStageUpdateEnd:
                    // restore-update only when target matches active track in player
                    if (Player?.ActiveTrack?.FullPath == m.Value.FullPath)
                    {
                        Player.Restore();
                    }
                    break;
                default:
                    // ignore
                    break;
            }
        });
    }
    
    public PlayerSession ExportPlayerSession()
    {
        var currentSession = Player.ExportPartialSession();
        currentSession.ActiveNodes = Explorer.ExportActiveNodes().ToArray();
        return currentSession;
    }
    
    partial void OnLyricEditModeChanged(bool value)
    {
        if (value)
        {
            if (Player.ActiveTrack != null)
            {
                // try to pull SYNC lyrics first
                var sync = Player.ActiveTrack.Lyrics.GetRawText(true);
                if (!string.IsNullOrEmpty(sync))
                {
                    EditableLyricsText = sync;
                }
                else
                {
                    EditableLyricsText = Player.ActiveTrack.Lyrics.GetRawText(false);
                }
            }
        }
        else
        {
            EditableLyricsText = string.Empty;
        }
    }
    
    [RelayCommand]
    private void SetMainWindowTitle(string? selectedNode)
    {
        WindowTitle = !string.IsNullOrWhiteSpace(selectedNode) 
            ? $"{DefaultTitle} - {selectedNode}" 
            : DefaultTitle;
    }
    
    [RelayCommand]
    private void TableRowOnDoubleClick(Track? track)
    {
        if (track != null)
        {
            // clone to avoid duplicating states in the future
            var clones = TrackList.SortedActiveAlbum;
            var targetTrack = clones.First(x => x.FullPath == track.FullPath);
            
            Player.BuildQueue(clones, targetTrack);
            
            Player.SetActiveTrack(targetTrack);
        }
    }
    
    [RelayCommand]
    private async Task LocateOnLocalDisk(Track? track)
    {
        if (track != null && !string.IsNullOrWhiteSpace(track.FullPath))
        {
            if (await Explorer.TryLocateAsync(track))
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    TrackList.VisualSelectTrack(track);
                }, DispatcherPriority.Background);
            }
        }
    }
    
    [RelayCommand]
    private async Task UpdateActiveTrackLyrics()
    {
        if (Player.ActiveTrack != null)
        {
            var format = TrackLyrics.DetectFormat(Player.ActiveTrack.FullPath);
            
            // special case: user wiped lyrics clean
            if (format == LyricsInfo.LyricsFormat.OTHER)
            {
                // determine what was actually deleted (what kind of lyrics)
                if (Player.ActiveTrack.Lyrics.SyncedLyrics != null)
                {
                    format = LyricsInfo.LyricsFormat.LRC;
                }
                else
                {
                    // CASE: Player.ActiveTrack.Lyrics.UnsyncedLyrics != null
                    format = LyricsInfo.LyricsFormat.UNSYNCHRONIZED;
                }
            }
            
            Player.ActiveTrack.Lyrics.Merge(format, EditableLyricsText);
            
            if (File.Exists(Player.ActiveTrack.FullPath))
            {
                try
                {
                    var atlTrack = new ATL.Track(Player.ActiveTrack.FullPath);
                    
                    atlTrack.Lyrics.Clear();
                    foreach (var info in Player.ActiveTrack.Lyrics.GetAtlLyricsInfo())
                    {
                        atlTrack.Lyrics.Add(info);
                    }
                    
                    // pass changes upstream before attempting file write (file could be busy by Player)
                    WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateBegin, Player.ActiveTrack));
                    
                    await atlTrack.SaveAsync();
                }
                catch (Exception ex)
                {
                    Log.Write(LogType.ERROR,
                        $"[MainViewModel] Failed to write into file '{Player.ActiveTrack}', exception: '{ex.Message}'");
                }
                finally
                {
                    WeakReferenceMessenger.Default.Send(new TrackNotificationMessage(TrackAction.TwoStageUpdateEnd, Player.ActiveTrack));
                }
            }
        }
    }
}