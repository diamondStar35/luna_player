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
        Help(_theme, Tr("Chooses a light or dark appearance for Luna. System default follows the Windows theme. Windows high-contrast colors always take priority. Restart Luna after changing this setting."));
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
        Help(_toolbar, Tr("Shows the Open file, Open folder and Preferences toolbar above the playback buttons. Clear this to hide it; the same commands remain available through menus and shortcuts. The toolbar is always hidden in full-screen mode."));
        // Translators: F1 help for showing playback status.
        Help(_status, Tr("Shows the track title, playback state, elapsed and remaining time, duration, file count, volume and speed in the status bar. Clear this to hide the bar. It is always hidden in full-screen mode."));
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
        Help(_videoLayout, Tr("Current layout uses the main window for video. Dedicated video area keeps video above the playback buttons. Restart Luna after changing this setting."));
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
        Help(_videoScaling, Tr("Fit shows the complete picture with its original proportions. Fill crops the edges to fill the area. Stretch fills the area by changing the picture's proportions. Changes apply immediately after pressing OK."));
        // Translators: Interface font size in points.
        var textSizeLabel = new StaticText(panel, label: Tr("Interface text size"));
        sizer.Add(textSizeLabel, flags: SizerFlags.All, border: 8);
        _textSize = new Choice(panel) { Name = textSizeLabel.Label };
        // Translators: Interface font size following Windows.
        _textSize.Add(Tr("System default"));
        for (var size = 8; size <= 48; size++) _textSize.Add(size.ToString());
        sizer.Add(_textSize, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the interface text-size selector.
        Help(_textSize, Tr("Sets the text size in Luna's main window and dialogs, from 8 to 48 points. System default uses the Windows text size. This does not change subtitle size or the text in native Windows menus and system dialogs. Changes apply when you press OK."));
        // Translators: Enables the background, text and accent color overrides below.
        _customColors = new CheckBox(panel, label: Tr("Use custom colors"));
        sizer.Add(_customColors, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for enabling the shared custom color palette.
        Help(_customColors, Tr("Enables the Background color, Text color and Accent color fields for Luna's own windows and dialogs. Clear this to use the current theme's colors. Native Windows menus and system dialogs keep their own appearance. Windows high-contrast colors take priority over custom colors. Changes apply when you press OK."));
        // Translators: Background color shared by application windows and dialogs.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, SystemSettings.GetColour(SystemColour.Window));
        // Translators: Foreground text color shared by application windows and dialogs.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, SystemSettings.GetColour(SystemColour.WindowText));
        // Translators: Accent color used for command controls.
        _accent = new(panel, sizer, Tr("Accent color"), settings.AccentColor, SystemSettings.GetColour(SystemColour.Highlight));
        // Translators: F1 help for entering the shared window background color.
        Help(_background.Input, Tr("Sets the background color of Luna's main window and dialogs. Enter a color as #RRGGBB, such as #182235, or leave this field empty to use the current theme's background."));
        // Translators: F1 help for choosing the shared window background color.
        Help(_background.ChooseButton, Tr("Opens a color picker for window and dialog backgrounds. Accepting a color puts its code in the Background color field. Press OK in Preferences to apply it."));
        // Translators: F1 help for entering the shared foreground text color.
        Help(_text.Input, Tr("Sets the text color in Luna's main window and dialogs. Enter a color as #RRGGBB, such as #F2F4F8, or leave this field empty to use the current theme's text color. Choose a color that is easy to read against your background."));
        // Translators: F1 help for choosing the shared foreground text color.
        Help(_text.ChooseButton, Tr("Opens a color picker for window and dialog text. Accepting a color puts its code in the Text color field. Press OK in Preferences to apply it."));
        // Translators: F1 help for entering the shared accent color.
        Help(_accent.Input, Tr("Sets the background color of buttons and the toolbar. Luna chooses light or dark button text to keep it readable. Enter a color as #RRGGBB, such as #264066, or leave this field empty to use the current theme's accent."));
        // Translators: F1 help for choosing the shared accent color.
        Help(_accent.ChooseButton, Tr("Opens a color picker for buttons and the toolbar. Accepting a color puts its code in the Accent color field. Press OK in Preferences to apply it."));
        _customColors.Toggled += (_, _) => EnableColors();
        panel.SetSizer(sizer);
        // Translators: F1 help for showing the track in the title bar.
        Help(_trackTitle, Tr("Shows the current track and pause state in Luna's window title. Screen readers may announce each title change. Leave this off, the default, to keep the title as Luna Player."));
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
                if (!_customColors.Checked)
                {
                    _customColors.Focus();
                    // Translators: An invalid saved color field is disabled until custom colors are enabled.
                    return TrFormat("{name} is invalid. Enable Use custom colors, then choose a color, enter a value such as #336699, or clear the field to follow the theme.", field.Input.Name);
                }
                field.Focus();
                // Translators: Invalid hexadecimal color in Appearance preferences; {name} identifies the field.
                return TrFormat("{name}: choose a color or enter a value such as #336699. Leave the field empty to follow the theme.", field.Input.Name);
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
