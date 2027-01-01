namespace LunaPlayer.Configuration.Models;

internal sealed class SubtitleSettings
{
    public bool Interrupt { get; set; }
    public string Font { get; set; } = "sans-serif";
    public double FontSize { get; set; } = 38;
    public bool Bold { get; set; }
    public string TextColor { get; set; } = "#FFFFFF";
    public bool ShowBackground { get; set; }
    public string BackgroundColor { get; set; } = "#000000";
    public string OutlineColor { get; set; } = "#000000";
    public double OutlineSize { get; set; } = 1.65;
    public double ShadowOffset { get; set; }
    public int Position { get; set; } = 100;

    internal SubtitleSettings Copy() => (SubtitleSettings)MemberwiseClone();
    internal void Apply(SubtitleSettings source)
    {
        Interrupt = source.Interrupt;
        Font = source.Font;
        FontSize = source.FontSize;
        Bold = source.Bold;
        TextColor = source.TextColor;
        ShowBackground = source.ShowBackground;
        BackgroundColor = source.BackgroundColor;
        OutlineColor = source.OutlineColor;
        OutlineSize = source.OutlineSize;
        ShadowOffset = source.ShadowOffset;
        Position = source.Position;
    }
}
