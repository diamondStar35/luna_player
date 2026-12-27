using System.Text.Json;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.YouTube;

namespace LunaPlayer.Tests.YouTube;

[TestClass, TestCategory("Unit")]
public sealed class ClientTests
{
    [TestMethod]
    public void ExistingSettingsLeaveClientSelectionToYtDlp()
    {
        var settings = JsonSerializer.Deserialize("""{"youTube":{"videoQuality":"P480"}}""",
            SettingsJsonContext.Default.Settings)!;
        Assert.AreEqual(VideoQuality.P480, settings.YouTube.VideoQuality);
        Assert.AreEqual(YouTubeClient.Default, settings.YouTube.PlayerClient);
        Assert.IsTrue(settings.YouTube.UsePoTokenProvider);
        var arguments = new List<string>();
        Utils.AddExtractionOptions(arguments, settings.YouTube, settings.YouTube.PlayerClient);
        Assert.DoesNotContain("--extractor-args", arguments);
        Assert.DoesNotContain("--no-warnings", arguments);
    }

    [TestMethod]
    [DataRow("Android", "android")]
    [DataRow("Web", "web")]
    [DataRow("MobileWeb", "mweb")]
    [DataRow("IOS", "ios")]
    [DataRow("TV", "tv")]
    [DataRow("WebEmbedded", "web_embedded")]
    [DataRow("AndroidVr", "android_vr")]
    [DataRow("WebCreator", "web_creator")]
    [DataRow("WebSafari", "web_safari")]
    [DataRow("SamsungTV", "tv_samsung")]
    [DataRow("VisionOS", "visionos")]
    public void ManualClientIsPassedOnlyOnTheInitialAttempt(string choice, string name)
    {
        var settings = new YouTubeSettings { PlayerClient = Enum.Parse<YouTubeClient>(choice) };
        var arguments = new List<string>();
        Utils.AddExtractionOptions(arguments, settings, settings.PlayerClient);
        Assert.Contains("--extractor-args", arguments);
        Assert.Contains($"youtube:player_client={name}", arguments);
        arguments.Clear();
        Utils.AddExtractionOptions(arguments, settings, YouTubeClient.Default);
        Assert.DoesNotContain("--extractor-args", arguments);
        Assert.AreEqual(choice, settings.PlayerClient.ToString());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CookiesTakePrecedenceOverAnIncompatibleClient(bool firefox)
    {
        using var workspace = new Workspace();
        var settings = new YouTubeSettings
        {
            PlayerClient = YouTubeClient.Android,
            CookiesFromFirefox = firefox,
            CookiesPath = workspace.File("cookies.txt", "")
        };
        var arguments = new List<string>();
        Utils.AddExtractionOptions(arguments, settings, settings.PlayerClient);
        Assert.Contains(firefox ? "--cookies-from-browser" : "--cookies", arguments);
        Assert.DoesNotContain(firefox ? "--cookies" : "--cookies-from-browser", arguments);
        Assert.DoesNotContain("--extractor-args", arguments);
        arguments.Clear();
        Utils.AddExtractionOptions(arguments, settings, YouTubeClient.MobileWeb);
        Assert.Contains("youtube:player_client=mweb", arguments);
    }
}
