using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWaffle.Desktop.Models;
using MusicWaffle.Desktop.Services;
using MusicWaffle.Desktop.ViewModels.FileManagement;
using MusicWaffle.Desktop.ViewModels.Playback;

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
        
        // try to load last active node
        // on success it will also trigger 'Explorer.FilesLoaded' event
        //TODO: med: remember and try to restore ALL expanded nodes
        // -- but don't change existing logic: return true|false only if last active node was 
        if (!Explorer.TrySetActiveNode(session.ActiveTreeNodeFullPath))
        {
            // on failure: manually dismiss last active
            SessionRestored = true;
            session.ActiveTreeNodeFullPath = string.Empty;
            session.DismissActive();
            Player.LoadSession(session);
        }

        Player.PropertyChanged += (sender, args) =>
        {
            if (args.PropertyName == nameof(Player.ActiveTrack))
            {
                TrackList.SyncActiveTrack(Player.ActiveTrack!);
            }
        };
        
        // update table when files finish loading and pass them along the pipeline
        Explorer.FilesLoaded += tracks =>
        {
            var list = tracks.ToList();
            
            if (!SessionRestored)
            {
                SessionRestored = true;
                session.ReconcileState(list);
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
    }
    
    public PlayerSession ExportPlayerSession()
    {
        var currentSession = Player.ExportPartialSession();
        currentSession.ActiveTreeNodeFullPath = Explorer.SelectedNode?.FullPath ?? string.Empty;
        return currentSession;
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
            Player.BuildQueue(TrackList.SortedActiveAlbum, track);
            
            Player.SetActiveTrack(track);
        }
    }
}