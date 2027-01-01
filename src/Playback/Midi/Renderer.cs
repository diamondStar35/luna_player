using System.Text;
using NAudio.Midi;
using NAudio.Sampler;
using NAudio.Sequencing;
using NAudio.SoundFont;
using MpvNet;

namespace LunaPlayer.Playback.Midi;

internal static class Renderer
{
    internal const string Protocol = "luna-midi";
    internal const int SampleRate = 48000;
    private static readonly object CacheLock = new();
    private static (string Key, SoundFont Font)? bank;
    private static (string Key, MidiFileSequence Sequence, long Frames)? recording;

    internal static bool IsMidi(string path) => Path.GetExtension(path).ToLowerInvariant() is ".mid" or ".midi";
    internal static bool IsAddress(string path) => path.StartsWith(Protocol + "://", StringComparison.Ordinal);

    internal static string Address(string path, string font)
        => Protocol + "://" + Convert.ToHexString(Encoding.UTF8.GetBytes(Path.GetFullPath(path)))
            + "/" + Convert.ToHexString(Encoding.UTF8.GetBytes(Path.GetFullPath(font)));

    internal static IMpvPcmSource Open(string address)
    {
        var pieces = address[(Protocol.Length + 3)..].Split('/');
        if (pieces.Length != 2) throw new InvalidDataException("Invalid MIDI input address.");
        return Create(Encoding.UTF8.GetString(Convert.FromHexString(pieces[0])),
            Encoding.UTF8.GetString(Convert.FromHexString(pieces[1])));
    }

    internal static Source Create(string path, string font)
    {
        var data = Prepare(path, font);
        return new(data.Font, data.Sequence, data.Frames);
    }

    internal static (SoundFont Font, MidiFileSequence Sequence, long Frames) Prepare(string path, string font)
    {
        lock (CacheLock)
        {
            var fontKey = Key(font);
            if (bank is not { } cachedBank || cachedBank.Key != fontKey)
                bank = (fontKey, new SoundFont(font));
            var fileKey = Key(path);
            if (recording is not { } cached || cached.Key != fileKey)
            {
                var midi = new MidiFile(path, strictChecking: false);
                if (midi.FileFormat is not (0 or 1) || midi.DeltaTicksPerQuarterNote is <= 0 or >= 0x8000)
                    throw new InvalidDataException("MIDI format 2 and SMPTE timing are not supported.");
                // MIDI starts at 120 BPM even when its first explicit tempo occurs later.
                if (!midi.Events.SelectMany(track => track).OfType<TempoEvent>().Any(item => item.AbsoluteTime == 0))
                    midi.Events[0].Insert(0, new TempoEvent(500000, 0));
                var sequence = MidiFileSequence.FromMidiFile(midi);
                // Preserve rests through the final End Of Track, as well as note/reverb releases.
                var lastTick = midi.Events.SelectMany(track => track).Select(item => item.AbsoluteTime).DefaultIfEmpty().Max();
                var seconds = sequence.TempoMap.SecondsFromTicks(MusicalTime.RescaleFromPpq(lastTick, midi.DeltaTicksPerQuarterNote));
                if (!double.IsFinite(seconds) || seconds < 0 || seconds > TimeSpan.MaxValue.TotalSeconds)
                    throw new InvalidDataException("Invalid MIDI duration.");
                recording = (fileKey, sequence, checked((long)Math.Ceiling((seconds + 2) * SampleRate)));
            }
            return (bank.Value.Font, recording.Value.Sequence, recording.Value.Frames);
        }
    }

    private static string Key(string path)
    {
        var file = new FileInfo(path);
        return file.FullName + "\n" + file.Length + "\n" + file.LastWriteTimeUtc.Ticks;
    }

    internal sealed class Source : IMpvPcmSource
    {
        private readonly SoundFont font;
        private readonly MidiFileSequence sequence;
        private SequencedMidiPlayer player = null!;
        private readonly float[] discard = new float[4096];
        private long position;
        private int cancelled;
        public int SampleRate => Renderer.SampleRate;
        public int Channels => 2;
        public long FrameCount { get; }

        internal Source(SoundFont font, MidiFileSequence sequence, long frames)
        {
            this.font = font;
            this.sequence = sequence;
            FrameCount = frames;
            Reset();
        }

        private void Reset()
        {
            var sampler = new SoundFontSampler(font, SampleRate, maxVoices: 256);
            var transport = new Transport(sequence.TempoMap, SampleRate);
            player = new SequencedMidiPlayer(transport, sequence.Timeline, sampler);
            transport.Play();
        }

        public int Read(Span<float> samples)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
            var frames = (int)Math.Min(samples.Length / Channels, FrameCount - position);
            if (frames <= 0) return 0;
            if (player.Transport.CurrentFrames > position) Reset();
            // Reconstruct notes, controllers, envelopes and effects only when audio
            // is requested. Container probes that seek to EOF must not synthesize
            // the entire recording just to discover its length.
            while (player.Transport.CurrentFrames < position)
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
                var count = (int)Math.Min(discard.Length / Channels, position - player.Transport.CurrentFrames);
                player.Read(discard.AsSpan(0, count * Channels));
            }
            player.Read(samples[..(frames * Channels)]);
            position += frames;
            return frames;
        }

        public long Seek(long frame)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
            if (frame < 0 || frame > FrameCount) return -1;
            return position = frame;
        }

        public void Cancel() => Interlocked.Exchange(ref cancelled, 1);
        public void Dispose() => Cancel();
    }
}
