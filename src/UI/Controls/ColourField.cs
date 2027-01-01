using LunaPlayer.Configuration.Models;
using LunaPlayer.UI.Services;
using WxSharp;

namespace LunaPlayer.UI.Controls;

internal sealed class ColourField
{
    private readonly StaticText _label;
    private readonly TextCtrl _text;
    private readonly Button _choose;
    private readonly Colour _fallback;

    internal ColourField(Window parent, BoxSizer sizer, string label, string value, Colour fallback)
    {
        _fallback = fallback;
        _label = new StaticText(parent, label: label);
        _text = new TextCtrl(parent, value: value) { Name = label };
        // Translators: Opens a color picker for the setting named by {name}.
        _choose = new Button(parent, label: TrFormat("Choose {name}", label));
        _choose.Click += (_, _) =>
        {
            using var dialog = new ColourDialog(parent, Selected);
            if (dialog.ShowModal() == StandardId.Ok)
            {
                var color = dialog.Colour;
                Value = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
                _text.Focus();
            }
        };
        _text.TextChanged += (_, _) => Preview();
        sizer.Add(_label, flags: SizerFlags.All, border: 8);
        var row = new BoxSizer(Orientation.Horizontal);
        row.Add(_text, proportion: 1, flags: SizerFlags.Expand | SizerFlags.BorderRight, border: 8);
        row.Add(_choose);
        sizer.Add(row, flags: SizerFlags.Expand | SizerFlags.BorderLeft | SizerFlags.BorderRight | SizerFlags.BorderBottom, border: 8);
        Preview();
    }

    internal string Value { get => _text.Value.Trim(); set { _text.Value = value; Preview(); } }
    internal TextCtrl Input => _text;
    internal Button ChooseButton => _choose;
    internal bool Valid(bool allowEmpty = false) => Settings.Color(Value, allowEmpty);
    internal void Focus() => _text.Focus();
    internal void Enable(bool enabled) => _label.Enabled = _text.Enabled = _choose.Enabled = enabled;
    private Colour Selected => Settings.Color(Value) ? Colour.Parse(Value) : _fallback;
    private void Preview()
    {
        var highContrast = ThemeService.IsHighContrast();
        var color = highContrast ? SystemSettings.GetColour(SystemColour.ButtonFace) : Selected;
        _choose.BackgroundColour = color;
        _choose.ForegroundColour = highContrast
            ? SystemSettings.GetColour(SystemColour.ButtonText) : AppearanceService.Contrast(color);
        _choose.Refresh();
    }
}
