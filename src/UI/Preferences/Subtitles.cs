using System.Globalization;
using LunaPlayer.Configuration.Models;
using LunaPlayer.UI.Controls;
using WxSharp;

namespace LunaPlayer.UI.Preferences;

internal sealed class SubtitlePreferences : PreferencesPage
{
    private readonly SubtitleSettings _settings;
    private readonly TextCtrl _font, _outlineSize, _shadow;
    private readonly SpinCtrl _size, _position;
    private readonly CheckBox _interrupt, _bold, _backgroundEnabled;
    private readonly ColourField _text, _background, _outline;

    internal SubtitlePreferences(Window parent, SubtitleSettings settings)
        : base(new ScrolledWindow(parent),
            // Translators: Navigation help when no individual subtitle setting has focus.
            Tr("Move through this page with Tab or Shift+Tab. Press F1 while a control is focused to hear what it changes."))
    {
        _settings = settings;
        var panel = (ScrolledWindow)Window;
        panel.SetScrollRate(8, 8);
        var sizer = new BoxSizer(Orientation.Vertical);
        // Translators: Allows a new spoken subtitle to interrupt the preceding line.
        _interrupt = new CheckBox(panel, label: Tr("Interrupt the current line when a new subtitle appears"));
        sizer.Add(_interrupt, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for interrupting subtitle speech.
        Help(_interrupt, Tr("When reading subtitles aloud, lets a new line stop the one still being spoken so the speech keeps pace with the picture. Leave it off, the default, to hear each line to the end before the next begins."));
        // Translators: Subtitle font-family label.
        var fontLabel = new StaticText(panel, label: Tr("Font"));
        sizer.Add(fontLabel, flags: SizerFlags.All, border: 8);
        _font = new TextCtrl(panel, value: settings.Font) { Name = fontLabel.Label };
        // Translators: F1 help for the subtitle font-family edit field.
        Help(_font, Tr("Sets the font family used to display plain-text subtitles. Enter an installed font name or use Choose font. The default, sans-serif, lets the renderer choose a suitable sans-serif font. Embedded ASS/SSA subtitle fonts are preserved."));
        var fontRow = new BoxSizer(Orientation.Horizontal);
        fontRow.Add(_font, proportion: 1, flags: SizerFlags.Expand | SizerFlags.BorderRight, border: 8);
        // Translators: Opens a font-family picker for subtitles.
        var chooseFont = new Button(panel, label: Tr("Choose font..."));
        chooseFont.Click += (_, _) => ChooseFont(panel);
        // Translators: F1 help for the subtitle font-picker button.
        Help(chooseFont, Tr("Opens the Windows font dialog. Accepting a font updates the Font, Font size and Bold controls on this page. Press OK in Preferences to apply those choices to plain-text subtitles."));
        fontRow.Add(chooseFont);
        sizer.Add(fontRow, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Subtitle font size in scaled video pixels.
        var sizeLabel = new StaticText(panel, label: Tr("Font size"));
        sizer.Add(sizeLabel, flags: SizerFlags.All, border: 8);
        _size = new SpinCtrl(panel, (int)Math.Round(settings.FontSize), 8, 160) { Name = sizeLabel.Label };
        sizer.Add(_size, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the integer subtitle font-size spinner; the unit is scaled video pixels.
        Help(_size, Tr("Sets the size of plain-text subtitles. Enter a whole number from 8 to 160 or use the arrow keys. The default is 38 scaled pixels at a window height of 720 pixels; the displayed size scales with the video window. Embedded ASS/SSA subtitle sizes are preserved."));
        // Translators: Uses bold subtitle text.
        _bold = new CheckBox(panel, label: Tr("Bold"));
        sizer.Add(_bold, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for bold subtitle text.
        Help(_bold, Tr("Displays plain-text subtitles in bold to make their letters thicker. Clear this to use regular text. Embedded ASS/SSA subtitle styling is preserved."));
        // Translators: Subtitle text color.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, Colour.White);
        // Translators: F1 help for entering the subtitle text color.
        Help(_text.Input, Tr("Sets the color of plain-text subtitle letters. Enter a color as #RRGGBB, such as #FFFFFF for white. Choose a color that remains readable over the video or your subtitle background. Embedded ASS/SSA text colors are preserved."));
        // Translators: F1 help for the subtitle text-color picker button.
        Help(_text.ChooseButton, Tr("Opens a color picker for plain-text subtitle letters. Accepting a color fills the Text color field. Press OK in Preferences to apply it."));
        // Translators: Adds a solid background behind subtitle text.
        _backgroundEnabled = new CheckBox(panel, label: Tr("Show subtitle background"));
        sizer.Add(_backgroundEnabled, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for drawing a box behind subtitle text.
        Help(_backgroundEnabled, Tr("Draws a background box around all lines of plain-text subtitles. Background color sets the box color, and Shadow offset sets its padding. Clear this to use an outline and optional shadow without a box. Embedded ASS/SSA styling is preserved."));
        // Translators: Subtitle background or shadow color.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, Colour.Black);
        // Translators: F1 help for entering the subtitle background and shadow color.
        Help(_background.Input, Tr("Sets the plain-text subtitle box color when Show subtitle background is enabled, or the shadow color when it is disabled. Enter a color as #RRGGBB, such as #000000 for black. A shadow is visible only when Shadow offset is greater than zero."));
        // Translators: F1 help for the subtitle background-color picker button.
        Help(_background.ChooseButton, Tr("Opens a color picker for the subtitle background box or shadow. Accepting a color fills the Background color field. Press OK in Preferences to apply it."));
        // Translators: Color of the outline surrounding subtitle glyphs.
        _outline = new(panel, sizer, Tr("Outline color"), settings.OutlineColor, Colour.Black);
        // Translators: F1 help for entering the subtitle outline color.
        Help(_outline.Input, Tr("Sets the color around each plain-text subtitle letter. Enter a color as #RRGGBB, such as #000000 for black. The outline is visible only when Outline size is greater than zero. Embedded ASS/SSA outline colors are preserved."));
        // Translators: F1 help for the subtitle outline-color picker button.
        Help(_outline.ChooseButton, Tr("Opens a color picker for plain-text subtitle outlines. Accepting a color fills the Outline color field. Press OK in Preferences to apply it."));
        // Translators: Width of subtitle glyph outlines in scaled video pixels.
        _outlineSize = Number(panel, sizer, Tr("Outline size"), settings.OutlineSize);
        // Translators: F1 help for the validated decimal subtitle outline-size field.
        Help(_outlineSize, Tr("Sets the thickness of the outline around plain-text subtitle letters. Enter a number from 0 to 10; decimal values are allowed. Zero removes the outline. The default is 1.65 scaled pixels, and the thickness scales with the video window."));
        // Translators: Subtitle shadow displacement; also background-box padding.
        _shadow = Number(panel, sizer, Tr("Shadow offset"), settings.ShadowOffset);
        // Translators: F1 help for the validated decimal subtitle shadow-offset field.
        Help(_shadow, Tr("Sets how far the plain-text subtitle shadow is displaced from the letters. Enter a number from 0 to 10; decimal values are allowed and zero removes the shadow. When Show subtitle background is enabled, this value instead controls the box padding. The distance scales with the video window."));
        // Translators: Subtitle position, from 0 at the top to 100 at the bottom.
        var positionLabel = new StaticText(panel, label: Tr("Vertical position (%)"));
        sizer.Add(positionLabel, flags: SizerFlags.All, border: 8);
        _position = new SpinCtrl(panel, settings.Position, 0, 100) { Name = positionLabel.Label };
        sizer.Add(_position, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the subtitle vertical-position spinner.
        Help(_position, Tr("Moves plain-text subtitles vertically within the video. Enter a whole number from 0 to 100: 0 places them at the top, 50 in the middle and 100 at the bottom. The default is 100. Embedded ASS/SSA subtitle positions are preserved."));
        panel.SetSizer(sizer);
        Refresh();
        panel.FitInside();
    }

    private void ChooseFont(Window parent)
    {
        var info = new FontInfo(_size.Value).FaceName(_font.Value);
        if (_bold.Checked) info.Bold();
        using var initial = new Font(info);
        using var dialog = new FontDialog(parent, initial);
        dialog.EnableEffects(false);
        dialog.SetSizeRange(8, 160);
        if (dialog.ShowModal() != StandardId.Ok) return;
        using var chosen = dialog.GetChosenFont();
        _font.Value = chosen.FaceName;
        _size.Value = chosen.PointSize;
        _bold.Checked = (int)chosen.Weight >= (int)FontWeight.Bold;
        _font.Focus();
    }

    private static TextCtrl Number(Window parent, BoxSizer sizer, string label, double value)
    {
        sizer.Add(new StaticText(parent, label: label), flags: SizerFlags.All, border: 8);
        var control = new TextCtrl(parent, value: value.ToString(CultureInfo.CurrentCulture)) { Name = label };
        sizer.Add(control, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        return control;
    }

    private static bool ValidNumber(TextCtrl control)
        => double.TryParse(control.Value, NumberStyles.Float, CultureInfo.CurrentCulture, out var value)
            && double.IsFinite(value) && value >= 0 && value <= 10;

    public override string? Validate()
    {
        if (string.IsNullOrWhiteSpace(_font.Value))
        {
            _font.Focus();
            // Translators: Missing font-family validation error.
            return Tr("Choose a subtitle font.");
        }
        foreach (var field in new[] { _text, _background, _outline })
            if (!field.Valid())
            {
                field.Focus();
                // Translators: Invalid subtitle color validation error; preserve the example hex value.
                return TrFormat("{name}: choose a color or enter a value such as #336699.", field.Input.Name);
            }
        if (!ValidNumber(_outlineSize))
        {
            _outlineSize.Focus();
            // Translators: Invalid subtitle outline width; only finite numbers in this range are accepted.
            return Tr("Outline size must be a number between 0 and 10.");
        }
        if (!ValidNumber(_shadow))
        {
            _shadow.Focus();
            // Translators: Invalid subtitle shadow displacement; only finite numbers in this range are accepted.
            return Tr("Shadow offset must be a number between 0 and 10.");
        }
        return null;
    }

    public override void Apply()
    {
        _settings.Interrupt = _interrupt.Checked;
        _settings.Font = _font.Value.Trim();
        _settings.FontSize = _size.Value;
        _settings.Bold = _bold.Checked;
        _settings.TextColor = _text.Value;
        _settings.ShowBackground = _backgroundEnabled.Checked;
        _settings.BackgroundColor = _background.Value;
        _settings.OutlineColor = _outline.Value;
        _settings.OutlineSize = double.Parse(_outlineSize.Value, NumberStyles.Float, CultureInfo.CurrentCulture);
        _settings.ShadowOffset = double.Parse(_shadow.Value, NumberStyles.Float, CultureInfo.CurrentCulture);
        _settings.Position = _position.Value;
    }

    public override void Refresh()
    {
        _interrupt.Checked = _settings.Interrupt;
        _font.Value = _settings.Font;
        _size.Value = (int)Math.Round(_settings.FontSize);
        _bold.Checked = _settings.Bold;
        _text.Value = _settings.TextColor;
        _backgroundEnabled.Checked = _settings.ShowBackground;
        _background.Value = _settings.BackgroundColor;
        _outline.Value = _settings.OutlineColor;
        _outlineSize.Value = _settings.OutlineSize.ToString(CultureInfo.CurrentCulture);
        _shadow.Value = _settings.ShadowOffset.ToString(CultureInfo.CurrentCulture);
        _position.Value = _settings.Position;
    }
}
