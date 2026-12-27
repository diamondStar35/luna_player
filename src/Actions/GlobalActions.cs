namespace LunaPlayer.Actions;

/// <summary>The actions that can be driven by a system-wide hot key, with the combinations they answer to by
/// default. A deliberately small set: every one of them is something a user wants while another application
/// has the focus, which is the only reason to take a combination away from the rest of the system.</summary>
internal static class GlobalActions
{
    private const ShortcutModifiers WinAlt = ShortcutModifiers.Win | ShortcutModifiers.Alt;

    /// <summary>Global actions carry a primary shortcut only; there is no secondary slot.</summary>
    internal static IReadOnlyList<ActionDefinition> All { get; } =
    [
        // Translators: Name of the command that starts or pauses playing, here in the list of shortcuts that work while another program is in front.
        new(ActionId.PlayPause, ShortcutCategory.Global, Tr("Play or pause"), new("space", WinAlt)),
        // Translators: Name of the command that moves back in the file, here in the list of shortcuts that work while another program is in front.
        new(ActionId.SeekBackward, ShortcutCategory.Global, Tr("Rewind by one step"), new("left", WinAlt)),
        // Translators: Name of the command that moves forward in the file, here in the list of shortcuts that work while another program is in front.
        new(ActionId.SeekForward, ShortcutCategory.Global, Tr("Fast forward by one step"), new("right", WinAlt)),
        // Translators: Name of the command that makes the sound louder, here in the list of shortcuts that work while another program is in front.
        new(ActionId.VolumeUp, ShortcutCategory.Global, Tr("Increase volume"), new("up", WinAlt)),
        // Translators: Name of the command that makes the sound quieter, here in the list of shortcuts that work while another program is in front.
        new(ActionId.VolumeDown, ShortcutCategory.Global, Tr("Decrease volume"), new("down", WinAlt)),
        // Translators: Name of the command that plays the next file, here in the list of shortcuts that work while another program is in front.
        new(ActionId.NextTrack, ShortcutCategory.Global, Tr("Play the next file"), new("page_down", WinAlt)),
        // Translators: Name of the command that plays the previous file, here in the list of shortcuts that work while another program is in front.
        new(ActionId.PreviousTrack, ShortcutCategory.Global, Tr("Play the previous file"), new("page_up", WinAlt)),
        // The same three keys as the local bindings, with the global modifier.
        // Translators: Name of the system-wide command that begins recording.
        new(ActionId.StartRecording, ShortcutCategory.Global, Tr("Start recording"), new("f9", WinAlt)),
        // Translators: Name of the system-wide command that holds a recording where it is, or starts it again.
        new(ActionId.PauseRecording, ShortcutCategory.Global, Tr("Pause or resume recording"), new("f7", WinAlt)),
        // Translators: Name of the system-wide command that ends a recording and closes the file.
        new(ActionId.StopRecording, ShortcutCategory.Global, Tr("Stop recording"), new("f8", WinAlt)),
    ];
}
