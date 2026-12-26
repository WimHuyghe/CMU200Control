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
using Xunit.Abstractions;

namespace Cmu200.Tests;

/// <summary>Tests with a real unit and a cable from RF3 OUT to RF2: only when CMU200_ADDRESS holds its GPIB address. The settings of the unit are put back.</summary>
public class HardwareTests(ITestOutputHelper o)
{
    [Fact] public void All_functions()
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("CMU200_ADDRESS"), out int a)) return; var log = new List<string>(); void P(string s) { o.WriteLine(s); log.Add(s); }
        using var c = new Cmu(new GpibConnection { Address = a }); c.Connect(); var found = c.Snapshot(); var m = new Meters(c); var bad = new List<string>(); void Try(string n, Action x) { var w = System.Diagnostics.Stopwatch.StartNew(); try { x(); P($"  {n}: ok, {w.ElapsedMilliseconds} ms"); } catch (Exception e) { bad.Add($"{n}: {e.Message.Split('\n')[0]}"); P($"  {n}: FAILED {e.Message}"); c.Error(); c.Forget(); } }
        try
        {
            P(c.Info.Identity); m.ReadRanges(); foreach (var q in c.Info.Connectors) P($"{q.Name} {(q.IsInput ? "in" : "out")} {q.Lo} … {q.Hi} dBm"); var s = new MeasureSetup(); s.Generator.On = true; s.Generator.Level = -20; var t = System.Diagnostics.Stopwatch.StartNew();
            Try("generator", () => m.Generate(s));
            Try("spectrum", () => { s.Sweep.Set(995e6, 1005e6); var d = m.Spectrum(s); var p = SpectrumAnalysis.Peaks(d.X, d.Y, 10)[0]; P($"{p.X / 1e6:0.0000} MHz {p.Y:0.00} dBm, level {d.Level}, {d.State}, RBW {d.Rbw}"); Assert.InRange(p.X, 999.98e6, 1000.02e6); Assert.InRange(p.Y, -28, -20); });
            Try("full span", () => { s.Sweep.Set(10e6, 2.7e9); var d = m.Spectrum(s); P($"RBW {d.Rbw}, floor {SpectrumAnalysis.Floor(d.Y):0.0}, level {d.Level} {d.State}"); });
            Try("three parts", () => { s.Sweep.Set(900e6, 1100e6); s.Sweep.FixedParts = 3; var d = m.Spectrum(s); s.Sweep.FixedParts = 0; P($"{d.X.Length} points, RBW {d.Rbw}, floor {SpectrumAnalysis.Floor(d.Y):0.0}, highest {d.Y.Max():0.00}"); Assert.Equal(1680, d.X.Length); });
            Try("narrow span", () => { s.Sweep.Set(1e9 - 500, 1e9 + 500); var d = m.Spectrum(s); P($"RBW {d.Rbw}, {SpectrumAnalysis.Peaks(d.X, d.Y, 10)[0]}"); });
            Try("power", () => { foreach (double l in new[] { 10.0, -20, -50, -80 }) { s.Generator.Level = l; m.Generate(s); var p = m.Power(s); P($"{l} → {p.Dbm:0.00} dBm (level {p.Level} {p.State})"); if (p.Dbm < l - 7 || p.Dbm > l + (l < -70 ? 4 : 1)) bad.Add($"power at {l}: {p.Dbm}"); } }); s.Generator.Level = 0; Try("generator 0 dBm", () => m.Generate(s));
            Try("wideband", () => { s.Power.Mode = PowerMode.Wideband; P($"{m.Power(s).Dbm:0.00}"); }); Try("tracking", () => { s.Power.Mode = PowerMode.Tracking; var p = m.Power(s); P($"{p.Dbm:0.00} dBm {p.Frequency:0.0} Hz"); Assert.InRange(p.Frequency, 1e9 - 50, 1e9 + 50); s.Power.Mode = PowerMode.Selective; });
            Try("power in time", () => { var b = m.Burst(s); P($"{b.T.Length} points {b.T[0]} … {b.T[^1]} s, {b.Dbm.Average():0.00} dBm"); });
            foreach (var mod in new[] { Modulation.Am, Modulation.Dsb, Modulation.Ssb, Modulation.Fm, Modulation.FmStereo }) Try("I/Q " + mod, () => { s.Generator.Modulation = mod; s.Generator.ModFrequency = 5000; s.Generator.FmFrequency = 5000; s.Generator.FmDeviation = 20000; s.Signal.Filter = "NYQ F500K"; s.Signal.Samples = 16384; m.Generate(s); var r = m.Signal(s).Record; var d = IqAnalysis.Demodulate(r, mod is Modulation.Fm or Modulation.FmStereo ? IqAnalysis.Kind.Fm : IqAnalysis.Kind.Am, 25e3); P($"{mod}: {IqAnalysis.Average(r):0.00} dBm, offset {IqAnalysis.CarrierOffset(r):0.0} Hz, peak {d.Half:0.00}, rate {d.Rate:0.0}, SINAD {d.Sinad:0.0} dB, THD {d.Thd:0.00} %"); });
            s.Generator.Modulation = Modulation.Off; Try("generator again", () => m.Generate(s));
            foreach (var f in c.UsableFilters) Try("filter " + f.Text, () => { s.Signal.Filter = $"{f.Kind} {f.Code}"; s.Signal.Samples = 1024; var r = m.Signal(s).Record; P($"{IqAnalysis.Average(r):0.00} dBm"); Assert.InRange(IqAnalysis.Average(r), -5, 0); });
            Try("phase noise", () => { s.Signal.Filter = "NYQ F50K"; s.Signal.Samples = 32768; var r = m.Signal(s).Record; var (f, q) = IqAnalysis.PhaseDensity(r); foreach (var p in IqAnalysis.OffsetCurve(f, q, 20, 25e3, 2, true)) P($"{p.Offset:0} Hz {p.Dbc:0.0} dBc/Hz"); });
            Try("response", () => { s.Response = new() { Start = 100e6, Stop = 2.6e9, Points = 51, Level = -10 }; var x = s.Response.Grid(); var d = new ResponseData { X = x, Dbm = new double[51], Level = -10 }; var w = System.Diagnostics.Stopwatch.StartNew(); m.Response(s, d, default, () => { }); P($"{w.ElapsedMilliseconds / 51.0:0} ms/point, {string.Join(" ", d.Dbm.Where((_, i) => i % 10 == 0).Select(v => v.ToString("0.00")))}"); Assert.All(d.Dbm, v => Assert.InRange(v, -18, -9)); });
            Try("level sweep", () => { s.Response = new() { Job = ResponseJob.LevelSweep, Frequency = 1e9, LevelFrom = -80, LevelTo = 10, LevelStep = 10, Bandwidth = 1e4 }; var x = s.Response.Levels(); var d = new ResponseData { X = x, Dbm = new double[x.Length], Level = 0 }; m.Response(s, d, default, () => { }); P(string.Join("  ", x.Zip(d.Dbm, (p, q) => $"{p}:{q - p:0.00}"))); });
            Try("second generator", () => { s.Generator.AuxOn = true; s.Generator.AuxFrequency = 910e6; s.Generator.AuxLevel = -20; s.Generator.Frequency = 900e6; s.Generator.Level = -20; m.Generate(s); s.Sweep.Set(880e6, 930e6); var d = m.Spectrum(s); foreach (var p in SpectrumAnalysis.Peaks(d.X, d.Y, 15, max: 6)) P($"{p.X / 1e6:0.00} MHz {p.Y:0.0} dBm"); s.Generator.AuxOn = false; m.Generate(s); });
            foreach (var p in Enum.GetValues<IqPath>()) Try("path " + p, () => { s.Input.RxPath = s.Generator.TxPath = p; s.Generator.Frequency = 1e9; m.Generate(s); P($"{p}: {m.Power(s).Dbm:0.0} dBm"); }); s.Input.RxPath = s.Generator.TxPath = IqPath.Bypass; Try("clock", () => { c.Clock(true, 4); c.Clock(false, 3); });
            foreach (string k in new[] { "RF1", "RF4" }) Try("input " + k, () => { s.Input.Connector = k; s.Sweep.Set(10e6, 2.7e9); var d = m.Spectrum(s); P($"floor {SpectrumAnalysis.Floor(d.Y):0.0} dBm, level {d.Level} {d.State}"); }); P($"total {t.ElapsedMilliseconds / 1000.0:0.0} s");
        }
        finally { c.Restore(found); var now = c.Snapshot(); var diff = found.Where(q => now.GetValueOrDefault(q.Key) != q.Value).Select(q => $"{q.Key}: {q.Value} → {now.GetValueOrDefault(q.Key)}").ToArray(); P("differences after restoring: " + (diff.Length == 0 ? "none" : string.Join("; ", diff))); bad.AddRange(diff); c.Leave(); File.WriteAllLines(Path.Combine(Path.GetTempPath(), "cmu200_hw.txt"), log); }
        Assert.Empty(bad);
    }
}
