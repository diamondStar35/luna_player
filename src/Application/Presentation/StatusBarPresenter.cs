using LunaPlayer.Configuration.Models;
using LunaPlayer.Playback;
using LunaPlayer.UI;

namespace LunaPlayer.Application.Presentation;

internal sealed class StatusBarPresenter(IMainView view, Player player, Settings settings,
    MediaTagsCache tags, Spotify.Playback.Sessions spotify)
{
    internal bool RequiresTick => settings.Appearance.ShowStatusBar && (player.IsLoaded || spotify.IsActive);

    internal void Update()
    {
        var activeSpotify = spotify.IsActive;
        var title = activeSpotify ? spotify.CurrentTitle ?? string.Empty : tags.For(player).Title;
        if (string.IsNullOrWhiteSpace(title)) title = player.CurrentDisplayName ?? string.Empty;
        string state;
        if (player.IsResolvingMedia)
            // Translators: Media is being prepared before playback can begin.
            state = Tr("Loading");
        else if (activeSpotify ? spotify.IsPlaying : player.IsPlaying)
            // Translators: The current track is playing.
            state = Tr("Playing");
        else if (activeSpotify || player.IsLoaded)
            // Translators: Playback is paused.
            state = Tr("Paused");
        else
            // Translators: Playback is stopped.
            state = Tr("Stopped");
        view.SetPlaybackStatus(new(title, state,
            activeSpotify ? spotify.Elapsed : player.Elapsed,
            activeSpotify ? spotify.Remaining : player.Remaining,
            activeSpotify ? spotify.Duration : player.Duration,
            (activeSpotify ? spotify.CurrentIndex : player.CurrentIndex) + 1,
            activeSpotify ? spotify.QueueCount : player.Count,
            player.Volume, player.Speed));
    }
}
