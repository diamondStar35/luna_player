using LunaPlayer.Configuration.Models;

namespace LunaPlayer.Playback;

internal static class SubtitleStyle
{
    internal static IReadOnlyDictionary<string, object> Options(SubtitleSettings settings) => new Dictionary<string, object>
    {
        ["sub-ass-override"] = "no",
        ["sub-font"] = settings.Font,
        ["sub-font-size"] = settings.FontSize,
        ["sub-bold"] = settings.Bold,
        ["sub-color"] = settings.TextColor,
        ["sub-back-color"] = settings.BackgroundColor,
        ["sub-border-color"] = settings.OutlineColor,
        ["sub-border-size"] = settings.OutlineSize,
        ["sub-border-style"] = settings.ShowBackground ? "background-box" : "outline-and-shadow",
        ["sub-shadow-offset"] = settings.ShadowOffset,
        ["sub-pos"] = settings.Position,
    };
}
