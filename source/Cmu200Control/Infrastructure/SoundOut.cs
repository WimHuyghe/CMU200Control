// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;
using Cmu200.Core.Dsp;

namespace Cmu200.App.Infrastructure;

/// <summary>
/// Plays samples on the loudspeaker of the PC with the functions of Windows itself. Short blocks go one after the other to the sound device; a sound can be repeated without a gap and exchanged while it plays.
/// </summary>
public sealed class SoundOut : IDisposable
{
    [StructLayout(LayoutKind.Sequential, Pack = 2)] private struct Format { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Block, Bits, Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct Header { public IntPtr Data; public uint Length, Recorded; public IntPtr User; public uint Flags, Loops; public IntPtr Next, Reserved; }
    [DllImport("winmm.dll")] private static extern int waveOutOpen(out IntPtr h, uint device, ref Format f, IntPtr callback, IntPtr instance, uint flags); [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(IntPtr h, IntPtr header, int size); [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(IntPtr h, IntPtr header, int size); [DllImport("winmm.dll")] private static extern int waveOutWrite(IntPtr h, IntPtr header, int size); [DllImport("winmm.dll")] private static extern int waveOutReset(IntPtr h); [DllImport("winmm.dll")] private static extern int waveOutClose(IntPtr h);
    private const int Blocks = 4, Size = SoundMaker.Rate / 20; private const uint Done = 1, Mapper = 0xFFFFFFFF, Event = 0x50000; private readonly object _lock = new(); private short[] _now, _next; private bool _repeat; private int _at; private volatile bool _stop; private readonly Thread _thread; private readonly double[] _tail = new double[Size / 8];
    /// <summary>Louder or weaker, 0 to 1.</summary>
    public double Volume { get; set; } = .5; /// <summary>The sound came to its end, or the device was lost. Comes from another thread.</summary>
    public event Action? Ended;
    /// <summary>For tests on a computer without a sound device: nothing goes out, the time goes on.</summary>
    public static bool Silent { get; set; }
    public SoundOut(short[] first, bool repeat, double volume)
    {
        (_now, _next, _repeat, Volume) = (first, first, repeat, volume); if (Silent) { _thread = new(Quiet) { IsBackground = true }; _thread.Start(); return; }
        var f = new Format { Tag = 1, Channels = 1, Rate = SoundMaker.Rate, Bytes = 2 * SoundMaker.Rate, Block = 2, Bits = 16 }; var free = new AutoResetEvent(false); int e = waveOutOpen(out var h, Mapper, ref f, free.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, Event); if (e != 0) { free.Dispose(); throw new InvalidOperationException(e == 2 ? "Windows has no sound device for the loudspeaker." : $"The sound device does not start (error {e})."); }
        _thread = new(() => Work(h, free)) { IsBackground = true, Name = "Sound" }; _thread.Start();
    }
    /// <summary>Another sound: it comes in the place of the one that plays, with a short transition.</summary>
    public void Change(short[] s, bool repeat) { lock (_lock) (_next, _repeat) = (s, repeat); }
    private void Quiet() { while (!_stop) { Thread.Sleep(50); if (Fill(new short[Size]) == 0) break; } if (!_stop) Ended?.Invoke(); }
    /// <summary>The next block; 0 = there is nothing more.</summary>
    private int Fill(short[] b)
    {
        short[] now; bool repeat, change; lock (_lock) { change = !ReferenceEquals(_now, _next); now = _next; repeat = _repeat; _now = now; } if (now.Length == 0) return 0; if (change) { if (_at >= now.Length) _at = 0; } int n = 0; double v = Volume * Volume; for (; n < b.Length; n++) { if (_at >= now.Length) { if (!repeat) break; _at = 0; } double y = now[_at++] * v; b[n] = (short)y; }
        // after a change the old sound goes over into the new one
        if (change) for (int i = 0; i < Math.Min(_tail.Length, n); i++) { double u = (double)i / _tail.Length; b[i] = (short)(b[i] * u + _tail[i] * (1 - u)); } if (n == b.Length && now.Length > 0) for (int i = 0; i < _tail.Length; i++) _tail[i] = now[(_at + i) % now.Length] * v; for (int i = n; i < b.Length; i++) b[i] = 0; return n;
    }
    private void Work(IntPtr h, AutoResetEvent free)
    {
        int size = Marshal.SizeOf<Header>(); var head = new IntPtr[Blocks]; var data = new IntPtr[Blocks]; for (int i = 0; i < Blocks; i++) { data[i] = Marshal.AllocHGlobal(2 * Size); head[i] = Marshal.AllocHGlobal(size); Marshal.StructureToPtr(new Header { Data = data[i], Length = 2 * Size, Flags = 0 }, head[i], false); waveOutPrepareHeader(h, head[i], size); var x = Marshal.PtrToStructure<Header>(head[i]); x.Flags |= Done; Marshal.StructureToPtr(x, head[i], false); }
        var b = new short[Size]; bool more = true; try
        {
            while (!_stop) { bool all = true; for (int i = 0; i < Blocks; i++) { var x = Marshal.PtrToStructure<Header>(head[i]); if ((x.Flags & Done) == 0) { all = false; continue; } if (!more) continue; if (Fill(b) == 0) { more = false; continue; } all = false; Marshal.Copy(b, 0, data[i], Size); x.Flags &= ~Done; Marshal.StructureToPtr(x, head[i], false); if (waveOutWrite(h, head[i], size) != 0) { more = false; break; } } if (!more && all) break; free.WaitOne(100); }
        }
        finally { waveOutReset(h); for (int i = 0; i < Blocks; i++) { waveOutUnprepareHeader(h, head[i], size); } waveOutClose(h); for (int i = 0; i < Blocks; i++) { Marshal.FreeHGlobal(head[i]); Marshal.FreeHGlobal(data[i]); } free.Dispose(); } if (!_stop) Ended?.Invoke();
    }
    public void Dispose() { _stop = true; if (Thread.CurrentThread != _thread) _thread.Join(1000); }
}
