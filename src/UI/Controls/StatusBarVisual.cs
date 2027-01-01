using System.Runtime.InteropServices;
using WxSharp;

namespace LunaPlayer.UI.Controls;

/// <summary>Colors the visual status text while the native fields remain available to accessibility tools.</summary>
internal sealed partial class StatusBarVisual
{
    private readonly StatusBar _bar;
    private Canvas? _canvas;
    private bool _shown;
    private IReadOnlyList<string> _fields = [];

    internal StatusBarVisual(StatusBar bar)
    {
        _bar = bar;
        _bar.Bind(WxEvents.SizeChanged, (_, args) =>
        {
            if (_canvas is not null && _shown)
            {
                _canvas.Size = _bar.ClientSize;
                _canvas.Refresh();
            }
            args.Skip();
        });
    }

    internal void Show(bool enabled)
    {
        if (_canvas is null && enabled)
        {
            // Create the non-focusable visual layer only when custom or compact text is needed.
            _canvas = new Canvas(_bar);
            _canvas.Paint += (_, _) => Paint();
            _canvas.Size = _bar.ClientSize;
        }
        if (_canvas is null || _shown == enabled) return;
        _shown = enabled;
        _canvas.Show(enabled);
        if (enabled)
        {
            _canvas.Size = _bar.ClientSize;
            _canvas.Refresh();
        }
    }

    internal void SetFields(IReadOnlyList<string> fields, IReadOnlyList<string> display)
    {
        _fields = display;
        if (_canvas is null) return;
        _canvas.ToolTip = string.Join(Environment.NewLine, fields);
        _canvas.Refresh();
    }

    private void Paint()
    {
        if (_canvas is null) return;
        _canvas.Clear(_canvas.BackgroundColour);
        using var font = _canvas.Font;
        _canvas.SetTextFont(font);
        _canvas.SetTextColour(_canvas.ForegroundColour);
        _canvas.SetPen(_canvas.ForegroundColour);
        for (var index = 0; index < _fields.Count; index++)
        {
            if (FieldRect(_bar.NativeHandle, 0x040A, index, out var bounds) == 0) continue;
            var text = Ellipsize(_fields[index], Math.Max(0, bounds.Right - bounds.Left - 12));
            var height = _canvas.MeasureText(text).Height;
            _canvas.DrawText(text, bounds.Left + 6, bounds.Top + Math.Max(0, (bounds.Bottom - bounds.Top - height) / 2));
            if (index > 0) _canvas.DrawLine(bounds.Left, bounds.Top + 3, bounds.Left, bounds.Bottom - 3);
        }
    }

    private string Ellipsize(string text, int width)
    {
        if (_canvas is null) return string.Empty;
        if (_canvas.MeasureText(text).Width <= width) return text;
        if (_canvas.MeasureText("…").Width > width) return string.Empty;
        var elements = System.Globalization.StringInfo.ParseCombiningCharacters(text);
        var low = 0;
        var high = elements.Length;
        while (low < high)
        {
            var mid = low + (high - low + 1) / 2;
            var length = mid < elements.Length ? elements[mid] : text.Length;
            if (_canvas.MeasureText(text[..length] + "…").Width <= width) low = mid;
            else high = mid - 1;
        }
        return text[..(low < elements.Length ? elements[low] : text.Length)] + "…";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds { internal int Left, Top, Right, Bottom; }

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint FieldRect(nint window, uint message, nint field, out Bounds bounds);
}
