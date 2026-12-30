// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using Cmu200.Core.Comm;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

/// <summary>The unit sweeps by itself, and the program fetches every sweep that is ready.</summary>
[Collection(TimeTests.Name)] public class SweepTests
{
    private static (SimCmu Sim, Meters M, List<string> Log) Open(bool real) { var sim = new SimCmu { RealTime = real, Dut = SimDut.Cable }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new Logged(new SimAdapter(sim), out var log)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m, log); }
    /// <summary>Writes down every command to the unit.</summary>
    private sealed class Logged : IGpibAdapter
    {
        private readonly IGpibAdapter _a; private readonly List<string> _log; public Logged(IGpibAdapter a, out List<string> log) { _a = a; log = _log = []; }
        public string Name => _a.Name; public bool IsSimulator => _a.IsSimulator; public bool Binary => _a.Binary; public bool Slow => _a.Slow; public void Open() => _a.Open(); public string InterfaceClear() => _a.InterfaceClear(); public IReadOnlyList<int> FindListeners() => _a.FindListeners(); public IGpibDevice OpenDevice(int address, int secondary = -1) => new Dev(_a.OpenDevice(address, secondary), _log); public void Dispose() => _a.Dispose();
        private sealed class Dev(IGpibDevice d, List<string> log) : IGpibDevice
        {
            public int Address => d.Address; public int Secondary => d.Secondary; public int TimeoutMs { get => d.TimeoutMs; set => d.TimeoutMs = value; } public void Write(string s) { log.Add(s.Trim()); d.Write(s); } public string Read() => d.Read(); public void WriteBytes(byte[] b) => d.WriteBytes(b); public byte[] ReadBytes() => d.ReadBytes(); public byte ReadStatusByte() => d.ReadStatusByte(); public void DeviceClear() => d.DeviceClear(); public void Trigger() => d.Trigger(); public void Remote() => d.Remote(); public void GoToLocal() => d.GoToLocal(); public void LocalLockout() => d.LocalLockout();
        }
    }
    private static MeasureSetup Setup() { var s = new MeasureSetup(); s.Input.AutoLevel = false; s.Input.Level = 0; s.Sweep.Set(999e6, 1001e6); return s; }

    [Fact] public void The_unit_goes_on_by_itself()
    {
        var (_, m, log) = Open(true); var s = Setup(); m.Spectrum(s, goOn: true); Assert.True(m.Unit.Sweeping); log.Clear(); var t = System.Diagnostics.Stopwatch.StartNew(); double[]? before = null; for (int i = 0; i < 12; i++) { var d = m.Spectrum(s, goOn: true); Assert.Equal(560, d.Y.Length); Assert.False(before != null && before.SequenceEqual(d.Y)); before = d.Y; }
        double each = t.Elapsed.TotalMilliseconds / 12; Assert.InRange(each, 60, 95 * TestPc.Slow); Assert.DoesNotContain("INIT:SPEC", log); Assert.DoesNotContain(log, q => q.StartsWith("READ")); Assert.Equal(12, log.Count(q => q == "FETC:ARR:SPEC:CURR?"));
    }
    [Fact] public void Another_setting_starts_new_sweeps()
    {
        var (_, m, log) = Open(false); var s = Setup(); m.Spectrum(s, goOn: true); log.Clear(); s.Input.Level = -10; m.Spectrum(s, goOn: true); int stop = log.IndexOf("ABOR:SPEC"), level = log.FindIndex(q => q.StartsWith("LEV:REF")), start = log.IndexOf("INIT:SPEC"); Assert.True(stop >= 0 && stop < level && level < start, string.Join(" | ", log));
        // the generator too: no sweep may have two settings
        log.Clear(); s.Generator.Frequency = 1000.5e6; m.Generate(s); Assert.False(m.Unit.Sweeping); Assert.Equal("ABOR:SPEC", log.First(q => !q.EndsWith('?'))); s.Sweep.Set(990e6, 1010e6); m.Spectrum(s, goOn: true); Assert.True(m.Unit.Sweeping);
        // and a measurement with its own commands
        log.Clear(); m.Spectrum(s); Assert.False(m.Unit.Sweeping); Assert.True(log.IndexOf("ABOR:SPEC") < log.IndexOf("READ:ARR:SPEC:CURR?")); m.Spectrum(s, goOn: true); m.Unit.Abort(); Assert.False(m.Unit.Sweeping);
    }
    [Fact] public void Several_sweeps_and_a_trigger_keep_their_own_commands()
    {
        var (_, m, _) = Open(false); var s = Setup(); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, 1e3); Assert.True(s.Sweep.Parts > 1); m.Spectrum(s, goOn: true); Assert.False(m.Unit.Sweeping);
    }
    [Theory, InlineData(500, true), InlineData(200, false)] public void A_stop_does_not_wait_for_a_long_sweep(double rbw, bool runs)
    {
        var (_, m, _) = Open(true); var s = Setup(); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, rbw); s.Sweep.Set(1e9 - 25e3, 1e9 + 25e3); Assert.Equal(runs, s.Sweep.Every < 1); using var stop = new CancellationTokenSource(150); var t = System.Diagnostics.Stopwatch.StartNew(); Assert.ThrowsAny<OperationCanceledException>(() => m.Spectrum(s, stop.Token, goOn: true)); Assert.True(t.ElapsedMilliseconds < 500 * TestPc.Slow); Assert.Equal(runs, m.Unit.Sweeping); m.Unit.EndSweeps(); Assert.False(m.Unit.Sweeping);
    }
    [Fact] public void The_same_levels_as_with_a_command_for_each()
    {
        var (_, m, _) = Open(false); var s = Setup(); m.Generate(s); double a = 0, b = 0; for (int i = 0; i < 20; i++) { a += SpectrumAnalysis.Floor(m.Spectrum(s).Y) / 20; b += SpectrumAnalysis.Floor(m.Spectrum(s, goOn: true).Y) / 20; } Assert.InRange(a - b, -.4, .4);
    }
    /// <summary>Bursts on a spectrum: the level stays up after the second one, but a signal that is switched off gets its lower level at once.</summary>
    [Fact] public void The_level_learns_that_there_are_bursts()
    {
        var a = new AutoLevel(); bool Take(double peak) { double level = a.Begin("x", 0, -77, 10); return a.Judge(peak, peak > level, -77, 10, 2, 5, 10000, true); } int Rounds(double peak) { int n = 1; while (Take(peak) && n < 6) n++; return n; }
        Rounds(-20); Assert.Equal(-15, a.Level); Assert.False(a.Bursts); Assert.True(Rounds(-90) <= 2); Assert.Equal(-77, a.Level); /* switched off: at once */ Assert.True(Rounds(-20) > 1); Assert.True(a.Bursts); double up = a.Level; for (int i = 0; i < 40; i++) Assert.Equal(1, Rounds(i % 6 == 5 ? -20 : -90)); Assert.Equal(up, a.Level);
    }
    [Fact] public void The_time_of_a_spectrum_is_the_one_of_the_unit() { Assert.Equal(.0705, Cmu.UsualTime(2e6, 2e4, 1), 4); Assert.InRange(Cmu.UsualTime(2e5, 2e3, 1), .16, .19); Assert.InRange(Cmu.UsualTime(5e4, 500, 1), .61, .65); /* measured on a real unit: 0.0705, 0.180 and 0.630 s */ Assert.True(Cmu.UsualTime(2.6e9, 1e6, 5) > 1); }
}
