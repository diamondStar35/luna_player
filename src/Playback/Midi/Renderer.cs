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
    private static (string Key, Bank Value)? bank;
    private static readonly Dictionary<string, Recording> Recordings = [];

    internal sealed record Recording(long Frames, (long Frame, MidiEvent Event)[] Events);

    internal sealed class Bank(SoundFont font)
    {
        private readonly Stack<SoundFontSampler> available = new();

        internal SoundFontSampler Rent()
        {
            lock (available)
                if (available.TryPop(out var sampler)) return sampler;
            return new SoundFontSampler(font, SampleRate, maxVoices: 256);
        }

        internal void Return(SoundFontSampler sampler)
        {
            // The current and queued tracks can each own a sampler. Retain only
            // two idle instances, including their decoded SF2 sample pools.
            lock (available)
                if (available.Count < 2) available.Push(sampler);
        }
    }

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
        return new(data.Bank, data.Recording);
    }

    internal static (Bank Bank, Recording Recording, long Frames) Prepare(string path, string font)
    {
        lock (CacheLock)
        {
            var fontKey = Key(font);
            if (bank is not { } cachedBank || cachedBank.Key != fontKey)
                bank = (fontKey, new Bank(new SoundFont(font)));
            var fileKey = Key(path);
            if (!Recordings.TryGetValue(fileKey, out var recording))
            {
                var midi = new MidiFile(path, strictChecking: false);
                if (midi.FileFormat is not (0 or 1) || midi.DeltaTicksPerQuarterNote is <= 0 or >= 0x8000)
                    throw new InvalidDataException("MIDI format 2 and SMPTE timing are not supported.");
                // Build once in bulk. MidiFileSequence adds events to a
                // copy-on-write timeline individually, copying O(n²) entries.
                // MIDI starts at 120 BPM until its first explicit tempo.
                var tempos = new SortedDictionary<long, double> { [0] = 120 };
                foreach (var tempo in midi.Events.SelectMany(track => track).OfType<TempoEvent>())
                    tempos[MusicalTime.RescaleFromPpq(tempo.AbsoluteTime, midi.DeltaTicksPerQuarterNote)] = tempo.Tempo;
                var tempoMap = new StaticTempoMap(tempos.Select(pair => (pair.Key, pair.Value)));
                // Preserve rests through the final End Of Track, as well as note/reverb releases.
                var lastTick = midi.Events.SelectMany(track => track).Select(item => item.AbsoluteTime).DefaultIfEmpty().Max();
                var seconds = tempoMap.SecondsFromTicks(MusicalTime.RescaleFromPpq(lastTick, midi.DeltaTicksPerQuarterNote));
                if (!double.IsFinite(seconds) || seconds < 0 || seconds > TimeSpan.MaxValue.TotalSeconds)
                    throw new InvalidDataException("Invalid MIDI duration.");
                var events = midi.Events.SelectMany(track => track)
                    .Where(item => item is NoteEvent or ControlChangeEvent or PatchChangeEvent or PitchWheelChangeEvent or ChannelAfterTouchEvent or SysexEvent)
                    .OrderBy(item => item.AbsoluteTime)
                    .Select(item => (checked((long)Math.Round(tempoMap.SecondsFromTicks(
                        MusicalTime.RescaleFromPpq(item.AbsoluteTime, midi.DeltaTicksPerQuarterNote)) * SampleRate)), item)).ToArray();
                recording = new(checked((long)Math.Ceiling((seconds + 2) * SampleRate)), events);
                // Adjacent-file preparation must not evict the current song.
                if (Recordings.Count >= 8) Recordings.Remove(Recordings.Keys.First());
                Recordings.Add(fileKey, recording);
            }
            return (bank.Value.Value, recording, recording.Frames);
        }
    }

    private static string Key(string path)
    {
        var file = new FileInfo(path);
        return file.FullName + "\n" + file.Length + "\n" + file.LastWriteTimeUtc.Ticks;
    }

    internal sealed class Source : IMpvPcmSource
    {
        private readonly Bank bank;
        private readonly Recording recording;
        private SoundFontSampler? sampler;
        private long renderedPosition = -1;
        private int nextEvent;
        private readonly float[] discard = new float[4096];
        private long position;
        private int cancelled;
        private int disposed;
        public int SampleRate => Renderer.SampleRate;
        public int Channels => 2;
        public long FrameCount => recording.Frames;

        internal Source(Bank bank, Recording recording)
        {
            this.bank = bank;
            this.recording = recording;
        }

        private void Restore()
        {
            sampler ??= bank.Rent();
            Chase.Reset(sampler, discard);
            // Chase MIDI messages without rendering the elapsed song. Render at
            // most 250 ms to settle restarted notes and effects at the seek point.
            var start = Math.Max(0, position - SampleRate / 4);
            Chase.Restore(sampler, recording.Events, start, () => Volatile.Read(ref cancelled) != 0);
            renderedPosition = start;
            nextEvent = LowerBound(start);
        }

        private int LowerBound(long frame)
        {
            var low = 0;
            var high = recording.Events.Length;
            while (low < high)
            {
                var mid = low + (high - low) / 2;
                if (recording.Events[mid].Frame < frame) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        private void Render(Span<float> samples)
        {
            var end = renderedPosition + samples.Length / Channels;
            var written = 0;
            while (nextEvent < recording.Events.Length && recording.Events[nextEvent].Frame < end)
            {
                if ((nextEvent & 255) == 0)
                    ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
                var entry = recording.Events[nextEvent++];
                var count = checked((int)(entry.Frame - renderedPosition) * Channels);
                if (count > 0) sampler!.Read(samples.Slice(written, count));
                written += count;
                renderedPosition = entry.Frame;
                sampler!.ProcessMidiEvent(entry.Event);
            }
            if (written < samples.Length) sampler!.Read(samples[written..]);
            renderedPosition = end;
        }

        public int Read(Span<float> samples)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
            var frames = (int)Math.Min(samples.Length / Channels, FrameCount - position);
            if (frames <= 0) return 0;
            if (renderedPosition != position) Restore();
            while (renderedPosition < position)
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
                var count = (int)Math.Min(discard.Length / Channels, position - renderedPosition);
                Render(discard.AsSpan(0, count * Channels));
            }
            for (var written = 0; written < frames;)
            {
                ObjectDisposedException.ThrowIf(Volatile.Read(ref cancelled) != 0, this);
                var count = Math.Min(discard.Length / Channels, frames - written);
                Render(samples.Slice(written * Channels, count * Channels));
                written += count;
            }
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
        public void Dispose()
        {
            Cancel();
            if (Interlocked.Exchange(ref disposed, 1) == 0 && sampler is { } used)
                bank.Return(used);
        }
    }
}
