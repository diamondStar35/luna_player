using System.Runtime.ExceptionServices;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Playback.Midi;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.UI.Audio;
using LunaPlayer.UI.Services;
using NAudio.Wave;
using WxSharp;

namespace LunaPlayer.Tests.Playback;

[TestClass, DoNotParallelize, TestCategory("Integration")]
public sealed class MidiSystemTests
{
    [TestMethod]
    public async Task GeneralUserDownloadRendersAudibleMidiAndNativeTransportWorks()
    {
        var font = Environment.GetEnvironmentVariable("LUNA_TEST_SOUNDFONT");
        if (string.IsNullOrEmpty(font)) Assert.Inconclusive("Set LUNA_TEST_SOUNDFONT to an SF2 file for MIDI system tests.");
        using var workspace = new Workspace();
        var midi = Path.Combine(workspace.Root, "test.mid");
        // Four beats at 120 BPM, middle C on channel 1.
        File.WriteAllBytes(midi, Convert.FromHexString("4D546864000000060000000101E04D54726B0000000D00903C648F00803C0000FF2F00"));
        var selected = font;
        using var renderer = new Renderer(() => selected, Path.Combine(workspace.Root, "cache"));
        var input = await renderer.ResolveAsync(midi, null, CancellationToken.None);
        using (var audio = new WaveFileReader(input.Address))
        {
            Assert.AreEqual(4, audio.TotalTime.TotalSeconds, 0.01);
            var bytes = new byte[44100];
            Assert.IsGreaterThan(0, audio.Read(bytes, 0, bytes.Length));
            Assert.IsTrue(bytes.Any(value => value != 0), "The soundfont must produce non-silent PCM audio.");
        }
        Assert.AreEqual(input.Address, (await renderer.ResolveAsync(midi, null, CancellationToken.None)).Address);
        File.SetLastWriteTimeUtc(midi, DateTime.UtcNow.AddMinutes(1));
        Assert.AreNotEqual(input.Address, (await renderer.ResolveAsync(midi, null, CancellationToken.None)).Address);
        using var engine = NativeHost.Create();
        Assert.IsTrue(engine.Load(input.Address, paused: true));
        await NativeHost.Until(() => !engine.IsLoading && engine.Duration is > 0);
        Assert.AreEqual(4, engine.Duration!.Value, 0.1);
        engine.SeekAbsolute(1);
        await NativeHost.Until(() => engine.Elapsed is > 0.9);
        engine.Play();
        await NativeHost.Until(() => !engine.IsPaused && engine.Elapsed is > 1.1);
        engine.Pause();
        await NativeHost.Until(() => engine.IsPaused);
        engine.Stop();
        engine.Dispose();
        renderer.Dispose();
        Assert.IsEmpty(Directory.GetDirectories(Path.Combine(workspace.Root, "cache")));
        using var second = new Renderer(() => selected, Path.Combine(workspace.Root, "cache"));
        selected = Path.Combine(workspace.Root, "removed.sf2");
        await Assert.ThrowsAsync<MissingSoundFontException>(() => second.ResolveAsync(midi, null, CancellationToken.None));
    }

    [TestMethod]
    public void OptionalRealDownloadPassesHashAndSoundFontValidation()
    {
        var directory = Environment.GetEnvironmentVariable("LUNA_TEST_SOUNDFONT_DOWNLOAD");
        if (string.IsNullOrEmpty(directory)) Assert.Inconclusive("Set LUNA_TEST_SOUNDFONT_DOWNLOAD to a test output directory to test the real download.");
        var updates = 0;
        var path = SoundFonts.Download(directory, _ => updates++, CancellationToken.None);
        SoundFonts.Validate(path);
        Assert.IsGreaterThan(0, updates);
        Assert.IsTrue(File.Exists(Path.Combine(directory, "GeneralUser-GS-LICENSE.txt")));
        Assert.IsEmpty(Directory.GetDirectories(directory));
    }

    [TestMethod]
    public void NativeMidiPreferencesExposePathBrowseAndDownloadAndApplyOnlyWhenAccepted()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                NativeHost.Initialize();
                using var app = new App();
                using var frame = new Frame(title: "MIDI preferences system test");
                var settings = new AudioSettings();
                var page = new MidiPreferences(frame, settings, new WxDispatcher());
                var children = page.Window.GetChildren().OfType<Window>().ToArray();
                var field = children.OfType<TextCtrl>().Single();
                CollectionAssert.AreEqual(new[] { "Browse...", "Download GeneralUser GS soundfont" },
                    children.OfType<Button>().Select(button => button.Label).ToArray());
                Assert.IsNull(page.Validate());
                field.Value = "missing.sf2";
                Assert.AreEqual(string.Empty, settings.MidiSoundFont);
                Assert.IsNotNull(page.Validate());
                field.Value = string.Empty;
                Assert.IsNull(page.Validate());
                var font = Environment.GetEnvironmentVariable("LUNA_TEST_SOUNDFONT");
                if (!string.IsNullOrEmpty(font))
                {
                    using var workspace = new Workspace();
                    var copy = Path.Combine(workspace.Root, "selected.sf2");
                    File.Copy(font, copy);
                    field.Value = copy;
                    Assert.IsNull(page.Validate());
                    File.WriteAllText(copy, "corrupt after validation");
                    Assert.IsNotNull(page.Validate());
                    field.Value = font;
                    Assert.IsNull(page.Validate());
                    page.Apply();
                    Assert.AreEqual(font, settings.MidiSoundFont);
                    page.Refresh();
                    Assert.AreEqual(font, field.Value);
                }
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
