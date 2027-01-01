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
        Help(_interrupt, Tr("Stops the subtitle being spoken when a new line appears. When disabled, finishes the current line before reading the next."));
        // Translators: Subtitle font-family label.
        var fontLabel = new StaticText(panel, label: Tr("Font"));
        sizer.Add(fontLabel, flags: SizerFlags.All, border: 8);
        _font = new TextCtrl(panel, value: settings.Font) { Name = fontLabel.Label };
        // Translators: F1 help for the subtitle font-family edit field.
        Help(_font, Tr("Enter an installed font name, such as Arial, or use Choose font to browse. The default, sans-serif, chooses a suitable font automatically. Subtitles with their own fonts keep them."));
        var fontRow = new BoxSizer(Orientation.Horizontal);
        fontRow.Add(_font, proportion: 1, flags: SizerFlags.Expand | SizerFlags.BorderRight, border: 8);
        // Translators: Opens a font-family picker for subtitles.
        var chooseFont = new Button(panel, label: Tr("Choose font..."));
        chooseFont.Click += (_, _) => ChooseFont(panel);
        // Translators: F1 help for the subtitle font-picker button.
        Help(chooseFont, Tr("Browse installed fonts. Your selection also updates Font size and Bold."));
        fontRow.Add(chooseFont);
        sizer.Add(fontRow, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Subtitle font size in scaled video pixels.
        var sizeLabel = new StaticText(panel, label: Tr("Font size"));
        sizer.Add(sizeLabel, flags: SizerFlags.All, border: 8);
        _size = new SpinCtrl(panel, (int)Math.Round(settings.FontSize), 8, 160) { Name = sizeLabel.Label };
        sizer.Add(_size, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the integer subtitle font-size spinner; the unit is scaled video pixels.
        Help(_size, Tr("Controls how large subtitles appear, from 8 to 160. The default, 38, means 38 pixels at a window height of 720 pixels and scales with the window. Subtitles with their own styling keep their size."));
        // Translators: Uses bold subtitle text.
        _bold = new CheckBox(panel, label: Tr("Bold"));
        sizer.Add(_bold, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for bold subtitle text.
        Help(_bold, Tr("Uses thicker letters to make subtitles stand out against the video."));
        // Translators: Subtitle text color.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, Colour.White);
        // Translators: F1 help for entering the subtitle text color.
        Help(_text.Input, Tr("The color of subtitle letters. Enter a color code, such as #FFFFFF for white."));
        // Translators: F1 help for the subtitle text-color picker button.
        Help(_text.ChooseButton, Tr("Choose the subtitle text color from a palette."));
        // Translators: Adds a solid background behind subtitle text.
        _backgroundEnabled = new CheckBox(panel, label: Tr("Show subtitle background"));
        sizer.Add(_backgroundEnabled, flags: SizerFlags.All, border: 8);
        // Translators: F1 help for drawing a box behind subtitle text.
        Help(_backgroundEnabled, Tr("Adds a solid box behind the subtitles to separate them from the picture. Background color sets its color; Shadow offset sets the space around the text."));
        // Translators: Subtitle background or shadow color.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, Colour.Black);
        // Translators: F1 help for entering the subtitle background and shadow color.
        Help(_background.Input, Tr("Colors the subtitle box when enabled, or the text shadow when the box is off. Enter a color code, such as #000000 for black."));
        // Translators: F1 help for the subtitle background-color picker button.
        Help(_background.ChooseButton, Tr("Choose the subtitle background or shadow color from a palette."));
        // Translators: Color of the outline surrounding subtitle glyphs.
        _outline = new(panel, sizer, Tr("Outline color"), settings.OutlineColor, Colour.Black);
        // Translators: F1 help for entering the subtitle outline color.
        Help(_outline.Input, Tr("Enter a color code such as #000000 for a black outline around subtitle letters. Outline size must be greater than zero for it to show."));
        // Translators: F1 help for the subtitle outline-color picker button.
        Help(_outline.ChooseButton, Tr("Choose the subtitle outline color from a palette."));
        // Translators: Width of subtitle glyph outlines in scaled video pixels.
        _outlineSize = Number(panel, sizer, Tr("Outline size"), settings.OutlineSize);
        // Translators: F1 help for the validated decimal subtitle outline-size field.
        Help(_outlineSize, Tr("The thickness of the border around subtitle letters, scaled with the video. Enter 0 to 10; decimals are allowed, and 0 removes the border."));
        // Translators: Subtitle shadow displacement; also background-box padding.
        _shadow = Number(panel, sizer, Tr("Shadow offset"), settings.ShadowOffset);
        // Translators: F1 help for the validated decimal subtitle shadow-offset field.
        Help(_shadow, Tr("The distance between subtitle letters and their shadow. Enter 0 to 10; decimals are allowed, and 0 removes the shadow. With a background box, this controls the space between the text and the box edges instead."));
        // Translators: Subtitle position, from 0 at the top to 100 at the bottom.
        var positionLabel = new StaticText(panel, label: Tr("Vertical position (%)"));
        sizer.Add(positionLabel, flags: SizerFlags.All, border: 8);
        _position = new SpinCtrl(panel, settings.Position, 0, 100) { Name = positionLabel.Label };
        sizer.Add(_position, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: F1 help for the subtitle vertical-position spinner.
        Help(_position, Tr("Places subtitles vertically: 0 is the top, 50 the middle and 100 the bottom. Subtitles that specify their own position are left unchanged."));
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
            return Tr("Enter a font name or use Choose font.");
        }
        foreach (var field in new[] { _text, _background, _outline })
            if (!field.Valid())
            {
                field.Focus();
                // Translators: Invalid subtitle color validation error; preserve the example hex value.
                return TrFormat("{name}: enter a color code such as #336699.", field.Input.Name);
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
