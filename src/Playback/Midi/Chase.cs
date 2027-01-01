using NAudio.Midi;
using NAudio.Sampler;

namespace LunaPlayer.Playback.Midi;

/// <summary>Restores musical state without synthesizing the audio before a seek.</summary>
internal static class Chase
{
    private sealed record Note(NoteEvent On, int Bank, int Lsb, int Program, bool Released = false);

    internal static void Reset(SoundFontSampler sampler, Span<float> scratch)
    {
        for (var channel = 1; channel <= 16; channel++)
        {
            Control(sampler, channel, 64, 0);
            Control(sampler, channel, 123, 0);
            Control(sampler, channel, 121, 0);
            Patch(sampler, channel, 0, 0, 0);
            Control(sampler, channel, 101, 0);
            Control(sampler, channel, 100, 0);
            Control(sampler, channel, 6, 2);
            Control(sampler, channel, 38, 0);
            Control(sampler, channel, 101, 127);
            Control(sampler, channel, 100, 127);
        }
        sampler.AllSoundOff();
        // AllSoundOff uses a short anti-click fade. Finish it before reusing
        // this sampler, then clear effects so another song cannot leak through.
        sampler.Read(scratch);
        sampler.Reverb.Reset();
        sampler.Chorus.Reset();
    }

    internal static void Restore(SoundFontSampler sampler, (long Frame, MidiEvent Event)[] events,
        long frame, Func<bool> cancelled)
    {
        var notes = new Dictionary<(int Channel, int Key), Note>();
        var banks = new int[17];
        var lsbs = new int[17];
        var programs = new int[17];
        var sustain = new bool[17];
        var index = 0;
        foreach (var entry in events)
        {
            if (entry.Frame >= frame) break;
            if ((index++ & 255) == 0 && cancelled()) throw new OperationCanceledException();
            var item = entry.Event;
            var channel = item.Channel;
            if (item is NoteEvent note && note.CommandCode is MidiCommandCode.NoteOn or MidiCommandCode.NoteOff)
            {
                var key = (channel, note.NoteNumber);
                if (note.CommandCode == MidiCommandCode.NoteOn && note.Velocity > 0)
                    notes[key] = new(note, banks[channel], lsbs[channel], programs[channel]);
                else if (notes.TryGetValue(key, out var held))
                {
                    if (sustain[channel]) notes[key] = held with { Released = true };
                    else notes.Remove(key);
                }
                continue;
            }
            // Replaying control messages (including RPN/NRPN data in their
            // original order) is cheap and preserves the sampler's own rules.
            sampler.ProcessMidiEvent(item);
            if (item is PatchChangeEvent patch) programs[channel] = patch.Patch;
            if (item is not ControlChangeEvent cc) continue;
            switch ((int)cc.Controller)
            {
                case 0: banks[channel] = cc.ControllerValue; break;
                case 32: lsbs[channel] = cc.ControllerValue; break;
                case 64:
                case 121:
                    sustain[channel] = (int)cc.Controller == 64 && cc.ControllerValue >= 64;
                    if (!sustain[channel])
                        foreach (var key in notes.Where(pair => pair.Key.Channel == channel && pair.Value.Released).Select(pair => pair.Key).ToArray())
                            notes.Remove(key);
                    break;
                case 120:
                    // NAudio's All Sound Off silences the entire instrument.
                    notes.Clear();
                    break;
                case 123:
                    foreach (var key in notes.Keys.Where(key => key.Channel == channel).ToArray())
                    {
                        if (sustain[channel]) notes[key] = notes[key] with { Released = true };
                        else notes.Remove(key);
                    }
                    break;
            }
        }
        foreach (var (key, note) in notes)
        {
            // A held note can belong to a patch selected before the channel's
            // current patch. Start it on its original instrument.
            Patch(sampler, key.Channel, note.Bank, note.Lsb, note.Program);
            sampler.ProcessMidiEvent(new NoteOnEvent(0, key.Channel, key.Key, note.On.Velocity, 0));
            if (note.Released)
                sampler.ProcessMidiEvent(new NoteEvent(0, key.Channel, MidiCommandCode.NoteOff, key.Key, 0));
        }
        for (var channel = 1; channel <= 16; channel++)
            Patch(sampler, channel, banks[channel], lsbs[channel], programs[channel]);
    }

    private static void Control(SoundFontSampler sampler, int channel, int cc, int value)
        => sampler.ProcessMidiEvent(new ControlChangeEvent(0, channel, (MidiController)cc, value));

    private static void Patch(SoundFontSampler sampler, int channel, int bank, int lsb, int program)
    {
        Control(sampler, channel, 0, bank);
        Control(sampler, channel, 32, lsb);
        sampler.ProcessMidiEvent(new PatchChangeEvent(0, channel, program));
    }
}
