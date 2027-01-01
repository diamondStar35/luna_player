using System.Runtime.CompilerServices;
using LunaPlayer.Application;
using LunaPlayer.Configuration.Models;
using WxSharp;

namespace LunaPlayer.UI.Services;

/// <summary>Applies the shared palette and text size to existing and newly created application windows.</summary>
internal sealed class AppearanceService : IDisposable
{
    private sealed record Original(Colour Background, Colour Text, double TextSize)
    {
        internal bool ColorsApplied;
    }
    private readonly ConditionalWeakTable<Window, Original> _originals = new();
    private readonly App _app;
    private readonly IApplicationDispatcher _dispatcher;
    private double _systemTextSize;
    private AppearanceSettings _settings = new();
    private IDisposable? _monitor;
    private bool _active;
    private bool _highContrast;
    private bool _colorsWereApplied, _systemColorsChanged;

    internal AppearanceService(App app, IApplicationDispatcher dispatcher, AppearanceSettings settings)
    {
        _app = app;
        _dispatcher = dispatcher;
        _app.WindowCreated += Created;
        Update(settings);
    }

    internal void Update(AppearanceSettings settings)
    {
        if (_settings.TextSize == settings.TextSize
            && _settings.UseCustomColors == settings.UseCustomColors
            && _settings.BackgroundColor == settings.BackgroundColor
            && _settings.TextColor == settings.TextColor
            && _settings.AccentColor == settings.AccentColor) return;
        _settings = settings.Copy();
        var wasActive = _active;
        _active = settings.UseCustomColors || settings.TextSize > 0;
        if (!_active && !wasActive) return;
        if (_systemTextSize == 0)
        {
            using var font = SystemSettings.GetFont(SystemFont.DefaultGui);
            _systemTextSize = font.FractionalPointSize;
        }
        _highContrast = ThemeService.IsHighContrast();
        RefreshWindows();
        _monitor?.Dispose();
        _monitor = _settings.UseCustomColors || _colorsWereApplied
            ? _dispatcher.Repeat(TimeSpan.FromSeconds(1), CheckContrast) : null;
    }

    private void RefreshWindows()
    {
        var windows = _app.Windows;
        foreach (var window in windows) Apply(window);
        foreach (var window in windows.Where(window => window is Dialog or Frame)) window.Layout();
    }

    private void Created(Window window)
    {
        // Default system styling needs no per-control native calls or show-event traversal.
        if (_active) Apply(window);
        if (window is Dialog or Frame)
            window.Bind(WxEvents.Shown, (_, args) =>
            {
                if (args.Shown && _active) ApplyTree(window);
                args.Skip();
            });
    }

    private void ApplyTree(Window window)
    {
        Apply(window);
        foreach (var child in window.GetChildren())
            if (child is not null) ApplyTree(child);
    }

    private void Apply(Window window)
    {
        if (!_active && !_originals.TryGetValue(window, out _)) return;
        using var currentFont = window.Font;
        using var systemFont = currentFont.IsOk ? null : SystemSettings.GetFont(SystemFont.DefaultGui);
        var font = systemFont ?? currentFont;
        var original = _originals.GetValue(window, _ => new(window.BackgroundColour, window.ForegroundColour,
            _settings.TextSize > 0 && Math.Abs(font.FractionalPointSize - _settings.TextSize) < .1
                ? _systemTextSize : font.FractionalPointSize));
        var size = _settings.TextSize == 0 ? original.TextSize : _settings.TextSize;
        if (size > 0 && (!currentFont.IsOk || Math.Abs(font.FractionalPointSize - size) > .1))
        {
            font.FractionalPointSize = size;
            window.SetFont(font);
        }
        if (!_settings.UseCustomColors && !original.ColorsApplied) return;
        var button = window is Button or BitmapButton or ToolBar;
        var background = original.Background;
        var text = original.Text;
        if (_highContrast || _systemColorsChanged && !_settings.UseCustomColors)
        {
            background = SystemSettings.GetColour(button ? SystemColour.ButtonFace : SystemColour.Window);
            text = SystemSettings.GetColour(button ? SystemColour.ButtonText : SystemColour.WindowText);
        }
        else if (_settings.UseCustomColors)
        {
            background = Parse(button ? _settings.AccentColor : _settings.BackgroundColor,
                button ? SystemColour.Highlight : SystemColour.Window);
            text = button ? Contrast(background) : Parse(_settings.TextColor, SystemColour.WindowText);
        }
        if (window.BackgroundColour != background) window.BackgroundColour = background;
        if (window.ForegroundColour != text) window.ForegroundColour = text;
        original.ColorsApplied = _colorsWereApplied = true;
        window.Refresh();
    }

    private static Colour Parse(string value, SystemColour fallback)
        => Settings.Color(value) ? Colour.Parse(value) : SystemSettings.GetColour(fallback);

    internal static Colour Contrast(Colour color)
    {
        static double Linear(byte value) { var channel = value / 255d; return channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4); }
        var luminance = .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        return luminance > .179 ? Colour.Black : Colour.White;
    }

    private void CheckContrast()
    {
        var current = ThemeService.IsHighContrast();
        if (_highContrast == current) return;
        _highContrast = current;
        _systemColorsChanged = true;
        // Keep the timer alive while its native callback is on the stack.
        RefreshWindows();
    }

    public void Dispose()
    {
        _app.WindowCreated -= Created;
        _monitor?.Dispose();
    }
}
