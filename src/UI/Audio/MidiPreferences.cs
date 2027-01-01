using LunaPlayer.Application;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Media;
using LunaPlayer.Playback.Midi;
using LunaPlayer.UI.Controls;
using WxSharp;

namespace LunaPlayer.UI.Audio;

internal sealed class MidiPreferences : LunaPlayer.UI.Preferences.PreferencesPage
{
    private readonly MidiSettings _settings;
    private readonly TextCtrl _file;
    private readonly IApplicationDispatcher _dispatcher;

    internal MidiPreferences(Window parent, MidiSettings settings, IApplicationDispatcher dispatcher)
        : base(new ScrolledWindow(parent),
            // Translators: F1 help for the MIDI page under Audio. Keep MIDI, SF2 and GeneralUser GS unchanged.
            Tr("Choose an SF2 soundfont for MIDI playback. Leave the path empty to use GeneralUser GS, which Luna downloads automatically when first needed. You can also download it here. Changes are saved when you press OK."))
    {
        _settings = settings;
        _dispatcher = dispatcher;
        var panel = (ScrolledWindow)Window;
        panel.SetScrollRate(8, 8);
        var sizer = new BoxSizer(Orientation.Vertical);
        // Translators: Label for the instrument-bank path on the MIDI preferences page.
        sizer.Add(new StaticText(panel, label: Tr("SF2 soundfont file (empty uses GeneralUser GS)")), flags: SizerFlags.All, border: 8);
        _file = new TextCtrl(panel, value: settings.SoundFont);
        sizer.Add(_file, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Opens a file picker for a MIDI soundfont.
        var browse = new Button(panel, label: Tr("Browse..."));
        browse.Click += (_, _) => Browse();
        sizer.Add(browse, flags: SizerFlags.All, border: 8);
        // Translators: Clears the custom MIDI instrument-bank path and selects the default bank.
        var useDefault = new Button(panel, label: Tr("Use default soundfont"));
        useDefault.Click += (_, _) => { _file.Value = string.Empty; _file.Focus(); };
        sizer.Add(useDefault, flags: SizerFlags.All, border: 8);
        // Translators: Downloads the GeneralUser GS instrument bank. Keep GeneralUser GS unchanged.
        var download = new Button(panel, label: Tr("Download GeneralUser GS soundfont"));
        download.Click += (_, _) => Download();
        sizer.Add(download, flags: SizerFlags.All, border: 8);
        panel.SetSizer(sizer);
        panel.FitInside();
    }

    private void Browse()
    {
        using var dialog = new FileDialog(Window,
            // Translators: Title of the SF2 instrument-bank file picker.
            Tr("Choose a soundfont file"), wildcard:
            // Translators: Soundfont file filter. Keep *.sf2 and the separators unchanged.
            Tr("Soundfont files (*.sf2)|*.sf2"), style: FileDialogStyle.DefaultOpen);
        if (dialog.ShowModal() != StandardId.Ok) return;
        _file.Value = dialog.Path;
        _file.Focus();
    }

    private void Download()
    {
        // Translators: Title of the MIDI instrument-bank download progress dialog.
        var title = Tr("Downloading GeneralUser GS soundfont");
        // Translators: Initial status while connecting to the soundfont download site.
        var starting = Tr("Contacting the download site...");
        var prompt = new ProgressPrompt(title, starting, update => update.Name);
        var progress = new ProgressView(Window, title, starting, proportional: true, detailed: false);
        BackgroundProgress.Start(progress, _dispatcher, prompt,
            (report, token) =>
            {
                try
                {
                    var path = SoundFonts.Download(SoundFonts.DirectoryPath,
                        update => report(new LunaPlayer.Media.ProgressUpdate((int)update.Percent, 100, title)), token);
                    return (Path: path, Error: string.Empty);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception error) { return (Path: string.Empty, Error: error.Message); }
            }, result =>
            {
                if (result.Error.Length > 0)
                {
                    // Translators: MIDI instrument-bank download failure. {details} explains what failed.
                    LunaPlayer.UI.Services.Messages.Show(TrFormat("Could not download the soundfont.\n\n{details}", result.Error),
                        MessageBoxStyle.Ok | MessageBoxStyle.IconError, Window);
                    return;
                }
                _file.Value = result.Path;
                _file.Focus();
            });
    }

    public override string? Validate()
    {
        var path = _file.Value.Trim();
        if (path.Length == 0) return null;
        try { SoundFonts.Validate(path); return null; }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            _file.Focus();
            // Translators: Invalid MIDI instrument bank. {details} explains the error.
            return TrFormat("Choose a valid SF2 soundfont file.\n\n{details}", error.Message);
        }
    }

    public override void Apply() => _settings.SoundFont = _file.Value.Trim();
    public override void Refresh() => _file.Value = _settings.SoundFont;
}
