namespace LunaPlayer.Configuration.Models;

internal sealed class MidiSettings
{
    // Empty selects the automatically downloaded GeneralUser GS bank.
    public string SoundFont { get; set; } = string.Empty;
    internal MidiSettings Copy() => (MidiSettings)MemberwiseClone();
    internal void Apply(MidiSettings source) => SoundFont = source.SoundFont;
}
