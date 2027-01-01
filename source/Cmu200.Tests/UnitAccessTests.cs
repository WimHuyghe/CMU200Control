// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

/// <summary>Trigger, clock, hard disk and serial interface. The times of the simulated trigger are shared, so these tests run one after another.</summary>
[Collection(TimeTests.Name)] public class UnitAccessTests
{
    private static (SimCmu Sim, Meters M) Open() { var sim = new SimCmu { RealTime = false }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    private static MeasureSetup Setup() { var s = new MeasureSetup(); s.Generator.On = true; s.Generator.Frequency = 1e9; s.Generator.Level = -20; s.Sweep.Set(999e6, 1001e6); (s.Response.Start, s.Response.Stop, s.Response.Points) = (1e9, 1.01e9, 5); s.Signal.Samples = 1024; foreach (var t in new[] { s.Sweep.Trigger, s.Power.Trigger, s.Signal.Trigger, s.Response.Trigger }) t.Source = TriggerKind.External; return s; }
    private static ResponseData Sweep(Meters m, MeasureSetup s, CancellationToken stop = default) { double[] x = s.Response.Grid(); var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = s.Response.Level }; m.Response(s, d, stop, () => { }); return d; }
    /// <summary>Every kind of measurement; the settings are the ones of <see cref="Setup"/>.</summary>
    private static readonly (string Name, Action<Meters, MeasureSetup, CancellationToken> Do)[] All = [("spectrum", (m, s, t) => m.Spectrum(s, t)), ("selective", (m, s, t) => { s.Power.Mode = PowerMode.Selective; m.Power(s, t); }), ("wideband", (m, s, t) => { s.Power.Mode = PowerMode.Wideband; m.Power(s, t); }), ("with frequency", (m, s, t) => { s.Power.Mode = PowerMode.Tracking; m.Power(s, t); }), ("against time", (m, s, t) => m.Burst(s, t)), ("response", (m, s, t) => Sweep(m, s, t))];

    [Fact] public void Every_measurement_waits_for_the_trigger()
    {
        var (sim, m) = Open(); m.Generate(Setup()); (double e, double g, double p) = (SimCmu.External, SimCmu.GivesUp, Cmu.TriggerPatience); try
        {
            // the trigger comes after 0.15 s
            SimCmu.External = .15; foreach (var (name, go) in All) { var w = System.Diagnostics.Stopwatch.StartNew(); go(m, Setup(), default); Assert.True(w.ElapsedMilliseconds >= 130, $"{name} did not wait: {w.ElapsedMilliseconds} ms"); }
            // no trigger: the unit gives up and measures, but the program keeps waiting until it is stopped, and tells it
            (SimCmu.External, SimCmu.GivesUp, Cmu.TriggerPatience) = (double.PositiveInfinity, .2, .15); foreach (var (name, go) in All) { string said = ""; m.Waits = t => said = t; using var stop = new CancellationTokenSource(700); var w = System.Diagnostics.Stopwatch.StartNew(); Assert.ThrowsAny<OperationCanceledException>(() => go(m, Setup(), stop.Token)); Assert.InRange(w.ElapsedMilliseconds, 600, 3000); Assert.Contains("trigger", said); }
            { string said = ""; m.Waits = t => said = t; using var stop = new CancellationTokenSource(300); Assert.ThrowsAny<OperationCanceledException>(() => m.Signal(Setup(), stop.Token)); Assert.Contains("trigger", said); }
            // a trigger that comes after the unit has given up one time
            SimCmu.External = .5; SimCmu.GivesUp = .2; var late = Task.Run(async () => { await Task.Delay(400); SimCmu.External = .05; }); var c = System.Diagnostics.Stopwatch.StartNew(); m.Burst(Setup()); Assert.True(c.ElapsedMilliseconds > 390); late.Wait();
            // afterwards everything runs free again
            SimCmu.External = double.PositiveInfinity; var s = Setup(); foreach (var t in new[] { s.Sweep.Trigger, s.Power.Trigger, s.Signal.Trigger, s.Response.Trigger }) t.Source = TriggerKind.Free; foreach (var (_, go) in All) go(m, s, default); Assert.Equal(1024, m.Signal(s).Record.Length); Assert.Null(m.Unit.Error());
        }
        finally { (SimCmu.External, SimCmu.GivesUp, Cmu.TriggerPatience) = (e, g, p); }
    }
    [Theory] [InlineData(PowerMode.Tracking)] [InlineData(PowerMode.Selective)] public void Averages_wait_for_a_trigger_each(PowerMode mode) { var (_, m) = Open(); double e = SimCmu.External; try { SimCmu.External = .1; var s = Setup(); m.Generate(s); (s.Power.Mode, s.Power.Averages, s.Power.Frequency) = (mode, 4, 1e9); var w = System.Diagnostics.Stopwatch.StartNew(); var r = m.Power(s); Assert.InRange(w.ElapsedMilliseconds, 380, 1500); Assert.InRange(r.Dbm, -26, -22); } finally { SimCmu.External = e; } }
    [Fact] public void Copies_have_their_own_trigger() { var s = Setup(); var a = s.Sweep.Copy(); a.Trigger.Source = TriggerKind.Free; var b = s.Response.Copy(); b.Trigger.Pin = 6; Assert.True(s.Sweep.Trigger.On); Assert.Equal(8, s.Response.Trigger.Pin); }

    [Fact] public void Clock_gets_the_time_of_the_computer() { var (sim, m) = Open(); Assert.InRange((m.Unit.Now() - DateTime.Now).TotalMinutes, 13.9, 14.1); var (u, off) = m.Unit.SetClock(); Assert.InRange(off, -2, 2); Assert.InRange((u - DateTime.Now).TotalSeconds, -3, 3); }
    [Fact] public void Files_go_there_and_back()
    {
        var (sim, m) = Open(); var u = m.Unit; string was = u.Folder(); var data = Enumerable.Range(0, 3000).Select(i => (byte)(i * 31)).ToArray(); u.InFolder(@"\USERDATA", c => { c.MakeFolder("TEST"); return true; }); u.InFolder(@"\USERDATA\TEST", c => { c.WriteFile("A.BIN", data); return true; }); Assert.Equal(data, u.InFolder(@"\USERDATA\TEST", c => c.ReadFile("A.BIN"))); var f = u.InFolder(@"\USERDATA\TEST", c => c.List().Select(q => c.Describe(q.Name)).Single()); Assert.Equal(("A.BIN", 3000L), (f.Name, f.Size)); Assert.Equal(was, u.Folder());
        Assert.Throws<CmuException>(() => u.InFolder(@"\USERDATA\TEST", c => c.ReadFile("B.BIN"))); Assert.Equal(was, u.Folder()); Assert.Throws<CmuException>(() => u.InFolder(@"\NOTHERE", c => c.List())); Assert.Throws<CmuException>(() => u.InFolder(@"\USERDATA", c => { c.DeleteFolder("TEST"); return 0; })); u.InFolder(@"\USERDATA\TEST", c => { c.DeleteFile("A.BIN"); return 0; }); u.InFolder(@"\USERDATA", c => { c.DeleteFolder("TEST"); return 0; }); Assert.DoesNotContain(u.InFolder(@"\USERDATA", c => c.List()), q => q.Name == "TEST"); Assert.Null(u.Error());
    }
    [Theory, InlineData("Long name of a file.firmware", "LONGNAME.FIR"), InlineData("print.wmf", "PRINT.WMF"), InlineData("é.b", "FILE.B"), InlineData("NOEXT", "NOEXT")] public void Names_for_the_disk(string name, string expected) { Assert.Equal(expected, Cmu.ShortName(name)); Assert.True(Cmu.GoodName(expected)); }
    [Fact] public void Serial_line_carries_commands_and_files()
    {
        var sim = new SimCmu { RealTime = false }; var with = new GpibConnection { Backend = GpibBackend.Serial, ComPort = "COM1" }; var c = new Cmu(with, new SerialAdapter(with, b => new SimLine(sim, b))); c.Connect(); Assert.Equal((115200, 19200, true), (sim.Baud, with.Baud, with.Raised)); var m = new Meters(c); m.ReadRanges(); var s = Setup(); s.Sweep.Trigger.Source = TriggerKind.Free; m.Generate(s); var d = m.Spectrum(s); Assert.InRange(SpectrumAnalysis.Peaks(d.X, d.Y, 10)[0].Y, -26, -22); var data = Enumerable.Range(0, 600).Select(i => (byte)i).ToArray(); c.WriteFile("T.BIN", data); Assert.Equal(data, c.ReadFile("T.BIN")); c.Local(); c.Dispose(); Assert.Equal((19200, 19200, false), (sim.Baud, with.Baud, with.Raised));
    }
    [Theory, InlineData(9600, false, 19200), InlineData(38400, false, 38400), InlineData(115200, false, 19200), InlineData(115200, true, 19200)] public void Serial_line_finds_the_speed(int unit, bool raised, int known)
    {
        // raised: an earlier connection broke off and left the unit at the high speed, so its own one is the one from before
        var sim = new SimCmu { RealTime = false, Baud = unit }; var with = new GpibConnection { Backend = GpibBackend.Serial, ComPort = "COM1", Baud = known, Raised = raised }; var c = new Cmu(with, new SerialAdapter(with, b => new SimLine(sim, b))); c.Connect(); Assert.Equal(115200, sim.Baud); c.Local(); c.Dispose(); Assert.Equal(raised ? known : unit, sim.Baud); Assert.False(with.Raised);
    }
    /// <summary>In local the unit switches its outputs off, so it only goes there when they are off already.</summary>
    [Theory, InlineData("INIT:RFG:TX", "FETC:RFG:TX:STAT?"), InlineData("INIT:RFG:AUXT", "FETC:RFG:AUXT:STAT?")] public void Outputs_stay_on_after_the_connection(string on, string state)
    {
        var sim = new SimCmu { RealTime = false, Baud = 19200 }; Cmu Open() { var with = new GpibConnection { Backend = GpibBackend.Serial, ComPort = "COM1", Baud = 19200 }; var c = new Cmu(with, new SerialAdapter(with, b => new SimLine(sim, b))); c.Connect(); return c; }
        var c = Open(); Assert.False(c.OutputsOn); c.W(on); Assert.True(c.OutputsOn); c.Leave(); c.Dispose(); Assert.Equal(19200, sim.Baud);
        c = Open(); Assert.StartsWith("RUN", c.Q(state)); c.Local(); c.Dispose(); c = Open(); Assert.StartsWith("OFF", c.Q(state)); c.Leave(); c.Dispose(); Assert.Equal(19200, sim.Baud);
    }
    [Fact] public void A_level_above_the_limit_of_the_test_is_not_sent()
    {
        var with = new GpibConnection { Backend = GpibBackend.Serial, ComPort = "COM1", Baud = 19200 }; var sim = new SimCmu { RealTime = false, Baud = 19200 }; var c = new Cmu(with, new SerialAdapter(with, b => new SimLine(sim, b))); c.Connect(); double Now() => double.Parse(c.Q("SOUR:RFG:TX:LEV?"), System.Globalization.CultureInfo.InvariantCulture); c.W("OUTP RF3"); c.W("SOUR:RFG:TX:LEV 5"); Assert.Equal(5, Now());
        c.HighestOutput = 0; c.W("SOUR:RFG:TX:LEV -3"); foreach (string s in new[] { "SOUR:RFG:TX:LEV 0.1", "SOUR:RFG:TX:LEV 1.0E+001", "SOUR:RFG:AUXT:OLEV 5", "SOUR:RFG:GLIS:PLEV3 1" }) Assert.Throws<CmuException>(() => c.W(s)); Assert.Equal(-3, Now());
        c.W("CORR:LOSS:OUTP3:TX 2"); Assert.Throws<CmuException>(() => c.W("SOUR:RFG:TX:LEV -1")); c.W("SOUR:RFG:TX:LEV -2"); Assert.Equal(-2, Now()); c.Dispose();
    }
    [Fact] public void Serial_line_without_answer_tells_what_to_check()
    {
        var sim = new SimCmu { RealTime = false, Broken = true }; var with = new GpibConnection { Backend = GpibBackend.Serial, ComPort = "COM1" }; var e = Assert.Throws<GpibException>(() => new Cmu(with, new SerialAdapter(with, b => new SimLine(sim, b))).Connect()); Assert.Contains("null-modem", e.Message);
    }
}

public class PersistenceTests
{
    private static readonly double[] X = [.. Enumerable.Range(0, 200).Select(i => 1e8 + 1e5 * i)];
    private static double[] Noise(Random r, double level) => [.. X.Select(_ => level + 10 * Math.Log10(-Math.Log(1 - r.NextDouble()) / 1 + 1e-4))];
    [Fact] public void Steady_line_and_rare_level()
    {
        var s = new TraceStatistics(); var p = new Persistence(); for (int i = 0; i < 50; i++) { s.Add(X, [.. X.Select((_, k) => i == 20 && k is > 90 and < 110 ? -40.0 : -80)]); p.Follow(s); } var m = p.Map()!; Assert.Equal(50, p.Traces); double steady = m.At(X[30], -80), rare = m.At(X[100], -40), none = m.At(X[30], -40); Assert.InRange(steady, .9, 1); Assert.InRange(rare, .02, .8); Assert.Equal(0, none, .01); var (lo, hi) = m.Levels(X[0], X[^1])!.Value; Assert.InRange(lo, -83, -80); Assert.InRange(hi, -41, -37); (lo, hi) = m.Levels(X[0], X[50])!.Value; Assert.InRange(hi, -80, -77);
    }
    [Fact] public void Old_spectra_leave_nothing_behind()
    {
        var r = new Random(3); var s = new TraceStatistics { Window = 10 }; var p = new Persistence(); for (int i = 0; i < 40; i++) { s.Add(X, Noise(r, i < 25 ? -30 : -80)); p.Follow(s); } var q = new Persistence(); q.Follow(s); Assert.Equal(10, p.Traces); var a = p.Map()!; var b = q.Map()!; for (double f = X[0]; f <= X[^1]; f += 3e5) for (double l = -110; l < -20; l += 1) Assert.Equal(b.At(f, l), a.At(f, l), .02); Assert.Equal(0, a.At(X[100], -32), .001);
    }
    [Fact] public void Noise_is_smooth()
    {
        // between neighboring dots of the picture of 50 noise spectra the color changes by a few percent, not from dark to light
        var r = new Random(5); var s = new TraceStatistics(); var p = new Persistence(); for (int i = 0; i < 50; i++) s.Add(X, Noise(r, -90)); p.Follow(s); var m = p.Map(.4)!; var steps = new List<double>(); for (double f = X[5]; f < X[^5]; f += m.Pitch) for (double l = -96; l < -84; l += m.Step) { double v = m.At(f, l), b = m.At(f + m.Pitch, l), u = m.At(f, l + m.Step); /* at the edge of the envelope the color ends at once */ if (v > 0 && b > 0) steps.Add(Math.Abs(v - b)); if (v > 0 && u > 0) steps.Add(Math.Abs(v - u)); } Assert.True(steps.Average() < .03, $"average step {steps.Average():0.000}"); Assert.True(steps.Order().ElementAt((int)(.99 * steps.Count)) < .15, $"99 % {steps.Order().ElementAt((int)(.99 * steps.Count)):0.000}");
    }
}
