using LunaPlayer.Actions;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.UI.Preferences;
using WxSharp;

namespace LunaPlayer.Tests.Presentation;

[TestClass, DoNotParallelize, TestCategory("Integration")]
public sealed class ShortcutPreferencesTests
{
    [STATestMethod]
    public void EachCommandAppearsOnOnePageAndSecondarySettingsAreShared()
    {
        NativeHost.Initialize();
        using var app = new App();
        using var frame = new Frame(title: "Shortcut categories");
        var settings = new ShortcutSettings();
        var listed = new List<ActionId>();
        foreach (var category in Enum.GetValues<ShortcutCategory>())
        {
            var page = new ShortcutPreferences(frame, settings, category, null);
            var list = (ListCtrl)NativeFields.Read(typeof(ShortcutPreferences), page, "_list")!;
            var toggle = (CheckBox?)NativeFields.Read(typeof(ShortcutPreferences), page, "_disableSecondary");
            var editor = (ShortcutEditor)NativeFields.Read(typeof(ShortcutPreferences), page, "_editor")!;
            Assert.IsNotEmpty(editor.Actions);
            Assert.AreEqual((long)editor.Actions.Length, list.Count);
            Assert.IsTrue(editor.Actions.All(action => action.Category == category));
            Assert.AreEqual(category == ShortcutCategory.General, toggle is not null);
            if (toggle is not null) toggle.Checked = true;
            page.Apply();
            if (category != ShortcutCategory.Global)
                listed.AddRange(editor.Actions.Select(action => action.Id));
        }
        Assert.IsTrue(settings.DisableSecondary);
        CollectionAssert.AreEquivalent(ActionRegistry.All.Concat(MusicServerActions.All)
            .Select(action => action.Id).ToArray(), listed);
    }

    [STATestMethod]
    public void DraftChecksOtherPagesAndResetsJustTheSelectedCategory()
    {
        NativeHost.Initialize();
        using var app = new App();
        var live = new Settings();
        var draft = live.Copy();
        var audio = new ShortcutEditor(draft.Shortcuts, ShortcutCategory.Audio);
        var playback = new ShortcutEditor(draft.Shortcuts, ShortcutCategory.Playback);
        var volume = audio.Actions.Single(action => action.Id == ActionId.VolumeUp);
        var play = playback.Actions.Single(action => action.Id == ActionId.PlayPause);
        Assert.IsFalse(audio.TryAssign(volume, ShortcutSlot.Primary, new Shortcut("enter")));
        Assert.IsTrue(audio.TryAssign(volume, ShortcutSlot.Primary, new Shortcut("f22")));
        Assert.IsFalse(playback.TryAssign(play, ShortcutSlot.Secondary, new Shortcut("f22")));
        Assert.IsTrue(playback.TryAssign(play, ShortcutSlot.Secondary, new Shortcut("up")));
        Assert.IsFalse(audio.TryReset());
        Assert.AreEqual(new Shortcut("f22"), audio.Get(volume));
        Assert.IsTrue(playback.TryReset());
        Assert.IsFalse(playback.HasChanges);
        Assert.IsTrue(audio.HasChanges);
        Assert.IsEmpty(live.Shortcuts.Primary);
        Assert.IsTrue(new Changes(live, draft).ApplyTo(live));
        Assert.AreEqual(new Shortcut("f22"), live.Shortcuts.Primary[ActionId.VolumeUp]);
    }

    [STATestMethod]
    public void ServerBackspaceIsIndependentFromThePlayerAndCanBeReassigned()
    {
        NativeHost.Initialize();
        using var app = new App();
        var settings = new Settings();
        var editor = new ShortcutEditor(settings.Shortcuts, ShortcutCategory.MusicServers);
        var back = editor.Actions.Single(action => action.Id == ActionId.ServerBack);
        var open = editor.Actions.Single(action => action.Id == ActionId.OpenMusicServers);
        Assert.AreEqual(new Shortcut("backspace"), editor.Get(back));
        Assert.IsFalse(editor.TryAssign(open, ShortcutSlot.Primary, new Shortcut("backspace")));
        Assert.IsFalse(editor.TryAssign(back, ShortcutSlot.Primary, new Shortcut("enter")));
        var custom = new Shortcut("left", ShortcutModifiers.Alt);
        Assert.IsTrue(editor.TryAssign(back, ShortcutSlot.Primary, custom));
        settings.NormalizeShortcuts();
        Assert.AreEqual(custom, settings.Shortcuts.MusicServers[back.Id]);
        Assert.IsFalse(settings.Shortcuts.Primary.ContainsKey(back.Id));
        Assert.IsTrue(editor.TryReset());
        Assert.AreEqual(new Shortcut("backspace"), editor.Get(back));
    }
}
