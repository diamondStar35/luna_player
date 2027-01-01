using System.Text.Json;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Tests.Infrastructure;

namespace LunaPlayer.Tests.Configuration;

[TestClass]
public sealed class AppearanceTests
{
    [TestMethod]
    public void LegacyAppearanceAndSubtitleSettingsMoveWithoutLosingTheirValues()
    {
        const string json = """
            {"version":4,"general":{"theme":"Dark","startMaximized":true,"speakWindowTitle":true,"subtitleInterrupt":true}}
            """;
        var settings = JsonSerializer.Deserialize(json, SettingsJsonContext.Default.Settings)!;
        Assert.AreEqual(5, settings.Version);
        Assert.AreEqual(AppTheme.Dark, settings.Appearance.Theme);
        Assert.IsTrue(settings.Appearance.StartMaximized);
        Assert.IsTrue(settings.Appearance.ShowTrackInTitle);
        Assert.IsTrue(settings.Subtitles.Interrupt);
        using var written = JsonDocument.Parse(JsonSerializer.Serialize(settings, SettingsJsonContext.Default.Settings));
        var general = written.RootElement.GetProperty("general");
        Assert.IsFalse(general.TryGetProperty("theme", out _));
        Assert.IsFalse(general.TryGetProperty("startMaximized", out _));
        Assert.IsFalse(general.TryGetProperty("speakWindowTitle", out _));
        Assert.IsFalse(general.TryGetProperty("subtitleInterrupt", out _));
        using var work = new Workspace();
        var path = work.File("settings.json", json);
        Assert.AreEqual(AppTheme.Dark, SettingsStore.PeekTheme(path));
        File.WriteAllText(path, written.RootElement.GetRawText());
        Assert.AreEqual(AppTheme.Dark, SettingsStore.PeekTheme(path));
        Assert.IsTrue(SettingsStore.PeekStartMaximized(path));
    }

    [TestMethod]
    public void AppearanceAndSubtitleDraftsRemainIndependentAndRejectMalformedColors()
    {
        var original = new Settings();
        var draft = original.Copy();
        draft.Appearance.BackgroundColor = "#123456";
        draft.Appearance.VideoLayout = VideoLayout.SeparateArea;
        draft.Subtitles.FontSize = 44;
        Assert.AreEqual(string.Empty, original.Appearance.BackgroundColor);
        Assert.AreNotEqual(44d, original.Subtitles.FontSize);
        original.ApplyValues(draft);
        Assert.AreEqual("#123456", original.Appearance.BackgroundColor);
        Assert.AreEqual(44d, original.Subtitles.FontSize);
        using var work = new Workspace();
        var path = work.File("settings.json", JsonSerializer.Serialize(original, SettingsJsonContext.Default.Settings));
        Assert.AreEqual(VideoLayout.SeparateArea, SettingsStore.PeekVideoLayout(path));
        original.Subtitles.TextColor = "invalid";
        Assert.Throws<JsonException>(() => original.ValidateStored());
    }

    [TestMethod]
    public void NewSectionsTakePrecedenceOverLegacyKeysAndVersionlessFilesStillMigrate()
    {
        const string mixed = """
            {"version":4,"general":{"theme":"Dark","subtitleInterrupt":true},
            "appearance":{"theme":"Light"},"subtitles":{"interrupt":false}}
            """;
        var current = JsonSerializer.Deserialize(mixed, SettingsJsonContext.Default.Settings)!;
        Assert.AreEqual(AppTheme.Light, current.Appearance.Theme);
        Assert.IsFalse(current.Subtitles.Interrupt);
        var legacy = JsonSerializer.Deserialize("{\"general\":{\"theme\":\"Dark\",\"subtitleInterrupt\":true}}", SettingsJsonContext.Default.Settings)!;
        Assert.AreEqual(AppTheme.Dark, legacy.Appearance.Theme);
        Assert.IsTrue(legacy.Subtitles.Interrupt);
    }
}
