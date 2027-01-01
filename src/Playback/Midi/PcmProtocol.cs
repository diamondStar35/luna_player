using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace MpvNet;

public interface IMpvPcmSource : IDisposable
{
    int SampleRate { get; }
    int Channels { get; }
    long FrameCount { get; }
    /// <summary>Fills interleaved float samples and returns the number of complete sample frames.</summary>
    int Read(Span<float> samples);
    /// <summary>Moves to an absolute sample frame, returning the position or a negative error.</summary>
    long Seek(long frame);
    void Cancel();
}

public sealed partial class MPV
{
    private readonly Dictionary<string, Native.StreamOpenCallback> pcmProtocols = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<nint, PcmState> pcmSources = new();

    public unsafe void RegisterPcmProtocol(string protocol, Func<string, IMpvPcmSource> open)
    {
        lock (handlerLock)
        {
            if (pcmProtocols.ContainsKey(protocol)) return;
            if (PcmNative.mpv_pcm_cb_api_version() != 1)
                throw new NotSupportedException("The installed MPV library does not support PCM callbacks version 1.");
            Native.StreamOpenCallback callback = (_, uri, pointer) =>
            {
                PcmState? state = null;
                try
                {
                    var source = open(Native.Utf8(uri) ?? string.Empty);
                    state = new PcmState(this, source);
                    pcmSources[state.Cookie] = state;
                    var info = (PcmInfo*)pointer;
                    info->Cookie = state.Cookie;
                    info->SampleRate = source.SampleRate;
                    info->Channels = source.Channels;
                    info->Format = 2; // MPV_PCM_FORMAT_FLOAT32LE
                    info->Frames = source.FrameCount;
                    info->Read = Marshal.GetFunctionPointerForDelegate(state.Read);
                    info->Seek = Marshal.GetFunctionPointerForDelegate(state.Seek);
                    info->Close = Marshal.GetFunctionPointerForDelegate(state.Close);
                    info->Cancel = Marshal.GetFunctionPointerForDelegate(state.Cancel);
                    return 0;
                }
                catch { state?.Dispose(); return MpvError.LoadingFailed; }
            };
            MpvError.Throw(PcmNative.mpv_pcm_cb_add_ro(handle, Native.Z(protocol), nint.Zero, callback));
            pcmProtocols[protocol] = callback;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct PcmInfo
    {
        public ulong StructSize;
        public nint Cookie;
        public int SampleRate, Channels, Format;
        public long Frames;
        public nint Read, Seek, Close, Cancel;
        public fixed ulong Reserved[8];
    }

    private static class PcmNative
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate long ReadCallback(nint cookie, nint buffer, long frames);
        [DllImport("mpv", CallingConvention = CallingConvention.Cdecl)]
        internal static extern uint mpv_pcm_cb_api_version();
        [DllImport("mpv", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int mpv_pcm_cb_add_ro(nint handle, byte[] protocol, nint data, Native.StreamOpenCallback open);
    }

    private sealed class PcmState : IDisposable
    {
        private readonly MPV owner;
        private readonly IMpvPcmSource source;
        private readonly GCHandle root;
        private int closed;
        internal nint Cookie => GCHandle.ToIntPtr(root);
        internal readonly PcmNative.ReadCallback Read;
        internal readonly Native.StreamSeekCallback Seek;
        internal readonly Native.StreamCloseCallback Close;
        internal readonly Native.StreamCancelCallback Cancel;

        internal PcmState(MPV owner, IMpvPcmSource source)
        {
            this.owner = owner;
            this.source = source;
            root = GCHandle.Alloc(this);
            Read = ReadSamples;
            Seek = (_, frame) => { try { return source.Seek(frame); } catch { return -1; } };
            Close = _ => Dispose();
            Cancel = _ => { try { source.Cancel(); } catch { } };
        }

        private unsafe long ReadSamples(nint _, nint buffer, long frames)
        {
            try
            {
                var count = checked((int)Math.Min(frames, int.MaxValue / source.Channels));
                return source.Read(new Span<float>((void*)buffer, count * source.Channels));
            }
            catch { return -1; }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref closed, 1) != 0) return;
            owner.pcmSources.TryRemove(Cookie, out _);
            try { source.Dispose(); }
            finally { root.Free(); }
        }
    }
}
