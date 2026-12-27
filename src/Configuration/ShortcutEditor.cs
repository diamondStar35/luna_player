using LunaPlayer.Actions;
using LunaPlayer.Configuration.Models;

namespace LunaPlayer.Configuration;

/// <summary>Each category edits the same Preferences draft. Conflicts follow where a key works,
/// even when its other assignment is on a page that has never been opened.</summary>
internal sealed class ShortcutEditor(ShortcutSettings settings, ShortcutCategory category)
{
    internal ActionDefinition[] Actions { get; } = category == ShortcutCategory.Global
        ? [.. GlobalActions.All]
        : [.. ActionRegistry.All.Concat(MusicServerActions.All).Where(action => action.Category == category)];

    internal static bool InServerBrowser(ActionDefinition action)
        => action.Category == ShortcutCategory.MusicServers && MusicServerActions.All.Contains(action);

    private static IReadOnlyList<ActionDefinition> Scope(ActionDefinition action)
        => action.Category == ShortcutCategory.Global ? GlobalActions.All
            : InServerBrowser(action) ? MusicServerActions.All : ActionRegistry.All;

    private Dictionary<ActionId, Shortcut> Overrides(ActionDefinition action, ShortcutSlot slot)
    {
        if (action.Category == ShortcutCategory.Global) return settings.Global;
        if (InServerBrowser(action)) return settings.MusicServers;
        return slot == ShortcutSlot.Primary ? settings.Primary : settings.Secondary;
    }

    private static Shortcut? Default(ActionDefinition action, ShortcutSlot slot)
        => slot == ShortcutSlot.Primary ? action.PrimaryShortcut : action.SecondaryShortcut;

    internal Shortcut? Get(ActionDefinition action, ShortcutSlot slot = ShortcutSlot.Primary)
    {
        if (slot == ShortcutSlot.Secondary && action.SecondaryShortcut is null) return null;
        return Overrides(action, slot).TryGetValue(action.Id, out var value) ? value : Default(action, slot);
    }

    internal bool TryAssign(ActionDefinition action, ShortcutSlot slot, Shortcut shortcut)
    {
        if (slot == ShortcutSlot.Secondary && action.SecondaryShortcut is null) return false;
        foreach (var other in Scope(action))
        {
            if ((other.Id != action.Id || slot != ShortcutSlot.Primary) && Get(other) == shortcut) return false;
            if ((other.Id != action.Id || slot != ShortcutSlot.Secondary)
                && Get(other, ShortcutSlot.Secondary) == shortcut) return false;
        }
        var overrides = Overrides(action, slot);
        if (shortcut == Default(action, slot)) overrides.Remove(action.Id);
        else overrides[action.Id] = shortcut;
        return true;
    }

    internal bool HasChanges => Actions.Any(action => Get(action) != action.PrimaryShortcut
        || Get(action, ShortcutSlot.Secondary) != action.SecondaryShortcut);

    internal bool TryReset()
    {
        // A default key may have been reassigned on a different page. Never silently undo that edit.
        foreach (var action in Actions)
        {
            foreach (var other in Scope(action))
            {
                if (other.Category == category) continue;
                if (Get(other) is Shortcut primary && (primary == action.PrimaryShortcut || primary == action.SecondaryShortcut)
                    || Get(other, ShortcutSlot.Secondary) is Shortcut secondary
                        && (secondary == action.PrimaryShortcut || secondary == action.SecondaryShortcut))
                    return false;
            }
        }
        foreach (var action in Actions)
        {
            Overrides(action, ShortcutSlot.Primary).Remove(action.Id);
            if (action.SecondaryShortcut is not null)
                Overrides(action, ShortcutSlot.Secondary).Remove(action.Id);
        }
        return true;
    }
}
