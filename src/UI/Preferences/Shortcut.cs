using LunaPlayer.UI.Services;
using System.Runtime.InteropServices;
using LunaPlayer.Actions;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using WxSharp;

namespace LunaPlayer.UI.Preferences;

internal sealed class ShortcutPreferences : PreferencesPage
{
    private readonly ShortcutSettings _settings;
    private readonly ShortcutCategory _category;
    private readonly ShortcutEditor _editor;
    private readonly GlobalShortcuts? _globals;
    private ActionDefinition[] Actions => _editor.Actions;
    private readonly ListCtrl _list;
    private readonly CheckBox? _disableSecondary;
    private readonly Button _editPrimary;
    private readonly Button? _editSecondary;
    private readonly Button _reset;

    internal static string Label(ShortcutCategory category) => category switch
    {
        // Translators: Shortcut category for application settings, help and other general commands.
        ShortcutCategory.General => Tr("General"),
        // Translators: Shortcut category for playback and track navigation.
        ShortcutCategory.Playback => Tr("Playback"),
        // Translators: Shortcut category for volume, audio tracks and effects.
        ShortcutCategory.Audio => Tr("Audio"),
        // Translators: Shortcut category for seeking by time, step size and percentage.
        ShortcutCategory.Seeking => Tr("Seeking"),
        // Translators: Shortcut category for opening and managing files.
        ShortcutCategory.Files => Tr("Files"),
        // Translators: Shortcut category for playlist commands.
        ShortcutCategory.Playlists => Tr("Playlists"),
        // Translators: Shortcut category for saving and jumping to bookmarks.
        ShortcutCategory.Bookmarks => Tr("Bookmarks"),
        // Translators: Shortcut category for marking, saving and repeating selections.
        ShortcutCategory.Selections => Tr("Selections"),
        // Translators: Shortcut category for reading and loading subtitles.
        ShortcutCategory.Subtitles => Tr("Subtitles"),
        // Translators: Shortcut category for YouTube browsing and playback commands.
        ShortcutCategory.YouTube => Tr("YouTube"),
        // Translators: Shortcut category for downloading files and managing the download queue.
        ShortcutCategory.Downloads => Tr("Downloads"),
        ShortcutCategory.MusicServers => Subsonic.Words.Title,
        // Translators: Shortcut category for recording commands.
        ShortcutCategory.Recording => Tr("Recording"),
        // Translators: Shortcut category for tools and online services.
        ShortcutCategory.Tools => Tr("Tools"),
        // Translators: Shortcut page for combinations that work while another application has focus.
        ShortcutCategory.Global => Tr("Global Shortcuts"),
        _ => throw new ArgumentOutOfRangeException(nameof(category)),
    };

    internal ShortcutPreferences(Window parent, ShortcutSettings settings, ShortcutCategory category, GlobalShortcuts? globals)
        : base(new Panel(parent), category switch
        {
            ShortcutCategory.MusicServers => Subsonic.Words.ShortcutHelp,
            // Translators: Spoken description of the Global shortcuts settings page, read when the page is opened.
            ShortcutCategory.Global => Tr("System-wide shortcuts. Select an action, then edit the combination that triggers it from any application."),
            // Translators: Spoken description of a shortcut category in Preferences.
            _ => Tr("Select an action to change its keyboard shortcut. Some actions also have a secondary shortcut."),
        })
    {
        _settings = settings;
        _category = category;
        _globals = globals;
        _editor = new ShortcutEditor(settings, category);
        var panel = (Panel)Window;
        var heading = new StaticText(panel, label: Label(category));
        _list = new ListCtrl(panel, style: ListCtrlStyle.Report | ListCtrlStyle.SingleSelection);
        // Translators: Heading of the shortcut list column naming each command.
        _list.InsertColumn(0, Tr("Action"), 210);
        _list.InsertColumn(1, HasSecondary
            // Translators: Heading of the shortcut list column holding the first key combination of each command.
            ? Tr("Primary Shortcut")
            // Translators: Heading of the shortcut list column holding the key combination of each command, on the page
            // where a command has only one.
            : Tr("Shortcut"), 125);
        if (HasSecondary)
            // Translators: Heading of the shortcut list column holding the second, alternative key combination of each command.
            _list.InsertColumn(2, Tr("Secondary Shortcut"), 135);
        if (category == ShortcutCategory.MusicServers)
            // Translators: Column showing the window in which a music server shortcut works.
            _list.InsertColumn(2, Tr("Applies to"), 125);
        if (category == ShortcutCategory.General)
        {
            // Translators: Checkbox on the General shortcut page in Preferences; stop handling each action's alternative key combination.
            _disableSecondary = new CheckBox(panel, label: Tr("Disable secondary shortcuts"));
            // Translators: F1 help for the Disable secondary shortcuts checkbox on the General shortcut page.
            Help(_disableSecondary, Tr("Disables the alternative shortcuts in the Secondary Shortcut column so those keys keep their normal behavior in the interface. Primary and global shortcuts remain active. Your secondary shortcut assignments are kept and become active again when you clear this checkbox."));
        }
        _editPrimary = new Button(panel, label: HasSecondary
            // Translators: Button that changes the first key combination of the chosen command.
            ? Tr("Edit Primary Shortcut")
            // Translators: Button that changes the key combination of the chosen command, on the page where a command has only one.
            : Tr("Edit Shortcut"));
        // Translators: Button that changes the second, alternative key combination of the chosen command.
        _editSecondary = HasSecondary ? new Button(panel, label: Tr("Edit Secondary Shortcut")) : null;
        // Translators: Button that puts every shortcut on this page back to the combination the player came with.
        _reset = new Button(panel, label: Tr("Reset to Defaults"));

        var buttons = new BoxSizer(Orientation.Horizontal);
        buttons.Add(_editPrimary, flags: SizerFlags.BorderRight, border: 6);
        if (_editSecondary is not null)
            buttons.Add(_editSecondary, flags: SizerFlags.BorderRight, border: 6);
        buttons.Add(_reset);
        var sizer = new BoxSizer(Orientation.Vertical);
        sizer.Add(heading, flags: SizerFlags.BorderLeft | SizerFlags.BorderRight | SizerFlags.BorderTop, border: 8);
        sizer.Add(_list, proportion: 1, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        if (_disableSecondary is not null)
            sizer.Add(_disableSecondary, flags: SizerFlags.BorderLeft | SizerFlags.BorderRight | SizerFlags.BorderBottom, border: 8);
        sizer.Add(buttons, flags: SizerFlags.BorderLeft | SizerFlags.BorderRight | SizerFlags.BorderBottom, border: 8);
        panel.SetSizer(sizer);

        _list.ItemSelected += (_, _) => UpdateButtons();
        _list.ItemDeselected += (_, _) => UpdateButtons();
        _list.ItemActivated += (_, _) => Edit(ShortcutSlot.Primary);
        if (_disableSecondary is not null)
            _disableSecondary.Toggled += (_, _) => UpdateButtons();
        _editPrimary.Click += (_, _) => Edit(ShortcutSlot.Primary);
        if (_editSecondary is not null)
            _editSecondary.Click += (_, _) => Edit(ShortcutSlot.Secondary);
        _reset.Click += (_, _) => Reset();
        Refresh();
    }

    private bool HasSecondary => Actions.Any(action => action.SecondaryShortcut is not null);

    public override void Apply()
    {
        if (_disableSecondary is not null)
            _settings.DisableSecondary = _disableSecondary.Checked;
    }

    public override void Refresh()
    {
        if (_disableSecondary is not null)
            _disableSecondary.Checked = _settings.DisableSecondary;
        Rebuild();
    }

    private void Edit(ShortcutSlot slot)
    {
        var index = _list.SelectedIndex;
        if (index < 0 || index >= Actions.Length) return;
        var action = Actions[(int)index];
        if (slot == ShortcutSlot.Secondary && (!HasSecondary || action.SecondaryShortcut is null)) return;
        var shortcut = Capture();
        if (shortcut is null) return;
        if (!_editor.TryAssign(action, slot, shortcut.Value))
        {
            Messages.Show(
                // Translators: Shown when the combination the user pressed is already used by another command.
                Tr("That shortcut is already assigned to another action."),
                MessageBoxStyle.Ok | MessageBoxStyle.IconError, Window);
            return;
        }
        Rebuild(index);
    }

    private Shortcut? Capture()
    {
        using var dialog = new ShortcutCapture(Window, allowWin: _category == ShortcutCategory.Global);
        // Hot keys are exclusive, so any that are live would swallow the key press instead of it being recorded.
        _globals?.Suspend();
        try
        {
            return dialog.Show();
        }
        finally
        {
            _globals?.Resume();
        }
    }

    private void Reset()
    {
        if (!HasChangesFromDefaults()) return;
        if (Messages.Show(
            // Translators: Asks the user to confirm putting every shortcut on this page back to the combination the player came with.
            Tr("Reset the shortcuts on this page to their defaults?"),
            MessageBoxStyle.YesNo | MessageBoxStyle.IconQuestion, Window) != MessageBoxStyle.Yes) return;
        if (!_editor.TryReset())
        {
            Messages.Show(
                // Translators: A shortcut reset would overwrite a key assignment on a different page.
                Tr("A default shortcut is in use in another category. Change that assignment before resetting this page."),
                MessageBoxStyle.Ok | MessageBoxStyle.IconError, Window);
            return;
        }
        if (_disableSecondary is not null)
            _disableSecondary.Checked = false;
        Rebuild();
    }

    private void Rebuild(long selected = -1)
    {
        _list.Clear();
        foreach (var action in Actions)
        {
            var row = _list.AddItem(action.Label);
            _list.SetItem(row, 1, _editor.Get(action)?.ToDisplayString() ?? string.Empty);
            if (HasSecondary)
                _list.SetItem(row, 2, _editor.Get(action, ShortcutSlot.Secondary)?.ToDisplayString() ?? string.Empty);
            if (_category == ShortcutCategory.MusicServers)
                _list.SetItem(row, 2, ShortcutEditor.InServerBrowser(action)
                    // Translators: A music server shortcut available while browsing a server.
                    ? Tr("Server browser")
                    // Translators: A music server shortcut available in Luna's main window.
                    : Tr("Main player"));
        }
        if (selected >= 0 && selected < Actions.Length)
        {
            _list.SelectedIndex = selected;
            _list.SetFocused(selected);
            _list.EnsureVisible(selected);
            _list.Focus();
        }
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var index = _list.SelectedIndex;
        _editPrimary.Enabled = index >= 0;
        if (_editSecondary is not null)
            _editSecondary.Enabled = index >= 0 && index < Actions.Length && Actions[(int)index].SecondaryShortcut is not null;
        _reset.Enabled = HasChangesFromDefaults();
    }

    private bool HasChangesFromDefaults() => _disableSecondary?.Checked == true || _editor.HasChanges;
}

internal sealed partial class ShortcutCapture : IDisposable
{
    private const int AcceptId = 17031;
    private const int VirtualKeyLeftWindows = 0x5B;
    private const int VirtualKeyRightWindows = 0x5C;
    private readonly Dialog _dialog;
    private readonly bool _allowWin;
    private Shortcut? _shortcut;

    /// <param name="allowWin">Whether the Windows key counts as a modifier. Off for a local shortcut, which
    /// cannot use it: an accelerator table has no way to express that modifier.</param>
    internal ShortcutCapture(Window parent, bool allowWin = false)
    {
        _allowWin = allowWin;
        // A system-wide shortcut is a different thing from one that only works here, and the window that
        // asks for it says so - otherwise the two are indistinguishable once open.
        _dialog = new Dialog(parent, title: allowWin
            // Translators: Title of the window that waits for a combination that will work while another program is in front.
            ? Tr("Set Global Shortcut")
            // Translators: Title of the small window that waits for the user to press the combination they want.
            : Tr("Set Shortcut"));
        var label = new StaticText(_dialog, label: allowWin
            // Translators: Message in the window that waits for a system-wide key combination. Escape is the name of the key that closes it.
            ? Tr("Press the desired global shortcut. Escape cancels.")
            // Translators: Message in the window that waits for a key combination. Escape is the name of the key that closes it.
            : Tr("Press the desired shortcut. Escape cancels."));
        var sizer = new BoxSizer(Orientation.Vertical);
        sizer.Add(label, flags: SizerFlags.All, border: 10);
        _dialog.SetSizer(sizer);
        _dialog.Fit();
        _dialog.Center(onParent: true);
        _dialog.Bind(WxEvents.CharHook, OnKey);
    }

    internal Shortcut? Show() => _dialog.ShowModal() == AcceptId ? _shortcut : null;
    public void Dispose() => _dialog.Dispose();

    private void OnKey(object? sender, KeyEventArgs args)
    {
        if (args.Code == Key.Escape)
        {
            _dialog.EndModal(StandardId.Cancel);
            return;
        }
        var key = ShortcutKeys.NameOf(args.Code, args.KeyCode);
        if (key is null) return;
        var modifiers = ShortcutModifiers.None;
        if (args.Control) modifiers |= ShortcutModifiers.Control;
        if (args.Shift) modifiers |= ShortcutModifiers.Shift;
        if (args.Alt) modifiers |= ShortcutModifiers.Alt;
        if (_allowWin && IsWindowsKeyDown()) modifiers |= ShortcutModifiers.Win;
        _shortcut = new Shortcut(key, modifiers);
        _dialog.EndModal(AcceptId);
    }

    /// <summary>wxMSW fills only shift, control and alt on a key event, so the Windows key is invisible to it
    /// and has to be read from the platform. Asked once, as a key arrives - this is not polling.</summary>
    private static bool IsWindowsKeyDown()
        => (GetAsyncKeyState(VirtualKeyLeftWindows) & 0x8000) != 0
            || (GetAsyncKeyState(VirtualKeyRightWindows) & 0x8000) != 0;

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int virtualKey);
}
