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
            // Translators: F1 help for subtitle preferences. ASS and SSA are subtitle formats.
            Tr("Customize the appearance of plain-text subtitles. Embedded ASS/SSA styling is preserved. Vertical position runs from 0 at the top to 100 at the bottom. Font size, outline and shadow scale with the video. Subtitle speech interruption is controlled separately."))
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
        sizer.Add(new StaticText(panel, label: Tr("Font")), flags: SizerFlags.All, border: 8);
        _font = new TextCtrl(panel, value: settings.Font);
        var fontRow = new BoxSizer(Orientation.Horizontal);
        fontRow.Add(_font, proportion: 1, flags: SizerFlags.Expand | SizerFlags.BorderRight, border: 8);
        // Translators: Opens a font-family picker for subtitles.
        var chooseFont = new Button(panel, label: Tr("Choose font..."));
        chooseFont.Click += (_, _) => ChooseFont(panel);
        fontRow.Add(chooseFont);
        sizer.Add(fontRow, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Subtitle font size in scaled video pixels.
        sizer.Add(new StaticText(panel, label: Tr("Font size")), flags: SizerFlags.All, border: 8);
        _size = new SpinCtrl(panel, (int)Math.Round(settings.FontSize), 8, 160);
        sizer.Add(_size, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        // Translators: Uses bold subtitle text.
        _bold = new CheckBox(panel, label: Tr("Bold"));
        sizer.Add(_bold, flags: SizerFlags.All, border: 8);
        // Translators: Subtitle text color.
        _text = new(panel, sizer, Tr("Text color"), settings.TextColor, Colour.White);
        // Translators: Adds a solid background behind subtitle text.
        _backgroundEnabled = new CheckBox(panel, label: Tr("Show subtitle background"));
        sizer.Add(_backgroundEnabled, flags: SizerFlags.All, border: 8);
        // Translators: Subtitle background or shadow color.
        _background = new(panel, sizer, Tr("Background color"), settings.BackgroundColor, Colour.Black);
        // Translators: Color of the outline surrounding subtitle glyphs.
        _outline = new(panel, sizer, Tr("Outline color"), settings.OutlineColor, Colour.Black);
        // Translators: Width of subtitle glyph outlines in scaled video pixels.
        _outlineSize = Number(panel, sizer, Tr("Outline size"), settings.OutlineSize);
        // Translators: Subtitle shadow displacement; also background-box padding.
        _shadow = Number(panel, sizer, Tr("Shadow offset"), settings.ShadowOffset);
        // Translators: Subtitle position, from 0 at the top to 100 at the bottom.
        sizer.Add(new StaticText(panel, label: Tr("Vertical position (%)")), flags: SizerFlags.All, border: 8);
        _position = new SpinCtrl(panel, settings.Position, 0, 100);
        sizer.Add(_position, flags: SizerFlags.All | SizerFlags.Expand, border: 8);
        _backgroundEnabled.Toggled += (_, _) => _background.Enable(_backgroundEnabled.Checked);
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
        var control = new TextCtrl(parent, value: value.ToString(CultureInfo.CurrentCulture));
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
                return Tr("Choose a color or enter a value such as #336699.");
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
        _background.Enable(_settings.ShowBackground);
        _outline.Value = _settings.OutlineColor;
        _outlineSize.Value = _settings.OutlineSize.ToString(CultureInfo.CurrentCulture);
        _shadow.Value = _settings.ShadowOffset.ToString(CultureInfo.CurrentCulture);
        _position.Value = _settings.Position;
    }
}
