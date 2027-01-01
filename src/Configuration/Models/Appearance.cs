using System.Text.Json.Serialization;

namespace LunaPlayer.Configuration.Models;

internal enum VideoLayout { CurrentWindow, SeparateArea }
internal enum VideoScaling { Fit, Fill, Stretch }

internal sealed class AppearanceSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
    public AppTheme Theme { get; set; } = AppTheme.SystemDefault;
    public bool StartMaximized { get; set; }
    public bool ShowTrackInTitle { get; set; }
    public bool ShowToolbar { get; set; } = true;
    public bool ShowStatusBar { get; set; } = true;
    [JsonConverter(typeof(JsonStringEnumConverter<VideoLayout>))]
    public VideoLayout VideoLayout { get; set; } = VideoLayout.CurrentWindow;
    [JsonConverter(typeof(JsonStringEnumConverter<VideoScaling>))]
    public VideoScaling VideoScaling { get; set; } = VideoScaling.Fit;
    public int TextSize { get; set; }
    public bool UseCustomColors { get; set; }
    public string BackgroundColor { get; set; } = string.Empty;
    public string TextColor { get; set; } = string.Empty;
    public string AccentColor { get; set; } = string.Empty;

    internal AppearanceSettings Copy() => (AppearanceSettings)MemberwiseClone();
    internal void Apply(AppearanceSettings source)
    {
        Theme = source.Theme;
        StartMaximized = source.StartMaximized;
        ShowTrackInTitle = source.ShowTrackInTitle;
        ShowToolbar = source.ShowToolbar;
        ShowStatusBar = source.ShowStatusBar;
        VideoLayout = source.VideoLayout;
        VideoScaling = source.VideoScaling;
        TextSize = source.TextSize;
        UseCustomColors = source.UseCustomColors;
        BackgroundColor = source.BackgroundColor;
        TextColor = source.TextColor;
        AccentColor = source.AccentColor;
    }
}
