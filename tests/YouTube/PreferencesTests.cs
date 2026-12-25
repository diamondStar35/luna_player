using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.UI.YouTube;
using WxSharp;

namespace LunaPlayer.Tests.YouTube;

[TestClass, DoNotParallelize, TestCategory("Integration")]
public sealed class PreferencesTests
{
    [STATestMethod]
    public void ClientChoiceHasContextHelpAndTracksTheSettingsDraft()
    {
        NativeHost.Initialize();
        using var app = new App();
        using var frame = new Frame(title: "YouTube preferences");
        var settings = new Settings();
        var draft = settings.Copy();
        var page = new GeneralPreferences(frame, draft.YouTube, null!);
        var choice = (Choice)NativeFields.Read(typeof(GeneralPreferences), page, "_playerClient")!;
        Assert.AreEqual(Enum.GetValues<YouTubeClient>().Length, choice.Count);
        Assert.AreEqual(0, choice.SelectedIndex);
        StringAssert.Contains(choice[0], "yt-dlp");
        StringAssert.Contains(page.GetContextHelp(choice), "yt-dlp");
        choice.SelectedIndex = (int)YouTubeClient.Android;
        Assert.AreEqual(YouTubeClient.Default, draft.YouTube.PlayerClient);
        page.Apply();
        Assert.AreEqual(YouTubeClient.Default, settings.YouTube.PlayerClient);
        Assert.IsTrue(new Changes(settings, draft).ApplyTo(settings));
        using var workspace = new Workspace();
        var path = Path.Combine(workspace.Root, "settings.json");
        var store = new SettingsStore(path);
        Assert.IsTrue(store.SaveExplicit(settings), store.LastError);
        var loaded = new SettingsStore(path).LoadForStartup();
        Assert.AreEqual(YouTubeClient.Android, loaded.YouTube.PlayerClient);
        draft.YouTube.PlayerClient = YouTubeClient.MobileWeb;
        page.Refresh();
        Assert.AreEqual((int)draft.YouTube.PlayerClient, choice.SelectedIndex);
    }
}
