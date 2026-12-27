namespace LunaPlayer.Actions;

internal static class PlaylistActions
{
    internal static IReadOnlyList<ActionDefinition> All { get; } =
    [
        // Translators: Command opening the saved playlist manager.
        new(ActionId.MyPlaylists, ShortcutCategory.Playlists, Tr("My Playlists...")),
        // Translators: Command creating an empty named playlist.
        new(ActionId.CreatePlaylist, ShortcutCategory.Playlists, Tr("Create Playlist...")),
        // Translators: Command saving current entries with a name and description into My Playlists.
        new(ActionId.SaveCurrentPlaylist, ShortcutCategory.Playlists, Tr("Save Current Playlist...")),
        // Translators: Command exporting current entries to JSON, M3U or M3U8.
        new(ActionId.ExportPlaylist, ShortcutCategory.Playlists, Tr("Save Playlist As...")),
        // Translators: Command appending multiple files to the playback list.
        new(ActionId.AddPlaylistFiles, ShortcutCategory.Playlists, Tr("Add Files..."), new("f", ShortcutModifiers.Control | ShortcutModifiers.Alt)),
        // Translators: Command appending a folder reference to the playback list.
        new(ActionId.AddPlaylistFolder, ShortcutCategory.Playlists, Tr("Add Folder..."), new("d", ShortcutModifiers.Control | ShortcutModifiers.Alt)),
    ];
}
