using System.Runtime.InteropServices;
using WxSharp;

namespace LunaPlayer.UI.Controls;

/// <summary>Supplies readable text colors to the Windows toolbar's native custom-draw notification.</summary>
internal sealed class ToolBarVisual : IDisposable
{
    private const nuint SubclassId = 0x4C554E41;
    private readonly nint _frame, _handle;
    private readonly ToolBar _toolbar;
    private readonly SubclassProc _callback;
    private bool _enabled, _disposed;

    internal ToolBarVisual(Frame frame, ToolBar toolbar)
    {
        _frame = frame.NativeHandle;
        _handle = toolbar.NativeHandle;
        _toolbar = toolbar;
        _callback = WindowProc;
        if (!SetWindowSubclass(_frame, _callback, SubclassId, 0))
            throw new InvalidOperationException("The toolbar drawing handler could not be installed.");
    }

    internal void Enable(bool enabled) { _enabled = enabled; _toolbar.Refresh(); }

    private unsafe nint WindowProc(nint window, uint message, nint w, nint l, nuint id, nuint data)
    {
        if (message == 0x0082) Dispose(); // WM_NCDESTROY
        try
        {
            if (!_disposed && _enabled && message == 0x004E && l != 0 && !Services.ThemeService.IsHighContrast())
            {
                var draw = (ToolDraw*)l;
                if (draw->Draw.Header.From == _handle && draw->Draw.Header.Code == -12) // NM_CUSTOMDRAW
                {
                    if (draw->Draw.Stage == 1) return 0x20; // CDRF_NOTIFYITEMDRAW
                    if (draw->Draw.Stage == 0x10001 && (draw->Draw.State & 4) == 0)
                    {
                        var color = ColorRef(Services.AppearanceService.Contrast(_toolbar.BackgroundColour));
                        if ((draw->Draw.State & 0x41) != 0) color = HoverText((draw->Draw.State & 1) != 0);
                        draw->Text = draw->TextHighlight = color;
                        return 0x00800000; // TBCDRF_USECDCOLORS
                    }
                }
            }
        }
        catch (Exception error) { Console.Error.WriteLine(error); }
        return DefSubclassProc(window, message, w, l);
    }

    private uint HoverText(bool pressed)
    {
        var theme = OpenThemeData(_handle, "Toolbar");
        try
        {
            if (theme != 0 && GetThemeColor(theme, 1, pressed ? 3 : 2, 3803, out var color) == 0)
                return color;
        }
        finally { if (theme != 0) _ = CloseThemeData(theme); }
        return ColorRef(SystemSettings.GetColour(SystemColour.ButtonText));
    }

    private static uint ColorRef(Colour color) => (uint)(color.R | color.G << 8 | color.B << 16);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _ = RemoveWindowSubclass(_frame, _callback, SubclassId);
        GC.KeepAlive(_callback);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Header { internal nint From; internal nuint Id; internal int Code; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds { internal int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct CustomDraw
    {
        internal Header Header;
        internal uint Stage;
        internal nint Dc;
        internal Bounds Bounds;
        internal nuint Item;
        internal uint State;
        internal nint Data;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ToolDraw
    {
        internal CustomDraw Draw;
        internal nint MonoBrush, LineBrush, LinePen;
        internal uint Text, Mark, TextHighlight;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint SubclassProc(nint window, uint message, nint w, nint l, nuint id, nuint data);
    [DllImport("comctl32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(nint window, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(nint window, SubclassProc callback, nuint id);
    [DllImport("comctl32.dll", ExactSpelling = true)]
    private static extern nint DefSubclassProc(nint window, uint message, nint w, nint l);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint OpenThemeData(nint window, string classes);
    [DllImport("uxtheme.dll", ExactSpelling = true)]
    private static extern int GetThemeColor(nint theme, int part, int state, int property, out uint color);
    [DllImport("uxtheme.dll", ExactSpelling = true)]
    private static extern int CloseThemeData(nint theme);
}
