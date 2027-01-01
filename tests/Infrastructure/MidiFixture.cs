using System.Text;

namespace LunaPlayer.Tests.Infrastructure;

internal static class MidiFixture
{
    // A generated single-cycle tone bank; no external soundfont or music fixtures.
    internal static string Font(Workspace work)
    {
        static byte[] Data(Action<BinaryWriter> write)
        { using var stream = new MemoryStream(); using var writer = new BinaryWriter(stream); write(writer); return stream.ToArray(); }
        static void Name(BinaryWriter writer, string name) => writer.Write(Encoding.ASCII.GetBytes(name.PadRight(20, '\0')));
        static byte[] Chunk(string id, params byte[][] parts) => Data(writer =>
        {
            var bytes = parts.SelectMany(part => part).ToArray();
            writer.Write(Encoding.ASCII.GetBytes(id)); writer.Write(bytes.Length); writer.Write(bytes);
            if (bytes.Length % 2 != 0) writer.Write((byte)0);
        });
        static byte[] List(string type, params byte[][] parts) => Chunk("LIST", [Encoding.ASCII.GetBytes(type), .. parts]);
        static byte[] Bag(ushort generator) => Data(writer => { writer.Write(generator); writer.Write((ushort)0); });
        static byte[] Header(string name, ushort bag) => Data(writer =>
        { Name(writer, name); writer.Write((ushort)0); writer.Write((ushort)0); writer.Write(bag); writer.Write(new byte[12]); });
        static byte[] Instrument(string name, ushort bag) => Data(writer => { Name(writer, name); writer.Write(bag); });
        var info = List("INFO", Chunk("ifil", [2, 0, 4, 0]), Chunk("INAM", "Luna test\0"u8.ToArray()));
        var wave = Data(writer =>
        {
            for (var n = 0; n < 256; n++) writer.Write((short)(12000 * Math.Sin(2 * Math.PI * n / 256)));
            writer.Write(new byte[92]);
        });
        var generators = Data(writer =>
        {
            foreach (var (op, value) in new (ushort, short)[] { (38, -1200), (54, 1), (58, 69), (53, 0) })
            { writer.Write(op); writer.Write(value); }
        });
        var sample = Data(writer =>
        {
            Name(writer, "Tone"); writer.Write(0u); writer.Write(256u); writer.Write(0u); writer.Write(256u);
            writer.Write(48000u); writer.Write((byte)69); writer.Write((sbyte)0); writer.Write((ushort)0); writer.Write((ushort)1);
        });
        var presets = List("pdta", Chunk("phdr", Header("Tone", 0), Header("EOP", 1)),
            Chunk("pbag", Bag(0), Bag(1)), Chunk("pmod", new byte[10]), Chunk("pgen", [41, 0, 0, 0]),
            Chunk("inst", Instrument("Tone", 0), Instrument("EOI", 1)), Chunk("ibag", Bag(0), Bag(4)),
            Chunk("imod", new byte[10]), Chunk("igen", generators), Chunk("shdr", sample, new byte[46]));
        var path = Path.Combine(work.Root, "generated.sf2");
        System.IO.File.WriteAllBytes(path, Chunk("RIFF", "sfbk"u8.ToArray(), info, List("sdta", Chunk("smpl", wave)), presets));
        return path;
    }

    internal static string File(Workspace work, bool initialTempo = true, string name = "exercise.mid")
    {
        using var track = new MemoryStream();
        void Event(int ticks, params byte[] bytes)
        {
            Span<byte> delta = stackalloc byte[4]; var index = 3; delta[index] = (byte)(ticks & 127);
            while ((ticks >>= 7) > 0) delta[--index] = (byte)((ticks & 127) | 128);
            track.Write(delta[index..]); track.Write(bytes);
        }
        if (initialTempo) Event(0, 255, 81, 3, 7, 161, 32);
        Event(0, 192, 0); Event(0, 176, 64, 127); Event(0, 144, 69, 100);
        Event(240, 176, 7, 65); Event(240, 128, 69, 0);
        Event(0, 255, 81, 3, 3, 208, 144); // 240 BPM after the first half-second
        Event(480, 176, 64, 0); Event(480, 255, 47, 0);
        var path = Path.Combine(work.Root, name);
        using var output = new BinaryWriter(System.IO.File.Create(path));
        output.Write("MThd"u8); output.Write(new byte[] { 0, 0, 0, 6, 0, 0, 0, 1, 1, 224 });
        output.Write("MTrk"u8);
        Span<byte> length = stackalloc byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(length, (int)track.Length);
        output.Write(length); output.Write(track.ToArray());
        return path;
    }

    internal static string LongFile(Workspace work, string name = "long.mid")
    {
        var events = new NAudio.Midi.MidiEventCollection(0, 480);
        events.AddTrack();
        // A long held, pedalled tone, followed by a muted section. Seeking
        // into it must chase state rather than render thirty minutes of PCM.
        events.AddEvent(new NAudio.Midi.ControlChangeEvent(0, 1, NAudio.Midi.MidiController.Sustain, 127), 0);
        events.AddEvent(new NAudio.Midi.NoteOnEvent(0, 1, 69, 100, 0), 0);
        events.AddEvent(new NAudio.Midi.NoteEvent(480, 1, NAudio.Midi.MidiCommandCode.NoteOff, 69, 0), 0);
        events.AddEvent(new NAudio.Midi.ControlChangeEvent(1500 * 960, 1, NAudio.Midi.MidiController.MainVolume, 0), 0);
        events.AddEvent(new NAudio.Midi.MetaEvent(NAudio.Midi.MetaEventType.EndTrack, 0, 1800 * 960), 0);
        var path = Path.Combine(work.Root, name);
        NAudio.Midi.MidiFile.Export(path, events);
        return path;
    }

    internal static string DenseFile(Workspace work)
    {
        var events = new NAudio.Midi.MidiEventCollection(1, 480);
        events.AddTrack();
        events.AddEvent(new NAudio.Midi.TempoEvent(500000, 0), 0);
        events.AddEvent(new NAudio.Midi.MetaEvent(NAudio.Midi.MetaEventType.EndTrack, 0, 120000), 0);
        events.AddTrack();
        for (var index = 0; index < 20000; index++)
        {
            events.AddEvent(new NAudio.Midi.NoteOnEvent(index * 6, 1, 69, 80, 0), 1);
            events.AddEvent(new NAudio.Midi.NoteEvent(index * 6 + 3, 1, NAudio.Midi.MidiCommandCode.NoteOff, 69, 0), 1);
        }
        events.AddEvent(new NAudio.Midi.MetaEvent(NAudio.Midi.MetaEventType.EndTrack, 0, 120000), 1);
        var path = Path.Combine(work.Root, "dense.mid");
        NAudio.Midi.MidiFile.Export(path, events);
        return path;
    }
}
