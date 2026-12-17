using System.Security.Cryptography;
using System.Text;
using LunaPlayer.Media;
using MeltySynth;
using NAudio.Wave;

namespace LunaPlayer.Playback.Midi;

internal sealed class MissingSoundFontException : IOException
{
    internal MissingSoundFontException() : base("Choose an available SF2 soundfont in MIDI preferences first.") { }
}

/// <summary>Prepares MIDI off the UI thread, retaining the original file as the playlist identity.</summary>
internal sealed class Renderer : IMediaResolver, IDisposable
{
    private const int SampleRate = 44100;
    private readonly Func<string> _soundFont;
    private readonly string _cacheDirectory;
    private readonly Lock _gate = new();
    private readonly CancellationTokenSource _lifetime = new();
    private int _renders;
    private bool _disposed;

    internal Renderer(Func<string> soundFont, string cacheDirectory)
    {
        _soundFont = soundFont;
        // Generated PCM belongs to this session and is removed after the engine releases its files.
        _cacheDirectory = Path.Combine(cacheDirectory, Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _lifetime.Cancel();
            if (_renders == 0) CleanCache();
        }
    }

    private void CleanCache()
    {
        try { if (Directory.Exists(_cacheDirectory)) Directory.Delete(_cacheDirectory, recursive: true); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Cache cleanup must not prevent shutdown if another process still holds a generated file.
        }
        _lifetime.Dispose();
    }

    internal static bool IsMidi(string path)
        => Path.GetExtension(path).Equals(".mid", StringComparison.OrdinalIgnoreCase)
            || Path.GetExtension(path).Equals(".midi", StringComparison.OrdinalIgnoreCase);

    public bool Handles(string address) => !address.Contains("://", StringComparison.Ordinal) && IsMidi(address);

    public Task<MediaInput> ResolveAsync(string address, double? position, CancellationToken token)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ++_renders;
        }
        return Task.Run(() =>
        {
            try
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
                return Render(address, cancellation.Token);
            }
            finally
            {
                lock (_gate)
                {
                    --_renders;
                    if (_disposed && _renders == 0) CleanCache();
                }
            }
        });
    }

    private MediaInput Render(string address, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var font = _soundFont();
        if (string.IsNullOrWhiteSpace(font) || !File.Exists(font)) throw new MissingSoundFontException();
        var source = new FileInfo(address);
        var bank = new FileInfo(font);
        var identity = $"{source.FullName}|{source.Length}|{source.LastWriteTimeUtc.Ticks}|{bank.FullName}|{bank.Length}|{bank.LastWriteTimeUtc.Ticks}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        Directory.CreateDirectory(_cacheDirectory);
        var destination = Path.Combine(_cacheDirectory, hash + ".wav");
        var tags = new MediaTags(Path.GetFileNameWithoutExtension(address), string.Empty, string.Empty);
        if (File.Exists(destination)) return new(destination, tags);
        var timeline = Timeline.Read(address);
        // PCM WAV has a 32-bit data length. Refuse oversized inputs before creating a partial file.
        if (timeline.Duration + 2 > (uint.MaxValue - 64d) / (SampleRate * 4))
            throw new InvalidDataException("The MIDI file is too long to prepare for playback.");
        var synthesizer = new Synthesizer(font, SampleRate);
        token.ThrowIfCancellationRequested();
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            using (var writer = new WaveFileWriter(temporary, new WaveFormat(SampleRate, 16, 2)))
            {
                var samples = new short[2048];
                var bytes = new byte[samples.Length * sizeof(short)];
                long frame = 0;
                void Until(double seconds)
                {
                    var end = (long)Math.Round(seconds * SampleRate);
                    while (frame < end)
                    {
                        token.ThrowIfCancellationRequested();
                        var count = (int)Math.Min(samples.Length / 2, end - frame) * 2;
                        synthesizer.RenderInterleavedInt16(samples.AsSpan(0, count));
                        Buffer.BlockCopy(samples, 0, bytes, 0, count * sizeof(short));
                        writer.Write(bytes, 0, count * sizeof(short));
                        frame += count / 2;
                    }
                }
                foreach (var item in timeline.Events)
                {
                    Until(item.Seconds);
                    var message = item.Event.GetAsShortMessage();
                    synthesizer.ProcessMidiMessage(message & 0x0F, message & 0xF0,
                        (message >> 8) & 0x7F, (message >> 16) & 0x7F);
                }
                Until(timeline.Duration);
                for (var channel = 0; channel < 16; channel++) synthesizer.ProcessMidiMessage(channel, 0xB0, 123, 0);
                Until(timeline.Duration + 2);
            }
            token.ThrowIfCancellationRequested();
            try { File.Move(temporary, destination); }
            catch (IOException) when (File.Exists(destination))
            {
                // Concurrent preparation of the same source may have already published this cache entry.
            }
            return new(destination, tags, timeline.Duration + 2);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

internal sealed class Resolver(IMediaResolver midi, IMediaResolver other) : IMediaResolver
{
    public bool Handles(string address) => midi.Handles(address) || other.Handles(address);
    public Task<MediaInput> ResolveAsync(string address, double? position, CancellationToken token)
        => (midi.Handles(address) ? midi : other).ResolveAsync(address, position, token);
}
