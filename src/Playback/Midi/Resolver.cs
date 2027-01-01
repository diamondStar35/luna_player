using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;

namespace LunaPlayer.Playback.Midi;

internal sealed class Resolver(Func<MidiSettings> settings, IMediaResolver fallback) : IMediaResolver
{
    public bool Handles(string address) => Renderer.IsMidi(address) && !LinkValidator.TryGetHttpUrl(address, out _)
        || fallback.Handles(address);

    public async Task<MediaInput> ResolveAsync(string address, double? position, CancellationToken token)
    {
        if (!Renderer.IsMidi(address) || LinkValidator.TryGetHttpUrl(address, out _))
            return await fallback.ResolveAsync(address, position, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var font = await SoundFonts.ResolveAsync(settings().SoundFont, token).ConfigureAwait(false);
        var data = Renderer.Prepare(address, font);
        token.ThrowIfCancellationRequested();
        return new(Renderer.Address(address, font), new MediaTags(Path.GetFileNameWithoutExtension(address), string.Empty, string.Empty),
            data.Frames / (double)Renderer.SampleRate,
            Format: new("pcm_f32le", "MIDI", SampleRate: Renderer.SampleRate, BitDepth: 32, Channels: 2));
    }
}
