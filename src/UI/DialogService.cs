using LunaPlayer.Playback;
using LunaPlayer.UI.Services;
using LunaPlayer.UI.Services.Dialogs;
using LunaPlayer.Playlist;
using LunaPlayer.Application;
using LunaPlayer.Actions;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;
using LunaPlayer.UI.Equalizer;
using WxSharp;
using SharedDownloads = LunaPlayer.Downloads;

namespace LunaPlayer.UI;

/// <summary>Routes dialog requests to the feature services and owns their lifetimes.</summary>
///
/// <remarks>
/// Dialogs are parented to the active top-level window, not always the main one: a dialog opened from inside
/// another - the Preferences window's "download components" button is the case in point - must be a child of
/// that window, or closing it hands activation back to a disabled window and the player looks hung. Falls
/// back to the main frame when nothing is active (startup, or when Luna is not foreground).
/// </remarks>
internal sealed class DialogService : IDialogService, IDisposable
{
    private readonly PlaylistsDialogs _playlists;
    private readonly SpotifyDialogs _spotify;
    private readonly RadioDialogs _radio;
    private readonly AudioDialogs _audio;
    private readonly PlaybackDialogs _playback;
    private readonly SelectionsDialogs _selections;
    private readonly YouTubeDialogs _youtube;
    private readonly IptvDialogs _iptv;
    private readonly EqualizerDialogs _equalizer;
    private readonly ConversionDialogs _conversion;
    private readonly RecordingDialogs _recording;
    private readonly PreferencesDialogs _preferences;
    private readonly InformationDialogs _information;
    private readonly Frame _frame;
    private readonly IApplicationDispatcher _dispatcher;
    private Subsonic.BrowserDialog? _musicServers;
    private Subsonic.SongActions? _musicItems;
    private readonly HashSet<LunaPlayer.UI.Controls.ProgressView> _progressWindows = [];
    private bool? _toastNotificationsAvailable;
    private bool _disposed;
    private LunaPlayer.Media.Discs.DiscFormat _lastDiscFormat;

    internal DialogService(
        Frame frame, IApplicationDispatcher dispatcher,
        LunaPlayer.Recording.AudioCatalog catalog, LunaPlayer.UI.Services.GlobalShortcuts globalShortcuts,
        Action<ActionId> requestAction)
    {
        _frame = frame; _dispatcher = dispatcher;
        var context = new DialogContext(frame, dispatcher, catalog, globalShortcuts, requestAction, this);
        _playlists = new PlaylistsDialogs(context);
        _spotify = new SpotifyDialogs(context);
        _radio = new RadioDialogs(context);
        _audio = new AudioDialogs(context);
        _playback = new PlaybackDialogs(context);
        _selections = new SelectionsDialogs(context);
        _youtube = new YouTubeDialogs(context);
        _iptv = new IptvDialogs(context);
        _equalizer = new EqualizerDialogs(context);
        _conversion = new ConversionDialogs(context);
        _recording = new RecordingDialogs(context);
        _preferences = new PreferencesDialogs(context);
        _information = new InformationDialogs(context);

    }

    public void ShowMusicServers(LunaPlayer.Subsonic.Servers.Connections connections, Player player, LunaPlayer.Downloads.DownloadQueue downloads,
        Action showQueue, Action<string> speak, ShortcutSettings shortcuts)
    {
        if (_musicServers?.IsDisposed == true) _musicServers = null;
        _musicServers ??= new Subsonic.BrowserDialog(connections, player, _dispatcher, this, downloads, showQueue, speak, shortcuts);
        _musicServers.Show();
    }
    public void RefreshMusicServers() => _musicServers?.Profiles();
    public void MusicServerContentChanged(Guid server) => _musicServers?.ContentChanged(server);
    public void MusicServerStatus(Guid server, Exception? error) => _musicServers?.ConnectionStatus(server, error);

    public string? ChooseDownloadDestination(string fileName)
    {
        // Translators: Title of the native save dialog for downloading the current online file.
        using var dialog = new FileDialog(DialogParent, message: Tr("Download file"),
            directory: Paths.DefaultDownloadsDirectory, fileName: fileName, wildcard: "*.*", style: FileDialogStyle.Save);
        return dialog.ShowModal() == StandardId.Ok ? dialog.Path : null;
    }

    private Window DialogParent => Wx.GetActiveWindow() ?? _frame;

    public LunaPlayer.UI.Discs.DiscSelection? ChooseDisc(string initialDirectory)
    {
        using var dialog = new DirDialog(DialogParent,
            // Translators: Title of the native folder picker for DVD-Video and DVD-Audio playback.
            message: Tr("Open DVD"), defaultPath: initialDirectory, style: DirDialogStyle.DirMustExist);
        using var hook = new LunaPlayer.UI.Discs.Picker(dialog, _lastDiscFormat);
        if (!dialog.SetCustomizeHook(hook)) throw new PlatformNotSupportedException("DVD dialog customization requires Windows.");
        if (dialog.ShowModal() != StandardId.Ok) return null;
        var result = hook.TakeSelection(dialog.Path);
        if (result is not null) _lastDiscFormat = result.Format;
        return result;
    }

    public LunaPlayer.UI.Contracts.FileSelection? ChooseFile(string initialDirectory)
    {
        // Translators: Extra Open File filter for Luna playlist documents; keep JSON and the wildcard unchanged.
        var jsonFilter = Tr("JSON playlists (*.json)|*.json");
        using var dialog = new FileDialog(DialogParent, message: "", directory: initialDirectory, wildcard: MediaLibrary.DialogWildcard + "|" + jsonFilter, style: FileDialogStyle.DefaultOpen);
        return dialog.ShowModal() == StandardId.Ok ? new(dialog.Path, dialog.Directory) : null;
    }
    public string? ChooseFolder(string initialDirectory, string message = "")
    {
        using var dialog = new DirDialog(DialogParent, message: message, defaultPath: initialDirectory, style: DirDialogStyle.DirMustExist);
        return dialog.ShowModal() == StandardId.Ok ? dialog.Path : null;
    }
    public string? PromptText(string message, string caption, string value = "")
    { using var dialog = new TextEntryDialog(DialogParent, message, caption, value); return dialog.ShowModal() == StandardId.Ok ? dialog.Value : null; }
    public void ShowMidiWarning() => _preferences.ShowMidiWarning();
    public bool Confirm(string message, bool ownerOnly = false) => Messages.Show(message, MessageBoxStyle.YesNo | MessageBoxStyle.IconWarning, DialogParent, ownerOnly) == MessageBoxStyle.Yes;
    public void ShowInfo(string message) => Messages.Show(message, MessageBoxStyle.Ok | MessageBoxStyle.IconInformation, DialogParent);
    public void ShowMainInfo(string message) => Messages.Show(message, MessageBoxStyle.Ok | MessageBoxStyle.IconInformation, _frame);
    public void ShowMainSuccess(string message) => Messages.Success(message, _frame);
    public void ShowWarning(string message) => Messages.Show(message, MessageBoxStyle.Ok | MessageBoxStyle.IconWarning, DialogParent);
    public void ShowError(string message, bool ownerOnly = false) => Messages.Show(message, MessageBoxStyle.Ok | MessageBoxStyle.IconError, DialogParent, ownerOnly);
    public void ShowMainError(string message) => Messages.Show(message, MessageBoxStyle.Ok | MessageBoxStyle.IconError, _frame);
    public void ShowNotification(string title, string message)
    {
        // wxWidgets falls back to a notification-area icon for balloon messages. Luna never owns a tray
        // icon, so use the Windows toast implementation only and fall back to an ordinary accessible box.
        _toastNotificationsAvailable ??= NotificationMessage.UseToasts(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                AppInfo.Name, $"{AppInfo.Name}.lnk"),
            AppInfo.AppUserModelId);
        if (!_toastNotificationsAvailable.Value
            || !new NotificationMessage(title, message).Show())
            ShowInfo(message);
    }
    public LunaPlayer.UI.Contracts.IProgressView BeginProgress(string title, string message, bool proportional, bool detailed, bool modal = true)
    {
        var progress = new LunaPlayer.UI.Controls.ProgressView(modal ? DialogParent : null, title, message, proportional, detailed, modal);
        progress.Closed += closed => _progressWindows.Remove(closed);
        _progressWindows.Add(progress);
        return progress;
    }

    /// <summary>Tears down retained dialogs before the main frame that owns them is destroyed.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _musicItems?.Dispose();
        foreach (var progress in _progressWindows.ToArray()) progress.Dispose();
        _musicServers?.Dispose();
        _recording.Dispose();
        _playlists.Dispose(); _spotify.Dispose(); _radio.Dispose(); _youtube.Dispose();
    }
    public void EditPlaylist(Document document, Action<string> speak, Func<Document, bool> save, Action saved, bool metadataOnly = false)
        => _playlists.EditPlaylist(document, speak, save, saved, metadataOnly);
    internal bool TryClosePlaylistEditors() => _playlists.TryCloseEditors();
    public void ManagePlaylists(IReadOnlyList<Document> documents, Action<LunaPlayer.UI.Playlists.PlaylistRequest> request) => _playlists.ManagePlaylists(documents, request);
    public void RefreshPlaylists(IReadOnlyList<Document> documents, Guid? selectedId = null) => _playlists.RefreshPlaylists(documents, selectedId);
    public string[] ChoosePlaylistFiles() => _playlists.ChoosePlaylistFiles();
    public string? ChoosePlaylistDestination() => _playlists.ChoosePlaylistDestination();
    public Spotify.DialogOutcome ShowSpotifyBrowser(LunaPlayer.Spotify.Catalog catalog,
        LunaPlayer.Spotify.Auth auth, SpotifySettings settings, Action<string> speak,
        Spotify.DialogOutcome? playback = null) => _spotify.ShowSpotifyBrowser(catalog, auth, settings, speak, playback);
    public LunaPlayer.Radio.StationView? ShowRadioBrowser(LunaPlayer.Radio.Browsing state,
        LunaPlayer.Radio.Catalog catalog, LunaPlayer.Radio.Library library, Action<string> speak,
        IClipboardService clipboard, bool returnToStation) => _radio.ShowRadioBrowser(state, catalog, library, speak, clipboard, returnToStation);
    public int? ChooseAudioDevice(IReadOnlyList<string> descriptions, int selectedIndex) => _audio.ChooseAudioDevice(descriptions, selectedIndex);
    public int? ChooseAudioTrack(IReadOnlyList<string> labels, int selectedIndex) => _audio.ChooseAudioTrack(labels, selectedIndex);
    public string? ChooseSubtitleFile() => _playback.ChooseSubtitleFile();
    public string? PromptSubtitleUrl() => _playback.PromptSubtitleUrl();
    public double? ChooseTime(double duration, double elapsed) => _playback.ChooseTime(duration, elapsed);
    public LunaPlayer.UI.Playback.SleepTimerDialogResult? ChooseSleepTimer(LunaPlayer.UI.Playback.SleepTimerRequest initial, bool armed, string? statusText) => _playback.ChooseSleepTimer(initial, armed, statusText);
    public double? ChooseSelectionTime(string title, string prompt, double duration, double elapsed) => _selections.ChooseSelectionTime(title, prompt, duration, elapsed);
    public string? ChooseSelectionDestination(string source, bool video) => _selections.ChooseSelectionDestination(source, video);
    public LunaPlayer.UI.Selections.SelectionSaveOptions? ChooseSelectionBatch(string source, bool video) => _selections.ChooseSelectionBatch(source, video);
    public bool ConfirmCloseWithDownloads() => _youtube.ConfirmCloseWithDownloads();
    public LunaPlayer.UI.YouTube.YouTubeLinkKind? ChooseYouTubeLinkKind() => _youtube.ChooseYouTubeLinkKind();
    public LunaPlayer.UI.YouTube.YouTubeSearchRequest? SearchYouTube(LunaPlayer.UI.YouTube.YouTubeSearchPrompt prompt) => _youtube.SearchYouTube(prompt);
    public void ManageFavorites(IReadOnlyList<LunaPlayer.UI.YouTube.FavoriteListItem> favorites, Action<LunaPlayer.UI.YouTube.FavoriteRequest> request) => _youtube.ManageFavorites(favorites, request);
    public void RefreshFavorites(IReadOnlyList<LunaPlayer.UI.YouTube.FavoriteListItem> favorites, string? selectedId = null) => _youtube.RefreshFavorites(favorites, selectedId);
    public void CloseFavorites() => _youtube.CloseFavorites();
    public void EditFavorite(string caption, LunaPlayer.UI.YouTube.FavoriteDraft value, Action<LunaPlayer.UI.YouTube.FavoriteDraft?> completed) => _youtube.EditFavorite(caption, value, completed);
    public LunaPlayer.UI.YouTube.ResultChoice? ShowYouTubeResults(LunaPlayer.UI.YouTube.YouTubeResultsPrompt prompt) => _youtube.ShowYouTubeResults(prompt);
    public bool OfferYouTubeComponents() => _youtube.OfferYouTubeComponents();
    public LunaPlayer.YouTube.Download.OptionsResult? ShowDownloadOptions(LunaPlayer.YouTube.Download.Request defaults) => _youtube.ShowDownloadOptions(defaults);
    public void ShowDownloadQueue(
        SharedDownloads.DownloadQueue queue,
        Func<IReadOnlyList<string>, string?> addLinks,
        Action start) => _youtube.ShowDownloadQueue(queue, addLinks, start);
    public void ShowDownloadProgress(
        SharedDownloads.DownloadQueue queue,
        Guid itemId) => _youtube.ShowDownloadProgress(queue, itemId);
    internal void CloseDownloadProgressWindows() => _youtube.CloseDownloadProgressWindows();
    public void ShowVideoDescription(string title, string description) => _youtube.ShowVideoDescription(title, description);
    public LunaPlayer.UI.Iptv.IptvSourceRequest? ManageIptvSources(IReadOnlyList<LunaPlayer.UI.Iptv.IptvSourceListItem> sources, string selectedId) => _iptv.ManageIptvSources(sources, selectedId);
    public LunaPlayer.Iptv.IptvSourceDraft? EditIptvSource(string caption, LunaPlayer.Iptv.IptvSourceDraft value) => _iptv.EditIptvSource(caption, value);
    public int? BrowseChannels(LunaPlayer.UI.Iptv.ChannelBrowserPrompt prompt) => _iptv.BrowseChannels(prompt);
    public LunaPlayer.UI.Equalizer.EqualizerEditResult? EditEqualizerPreset(LunaPlayer.UI.Equalizer.EqualizerEditContext context) => _equalizer.EditEqualizerPreset(context);
    public bool ManageEqualizerPresets(LunaPlayer.Equalizer.Library library) => _equalizer.ManageEqualizerPresets(library);
    public ConversionRequest? ShowMediaConverter(IReadOnlyList<string>? initialFiles = null) => _conversion.ShowMediaConverter(initialFiles);
    public ConversionOutcome? RunConversion(
        Func<Action<ConversionProgress>, CancellationToken, ConversionOutcome> work) => _conversion.RunConversion(work);
    public void ShowConversionReport(string title, string message, string details) => _conversion.ShowConversionReport(title, message, details);
    public void ShowRecording(
        LunaPlayer.Recording.AudioCatalog catalog, LunaPlayer.Recording.RecordingSources sources, LunaPlayer.Recording.RecordingEngine engine) => _recording.ShowRecording(catalog, sources, engine);
    public Settings? EditPreferences(Settings settings, LunaPlayer.UI.Preferences.PrefsOps operations, Action<string> speakHelp,
        bool openSpotifyCredentials = false) => _preferences.EditPreferences(settings, operations, speakHelp, openSpotifyCredentials);
    public void ShowAbout() => _information.ShowAbout();
    public bool OfferAppUpdate(LunaPlayer.UI.Updates.AppUpdatePrompt prompt) => _information.OfferAppUpdate(prompt);
    public LunaPlayer.UI.Bookmarks.BookmarkManagementRequest? ManageBookmarks(IReadOnlyList<LunaPlayer.UI.Bookmarks.BookmarkListItem> bookmarks) => _information.ManageBookmarks(bookmarks);
    public LunaPlayer.UI.Playlists.OpenedFilesRequest? ChooseOpenedFile(int count, Func<int, string> nameAt, int selectedIndex) => _information.ChooseOpenedFile(count, nameAt, selectedIndex);
    public LunaPlayer.UI.Playlists.OpenedFilesRequest? ChooseOpenedFile(int count, Func<int, string> nameAt, int selectedIndex, IReadOnlyList<string> paths)
        => _information.ChooseOpenedFile(count, nameAt, selectedIndex,
            index => index >= 0 && index < paths.Count ? _musicItems?.Menu(paths[index]) : null);
    public void ConfigureMusicServerItems(LunaPlayer.Subsonic.Servers.Connections connections, Player player,
        LunaPlayer.Downloads.DownloadQueue downloads, Action<string> speak)
    { _musicItems?.Dispose(); _musicItems = new(null, connections, player, _dispatcher, downloads, this, speak); }
    public void ActOnServerSong(string path, Subsonic.SongAction action, double? position = null)
        => _musicItems?.Execute(path, action, position);
    public void EditServerItem(string path, LunaPlayer.UI.Playlists.OpenedFilesAction action) => _musicItems?.Execute(path, action);
    public void ShowTextInfo(string title, string text) => _information.ShowTextInfo(title, text);
}
