using NAudio.Midi;

namespace LunaPlayer.Playback.Midi;

internal readonly record struct TimedEvent(double Seconds, MidiEvent Event);

internal sealed record Timeline(IReadOnlyList<TimedEvent> Events, double Duration)
{
    internal static Timeline Read(string path)
    {
        var file = new MidiFile(path, strictChecking: false);
        if (file.FileFormat == 2 || file.DeltaTicksPerQuarterNote <= 0 || file.DeltaTicksPerQuarterNote >= 0x8000)
            throw new InvalidDataException("MIDI format 2 and SMPTE timing are not supported.");
        var events = new List<TimedEvent>();
        long previous = 0;
        double seconds = 0;
        var tempo = 500000;
        // OrderBy is stable: track order and simultaneous controller/note order are preserved.
        foreach (var item in file.Events.SelectMany(track => track).OrderBy(item => item.AbsoluteTime))
        {
            seconds += (item.AbsoluteTime - previous) * (double)tempo / file.DeltaTicksPerQuarterNote / 1000000;
            previous = item.AbsoluteTime;
            if (item is TempoEvent change)
            {
                if (change.MicrosecondsPerQuarterNote <= 0)
                    throw new InvalidDataException("The MIDI file contains an invalid tempo.");
                tempo = change.MicrosecondsPerQuarterNote;
            }
            else if ((int)item.CommandCode is >= 0x80 and <= 0xE0)
                events.Add(new(seconds, item));
        }
        return new(events, seconds);
    }
}
