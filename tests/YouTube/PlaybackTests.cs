using System.Text.Json;
using LunaPlayer.Configuration.Models;
using LunaPlayer.YouTube;
using LunaPlayer.YouTube.Client;
using LunaPlayer.YouTube.Download;
using LunaPlayer.YouTube.Playback;

namespace LunaPlayer.Tests.YouTube;

[TestClass, TestCategory("Unit")]
public sealed class PlaybackTests
{
    [TestMethod]
    [DataRow(0, "bv*+ba/b")]
    [DataRow(-1, "wv*+wa/w")]
    [DataRow(720, "bv*[height<=?720]+ba/b[height<=?720]/bv*+ba/b")]
    public void VideoCanUseSeparateTracksOrOneCombinedStream(int quality, string selector)
    {
        Assert.AreEqual(selector, Runner.Format(false, quality));
    }

    [TestMethod]
    public void DownloadsKeepWarningsEnabled()
    {
        var request = new Request { Url = "https://example.org", Folder = "downloads" };
        Assert.DoesNotContain("--no-warnings", Arguments.Build(request));
    }

    [TestMethod]
    public void SplitTracksAreIdentifiedByCodecAndExpireTogether()
    {
        using var json = JsonDocument.Parse("""
            {"requested_formats":[
              {"url":"https://test/audio?expire=2000001000","vcodec":"none","acodec":"opus"},
              {"url":"https://test/video?expire=2000002000","vcodec":"av1","acodec":"none"}
            ]}
            """);
        var pair = Helpers.PickStream(json.RootElement, false);
        Assert.IsNotNull(pair);
        var result = Resolver.Ready(YouTubeResult.None, pair.Value).Value;
        Assert.IsNotNull(result);
        Assert.AreEqual("https://test/video?expire=2000002000", result.Url);
        Assert.AreEqual("https://test/audio?expire=2000001000", result.AudioUrl);
        Assert.AreEqual(DateTimeOffset.FromUnixTimeSeconds(2000001000 - 120), result.Expires);
        var audio = Helpers.PickStream(json.RootElement, true);
        Assert.AreEqual(result.AudioUrl, audio?.Url);
        Assert.IsNull(audio?.AudioUrl);
    }

    [TestMethod]
    public void CombinedVideoAndAudioOnlyFormatsUseOneAddress()
    {
        using var combined = JsonDocument.Parse("""{"url":"https://test/both","vcodec":"avc","acodec":"aac"}""");
        var single = Helpers.PickStream(combined.RootElement, false);
        Assert.AreEqual("https://test/both", single?.Url);
        Assert.IsNull(single?.AudioUrl);
        using var audio = JsonDocument.Parse("""{"url":"https://test/audio","vcodec":"none","acodec":null}""");
        Assert.AreEqual("https://test/audio", Helpers.PickStream(audio.RootElement, true)?.Url);
        Assert.IsNull(Helpers.PickStream(audio.RootElement, false));
    }

    [TestMethod]
    public void IncompleteSplitVideoIsRetriedInsteadOfPlayingSilently()
    {
        using var json = JsonDocument.Parse("""
            {"requested_formats":[{"url":"https://test/video","acodec":"none"},{"vcodec":"none"}]}
            """);
        Assert.IsNull(Helpers.PickStream(json.RootElement, false));
        Assert.IsNull(Helpers.PickStream(["https://test/video", "invalid"], false));
    }

    [TestMethod]
    public void DirectUrlFallbackKeepsTheSecondTrackAndCanPlayItAlone()
    {
        string[] urls = ["https://test/video", "https://test/audio"];
        var pair = Helpers.PickStream(urls, false);
        Assert.AreEqual(urls[0], pair?.Url);
        Assert.AreEqual(urls[1], pair?.AudioUrl);
        var audio = Helpers.PickStream(urls, true);
        Assert.AreEqual(urls[1], audio?.Url);
        Assert.IsNull(audio?.AudioUrl);
    }

    [TestMethod]
    public void ClientChangeBypassesPrefetchedStreams()
    {
        var settings = new Settings();
        using var cache = new ResolveCache(new Resolver(new Runner(settings)));
        var key = cache.Key("watch", false, 720);
        settings.YouTube.PlayerClient = YouTubeClient.MobileWeb;
        Assert.AreNotEqual(key, cache.Key("watch", false, 720));
        var withProvider = cache.Key("watch", false, 720);
        settings.YouTube.UsePoTokenProvider = false;
        Assert.AreNotEqual(withProvider, cache.Key("watch", false, 720));
    }

    [TestMethod]
    public void TheDiagnosticRetainsTheCauseWithoutSignedUrlsOrProgress()
    {
        var messages = new YtDlpDiagnostics();
        messages.Add("WARNING: Formats skipped because they are missing a URL. See https://test/?sig=secret");
        messages.Add("WARNING: Only images are available");
        messages.Add("ERROR: Requested format is not available");
        for (var i = 0; i < 20; i++) messages.Add($"Progress {i}");
        var failure = messages.Failure(1);
        StringAssert.StartsWith(failure, "ERROR: Requested format");
        StringAssert.Contains(failure, "missing a URL");
        Assert.IsFalse(failure.Contains("secret", StringComparison.Ordinal));
        Assert.IsFalse(failure.Contains("Progress", StringComparison.Ordinal));
        Assert.IsFalse(Runner.RateLimited(new YtDlpRun([], failure)));
    }

    [TestMethod]
    public void RateLimitIsNotHiddenByOtherWarningsOrTheFinalError()
    {
        var messages = new YtDlpDiagnostics();
        messages.Add("WARNING: Retrying");
        messages.Add("WARNING: HTTP Error 429: Too Many Requests");
        messages.Add("WARNING: Only images are available");
        messages.Add("ERROR: Requested format is not available");
        Assert.IsTrue(Runner.RateLimited(new YtDlpRun([], messages.Failure(1))));
    }
}
