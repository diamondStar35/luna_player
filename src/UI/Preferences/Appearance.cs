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
            // Translators: Navigation help when no individual Appearance setting has focus.
            Tr("Move through this page with Tab or Shift+Tab. Press F1 while a control is focused to hear what it changes."))
    {
        _settings = settings;
        var panel = (ScrolledWindow)Window;
        panel.SetScrollRate(8, 8);
        var sizer = new BoxSizer(Orientation.Vertical);
        // Translators: The light/dark appearance selector.
        var themeLabel = new StaticText(panel, label: Tr("Theme"));
        sizer.Add(themeLabel, flags: SizerFlags.All, border: 8);
        _theme = new Choice(panel) { Name = themeLabel.Label };
        // Translators: Theme choice following Windows.
        _theme.Add(Tr("System default"));
        // Translators: Light application theme.
        _theme.Add(Tr("Light"));
        // Translators: Dark application theme.
        _theme.Add(Tr("Dark"));
        sizer.Add(_theme, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the application theme selector.
        Help(_theme, Tr("Choose a light or dark theme, or follow Windows with System default. Windows high-contrast colors take priority. Restart Luna to use the new theme."));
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
        // Translators: F1 help for showing the main toolbar.
        Help(_toolbar, Tr("Shows Open file, Open folder and Preferences above the playback buttons. These commands are also available in the menus. The toolbar stays hidden in full-screen mode."));
        // Translators: F1 help for showing playback status.
        Help(_status, Tr("Shows playback details at the bottom of the window: track title, state, times, file count, volume and speed. The status bar stays hidden in full-screen mode."));
        // Translators: Selects which part of the main window hosts video playback.
        var layoutLabel = new StaticText(panel, label: Tr("Video layout"));
        sizer.Add(layoutLabel, flags: SizerFlags.All, border: 8);
        _videoLayout = new Choice(panel) { Name = layoutLabel.Label };
        // Translators: Existing layout, with video hosted by the main window.
        _videoLayout.Add(Tr("Current layout"));
        // Translators: Video is confined to an area above the playback buttons.
        _videoLayout.Add(Tr("Dedicated video area"));
        sizer.Add(_videoLayout, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the video host layout; this choice is applied only at startup.
        Help(_videoLayout, Tr("Current layout lets video use the main window. Dedicated video area places it above the playback buttons. Restart Luna to use the new layout."));
        // Translators: Controls video scaling within its display area.
        var scalingLabel = new StaticText(panel, label: Tr("Video scaling"));
        sizer.Add(scalingLabel, flags: SizerFlags.All, border: 8);
        _videoScaling = new Choice(panel) { Name = scalingLabel.Label };
        // Translators: Preserves aspect ratio, adding empty borders if necessary.
        _videoScaling.Add(Tr("Fit"));
        // Translators: Preserves aspect ratio and crops edges to fill the available area.
        _videoScaling.Add(Tr("Fill"));
        // Translators: Fills the area without preserving aspect ratio.
        _videoScaling.Add(Tr("Stretch"));
        sizer.Add(_videoScaling, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help describing the video scaling choices.
        Help(_videoScaling, Tr("Fit shows the whole picture without distortion. Fill crops the edges to cover the video area. Stretch covers the area but can make the picture look wider or taller."));
        // Translators: Interface font size in points.
        var textSizeLabel = new StaticText(panel, label: Tr("Interface text size"));
        sizer.Add(textSizeLabel, flags: SizerFlags.All, border: 8);
        _textSize = new Choice(panel) { Name = textSizeLabel.Label };
        // Translators: Interface font size following Windows.
        _textSize.Add(Tr("System default"));
        for (var size = 8; size <= 48; size++) _textSize.Add(size.ToString());
        sizer.Add(_textSize, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the interface text-size selector.
        Help(_textSize, Tr("Sets text in Luna's own windows and dialogs to a size from 8 to 48 points. System default follows the Windows font size. Subtitle size is controlled on the Subtitles page."));
        // Translators: Enables the background, text and accent color overrides below.
        _customColors = new CheckBox(panel, label: Tr("Use custom colors"));
        sizer.Add(_customColors, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for enabling the shared custom color palette.
        Help(_customColors, Tr("Uses the colors below for Luna's own windows and dialogs instead of the theme's colors. Windows high-contrast colors take priority."));
        // Translators: Background color shared by application windows and dialogs.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, SystemSettings.GetColour(SystemColour.Window));
        // Translators: Foreground text color shared by application windows and dialogs.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, SystemSettings.GetColour(SystemColour.WindowText));
        // Translators: Accent color used for command controls.
        _accent = new(panel, sizer, Tr("Accent color"), settings.AccentColor, SystemSettings.GetColour(SystemColour.Highlight));
        // Translators: F1 help for entering the shared window background color.
        Help(_background.Input, Tr("The background color of Luna's windows and dialogs. Enter a color code such as #182235, or leave blank to follow the theme."));
        // Translators: F1 help for choosing the shared window background color.
        Help(_background.ChooseButton, Tr("Choose the window background color from a palette."));
        // Translators: F1 help for entering the shared foreground text color.
        Help(_text.Input, Tr("The color of text in Luna's windows and dialogs. Enter a color code such as #F2F4F8, or leave blank to follow the theme."));
        // Translators: F1 help for choosing the shared foreground text color.
        Help(_text.ChooseButton, Tr("Choose the window text color from a palette."));
        // Translators: F1 help for entering the shared accent color.
        Help(_accent.Input, Tr("The color used for buttons and the toolbar. Button text adjusts for contrast. Enter a color code such as #264066, or leave blank to follow the theme."));
        // Translators: F1 help for choosing the shared accent color.
        Help(_accent.ChooseButton, Tr("Choose the button and toolbar color from a palette."));
        _customColors.Toggled += (_, _) => EnableColors();
        panel.SetSizer(sizer);
        // Translators: F1 help for showing the track in the title bar.
        Help(_trackTitle, Tr("Adds the track name and pause state to the window title. Screen readers may announce these title changes."));
        // Translators: F1 help for starting maximized.
        Help(_startMaximized, Tr("Opens Luna with its main window maximized on the next launch."));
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
                if (!_customColors.Checked)
                {
                    _customColors.Focus();
                    // Translators: An invalid saved color field is disabled until custom colors are enabled.
                    return TrFormat("{name} has an invalid color code. Enable Use custom colors to edit it.", field.Input.Name);
                }
                field.Focus();
                // Translators: Invalid hexadecimal color in Appearance preferences; {name} identifies the field.
                return TrFormat("{name}: enter a color code such as #336699, or leave blank to follow the theme.", field.Input.Name);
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
