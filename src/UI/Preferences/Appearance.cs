using LunaPlayer.Configuration.Models;
using LunaPlayer.UI.Controls;
using WxSharp;

namespace LunaPlayer.UI.Preferences;

internal sealed class AppearancePreferences : PreferencesPage
{
    private readonly AppearanceSettings _settings;
    private readonly Choice _theme;
    private readonly Choice _textSize;
    private readonly Choice _videoLayout, _videoScaling;
    private readonly CheckBox _startMaximized, _trackTitle, _toolbar, _status, _customColors;
    private readonly ColourField _background, _text, _accent;

    internal AppearancePreferences(Window parent, AppearanceSettings settings)
        : base(new ScrolledWindow(parent),
            // Translators: F1 help for Appearance preferences.
            Tr("Customize the window, toolbar, status bar, text size and colors. Leave color fields empty to follow the theme. Windows high-contrast colors take priority. Theme changes take effect after restarting Luna."))
    {
        _settings = settings;
        var panel = (ScrolledWindow)Window;
        panel.SetScrollRate(8, 8);
        var sizer = new BoxSizer(Orientation.Vertical);
        // Translators: The light/dark appearance selector.
        sizer.Add(new StaticText(panel, label: Tr("Theme")), flags: SizerFlags.All, border: 8);
        _theme = new Choice(panel);
        // Translators: Theme choice following Windows.
        _theme.Add(Tr("System default"));
        // Translators: Light application theme.
        _theme.Add(Tr("Light"));
        // Translators: Dark application theme.
        _theme.Add(Tr("Dark"));
        sizer.Add(_theme, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Opens the main window maximized on the next launch.
        _startMaximized = new CheckBox(panel, label: Tr("Start maximized"));
        // Translators: Shows the active track in the title bar.
        _trackTitle = new CheckBox(panel, label: Tr("Show the playing track in the window title"));
        // Translators: Shows the main-window command toolbar.
        _toolbar = new CheckBox(panel, label: Tr("Show toolbar"));
        // Translators: Shows playback information at the bottom of the main window.
        _status = new CheckBox(panel, label: Tr("Show status bar"));
        foreach (var control in new[] { _startMaximized, _trackTitle, _toolbar, _status })
            sizer.Add(control, flags: SizerFlags.All, border: 8);
        // Translators: Selects which part of the main window hosts video playback.
        sizer.Add(new StaticText(panel, label: Tr("Video layout")), flags: SizerFlags.All, border: 8);
        _videoLayout = new Choice(panel);
        // Translators: Existing layout, with video hosted by the main window.
        _videoLayout.Add(Tr("Current layout"));
        // Translators: Video is confined to an area above the playback buttons.
        _videoLayout.Add(Tr("Dedicated video area"));
        sizer.Add(_videoLayout, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the video host layout; this choice is applied only at startup.
        Help(_videoLayout, Tr("Current layout uses the main window for video. Dedicated video area keeps video above the playback buttons. Restart Luna after changing this setting."));
        // Translators: Controls video scaling within its display area.
        sizer.Add(new StaticText(panel, label: Tr("Video scaling")), flags: SizerFlags.All, border: 8);
        _videoScaling = new Choice(panel);
        // Translators: Preserves aspect ratio, adding empty borders if necessary.
        _videoScaling.Add(Tr("Fit"));
        // Translators: Preserves aspect ratio and crops edges to fill the available area.
        _videoScaling.Add(Tr("Fill"));
        // Translators: Fills the area without preserving aspect ratio.
        _videoScaling.Add(Tr("Stretch"));
        sizer.Add(_videoScaling, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help describing the video scaling choices.
        Help(_videoScaling, Tr("Fit shows the complete picture with its original proportions. Fill crops the edges to fill the area. Stretch fills the area by changing the picture's proportions. Changes apply immediately after pressing OK."));
        // Translators: Interface font size in points.
        sizer.Add(new StaticText(panel, label: Tr("Interface text size")), flags: SizerFlags.All, border: 8);
        _textSize = new Choice(panel);
        // Translators: Interface font size following Windows.
        _textSize.Add(Tr("System default"));
        for (var size = 8; size <= 48; size++) _textSize.Add(size.ToString());
        sizer.Add(_textSize, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Enables the background, text and accent color overrides below.
        _customColors = new CheckBox(panel, label: Tr("Use custom colors"));
        sizer.Add(_customColors, flags: SizerFlags.All, border: 8);
        // Translators: Background color shared by application windows and dialogs.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, SystemSettings.GetColour(SystemColour.Window));
        // Translators: Foreground text color shared by application windows and dialogs.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, SystemSettings.GetColour(SystemColour.WindowText));
        // Translators: Accent color used for command controls.
        _accent = new(panel, sizer, Tr("Accent color"), settings.AccentColor, SystemSettings.GetColour(SystemColour.Highlight));
        _customColors.Toggled += (_, _) => EnableColors();
        panel.SetSizer(sizer);
        // Translators: F1 help for showing the track in the title bar.
        Help(_trackTitle, Tr("Shows the playing track in the window title, marked as paused when it is."));
        // Translators: F1 help for starting maximized.
        Help(_startMaximized, Tr("Opens Luna's main window maximized. Leave this off to use the normal window size. Changes take effect the next time Luna starts."));
        Refresh();
        panel.FitInside();
    }

    private void EnableColors()
    {
        _background.Enable(_customColors.Checked);
        _text.Enable(_customColors.Checked);
        _accent.Enable(_customColors.Checked);
    }

    public override string? Validate()
    {
        foreach (var field in new[] { _background, _text, _accent })
            if (!field.Valid(allowEmpty: true))
            {
                field.Focus();
                // Translators: Invalid hexadecimal color in Appearance preferences.
                return Tr("Choose a color or enter a value such as #336699. Leave the field empty to follow the theme.");
            }
        return null;
    }

    public override void Apply()
    {
        _settings.Theme = (AppTheme)Math.Max(0, _theme.SelectedIndex);
        _settings.StartMaximized = _startMaximized.Checked;
        _settings.ShowTrackInTitle = _trackTitle.Checked;
        _settings.ShowToolbar = _toolbar.Checked;
        _settings.ShowStatusBar = _status.Checked;
        _settings.VideoLayout = (VideoLayout)Math.Max(0, _videoLayout.SelectedIndex);
        _settings.VideoScaling = (VideoScaling)Math.Max(0, _videoScaling.SelectedIndex);
        _settings.TextSize = _textSize.SelectedIndex <= 0 ? 0 : _textSize.SelectedIndex + 7;
        _settings.UseCustomColors = _customColors.Checked;
        _settings.BackgroundColor = _background.Value;
        _settings.TextColor = _text.Value;
        _settings.AccentColor = _accent.Value;
    }

    public override void Refresh()
    {
        _theme.SelectedIndex = (int)_settings.Theme;
        _startMaximized.Checked = _settings.StartMaximized;
        _trackTitle.Checked = _settings.ShowTrackInTitle;
        _toolbar.Checked = _settings.ShowToolbar;
        _status.Checked = _settings.ShowStatusBar;
        _videoLayout.SelectedIndex = (int)_settings.VideoLayout;
        _videoScaling.SelectedIndex = (int)_settings.VideoScaling;
        _textSize.SelectedIndex = _settings.TextSize == 0 ? 0 : _settings.TextSize - 7;
        _customColors.Checked = _settings.UseCustomColors;
        _background.Value = _settings.BackgroundColor;
        _text.Value = _settings.TextColor;
        _accent.Value = _settings.AccentColor;
        EnableColors();
    }
}
