using LunaPlayer.Actions;
using LunaPlayer.Accessibility;
using LunaPlayer.Application.Commands;
using LunaPlayer.Application.Commands.Files;
using LunaPlayer.Application.Presentation;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;
using LunaPlayer.Playback;
using LunaPlayer.UI;

namespace LunaPlayer.Application;

/// <summary>Wires the view and the player together: routes commands, keeps the presenters in step with
/// playback, and owns startup and shutdown. The view state, window title and Windows media overlay are each
/// their own presenter; what is left here is coordination and the end-of-playback decision.</summary>
internal sealed partial class ApplicationController : IDisposable
{
    private readonly IMainView _view;
    private readonly Player _player;
    private readonly Settings _settings;
    private readonly SettingsStore _settingsStore;
    private readonly IApplicationDispatcher _dispatcher;
    private readonly ActionRouter _router;
    private readonly Files _fileActions;
    private readonly PlaybackSelection _selection;
    private readonly SelectionSlots _selections;
    private readonly PlaybackSessions _sessions;
    private readonly SleepTimer _sleepTimer;
    private readonly ISpeechOutput _speech;
    private readonly MediaTagsCache _tags = new();
    private readonly ViewStatePresenter _viewState;
    private readonly WindowTitlePresenter _title;
    private readonly StatusBarPresenter _status;
    private readonly MediaOverlayPresenter _overlay;
    private readonly DiscordPresencePresenter _discord;
    private readonly Clock _presentationClock;
    private readonly LunaPlayer.Spotify.Playback.Sessions _spotify;
    private string? _selectionPath;
    private int _selectionPlaylistIndex = -1;
    private string? _selectionItemId;
    private Task? _shutdownTask;
    private bool _shutDown;

    internal ApplicationController(
        IMainView view,
        Player player,
        Settings settings,
        SettingsStore settingsStore,
        IApplicationDispatcher dispatcher,
        ActionRouter router,
        Files fileActions,
        PlaybackSelection selection,
        SelectionSlots selections,
        PlaybackSessions sessions,
        SleepTimer sleepTimer,
        ISpeechOutput speech,
        SystemMediaControls mediaControls,
        LunaPlayer.Spotify.Playback.Sessions spotify,
        LunaPlayer.Subsonic.Servers.Metadata serverMetadata)
    {
        _view = view;
        _player = player;
        _settings = settings;
        _settingsStore = settingsStore;
        _dispatcher = dispatcher;
        _router = router;
        _fileActions = fileActions;
        _selection = selection;
        _selections = selections;
        _sessions = sessions;
        _sleepTimer = sleepTimer;
        _speech = speech;
        _spotify = spotify;
        _selectionPath = player.CurrentPath;
        _selectionItemId = player.CurrentItemId;
        _selectionPlaylistIndex = player.CurrentIndex;
        _viewState = new ViewStatePresenter(view, player, speech, sessions, spotify, serverMetadata);
        _title = new WindowTitlePresenter(view, player, settings, _tags, spotify);
        _status = new StatusBarPresenter(view, player, settings, _tags, spotify);
        _overlay = new MediaOverlayPresenter(
            player,
            settings,
            dispatcher,
            _tags,
            mediaControls,
            spotify,
            () => sessions.CanMoveNext,
            () => sessions.CanMovePrevious,
            HandleAction);
        _discord = new DiscordPresencePresenter(player, settings, _tags, spotify,
            () => sessions.CurrentYouTubeItem, () => sessions.Radio.CurrentStation);
        _presentationClock = new(dispatcher, OnPresentationTick);
        _view.ActionRequested += HandleAction;
        _view.CloseRequested += ShutdownAsync;
        _view.EscapePressed += _sessions.HandleEscape;
        _player.CurrentChanged += OnCurrentChanged;
        _player.StateChanged += SyncViewState;
        _player.AudioFilterFailed += OnAudioFilterFailed;
        _player.SelectionSeekCompleted += OnSelectionSeekCompleted;
        _player.SelectionEnded += OnSelectionEnded;
        _player.Ended += OnPlaybackEnded;
        _player.VideoAvailabilityChanged += OnVideoAvailabilityChanged;
        _player.AudioTracksChanged += OnAudioTracksChanged;
        _player.MetadataChanged += OnMetadataChanged;
        _viewState.PushInitial();
        _overlay.ApplySetting();
        _overlay.Sync();
        _title.Update();
        _status.Update();
        _discord.Sync();
        _presentationClock.Update(_overlay.RequiresTick || _status.RequiresTick || _settings.Discord.Enabled || _player.RequiresMediaTick);
    }

    internal void OpenPaths(IEnumerable<string> paths)
    {
        if (!_shutDown)
            _fileActions.OpenPaths(paths);
    }

    internal Task ShutdownAsync()
    {
        if (_shutdownTask is not null)
            return _shutdownTask;
        _shutDown = true;
        // Stop presentation sampling before any playback or worker state is torn down.
        _presentationClock.Dispose();
        var discordTask = _discord.ShutdownAsync();
        // Before the volume is read into settings: a timer fading out has lowered the player's volume, and
        // disposing it puts the user's own volume back so that is what gets saved. Quiet, unlike Cancel: the
        // screen reader is moving to the next application and an announcement here would talk over it.
        _sleepTimer.Dispose();
        _settings.Audio.Volume = _player.Volume;
        _settings.Audio.Speed = _player.Speed;
        _settings.Audio.Pitch = _player.Pitch;
        _settings.Audio.Pan = _player.Pan;
        var path = _player.CurrentPath;
        var elapsed = _player.SourceElapsed;
        // Stop before touching the filesystem: saving a position or checking a path on slow storage can
        // stall, but neither operation needs playback to remain active once its values have been captured.
        var radioTask = _sessions.Radio.ShutdownAsync();
        _player.Stop();
        if (!_spotify.IsActive) _player.SavePosition(path, elapsed);
        if (_settings.General.RememberLastPosition && path is not null && File.Exists(path))
        {
            _settings.Playback.LastFile = path;
            _settings.Playback.LastPosition = Math.Max(0, elapsed ?? 0);
        }
        // Snapshot and validate settings on this thread because shortcut validation uses wx localization;
        // only its disk write runs in the background. It proceeds alongside media shutdown, since storage,
        // antivirus, network streams and audio/video devices can each be slow on a particular machine.
        _spotify.Stop(restoreSession: false);
        var saveTask = _settingsStore.SaveSessionAsync(_settings);
        var playerTask = Task.Run(_player.Dispose);
        // The frame remains hidden but alive until shutdown finishes, preserving the window handle mpv uses.
        return _shutdownTask = Task.WhenAll(saveTask, playerTask, radioTask, discordTask);
    }

    public void Dispose()
    {
        _view.ActionRequested -= HandleAction;
        _view.CloseRequested -= ShutdownAsync;
        _player.CurrentChanged -= OnCurrentChanged;
        _player.StateChanged -= SyncViewState;
        _player.AudioFilterFailed -= OnAudioFilterFailed;
        _player.SelectionSeekCompleted -= OnSelectionSeekCompleted;
        _player.SelectionEnded -= OnSelectionEnded;
        _player.Ended -= OnPlaybackEnded;
        _player.VideoAvailabilityChanged -= OnVideoAvailabilityChanged;
        _player.AudioTracksChanged -= OnAudioTracksChanged;
        _player.MetadataChanged -= OnMetadataChanged;
        _view.EscapePressed -= _sessions.HandleEscape;
        ShutdownAsync().GetAwaiter().GetResult();
        _overlay.Dispose();
    }

    private void HandleAction(ActionId action)
    {
        if (_shutDown)
            return;
        if (!_router.Execute(action))
            throw new InvalidOperationException($"No handler is registered for {action}.");
    }

    private void OnCurrentChanged()
    {
        if (_shutDown)
            return;
        var path = _player.CurrentPath;
        var playlistIndex = _player.CurrentIndex;
        if (_selectionPath is not null
            && (path is null
                || _player.CurrentItemId != _selectionItemId
                || playlistIndex != _selectionPlaylistIndex
                || !Paths.AreSame(_selectionPath, path)))
            _selections.ClearAll();
        _selectionPath = path;
        _selectionItemId = _player.CurrentItemId;
        _selectionPlaylistIndex = playlistIndex;
        _selection.Reset();
        _selections.SwitchTo(path);
        SyncSelectionState();
    }

    /// <summary>Brings every presenter back in line with the player after a state change.</summary>
    private void SyncViewState()
    {
        if (_shutDown) return;
        _viewState.Sync();
        _overlay.ApplySetting();
        _overlay.Sync();
        _title.Update();
        _status.Update();
        _discord.Sync();
        _presentationClock.Update(_overlay.RequiresTick || _status.RequiresTick || _settings.Discord.Enabled || _player.RequiresMediaTick);
    }

    private void OnPresentationTick()
    {
        if (_shutDown) return;
        _player.SampleMedia();
        if (_overlay.RequiresTick) _overlay.Sync();
        if (_status.RequiresTick) _status.Update();
        _discord.Sync();
        _presentationClock.Update(_overlay.RequiresTick || _status.RequiresTick || _settings.Discord.Enabled || _player.RequiresMediaTick);
    }

    /// <summary>Refreshes the window when Spotify navigation selects a track before mpv loads its audio.</summary>
    internal void RefreshView() => SyncViewState();

    private void OnVideoAvailabilityChanged()
        => _dispatcher.Post(SyncViewState);

    private void OnSelectionSeekCompleted()
        => _dispatcher.Post(SyncViewState);

    private void OnSelectionEnded(double end)
        => _dispatcher.Post(() => HandleSelectionEnded(end));

    private void HandleSelectionEnded(double end)
    {
        if (_shutDown
            || !_selections.OneShotActive
            || _selections.Current is not SelectionRange current
            || Math.Abs(current.End - end) > 0.001
            || _player.Elapsed is double elapsed && Math.Abs(elapsed - end) > 0.5)
            return;
        _player.Pause();
        SyncViewState();
        SyncSelectionState();
    }

    private void OnAudioTracksChanged()
        => _dispatcher.Post(SyncViewState);

    private void OnMetadataChanged() => _dispatcher.Post(() =>
    {
        if (_shutDown) return;
        _discord.Sync();
        if (!_player.InRadioSession && _player.CatalogTags is null) return;
        _overlay.Sync();
        _title.Update();
    });

    private void OnPlaybackEnded(EndReason reason)
    {
        var spotifyEnd = _spotify.IsActive;
        var generation = _spotify.CurrentLoadGeneration;
        var itemId = _player.CurrentItemId;
        var playbackRevision = _player.PlaybackRevision;
        _dispatcher.Post(() =>
        {
            if (reason != EndReason.QueuedAdvance
                && (itemId != _player.CurrentItemId || playbackRevision != _player.PlaybackRevision)) return;
            if (spotifyEnd)
            {
                _spotify.HandleEnded(reason, generation);
                SyncViewState();
                return;
            }
            HandlePlaybackEnded(reason);
        });
    }

    private void HandlePlaybackEnded(EndReason reason)
    {
        if (_shutDown)
            return;
        if (reason == EndReason.ChapterStop)
        {
            _player.HoldAtChapterEnd();
            if (!_sleepTimer.OnTrackEnded())
                _speech.Speak(
                    // Translators: Spoken when the one-time chapter-end stop pauses playback.
                    Tr("Playback paused at the end of the chapter."),
                    // Translators: Brief announcement after pausing at a chapter boundary.
                    Tr("Chapter ended. Paused."));
            SyncViewState();
            return;
        }
        if (reason == EndReason.QueuedAdvance)
        {
            if (!_player.AcceptQueuedAdvance())
                return;
            _sessions.AcceptQueuedAdvance();
            if (_sleepTimer.OnTrackEnded())
            {
                SyncViewState();
                return;
            }
            AnnounceAutomaticNavigation();
            return;
        }
        if (reason is not (EndReason.EndOfFile or EndReason.Error))
            return;
        if (_player.CurrentPath is null)
            return;
        if (_spotify.IsActive) return;
        if (reason == EndReason.Error && _selections.PlaybackActive)
        {
            _player.ClearSelectionRange();
            _selections.DeactivatePlayback();
            SyncSelectionState();
        }
        // An end-of-track sleep timer fires here, ahead of the repeat and advance logic, and takes over the
        // end of the track: SyncViewState reflects the pause it may have left, and returning stops the player
        // advancing or looping past the point the user meant it to stop.
        if (_sleepTimer.OnTrackEnded())
        {
            SyncViewState();
            return;
        }
        if (_player.IsRepeatFileEnabled)
        {
            _player.RestartCurrent();
            return;
        }
        switch (_settings.Audio.EndBehavior)
        {
            case EndBehavior.Advance:
                // A video from YouTube goes to the next one in the list the user was shown, not the next
                // playlist entry - and its address may still be being fetched, which is what Pending says.
                // Stopping on that would end the session a moment before its successor arrived.
                switch (_sessions.TryNext())
                {
                    case YouTube.Playback.NavigationOutcome.Advanced:
                        AnnounceAutomaticNavigation();
                        return;
                    case YouTube.Playback.NavigationOutcome.Pending:
                        return;
                    case YouTube.Playback.NavigationOutcome.Exhausted:
                        _player.Stop();
                        return;
                }
                if (_player.Next(_settings.Audio.WrapPlaylist))
                    AnnounceAutomaticNavigation();
                else
                    _player.Stop();
                break;
            case EndBehavior.Loop:
                _player.RestartCurrent();
                break;
            case EndBehavior.None:
                // mpv's keep-open holds the finished file at its end, pausing itself to do it. That is a
                // change of state nothing told us about, so the play button and the overlay's clock are
                // brought up to date here rather than waiting for the user's next command.
                SyncViewState();
                break;
        }
    }

    private void AnnounceAutomaticNavigation()
    {
        if (_settings.General.SpeakFileOnNavigation && _player.CurrentDisplayName is string name)
            _speech.Speak(name, name);
    }

    private void SyncSelectionState()
        => SelectionStatePresenter.Sync(_view, _player, _selections);
}
