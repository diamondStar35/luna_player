namespace LunaPlayer.Actions;

internal readonly record struct BookmarkSlotAction(ActionId Id, int Slot);

internal static class MediaActions
{
    internal static IReadOnlyList<BookmarkSlotAction> BookmarkSlots { get; } =
    [
        new(ActionId.JumpBookmark1, 1), new(ActionId.JumpBookmark2, 2), new(ActionId.JumpBookmark3, 3),
        new(ActionId.JumpBookmark4, 4), new(ActionId.JumpBookmark5, 5), new(ActionId.JumpBookmark6, 6),
        new(ActionId.JumpBookmark7, 7), new(ActionId.JumpBookmark8, 8), new(ActionId.JumpBookmark9, 9),
        new(ActionId.JumpBookmark10, 10),
    ];

    internal static IReadOnlyList<ActionDefinition> All { get; } = Build();

    private static IReadOnlyList<ActionDefinition> Build()
    {
        var actions = new List<ActionDefinition>
        {
            // Translators: Shortcut for saving the current online file with its provider's default options.
            new(ActionId.VideoDirectDownload, ShortcutCategory.Downloads, Tr("Direct download of the current file"), new("d", ShortcutModifiers.Control)),
            // Translators: Shortcut for opening download options for the current online file.
            new(ActionId.VideoDownload, ShortcutCategory.Downloads, Tr("Download the current file..."), new("d", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut for adding the current online file to the download queue.
            new(ActionId.AddToDownloadQueue, ShortcutCategory.Downloads, Tr("Add the current file to the download queue"), new("q", ShortcutModifiers.Control)),
            // Translators: Name of the command that opens one or more media files, in the shortcuts list.
            new(ActionId.OpenFile, ShortcutCategory.Files, Tr("Open files"), new("o", ShortcutModifiers.Control)),
            // Translators: Name of the command that plays a network stream from a link.
            new(ActionId.OpenLink, ShortcutCategory.Files, Tr("Open a link to a network stream"), new("l", ShortcutModifiers.Control)),
            // Translators: Name of the command that opens every media file in a folder.
            new(ActionId.OpenFolder, ShortcutCategory.Files, Tr("Open all files in a folder"), new("o", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Shortcut-preferences action for opening a DVD-Video or DVD-Audio location in a native picker.
            new(ActionId.OpenDisc, ShortcutCategory.Files, Tr("Open a DVD disc")),
            // Translators: Name of the command that opens the folder holding the current file in Windows Explorer.
            new(ActionId.OpenContainingFolder, ShortcutCategory.Files, Tr("Show the current file in Windows Explorer"), new("f", ShortcutModifiers.Control)),
            // Translators: Name of the command that shows the Windows properties window for the current file.
            new(ActionId.OpenFileProperties, ShortcutCategory.Files, Tr("File properties dialog"), new("enter", ShortcutModifiers.Alt)),
            // Translators: Name of the command that opens the window listing the files currently loaded in the player.
            new(ActionId.OpenedFiles, ShortcutCategory.Files, Tr("Opened files dialog"), new("f2")),
            // Translators: Name of the command that removes the current file from the player.
            new(ActionId.CloseFile, ShortcutCategory.Files, Tr("Close the current file"), new("w", ShortcutModifiers.Control)),
            // Translators: Name of the command that removes every loaded file from the player.
            new(ActionId.CloseAllFiles, ShortcutCategory.Files, Tr("Close all files"), new("w", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that opens the player's settings window.
            new(ActionId.OpenPreferences, ShortcutCategory.General, Tr("Settings dialog"), new("p", ShortcutModifiers.Control)),
            // Translators: Name of the command that quits the player.
            new(ActionId.Exit, ShortcutCategory.General, Tr("Exit the player")),
            // Translators: Name of the command that speaks the details of the current file, such as its name and length.
            new(ActionId.AnnounceFileInfo, ShortcutCategory.Files, Tr("Speak information about the current file"), new("f")),
            // Translators: Name of the command that speaks the title stored in the current media file.
            new(ActionId.AnnounceTitle, ShortcutCategory.Files, Tr("Speak current media title"), new("i")),
            // Translators: Shortcut-preferences command that speaks the current file or live radio programme's artist.
            new(ActionId.AnnounceArtist, ShortcutCategory.Files, Tr("Speak current artist"), new("i", ShortcutModifiers.Shift)),
            // Translators: Shortcut-preferences command that speaks available tags such as genre, album and station information for the current media.
            new(ActionId.AnnounceMetadata, ShortcutCategory.Files, Tr("Speak current media metadata"), new("i", ShortcutModifiers.Control | ShortcutModifiers.Alt)),
            // Translators: Name of the command that gives the current file a new name on the disk.
            new(ActionId.RenameFile, ShortcutCategory.Files, Tr("Rename the current file"), new("f2", ShortcutModifiers.Shift)),
            // Translators: Name of the command that deletes the current file from the disk.
            new(ActionId.DeleteFile, ShortcutCategory.Files, Tr("Delete the current file from the disk"), new("delete", ShortcutModifiers.Shift)),
            // Translators: Name of the command that copies the current file to the clipboard.
            new(ActionId.CopyFile, ShortcutCategory.Files, Tr("Copy the current file to the clipboard"), new("c", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that pastes files copied from Windows Explorer into the player.
            new(ActionId.PasteFile, ShortcutCategory.Files, Tr("Paste files from the clipboard"), new("v", ShortcutModifiers.Control)),
            // Translators: Name of the command that marks or unmarks the current file. Marked files can then be copied, moved or deleted together.
            new(ActionId.ToggleMarkCurrent, ShortcutCategory.Files, Tr("Mark or unmark the current file"), new("k", ShortcutModifiers.Control)),
            // Translators: Name of the command that marks or unmarks every loaded file at once.
            new(ActionId.ToggleMarkAll, ShortcutCategory.Files, Tr("Mark or unmark all files"), new("a", ShortcutModifiers.Control)),
            // Translators: Name of the command that unmarks all marked files.
            new(ActionId.ClearMarks, ShortcutCategory.Files, Tr("Unmark all marked files"), new("k", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that speaks how many files are marked.
            new(ActionId.AnnounceMarkedCount, ShortcutCategory.Files, Tr("Speak the number of marked files"), new("k")),
            // Translators: Name of the command that copies the marked files into a folder the user chooses.
            new(ActionId.MarkedCopyToFolder, ShortcutCategory.Files, Tr("Copy the marked files to a folder")),
            // Translators: Name of the command that moves the marked files into a folder the user chooses.
            new(ActionId.MarkedMoveToFolder, ShortcutCategory.Files, Tr("Move the marked files to a folder")),
            // Translators: Name of the command that copies the marked files to the clipboard.
            new(ActionId.MarkedCopyToClipboard, ShortcutCategory.Files, Tr("Copy the marked files to the clipboard")),
            // Translators: Name of the command that deletes the marked files from the disk.
            new(ActionId.MarkedDelete, ShortcutCategory.Files, Tr("Delete the marked files from the disk")),
            // Translators: Name of the command that saves the position playing has reached as a bookmark.
            new(ActionId.AddBookmark, ShortcutCategory.Bookmarks, Tr("Add a bookmark at the current position"), new("b", ShortcutModifiers.Control)),
            // Translators: Name of the command that opens the window for renaming and deleting bookmarks.
            new(ActionId.ManageBookmarks, ShortcutCategory.Bookmarks, Tr("Manage bookmarks dialog"), new("b", ShortcutModifiers.Control | ShortcutModifiers.Shift)),
            // Translators: Name of the command that plays the file before the current one.
            new(ActionId.PreviousTrack, ShortcutCategory.Playback, Tr("Play the previous file"), new("page_up"), new("tab", ShortcutModifiers.Shift)),
            // Translators: Name of the command that plays the file after the current one.
            new(ActionId.NextTrack, ShortcutCategory.Playback, Tr("Play the next file"), new("page_down"), new("tab")),
            // Translators: Name of the command that plays the first file in the list.
            new(ActionId.FirstTrack, ShortcutCategory.Playback, Tr("Play the first file in the list"), new("home", ShortcutModifiers.Control)),
            // Translators: Name of the command that opens the window asking for a file number to jump to.
            new(ActionId.GoToFile, ShortcutCategory.Playback, Tr("Go to file dialog"), new("g", ShortcutModifiers.Control)),
            // Translators: Name of the command that plays the last file in the list.
            new(ActionId.LastTrack, ShortcutCategory.Playback, Tr("Play the last file in the list"), new("end", ShortcutModifiers.Control)),
            // Translators: Name of the command that turns playing the files in random order on or off.
            new(ActionId.ToggleShuffle, ShortcutCategory.Playback, Tr("Turn shuffle on or off"), new("z", ShortcutModifiers.Control)),
            // Translators: Name of the command that turns repeating the current file on or off.
            new(ActionId.ToggleRepeatFile, ShortcutCategory.Playback, Tr("Turn repeat file on or off"), new("r", ShortcutModifiers.Control)),
        };
        // Translators: Name of the command that jumps to one of the ten numbered bookmark slots of the current file.
        // {number} is the slot, 1 to 10.
        actions.AddRange(BookmarkSlots.Select(slot => new ActionDefinition(slot.Id, ShortcutCategory.Bookmarks, TrFormat("Jump to bookmark {number}", slot.Slot),
            new Shortcut(slot.Slot == 10 ? "0" : slot.Slot.ToString(), ShortcutModifiers.Alt))));
        return actions;
    }
}

internal static class BookmarkActions
{
    internal static IReadOnlyList<BookmarkSlotAction> Slots => MediaActions.BookmarkSlots;
}
