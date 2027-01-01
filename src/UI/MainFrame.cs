using LunaPlayer.Actions;
using LunaPlayer.Application;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Equalizer;
using LunaPlayer.Recording;
using System.Runtime.InteropServices;
using WxSharp;

namespace LunaPlayer.UI;

/// <summary>The main window: frame, transport buttons, and lifetime. Menu state lives in MenuController and
/// keyboard input in WindowInput; this forwards IMenuState calls and input events to them.</summary>
internal sealed partial class MainFrame : IMainView
{
    private readonly Frame _frame;
    private BoxSizer? _body;
    private readonly List<Bitmap> _transportBitmaps = [];
    private readonly Controls.VideoSurface? _videoSurface;
    private readonly List<Controls.CustomBitmapButton> _transportButtons = [];
    private LunaPlayer.UI.Controls.CustomBitmapButton? _playButton;
    private Bitmap? _playBitmap;
    private Bitmap? _pauseBitmap;
    private MenuController? _menus;
    private WindowInput? _input;
    private IApplicationDispatcher? _dispatcher;
    private LunaPlayer.Recording.AudioCatalog? _catalog;
    private DialogService? _dialogs;
    private bool _disposed;
    private bool _closing;
    private bool _closeFinished;
    private Task? _shutdownTask;
    private ToolBar? _toolbar;
    private Controls.ToolBarVisual? _toolbarVisual;
    private StatusBar? _statusBar;
    private Controls.StatusBarVisual? _statusVisual;
    private readonly string[] _statusText = new string[8];
    private Services.AppearanceService? _appearance;
    private PlaybackStatus? _lastStatus;
    private AppearanceSettings _appearanceSettings = new();
    // The title last handed to the frame, so an unchanged one is not set again: every set is a name-change
    // event a screen reader reads out, and repeating the same text would announce it for nothing.
    private string _windowTitle = AppInfo.Name;

    /// <summary>Creates only the top-level window. Its menus and controls are added after the window has
    /// been shown, so native and configuration startup work cannot delay the first visible frame.</summary>
    internal MainFrame(bool startMaximized, VideoLayout videoLayout = VideoLayout.CurrentWindow)
    {
        _frame = new Frame(title: AppInfo.Name, size: new Size(1000, 240));
        if (videoLayout == VideoLayout.SeparateArea)
        {
            _body = new BoxSizer(Orientation.Vertical);
            _videoSurface = new Controls.VideoSurface(_frame);
            _body.Add(_videoSurface, proportion: 1, flags: SizerFlags.Expand);
            _frame.SetSizer(_body);
        }
        // The themed window background rather than the grey a frame paints by default, so the main window
        // follows the chosen light/dark/high-contrast appearance. Asked of the system (not hard-coded), so
        // it is already the dark colour when dark mode is on.
        _frame.BackgroundColour = SystemSettings.GetColour(SystemColour.Window);
        _frame.Closing += OnClosing;
        if (startMaximized)
            _frame.Maximize();
    }

    /// <param name="dispatcher">Handed on to the windows that fetch things in the background - the
    /// recording window asks Windows for its devices and its encoders - so they post their answers back
    /// through the same guarded path as everything else.</param>
    internal void Initialize(
        ShortcutManager shortcuts,
        IReadOnlyList<ActionDefinition> actions,
        IApplicationDispatcher dispatcher,
        LunaPlayer.Recording.AudioCatalog catalog,
        IReadOnlyList<PresetEntry> presets,
        LunaPlayer.UI.Playlists.RecentMenuState recents,
        AppearanceSettings? appearance = null)
    {
        if (_input is not null)
            return;
        _dispatcher = dispatcher;
        _catalog = catalog;
        var visual = appearance ?? new AppearanceSettings();
        _appearance = new Services.AppearanceService(App.Current!, dispatcher, visual);
        if (_videoSurface is not null)
            // Translators: Accessible name of the dedicated video display area.
            _videoSurface.Name = Tr("Video area");
        // The window and taskbar icon, the same V2 moon-and-play mark embedded in the executable. Guarded so
        // a missing or unreadable asset file can never stop the window from opening.
        try
        {
            _frame.SetIcon(new Icon(Path.Combine(Paths.IconsDirectory, "LunaPlayer.ico")));
        }
        catch (Exception)
        {
            // A missing or unreadable optional icon must never prevent the main window from opening.
        }
        var menus = new MenuController(_frame, actions, shortcuts, presets, recents);
        _menus = menus;
        var input = new WindowInput(_frame, menus, shortcuts);
        _input = input;
        _toolbar = _frame.CreateToolBar(ToolBarStyle.Horizontal | ToolBarStyle.Text | ToolBarStyle.NoIcons);
        // Translators: Accessible name of the main-window toolbar.
        _toolbar.Name = Tr("Main toolbar");
        _toolbar.AddTool(menus.CommandIds[ActionId.OpenFile],
            // Translators: Main-window toolbar command for opening a file.
            Tr("Open file"),
            // Translators: Tooltip for the Open file toolbar command.
            Tr("Open a media file"));
        _toolbar.AddTool(menus.CommandIds[ActionId.OpenFolder],
            // Translators: Main-window toolbar command for opening a folder.
            Tr("Open folder"),
            // Translators: Tooltip for the Open folder toolbar command.
            Tr("Open a folder of media files"));
        _toolbar.AddSeparator();
        _toolbar.AddTool(menus.CommandIds[ActionId.OpenPreferences],
            // Translators: Main-window toolbar command for Preferences.
            Tr("Preferences"),
            // Translators: Tooltip for the Preferences toolbar command.
            Tr("Change player settings"));
        _statusBar = _frame.CreateStatusBar(8);
        // Translators: Accessible name of the status bar containing playback details.
        _statusBar.Name = Tr("Playback status");
        _statusVisual = new Controls.StatusBarVisual(_statusBar);
        _statusBar.Bind(WxEvents.SizeChanged, (_, args) =>
        {
            if (_lastStatus is not null) SetPlaybackStatus(_lastStatus);
            args.Skip();
        });
        _frame.StatusBarPane = -1;
        // The transport buttons show the control icons rather than text. They sit directly on the frame, not
        // on a wxPanel: a panel with no keyboard-focusable children becomes the focus target when the window
        // opens, and a screen reader announces "panel" on every launch. Each is a LunaPlayer.UI.Controls.CustomBitmapButton, which
        // draws only its icon, keeps a spoken name through its label, and declines focus so the window's
        // controls are reached through the menus and shortcut keys rather than Tab. The grey a bare frame
        // would paint is handled by the themed background set above.
        var controls = Paths.IconsDirectory;
        Bitmap LoadControl(string name) => new(Path.Combine(controls, name + ".png"));
        var previousBitmap = LoadControl("previous");
        var rewindBitmap = LoadControl("rewind");
        var playBitmap = LoadControl("play");
        _playBitmap = playBitmap;
        var pauseBitmap = LoadControl("pause");
        _pauseBitmap = pauseBitmap;
        var forwardBitmap = LoadControl("forward");
        var nextBitmap = LoadControl("next");
        // Held for the button lifetime: the Play button swaps between play and pause, and keeping every
        // bitmap alive until the frame goes avoids disposing one a button still draws.
        _transportBitmaps.AddRange(
            [previousBitmap, rewindBitmap, playBitmap, pauseBitmap, forwardBitmap, nextBitmap]);

        // Translators: Spoken name of the main-window button that plays the previous track. The button shows an icon, not this text.
        var previousButton = new LunaPlayer.UI.Controls.CustomBitmapButton(_frame, previousBitmap, Tr("Previous"));
        // Translators: Spoken name of the main-window button that steps playback backward. The button shows an icon, not this text.
        var rewindButton = new LunaPlayer.UI.Controls.CustomBitmapButton(_frame, rewindBitmap, Tr("Rewind"));
        // Translators: Spoken name of the main-window button that starts playback. It becomes Pause while playing. The button shows an icon, not this text.
        var playButton = new LunaPlayer.UI.Controls.CustomBitmapButton(_frame, playBitmap, Tr("Play"));
        _playButton = playButton;
        // Translators: Spoken name of the main-window button that steps playback forward. The button shows an icon, not this text.
        var forwardButton = new LunaPlayer.UI.Controls.CustomBitmapButton(_frame, forwardBitmap, Tr("Forward"));
        // Translators: Spoken name of the main-window button that plays the next track. The button shows an icon, not this text.
        var nextButton = new LunaPlayer.UI.Controls.CustomBitmapButton(_frame, nextBitmap, Tr("Next"));
        _transportButtons.AddRange([previousButton, rewindButton, playButton, forwardButton, nextButton]);

        var buttonSizer = new BoxSizer(Orientation.Horizontal);
        buttonSizer.Insert(0, previousButton, flags: SizerFlags.All, border: 5);
        buttonSizer.Add(rewindButton, flags: SizerFlags.All, border: 5);
        buttonSizer.Add(playButton, flags: SizerFlags.All, border: 5);
        buttonSizer.Add(forwardButton, flags: SizerFlags.All, border: 5);
        buttonSizer.Add(nextButton, flags: SizerFlags.All, border: 5);

        if (_body is null)
        {
            _body = new BoxSizer(Orientation.Vertical);
            _frame.SetSizer(_body);
        }
        _body.Add(buttonSizer, flags: SizerFlags.AlignCenterHorizontal | SizerFlags.All, border: 15);
        ApplyAppearance(visual);

        previousButton.Click += (_, _) => input.Request(ActionId.PreviousTrack);
        rewindButton.Click += (_, _) => input.Request(ActionId.SeekBackward);
        playButton.Click += (_, _) => input.Request(ActionId.PlayPause);
        forwardButton.Click += (_, _) => input.Request(ActionId.SeekForward);
        nextButton.Click += (_, _) => input.Request(ActionId.NextTrack);
        menus.SetMediaLoaded(false);
    }
    // Input events are raised by WindowInput and forwarded here; CloseRequested is the window's own.
    public event Action<ActionId>? ActionRequested
    {
        add => Input.ActionRequested += value;
        remove => Input.ActionRequested -= value;
    }
    public event Action<string?>? EqualizerPresetRequested
    {
        add => Input.EqualizerPresetRequested += value;
        remove => Input.EqualizerPresetRequested -= value;
    }
    public event Action<int?>? SubtitleTrackRequested
    {
        add => Input.SubtitleTrackRequested += value;
        remove => Input.SubtitleTrackRequested -= value;
    }
    public event Action<int>? ChapterRequested
    {
        add => Input.ChapterRequested += value;
        remove => Input.ChapterRequested -= value;
    }
    public void SetChapterState(IReadOnlyList<LunaPlayer.UI.Menus.ChapterMenuEntry> entries, int? current, bool stop, bool audiobook)
        => Menus.SetChapterState(entries, current, stop, audiobook);

    public event Action<LunaPlayer.UI.Playlists.RecentCommand>? RecentRequested
    {
        add => Input.RecentRequested += value;
        remove => Input.RecentRequested -= value;
    }
    public event Func<bool>? EscapePressed
    {
        add => Input.EscapePressed += value;
        remove => Input.EscapePressed -= value;
    }
    public event Func<bool>? CloseConfirmationRequested;
    public event Func<Task>? CloseRequested;

    public nint NativeHandle => _frame.NativeHandle;
    internal nint VideoHandle => _videoSurface?.NativeHandle ?? _frame.NativeHandle;

    public void Show()
    {
        _frame.Show();
        // wxWidgets normally leaves the first paint in the event queue. Force the lightweight shell to draw
        // now, before menu construction or any service completion callback can occupy the UI thread.
        _frame.Update();
    }

    public void Close() => _frame.Close();

    public void RestoreAndRaise()
    {
        _frame.Iconize(false);
        _frame.Raise();
    }

    public void SetPlaying(bool isPlaying)
    {
        var playButton = PlayButton;
        playButton.SetBitmap(isPlaying ? _pauseBitmap! : _playBitmap!);
        playButton.Label = isPlaying
            // Translators: Spoken name of the play/pause button while a track is playing, so the key pauses it.
            ? Tr("Pause")
            // Translators: Spoken name of the play/pause button while playback is stopped or paused.
            : Tr("Play");
    }

    public void SetWindowTitle(string title)
    {
        if (string.Equals(title, _windowTitle, StringComparison.Ordinal)) return;
        _windowTitle = title;
        _frame.Title = title;
    }

    public void ApplyAppearance(AppearanceSettings settings)
    {
        _appearanceSettings = settings.Copy();
        _appearance?.Update(settings);
        ShowChrome();
        if (settings.UseCustomColors && _toolbar is not null)
            _toolbarVisual ??= new Controls.ToolBarVisual(_frame, _toolbar);
        _toolbarVisual?.Enable(settings.UseCustomColors);
        _toolbar?.Realize();
        _statusVisual?.Show(settings.UseCustomColors);
        _frame.Layout();
        if (_lastStatus is not null) SetPlaybackStatus(_lastStatus);
    }

    public void SetPlaybackStatus(PlaybackStatus status)
    {
        _lastStatus = status;
        if (_statusBar is null) return;
        string[] fields =
        [
            // Translators: Status-bar title when no media has been opened.
            status.Title.Length > 0 ? status.Title : Tr("No file open"),
            status.State,
            // Translators: Playback times in the status bar, formatted as minutes:seconds or hours:minutes:seconds.
            TrFormat("Elapsed: {time}", StatusTime(status.Elapsed)),
            // Translators: Time remaining in the current track.
            TrFormat("Remaining: {time}", StatusTime(status.Remaining)),
            // Translators: Total duration of the current track.
            TrFormat("Duration: {time}", StatusTime(status.Duration)),
            // Translators: Current file number and the number of entries in the playlist.
            TrFormat("Files: {current}/{total}", status.FileIndex, status.FileCount),
            // Translators: Current playback volume as a percentage.
            TrFormat("Volume: {value}%", status.Volume.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture)),
            // Translators: Current playback speed as a multiplier.
            TrFormat("Speed: {value}×", status.Speed.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture)),
        ];
        for (var index = 0; index < fields.Length; index++)
            if (_statusText[index] != fields[index])
            {
                _statusText[index] = fields[index];
                _statusBar.SetText(fields[index], index);
            }
        var widths = new int[fields.Length];
        for (var index = 1; index < widths.Length; index++)
            widths[index] = -(_statusBar.GetTextExtent(fields[index]).Size.Width + 20);
        var compact = -widths.Skip(1).Sum() + 180 > _frame.ClientSize.Width;
        string[] display = compact
            ? [fields[0], fields[1], StatusTime(status.Elapsed),
                status.Remaining is { } remaining && double.IsFinite(remaining) ? "−" + StatusTime(remaining) : "--:--",
                StatusTime(status.Duration), $"{status.FileIndex}/{status.FileCount}",
                status.Volume.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture) + "%",
                status.Speed.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture) + "×"]
            : fields;
        if (compact)
            for (var index = 1; index < widths.Length; index++)
                widths[index] = -(_statusBar.GetTextExtent(display[index]).Size.Width + 20);
        // Proportional fields always fit, including large fonts and narrow windows.
        widths[0] = -Math.Max(180, _frame.ClientSize.Width + widths.Skip(1).Sum());
        _frame.SetStatusWidths(widths);
        _statusVisual?.Show(_appearanceSettings.UseCustomColors || compact);
        _statusVisual?.SetFields(fields, display);
    }

    private static string StatusTime(double? seconds)
    {
        if (seconds is not { } value || !double.IsFinite(value)) return "--:--";
        var time = TimeSpan.FromSeconds(Math.Max(0, value));
        return time.TotalHours >= 1 ? $"{(long)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    public void SetFullScreen(bool fullScreen)
    {
        _frame.ShowFullScreen(fullScreen, FullScreenStyle.All);
        ShowChrome();
        if (_videoSurface is not null)
            foreach (var button in _transportButtons) button.Show(!fullScreen);
        _frame.Layout();
        Menus.SetFullScreenChecked(fullScreen);
    }

    private void ShowChrome()
    {
        _toolbar?.Show(!_frame.IsFullScreen && _appearanceSettings.ShowToolbar);
        _statusBar?.Show(!_frame.IsFullScreen && _appearanceSettings.ShowStatusBar);
        RaiseChrome();
    }

    private void RaiseChrome()
    {
        if (_frame.IsFullScreen) return;
        // Keep windowed video behind the bars without activating the player or moving keyboard focus.
        if (_appearanceSettings.ShowToolbar && _toolbar is not null)
            _ = SetWindowPos(_toolbar.NativeHandle, 0, 0, 0, 0, 0, 0x0013);
        if (_appearanceSettings.ShowStatusBar && _statusBar is not null)
            _ = SetWindowPos(_statusBar.NativeHandle, 0, 0, 0, 0, 0, 0x0013);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    public bool IsFullScreen => _frame.IsFullScreen;

    /// <summary>Dialogs, built lazily and parented to this window.</summary>
    public IDialogService Dialogs => _dialogs ??= new DialogService(
        _frame, _dispatcher!, _catalog!, Input.GlobalShortcuts, Input.Request);

    public bool ApplyGlobalShortcuts(ShortcutManager shortcuts) => Input.ApplyGlobalShortcuts(shortcuts);

    public void ApplyShortcuts(ShortcutManager shortcuts)
    {
        Menus.ApplyShortcuts(shortcuts);
        Input.ApplyAccelerators(shortcuts);
    }
    public void SetShuffleChecked(bool isChecked) => Menus.SetShuffleChecked(isChecked);

    public void SetRepeatFileChecked(bool isChecked) => Menus.SetRepeatFileChecked(isChecked);

    public void SetSilenceRemovalChecked(bool isChecked) => Menus.SetSilenceRemovalChecked(isChecked);

    public void SetHeadphoneSpatializationState(bool available, bool enabled)
        => Menus.SetHeadphoneSpatializationState(available, enabled);

    public void SetSelectionState(SelectionMenuState state) => Menus.SetSelectionState(state);

    public void SetFullScreenAvailable(bool available) => Menus.SetFullScreenAvailable(available);

    public void SetEqualizerPreset(string? presetId) => Menus.SetEqualizerPreset(presetId);

    public void RebuildEqualizerMenu(IReadOnlyList<PresetEntry> presets, string? selected)
        => Menus.RebuildEqualizerMenu(presets, selected);

    public void RebuildSubtitleMenu(IReadOnlyList<LunaPlayer.UI.Playback.SubtitleMenuEntry> entries, int? activeId)
        => Menus.RebuildSubtitleMenu(entries, activeId);

    public void SetSubtitleRemember(bool on) => Menus.SetSubtitleRemember(on);

    public void RebuildRecentsMenu(
        IReadOnlyList<LunaPlayer.UI.Playlists.RecentMenuEntry> files,
        IReadOnlyList<LunaPlayer.UI.Playlists.RecentMenuEntry> folders,
        IReadOnlyList<LunaPlayer.UI.Playlists.RecentMenuEntry> playlists)
        => Menus.RebuildRecentsMenu(files, folders, playlists);

    public void SetSubtitleSelection(int? activeId) => Menus.SetSubtitleSelection(activeId);

    public void SetSubtitleControlsEnabled(bool enabled) => Menus.SetSubtitleControlsEnabled(enabled);

    public void SetMediaLoaded(bool loaded)
    {
        Menus.SetMediaLoaded(loaded);
        RaiseChrome();
    }
    public void SetDiscState(bool active, bool canPrevious, bool canNext) => Menus.SetDiscState(active, canPrevious, canNext);

    public void SetEditState(bool hasLocalFile, bool hasMedia) => Menus.SetEditState(hasLocalFile, hasMedia);

    public void SetBookmarkState(bool enabled) => Menus.SetBookmarkState(enabled);
    public void SetMusicServerState(bool enabled, bool? favorite = null) => Menus.SetMusicServerState(enabled, favorite);
    public void SetDownloadState(bool enabled) => Menus.SetDownloadState(enabled);

    public void SetMarkState(bool currentMarked, bool allMarked) => Menus.SetMarkState(currentMarked, allMarked);

    public void SetRecordingState(RecordingState state) => Menus.SetRecordingState(state);

    public void SetVideoOptionsEnabled(bool enabled) => Menus.SetVideoOptionsEnabled(enabled);

    public void SetAudioTrackControlsEnabled(bool enabled) => Menus.SetAudioTrackControlsEnabled(enabled);

    public void SetMarkedActionsEnabled(bool enabled) => Menus.SetMarkedActionsEnabled(enabled);

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        // Before the frame goes: a keyboard hook left installed keeps being called into a process that is
        // shutting down.
        _input?.Dispose();
        _toolbarVisual?.Dispose();
        _appearance?.Dispose();
        // Before the frame: the reused results window is a child of it, so it must be torn down before the
        // frame destroys the native window out from under it.
        _dialogs?.Dispose();
        _frame.Dispose();
        // After the frame, so the buttons that drew them are gone first.
        foreach (var bitmap in _transportBitmaps)
            bitmap.Dispose();
    }

    private void OnClosing(object? sender, CloseEventArgs args)
    {
        if (_closing)
        {
            if (!_closeFinished && args.CanVeto)
                args.Veto();
            else
            {
                // A non-vetoable system close must not destroy the video handle under an in-flight mpv
                // shutdown. Ordinary closes reach here only after CompleteCloseAsync marks it finished.
                if (!_closeFinished)
                    WaitForShutdown();
                args.Skip();
            }
            return;
        }

        if (!_closing && args.CanVeto && !CanClose())
        {
            args.Veto();
            return;
        }

        _closing = true;
        // Disappear as soon as the close is accepted, before settings, media devices and network streams are
        // released. The native frame is deliberately not destroyed yet: mpv renders into its handle and must
        // detach while that handle remains valid. This leaves slow device-specific teardown invisible without
        // racing it against destruction of the video window.
        _frame.Hide();
        // Request shutdown before releasing peripheral services. The controller stops playback synchronously
        // before its returned task begins waiting for file writes and native teardown, so audio stops in the
        // same close-event dispatch that Windows initiated.
        _shutdownTask = RequestShutdownAsync();
        // Retained dialogs own timers and menus that must be released while wx is alive. This also hides
        // parentless progress windows; their jobs stay owned by the queue until shutdown completes.
        _dialogs?.Dispose();
        // The listener marks itself inactive before asking its background message loop to exit. It therefore
        // cannot dispatch another action even though shutdown does not wait for that thread to finish.
        _input?.StopGlobalShortcuts();
        if (!args.CanVeto)
        {
            WaitForShutdown();
            args.Skip();
            return;
        }

        args.Veto();
        _ = CompleteCloseAsync(_shutdownTask);
    }

    private Task RequestShutdownAsync()
    {
        if (CloseRequested is null)
            return Task.CompletedTask;
        // Invoke every subscriber on the UI thread. Awaiting the first task before invoking the next
        // would move later subscribers onto a worker thread during an unfinished startup.
        var pending = new List<Task>();
        foreach (Func<Task> close in CloseRequested.GetInvocationList())
        {
            try { pending.Add(close()); }
            catch (Exception failure) { pending.Add(Task.FromException(failure)); }
        }
        return Task.WhenAll(pending);
    }

    private async Task CompleteCloseAsync(Task shutdown)
    {
        Exception? failure = null;
        try
        {
            await shutdown.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        try
        {
            void Finish()
            {
                if (_disposed)
                    return;
                if (failure is not null)
                    CrashReport.Report(failure);
                _closeFinished = true;
                _frame.Close(force: true);
            }

            if (_dispatcher is null)
                Wx.CallAfter(() => CrashReport.Guard(Finish));
            else
                _dispatcher.Post(Finish);
        }
        catch (InvalidOperationException)
        {
            // The event loop has already ended, so there is no frame left to close.
        }
    }

    private void WaitForShutdown()
    {
        try
        {
            _shutdownTask?.GetAwaiter().GetResult();
        }
        catch (Exception failure)
        {
            CrashReport.Report(failure);
        }
        _closeFinished = true;
    }

    private bool CanClose()
    {
        if (CloseConfirmationRequested is not null)
            foreach (Func<bool> confirm in CloseConfirmationRequested.GetInvocationList())
                if (!confirm())
                    return false;
        return _dialogs?.TryClosePlaylistEditors() ?? true;
    }

    private WindowInput Input
        => _input ?? throw new InvalidOperationException("The main window has not finished initializing.");

    private MenuController Menus
        => _menus ?? throw new InvalidOperationException("The main window has not finished initializing.");

    private LunaPlayer.UI.Controls.CustomBitmapButton PlayButton
        => _playButton ?? throw new InvalidOperationException("The main window has not finished initializing.");
}
