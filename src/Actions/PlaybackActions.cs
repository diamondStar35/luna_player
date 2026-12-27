namespace LunaPlayer.Actions;

internal readonly record struct SeekStepAction(ActionId Id, string Key, string Label, double Seconds);
internal readonly record struct PercentJumpAction(ActionId Id, int Percent);

internal static class PlaybackActions
{
    internal static IReadOnlyList<SeekStepAction> SeekSteps { get; } =
    [
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep1, "1", Tr("1 second"), 1),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep2, "2", Tr("5 seconds"), 5),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep3, "3", Tr("10 seconds"), 10),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep4, "4", Tr("20 seconds"), 20),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep5, "5", Tr("30 seconds"), 30),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep6, "6", Tr("1 minute"), 60),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep7, "7", Tr("2 minutes"), 120),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep8, "8", Tr("3 minutes"), 180),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep9, "9", Tr("5 minutes"), 300),
        // Translators: One of the amounts a single seek can move by, offered in the seek step list and spoken when it is chosen.
        new(ActionId.SeekStep0, "0", Tr("10 minutes"), 600),
        // Translators: The last entry in the seek step list: it asks the user for a number of seconds instead of using a preset amount.
        new(ActionId.SeekStepCustom, "-", Tr("Custom value"), 0),
    ];

    internal static IReadOnlyList<PercentJumpAction> PercentJumps { get; } =
    [
        new(ActionId.JumpPercent10, 10),
        new(ActionId.JumpPercent15, 15),
        new(ActionId.JumpPercent20, 20),
        new(ActionId.JumpPercent25, 25),
        new(ActionId.JumpPercent30, 30),
        new(ActionId.JumpPercent35, 35),
        new(ActionId.JumpPercent40, 40),
        new(ActionId.JumpPercent45, 45),
        new(ActionId.JumpPercent50, 50),
        new(ActionId.JumpPercent55, 55),
        new(ActionId.JumpPercent60, 60),
        new(ActionId.JumpPercent65, 65),
        new(ActionId.JumpPercent70, 70),
        new(ActionId.JumpPercent75, 75),
        new(ActionId.JumpPercent80, 80),
        new(ActionId.JumpPercent85, 85),
        new(ActionId.JumpPercent90, 90),
        new(ActionId.JumpPercent95, 95),
        new(ActionId.JumpPercent100, 100),
    ];

    internal static IReadOnlyList<ActionDefinition> All { get; } = Build();

    private static IReadOnlyList<ActionDefinition> Build()
    {
        var actions = new List<ActionDefinition>
        {
            // Translators: Name of the command that starts playing, or pauses playing, in the shortcuts list.
            new(ActionId.PlayPause, ShortcutCategory.Playback, Tr("Play or pause"), new("space"), new("enter")),
            // Translators: Name of the command that moves back in the file by the chosen seek step.
            new(ActionId.SeekBackward, ShortcutCategory.Seeking, Tr("Rewind by one step"), new("left")),
            // Translators: Name of the command that moves forward in the file by the chosen seek step.
            new(ActionId.SeekForward, ShortcutCategory.Seeking, Tr("Fast forward by one step"), new("right")),
            // Translators: Name of the command that moves back by twice the chosen seek step.
            new(ActionId.SeekBackwardX2, ShortcutCategory.Seeking, Tr("Rewind by two steps"), new("left", ShortcutModifiers.Shift)),
            // Translators: Name of the command that moves forward by twice the chosen seek step.
            new(ActionId.SeekForwardX2, ShortcutCategory.Seeking, Tr("Fast forward by two steps"), new("right", ShortcutModifiers.Shift)),
            // Translators: Name of the command that jumps to the very start of the file.
            new(ActionId.SeekStart, ShortcutCategory.Seeking, Tr("Beginning of the file"), new("home")),
            // Translators: Name of the command that jumps to the very end of the file.
            new(ActionId.SeekEnd, ShortcutCategory.Seeking, Tr("End of the file"), new("end")),
            // Translators: Name of the command that opens the window asking for a time to jump to.
            new(ActionId.GoToTime, ShortcutCategory.Seeking, Tr("Go to time dialog"), new("g", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that opens the window listing the audio output devices to play through.
            new(ActionId.SoundCards, ShortcutCategory.Audio, Tr("Sound cards dialog"), new("a", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that fills the whole screen with the video, or leaves that mode, shown in the shortcut list and the Player menu.
            new(ActionId.ToggleFullScreen, ShortcutCategory.Playback, Tr("Full screen"), new("f11")),
            // Translators: Name of the command that opens the window listing the file's audio tracks to switch between.
            new(ActionId.OpenAudioTracks, ShortcutCategory.Audio, Tr("Audio tracks dialog"), new("t", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut command that jumps to the previous chapter in the current source file.
            new(ActionId.PreviousChapter, ShortcutCategory.Playback, Tr("Go to the previous chapter"), new("page_up", ShortcutModifiers.Control)),
            // Translators: Shortcut command that jumps to the next chapter in the current source file.
            new(ActionId.NextChapter, ShortcutCategory.Playback, Tr("Go to the next chapter"), new("page_down", ShortcutModifiers.Control)),
            // Translators: Shortcut command that speaks the current chapter name.
            new(ActionId.AnnounceChapter, ShortcutCategory.Playback, Tr("Speak current chapter name"), new("c")),
            // Translators: Shortcut command that pauses once at the current chapter's end.
            new(ActionId.ToggleChapterStop, ShortcutCategory.Playback, Tr("Stop playback at the end of current chapter")),
            // Translators: Shortcut command that treats chapters as individual playlist items.
            new(ActionId.ToggleAudiobookMode, ShortcutCategory.Playback, Tr("Turn audiobook mode on or off")),
            // Translators: Shortcut command that selects the next audio track within the current media file.
            new(ActionId.NextAudioTrack, ShortcutCategory.Audio, Tr("Next audio track"), new("page_down", ShortcutModifiers.Shift)),
            // Translators: Name of the command that switches to the previous audio track in the file.
            new(ActionId.PreviousAudioTrack, ShortcutCategory.Audio, Tr("Previous audio track"), new("page_up", ShortcutModifiers.Shift)),
            // Translators: Name of the command that starts or stops reading the file's subtitles aloud.
            new(ActionId.ToggleSubtitles, ShortcutCategory.Subtitles, Tr("Turn subtitle reading on or off"), new("u", ShortcutModifiers.Control)),
            // Translators: Name of the command that loads a subtitle file from this computer.
            new(ActionId.LoadSubtitleFile, ShortcutCategory.Subtitles, Tr("Load subtitle from file"), new("j", ShortcutModifiers.Control)),
            // Translators: Name of the command that loads a subtitle from a web address.
            new(ActionId.LoadSubtitleUrl, ShortcutCategory.Subtitles, Tr("Load subtitle from a web address"), new("j", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that keeps the chosen subtitle selected across the playlist for this session.
            new(ActionId.RememberSubtitle, ShortcutCategory.Subtitles, Tr("Remember subtitle for this session"), new("u", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that makes the sound louder.
            new(ActionId.VolumeUp, ShortcutCategory.Audio, Tr("Increase volume"), new("up")),
            // Translators: Name of the command that makes the sound quieter.
            new(ActionId.VolumeDown, ShortcutCategory.Audio, Tr("Decrease volume"), new("down")),
            // Translators: Name of the command that sets the volume to the loudest setting in one step.
            new(ActionId.VolumeMaximize, ShortcutCategory.Audio, Tr("Set volume to maximum"),
                new("up", ShortcutModifiers.Control | ShortcutModifiers.Alt)),
            // Translators: Name of the command that sets the volume to the quietest setting in one step.
            new(ActionId.VolumeMinimize, ShortcutCategory.Audio, Tr("Set volume to minimum"),
                new("down", ShortcutModifiers.Control | ShortcutModifiers.Alt)),
            // Translators: Name of the command that speaks the current volume.
            new(ActionId.AnnounceVolume, ShortcutCategory.Audio, Tr("Speak current volume"), new("v")),
            // Translators: Name of the command that speaks how much of the file has already played.
            new(ActionId.AnnounceElapsed, ShortcutCategory.Playback, Tr("Speak elapsed time"), new("e")),
            // Translators: Name of the command that speaks how much of the file is left to play.
            new(ActionId.AnnounceRemaining, ShortcutCategory.Playback, Tr("Speak remaining time"), new("r")),
            // Translators: Name of the command that speaks the total length of the file.
            new(ActionId.AnnounceDuration, ShortcutCategory.Playback, Tr("Speak total duration"), new("t")),
            // Translators: Name of the command that speaks how far through the file playing has reached, as a percentage.
            new(ActionId.AnnouncePercent, ShortcutCategory.Playback, Tr("Speak position as a percentage"), new("p")),
            // Translators: Name of the command that speaks how fast the file is playing.
            new(ActionId.AnnounceSpeed, ShortcutCategory.Playback, Tr("Speak playback speed"), new("s")),
            // Translators: Name of the command that switches between short and detailed spoken announcements.
            new(ActionId.ToggleVerbosity, ShortcutCategory.General, Tr("Switch between brief and detailed announcements"), new("v", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that plays the file faster.
            new(ActionId.SpeedUp, ShortcutCategory.Playback, Tr("Increase playback speed"), new("up", ShortcutModifiers.Control)),
            // Translators: Name of the command that plays the file slower.
            new(ActionId.SpeedDown, ShortcutCategory.Playback, Tr("Decrease playback speed"), new("down", ShortcutModifiers.Control)),
            // Translators: Name of the command that returns the playing speed to normal.
            new(ActionId.ResetSpeed, ShortcutCategory.Playback, Tr("Reset playback speed to normal"), new("y", ShortcutModifiers.Alt)),
            // Translators: Name of the command that raises audio pitch without changing playback speed.
            new(ActionId.PitchUp, ShortcutCategory.Audio, Tr("Raise pitch"), new("up", ShortcutModifiers.Shift)),
            // Translators: Name of the command that lowers audio pitch without changing playback speed.
            new(ActionId.PitchDown, ShortcutCategory.Audio, Tr("Lower pitch"), new("down", ShortcutModifiers.Shift)),
            // Translators: Name of the command that returns audio pitch to its original value.
            new(ActionId.ResetPitch, ShortcutCategory.Audio, Tr("Reset pitch to normal"),
                new("p", ShortcutModifiers.Alt | ShortcutModifiers.Shift)),
            // Translators: Name of the command that speaks the current audio pitch.
            new(ActionId.AnnouncePitch, ShortcutCategory.Audio, Tr("Speak current pitch"), new("p", ShortcutModifiers.Shift)),
            // Translators: Name of the command that moves the sound toward the left speaker.
            new(ActionId.PanLeft, ShortcutCategory.Audio, Tr("Pan audio left"), new("left", ShortcutModifiers.Control)),
            // Translators: Name of the command that moves the sound toward the right speaker.
            new(ActionId.PanRight, ShortcutCategory.Audio, Tr("Pan audio right"), new("right", ShortcutModifiers.Control)),
            // Translators: Name of the command that speaks the current left/right audio balance.
            new(ActionId.AnnouncePan, ShortcutCategory.Audio, Tr("Speak current pan"), new("b")),
            // Translators: Shortcut command that enables or disables headphone spatialization for this session.
            new(ActionId.ToggleHeadphoneSpatialization, ShortcutCategory.Audio, Tr("Turn headphone spatialization on or off"),
                new("h", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut command that rotates the virtual speakers left around the listener.
            new(ActionId.RotateSofaLeft, ShortcutCategory.Audio, Tr("Rotate headphone spatialization left"),
                new("left", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut command that rotates the virtual speakers right around the listener.
            new(ActionId.RotateSofaRight, ShortcutCategory.Audio, Tr("Rotate headphone spatialization right"),
                new("right", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut command that raises the virtual speakers above the listener.
            new(ActionId.SofaElevationUp, ShortcutCategory.Audio, Tr("Raise headphone spatialization elevation"),
                new("up", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut command that lowers the virtual speakers below the listener.
            new(ActionId.SofaElevationDown, ShortcutCategory.Audio, Tr("Lower headphone spatialization elevation"),
                new("down", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that turns skipping the silent parts of the file on or off.
            new(ActionId.ToggleSilenceRemoval, ShortcutCategory.Audio, Tr("Turn silence removal on or off"), new("m", ShortcutModifiers.Control)),
            // Translators: Name of the command that opens the equalizer editor on the preset in use, shown in the shortcut list.
            new(ActionId.EditEqualizerPreset, ShortcutCategory.Audio, Tr("Edit the current equalizer preset")),
            // Translators: Name of the command that opens the window listing every equalizer preset, shown in the shortcut list.
            new(ActionId.ManageEqualizerPresets, ShortcutCategory.Audio, Tr("Manage equalizer presets")),
            // Translators: Name of the command that marks the beginning of a part of the file to play on its own.
            new(ActionId.StartSelection, ShortcutCategory.Selections, Tr("Mark start of selection"), new("[")),
            // Translators: Name of the command that marks the end of a part of the file to play on its own.
            new(ActionId.EndSelection, ShortcutCategory.Selections, Tr("Mark end of selection"), new("]")),
            // Translators: Name of the command that forgets the marked part and plays the whole file again.
            new(ActionId.ClearSelection, ShortcutCategory.Selections, Tr("Clear the selection"), new("backspace")),
            // Translators: Name of the command that marks the beginning of a precise selection slot.
            new(ActionId.SetSelectionStartMarker, ShortcutCategory.Selections, Tr("Set selection start marker"), new("[", ShortcutModifiers.Shift)),
            // Translators: Name of the command that asks for the exact time where a selection begins.
            new(ActionId.SetSelectionStartTime, ShortcutCategory.Selections, Tr("Set selection start time"), new("[", ShortcutModifiers.Control)),
            // Translators: Name of the command that marks the end of a precise selection slot.
            new(ActionId.SetSelectionEndMarker, ShortcutCategory.Selections, Tr("Set selection end marker"), new("]", ShortcutModifiers.Shift)),
            // Translators: Name of the command that asks for the exact time where a selection ends.
            new(ActionId.SetSelectionEndTime, ShortcutCategory.Selections, Tr("Set selection end time"), new("]", ShortcutModifiers.Control)),
            // Translators: Name of the command that plays the selection before the current one.
            new(ActionId.PreviousSelection, ShortcutCategory.Selections, Tr("Previous selection"), new("b", ShortcutModifiers.Shift)),
            // Translators: Name of the command that plays the selection after the current one.
            new(ActionId.NextSelection, ShortcutCategory.Selections, Tr("Next selection"), new("n", ShortcutModifiers.Shift)),
            // Translators: Name of the command that removes the current precise selection slot.
            new(ActionId.ClearSelectionPoint, ShortcutCategory.Selections, Tr("Clear selection point"), new("backspace", ShortcutModifiers.Shift)),
            // Translators: Name of the command that removes every selection from the current file.
            new(ActionId.ClearAllSelections, ShortcutCategory.Selections, Tr("Clear all selections"), new("backspace", ShortcutModifiers.Control)),
            // Translators: Name of the command that saves the selected part as a new media file.
            new(ActionId.SaveSelection, ShortcutCategory.Selections, Tr("Save selected time to a file"), new("s", ShortcutModifiers.Control)),
            // Translators: Name of the command that saves every precise selection as a separate media file.
            new(ActionId.SaveSelections, ShortcutCategory.Selections, Tr("Save selection points to files"),
                new("s", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that turns repeated selection playback on or off.
            new(ActionId.ToggleRepeatSelections, ShortcutCategory.Selections, Tr("Repeat selections")),
        };

        actions.AddRange(SeekSteps.Select(step => new ActionDefinition(
            step.Id, ShortcutCategory.Seeking,
            // Translators: Name of the command that chooses how far a single rewind or fast forward moves.
            // {amount} is one of the seek step amounts, such as "10 seconds".
            TrFormat("Set seek step to {amount}", step.Label),
            new Shortcut(step.Key, ShortcutModifiers.Shift))));

        foreach (var jump in PercentJumps)
        {
            var digit = jump.Percent == 100 ? "0" : (jump.Percent / 10).ToString();
            var modifiers = jump.Percent % 10 == 5
                ? ShortcutModifiers.Control | ShortcutModifiers.Shift
                : ShortcutModifiers.Control;
            Shortcut? secondary = jump.Percent == 100
                ? new Shortcut("0", ShortcutModifiers.Control | ShortcutModifiers.Shift)
                : null;
            actions.Add(new ActionDefinition(
                jump.Id, ShortcutCategory.Seeking,
                // Translators: Name of the command that jumps to a position given as a percentage of the file.
                // {percent} is a whole number from 10 to 100.
                TrFormat("Jump to {percent}% of the file", jump.Percent),
                new Shortcut(digit, modifiers),
                secondary));
        }

        return actions;
    }
}
