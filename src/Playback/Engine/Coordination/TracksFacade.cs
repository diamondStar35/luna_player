using System.Globalization;
using LunaPlayer.Configuration;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Equalizer;
namespace LunaPlayer.Playback;
internal sealed partial class PlaybackCoordinator
{
    public IReadOnlyList<AudioDevice> GetAudioDevices() => _tracks.GetAudioDevices();
    public string CurrentAudioDevice => _tracks.CurrentAudioDevice;
    public bool SetAudioDevice(string name) => _tracks.SetAudioDevice(name);
    public IReadOnlyList<AudioTrack> GetAudioTracks() => _tracks.GetAudioTracks();
    public StreamFormat? GetStreamFormat() => _tracks.GetStreamFormat();
    public bool SetAudioTrack(int id) => _tracks.SetAudioTrack(id);
    public IReadOnlyList<SubtitleTrack> GetSubtitleTracks() => _tracks.GetSubtitleTracks();
    public bool SetSubtitleTrack(int id) => _tracks.SetSubtitleTrack(id);
    public bool DisableSubtitles() => _tracks.DisableSubtitles();
    public void ConfigureVideoScaling(VideoScaling scaling) => _session.TryDo(mpv =>
    {
        mpv.SetProperty("video-aspect-override", -1);
        mpv.SetProperty("keepaspect", scaling != VideoScaling.Stretch);
        mpv.SetProperty("panscan", scaling == VideoScaling.Fill ? 1d : 0d);
    });
    public void ConfigureSubtitles(SubtitleSettings settings)
    {
        var values = SubtitleStyle.Options(settings);
        _session.TryDo(mpv =>
        {
            foreach (var (name, value) in values) mpv.SetProperty(name, value);
        });
    }
    public bool AddSubtitle(string source, string? title, string? language) => _tracks.AddSubtitle(source, title, language);
}
