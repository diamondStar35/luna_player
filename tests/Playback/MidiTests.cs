using System.Text.Json;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Playback;
using LunaPlayer.Playback.Midi;
using LunaPlayer.Tests.Infrastructure;

namespace LunaPlayer.Tests.Playback;

[TestClass, DoNotParallelize]
public sealed class MidiTests
{
    [TestMethod, TestCategory("Integration")]
    public void PreferencesReportCorruptBanksAndAllowTheDefaultBank()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                NativeHost.Initialize();
                using var app = new WxSharp.App();
                using var frame = new WxSharp.Frame(title: "MIDI preferences");
                using var work = new Workspace();
                var bank = MidiFixture.Font(work);
                var settings = new MidiSettings { SoundFont = bank };
                var page = new LunaPlayer.UI.Audio.MidiPreferences(frame, settings, new Subsonic.Pump());
                Assert.IsNull(page.Validate());
                File.WriteAllText(bank, "corrupt bank");
                Assert.IsNotNull(page.Validate());
                var field = page.Window.GetChildren().OfType<WxSharp.TextCtrl>().Single();
                field.Value = string.Empty;
                Assert.IsNull(page.Validate());
                page.Apply();
                Assert.AreEqual(string.Empty, settings.SoundFont);
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    [TestMethod]
    public void MidiSettingsAreNestedAndDraftsDoNotChangeTheLiveBank()
    {
        var original = new Settings();
        var draft = original.Copy();
        draft.Audio.Midi.SoundFont = "custom.sf2";
        Assert.AreEqual(string.Empty, original.Audio.Midi.SoundFont);
        var json = JsonSerializer.Serialize(draft, SettingsJsonContext.Default.Settings);
        using var document = JsonDocument.Parse(json);
        Assert.AreEqual("custom.sf2", document.RootElement.GetProperty("audio").GetProperty("midi").GetProperty("soundFont").GetString());
        original.ApplyValues(JsonSerializer.Deserialize(json, SettingsJsonContext.Default.Settings)!);
        Assert.AreEqual("custom.sf2", original.Audio.Midi.SoundFont);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void BlocksAndSeeksPreserveNotesControllersAndTempo(bool initialTempo)
    {
        using var work = new Workspace();
        var midi = MidiFixture.File(work, initialTempo);
        var bank = MidiFixture.Font(work);
        SoundFonts.Validate(bank);
        using var source = Renderer.Create(midi, bank);
        Assert.AreEqual(3 * 48000, source.FrameCount);
        var reference = new float[48000 * 2];
        for (var frame = 0; frame < 48000; frame += 1024)
        {
            var count = Math.Min(1024, 48000 - frame);
            Assert.AreEqual(count, source.Read(reference.AsSpan(frame * 2, count * 2)));
        }
        Assert.IsTrue(reference.Any(sample => Math.Abs(sample) > 0.001));
        foreach (var target in new[] { 12000, 6000 })
        {
            Assert.AreEqual(target, source.Seek(target));
            var actual = new float[2048];
            Assert.AreEqual(1024, source.Read(actual));
            for (var sample = 0; sample < actual.Length; sample++)
                Assert.AreEqual(reference[target * 2 + sample], actual[sample], 0.0001f, $"Seek to frame {target}, sample {sample}");
        }
        // Beyond the bounded pre-roll, held/sustained notes restart their
        // envelopes. Their audio is deliberately not a full-history render.
        source.Seek(36000);
        var sustained = new float[2048];
        source.Read(sustained);
        Assert.IsTrue(sustained.Any(sample => Math.Abs(sample) > 0.001), "A pedalled note disappeared after seeking.");
        source.Seek(source.FrameCount);
        Assert.AreEqual(0, source.Read(new float[64]));
        source.Cancel();
        Assert.Throws<ObjectDisposedException>(() => source.Seek(0));
    }

    [TestMethod]
    public void LongSeeksRestoreSustainAndVolumeWithoutRenderingElapsedAudio()
    {
        using var work = new Workspace();
        var midi = MidiFixture.LongFile(work);
        using var source = Renderer.Create(midi, MidiFixture.Font(work));
        var samples = new float[2048];
        source.Read(samples); // Warm the sampler before measuring seek work.
        foreach (var seconds in new[] { 1400, 20, 1200 })
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            source.Seek(seconds * 48000L);
            source.Read(samples);
            Assert.IsTrue(samples.Any(sample => Math.Abs(sample) > 0.001));
            Console.WriteLine($"MIDI seek {seconds}s: {watch.Elapsed.TotalMilliseconds:F1} ms");
            Assert.IsLessThan(TimeSpan.FromSeconds(2), watch.Elapsed, "Seek synthesized elapsed audio.");
        }
        source.Seek(1600 * 48000L);
        source.Read(samples);
        Assert.IsTrue(samples.All(sample => Math.Abs(sample) < 0.0001), "The chased volume controller was lost.");
    }

    [TestMethod]
    public void DenseMidiLoadsWithoutCopyingTheEventArrayForEveryNote()
    {
        using var work = new Workspace();
        var midi = MidiFixture.DenseFile(work);
        var bank = MidiFixture.Font(work);
        var allocated = GC.GetAllocatedBytesForCurrentThread();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var data = Renderer.Prepare(midi, bank);
        allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
        Console.WriteLine($"40,000 MIDI events: {watch.Elapsed.TotalMilliseconds:F1} ms, {allocated / 1048576d:F1} MiB allocated");
        Assert.AreEqual(40000, data.Recording.Events.Length);
        Assert.AreEqual(127 * 48000L, data.Frames);
        Assert.IsLessThan(128 * 1024 * 1024L, allocated, "Loading copied the timeline quadratically.");
    }

    [TestMethod, TestCategory("Integration")]
    public async Task SavedMidiStartsPlayingWithoutAnExtraPlayCommand()
    {
        using var work = new Workspace();
        var first = MidiFixture.LongFile(work);
        var second = MidiFixture.LongFile(work, "second.mid");
        var bank = MidiFixture.Font(work);
        var positions = new PositionStore(Path.Combine(work.Root, "positions.json"));
        positions.Set(first, 900);
        positions.Set(second, 1200);
        var pump = new Subsonic.Pump();
        using var engine = NativeHost.Create();
        using var player = new Player(engine, positions);
        player.SetMediaResolver(new Resolver(() => new MidiSettings { SoundFont = bank }, new NoOtherMedia()), pump.Post);
        player.TrackPositions(true);
        // Startup supplies LastFile/LastPosition to OpenFile through the same
        // configured-mode opening path. Do not issue Play or Pause afterwards.
        Assert.IsTrue(player.OpenFile(first, 900));
        await pump.Until(() => player.IsLoaded && !engine.IsLoading && engine.Elapsed > 900.05);
        Assert.IsFalse(player.IsPaused);
        Assert.IsTrue(player.OpenFiles([first, second], first, 900));
        await pump.Until(() => player.IsLoaded && !engine.IsLoading && engine.Elapsed > 900);
        Assert.IsTrue(player.Next(false));
        await pump.Until(() => player.CurrentPath == second && player.IsLoaded && !engine.IsLoading && engine.Elapsed > 1200);
        Assert.IsTrue(player.Previous(false));
        await pump.Until(() => player.CurrentPath == first && player.IsLoaded && !engine.IsLoading && engine.Elapsed > 900);
        Assert.IsFalse(player.IsPaused);
    }

    private sealed class NoOtherMedia : IMediaResolver
    {
        public bool Handles(string address) => false;
        public Task<MediaInput> ResolveAsync(string address, double? position, CancellationToken token) => throw new NotSupportedException();
    }

    [TestMethod]
    public void MissingDefaultSoundfontRequiresAnExplicitDownload()
    {
        using var work = new Workspace();
        var missing = Path.Combine(work.Root, "not-installed.sf2");
        Assert.Throws<SoundFonts.MissingDefaultException>(() => SoundFonts.Resolve(string.Empty, missing));
        Assert.Throws<SoundFonts.MissingDefaultException>(() => SoundFonts.Resolve(missing, missing));
        Assert.IsFalse(File.Exists(missing));
        Assert.AreEqual(MidiFixture.Font(work), SoundFonts.Resolve(string.Empty, Path.Combine(work.Root, "generated.sf2")));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CompletingSoundfontSetupResumesTheRequestedPositionUnlessStopped(bool stop)
    {
        using var work = new Workspace();
        var midi = MidiFixture.LongFile(work);
        var bank = MidiFixture.Font(work);
        var selected = Path.Combine(work.Root, "not-installed.sf2");
        var pump = new Subsonic.Pump();
        using var engine = new FakeEngine();
        using var player = new Player(engine);
        player.SetMediaResolver(new Resolver(() => new MidiSettings { SoundFont = selected }, new NoOtherMedia()), pump.Post);
        Action? retry = null;
        player.MediaResolutionFailed += _ => retry = player.CaptureMediaRetry();
        player.OpenFile(midi, 900);
        await pump.Until(() => retry is not null);
        if (stop) player.Stop();
        File.Copy(bank, selected);
        retry!();
        if (stop) Assert.IsFalse(player.IsLoaded, "Finishing a download restarted stopped playback.");
        else
        {
            await pump.Until(() => player.IsLoaded);
            Assert.AreEqual(900d, engine.Position);
            Assert.IsFalse(player.IsPaused);
        }
    }

    [TestMethod, TestCategory("Integration")]
    public async Task NativeMidiPlaybackUsesNormalTransportAndSavesTheOriginalFilePosition()
    {
        using var work = new Workspace();
        var midi = MidiFixture.File(work, name: "نغمة.mid");
        var bank = MidiFixture.Font(work);
        var positions = new PositionStore(Path.Combine(work.Root, "positions.json"));
        var pump = new Subsonic.Pump();
        using var engine = NativeHost.Create();
        using var player = new Player(engine, positions);
        var settings = new MidiSettings { SoundFont = bank };
        player.SetMediaResolver(new Resolver(() => settings, new NoOtherMedia()), pump.Post);
        player.TrackPositions(true);
        Assert.IsTrue(player.OpenFiles([midi]));
        player.Pause();
        await pump.Until(() => player.IsLoaded && !engine.IsLoading && engine.Duration is > 0);
        await NativeHost.Until(() => NativeHost.Handle(engine).GetProperty("pause") is true
            && NativeHost.Handle(engine).GetProperty("audio-fade/transport-active") is false);
        Assert.AreEqual(3d, engine.Duration!.Value, 0.001);
        Assert.AreEqual(midi, player.CurrentPath);
        using (var seek = new NativeHost.SeekCompletion(engine))
        {
            player.SeekAbsolute(0.6);
            await seek.Wait();
        }
        await NativeHost.Until(() => NativeHost.Handle(engine).GetProperty("seeking") is false
            && engine.Elapsed is > 0.55 and < 0.65);
        Assert.AreEqual(0.6, engine.Elapsed!.Value, 0.05);
        Assert.IsTrue(engine.SetLoopStart(0.2));
        Assert.IsTrue(engine.SetLoopEnd(0.8));
        Assert.IsTrue(engine.ClearLoop());
        engine.SetSpeed(1.25);
        engine.SetPitch(2);
        engine.Play();
        await NativeHost.Until(() => engine.Elapsed > 0.65);
        player.Pause();
        await NativeHost.Until(() => engine.IsPaused);
        var saved = player.SourceElapsed!.Value;
        player.SavePosition();
        player.Stop();
        Assert.AreEqual(saved, positions.Get(midi)!.Value, 0.05);
        Assert.IsFalse(player.IsLoaded);
        player.RefreshMidiSoundFont();
        Assert.IsFalse(player.IsLoaded, "Changing banks resumed stopped playback.");
        Assert.IsTrue(player.OpenFiles([midi]));
        player.Pause();
        await pump.Until(() => player.IsLoaded && !engine.IsLoading && engine.Duration is > 0);
        Assert.AreEqual(saved, player.SourceElapsed!.Value, 0.05, "The original MIDI file's saved position was not restored.");
        var replacement = Path.Combine(work.Root, "replacement.sf2");
        File.Copy(bank, replacement);
        settings.SoundFont = replacement;
        player.RefreshMidiSoundFont();
        await pump.Until(() => player.IsLoaded && !engine.IsLoading && engine.Duration is > 0);
        Assert.IsTrue(player.IsPaused);
        Assert.AreEqual(saved, player.SourceElapsed!.Value, 0.05);
        Assert.AreEqual(Renderer.Address(midi, replacement), NativeHost.Handle(engine).GetProperty("path"));
    }

    [TestMethod, TestCategory("Integration")]
    [DataRow(1, false)]
    [DataRow(2, false)]
    [DataRow(0, true)]
    public async Task QueuedMidiSourcesAdvanceWithGaplessAndCrossfade(int mode, bool crossfade)
    {
        using var work = new Workspace();
        var first = MidiFixture.File(work);
        var second = MidiFixture.File(work, name: "second.midi");
        var bank = MidiFixture.Font(work);
        var output = Path.Combine(work.Root, "midi.f32");
        NativeHost.Initialize();
        using var engine = new LunaPlayer.Playback.Engine(0, new Dictionary<string, object?>
        {
            ["ao"] = "pcm", ["vo"] = "null", ["ao-pcm-file"] = output,
            ["ao-pcm-waveheader"] = false, ["ao-pcm-append"] = true,
            ["audio-format"] = "float", ["audio-channels"] = "stereo", ["audio-samplerate"] = 48000,
            ["af"] = "@testclock:lavfi=[arealtime=speed=4]",
        });
        engine.ConfigurePlaybackEffects(new AudioSettings
        { GaplessPlayback = (GaplessPlaybackMode)mode, Crossfade = crossfade, CrossfadeMilliseconds = 250 });
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.Ended += reason => { if (reason == EndReason.EndOfFile) ended.TrySetResult(); };
        Assert.IsTrue(engine.Load(Renderer.Address(first, bank), paused: true, noVideo: true, itemId: "first"));
        await NativeHost.Until(() => !engine.IsLoading && engine.Duration is > 0);
        Assert.IsTrue(engine.QueueNext(Renderer.Address(second, bank), noVideo: true, itemId: "second"));
        engine.Play();
        await ended.Task.WaitAsync(TimeSpan.FromSeconds(12));
        var advance = engine.TakeQueuedAdvance();
        Assert.IsNotNull(advance);
        Assert.AreEqual("second", advance.Value.ItemId);
        engine.Dispose();
        var samples = AudioSignal.ReadFloats(output);
        Assert.IsTrue(samples.Any(value => Math.Abs(value) > 0.001));
        Assert.IsTrue(samples.Skip(3 * 48000 * 2).Any(value => Math.Abs(value) > 0.001), "The second MIDI source produced no audio.");
        Assert.IsTrue(samples.Length >= (crossfade ? 5 : 6) * 48000 * 2, "The transition lost a MIDI recording.");
    }
}
