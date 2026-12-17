using System.Text.Json;
using System.Net;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;
using LunaPlayer.Playback.Midi;
using LunaPlayer.Tests.Infrastructure;

namespace LunaPlayer.Tests.Playback;

[TestClass, TestCategory("Unit")]
public sealed class MidiTests
{
    [TestMethod]
    [DataRow("song.mid")]
    [DataRow("song.MIDI")]
    public void MidiIsRecognized(string path)
    {
        Assert.IsTrue(Renderer.IsMidi(path));
        Assert.Contains(Path.GetExtension(path).ToLowerInvariant(), MediaLibrary.SupportedExtensions);
    }

    [TestMethod]
    public void SoundFontDefaultsToEmptyAndSurvivesCopyApplyAndJson()
    {
        var settings = new Settings();
        Assert.AreEqual(string.Empty, settings.Audio.MidiSoundFont);
        settings.Audio.MidiSoundFont = @"C:\Fonts\My Font.sf2";
        var copy = settings.Copy();
        var target = new Settings(); target.ApplyValues(copy);
        var json = JsonSerializer.Serialize(target, SettingsJsonContext.Default.Settings);
        Assert.AreEqual(settings.Audio.MidiSoundFont,
            JsonSerializer.Deserialize(json, SettingsJsonContext.Default.Settings)!.Audio.MidiSoundFont);
        copy.Audio.MidiSoundFont = string.Empty;
        Assert.AreNotEqual(copy.Audio.MidiSoundFont, settings.Audio.MidiSoundFont);
    }

    [TestMethod]
    public async Task MissingSoundFontRaisesSpecificWarning()
    {
        using var workspace = new Workspace();
        using var renderer = new Renderer(() => string.Empty, workspace.Root);
        await Assert.ThrowsAsync<MissingSoundFontException>(() => renderer.ResolveAsync("song.mid", null, CancellationToken.None));
    }

    [TestMethod]
    public async Task DeletedSoundFontAlsoRaisesSetupWarning()
    {
        using var workspace = new Workspace();
        using var renderer = new Renderer(() => Path.Combine(workspace.Root, "deleted.sf2"), workspace.Root);
        await Assert.ThrowsAsync<MissingSoundFontException>(() => renderer.ResolveAsync("song.mid", null, CancellationToken.None));
    }

    [TestMethod]
    public void InvalidSoundFontIsRejected()
    {
        using var workspace = new Workspace();
        Assert.Throws<InvalidDataException>(() => SoundFonts.Validate(workspace.File("invalid.sf2", "invalid")));
    }

    [TestMethod]
    [DataRow(HttpStatusCode.NotFound)]
    [DataRow(HttpStatusCode.InternalServerError)]
    public void FailedDownloadsRemoveStagingAndPreserveExistingSoundFont(HttpStatusCode status)
    {
        using var workspace = new Workspace();
        var original = workspace.File("GeneralUser-GS-2.0.3.sf2", "original");
        using var client = new HttpClient(new Handler(status));
        Assert.Throws<HttpRequestException>(() => SoundFonts.Download(workspace.Root, _ => { }, CancellationToken.None, client));
        Assert.AreEqual("original", File.ReadAllText(original));
        Assert.IsEmpty(Directory.GetDirectories(workspace.Root));
    }

    [TestMethod]
    public void CorruptDownloadCannotBecomeTheSelectedSoundFont()
    {
        using var workspace = new Workspace();
        using var client = new HttpClient(new Handler(HttpStatusCode.OK));
        Assert.Throws<InvalidDataException>(() => SoundFonts.Download(workspace.Root, _ => { }, CancellationToken.None, client));
        Assert.IsEmpty(Directory.GetFileSystemEntries(workspace.Root));
    }

    [TestMethod]
    public void CancellationRemovesStagingAndDoesNotInstallASoundFont()
    {
        using var workspace = new Workspace();
        using var client = new HttpClient(new Handler(HttpStatusCode.OK));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => SoundFonts.Download(workspace.Root, _ => { }, cancellation.Token, client));
        Assert.IsEmpty(Directory.GetFileSystemEntries(workspace.Root));
    }

    [TestMethod]
    public void InstallerAndApplicationSupportTheSameFormats()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "src", "LunaPlayer.iss"))) root = root.Parent;
        Assert.IsNotNull(root);
        var script = File.ReadAllText(Path.Combine(root.FullName, "src", "LunaPlayer.iss"));
        var block = script[script.IndexOf("#dim Extensions[", StringComparison.Ordinal)..script.IndexOf("#define Index", StringComparison.Ordinal)];
        var extensions = System.Text.RegularExpressions.Regex.Matches(block, "\"(\\.[a-z0-9]+)\"")
            .Select(match => match.Groups[1].Value).Order().ToArray();
        CollectionAssert.AreEqual(MediaLibrary.SupportedExtensions.Order().ToArray(), extensions);
    }

    private sealed class Handler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(status) { Content = new ByteArrayContent("invalid"u8.ToArray()) });
        }
    }

    [TestMethod]
    public void ChangingSoundFontDoesNotRestartAStoppedMidi()
    {
        using var engine = new FakeEngine();
        using var player = new LunaPlayer.Playback.Player(engine);
        player.OpenFile("song.mid");
        player.Stop();
        var loads = engine.Loads.Count;
        player.RefreshMidiSoundFont();
        Assert.AreEqual(loads, engine.Loads.Count);
        Assert.IsFalse(player.IsLoaded);
    }

    [TestMethod]
    public void DisposedRendererRejectsPreparation()
    {
        using var workspace = new Workspace();
        var renderer = new Renderer(() => string.Empty, workspace.Root);
        renderer.Dispose();
        Assert.Throws<ObjectDisposedException>(() => renderer.ResolveAsync("song.mid", null, CancellationToken.None));
    }

    [TestMethod]
    public void TempoMapCombinesTracksAndRetainsStableOrdering()
    {
        using var workspace = new Workspace();
        var path = Path.Combine(workspace.Root, "tempo.mid");
        // Format 1: tempo track changes from 120 to 60 BPM at tick 480.
        File.WriteAllBytes(path, Convert.FromHexString(
            "4D546864000000060001000201E0" +
            "4D54726B0000001300FF510307A1208360FF51030F424000FF2F00" +
            "4D54726B0000000D00903C648740803C0000FF2F00"));
        var timeline = Timeline.Read(path);
        Assert.AreEqual(1.5, timeline.Duration, 0.0001);
        Assert.AreEqual(1.5, timeline.Events.Last().Seconds, 0.0001);
        Assert.AreEqual(0, timeline.Events.First().Seconds);
    }
}
