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

/// <summary>The measurements of version 1.15 with the simulated unit: check of lines, range table, digital signals and AM/PM.</summary>
public class ChecksTests(ITestOutputHelper log)
{
    private static (SimCmu Sim, Meters M) Open(SimDut d) { var sim = new SimCmu { RealTime = false, Dut = d }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }

    [Theory, InlineData(RxAttenuation.LowNoise), InlineData(RxAttenuation.Normal), InlineData(RxAttenuation.LowDistortion)] public void Own_harmonics_of_the_receiver_are_told_from_real_ones(RxAttenuation att)
    {
        var (_, m) = Open(SimDut.Oscillator); var s = new MeasureSetup(); s.Input.Attenuation = att; s.Sweep.Set(1.9e9, 2.1e9); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, 1e5); double last = 0; var q = m.CheckLines(s, 6, -200, 20, (p, _) => { Assert.InRange(p, last - 1e-9, 1); last = p; }); Assert.Equal(LineVerdict.Real, q.At(2e9, 2e5)!.Verdict);
        // the third harmonic is not there at the simulated oscillator: the receiver makes it. A strong level setting is needed to see it
        (_, m) = Open(SimDut.Oscillator); s.Input.AutoLevel = false; s.Input.Level = -5; s.Sweep.Set(3e9 - 2e8, 2.7e9); s.Sweep.Set(1e9 - 5e6, 1e9 + 5e6); q = m.CheckLines(s, 6, -60, 5); foreach (var l in q.Lines) log.WriteLine($"{l.F / 1e6:0.000} {l.Level:0.0} {l.Verdict} {l.Text}"); Assert.Equal(LineVerdict.Real, q.At(1e9, 5e4)!.Verdict);
    }
    [Fact] public void Intermodulation_of_the_receiver_is_found()
    {
        var (sim, m) = Open(SimDut.Cable); var s = new MeasureSetup(); var g = s.Generator; (g.On, g.Frequency, g.Level, g.AuxOn, g.AuxOutput, g.AuxFrequency, g.AuxLevel) = (true, 900e6, 0, true, "RF3", 901e6, 0); m.Generate(s); s.Sweep.Set(898e6, 903e6); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, 1e3); var q = m.CheckLines(s, 6, -100, 20); log.WriteLine($"level {q.Level} → {q.LevelMore}, noise {q.Rise:0.0} dB higher"); foreach (var l in q.Lines) log.WriteLine($"{l.F / 1e6:0.000} {l.Level:0.0} {l.Verdict} {l.Text}");
        foreach (double f in new[] { 900e6, 901e6 }) Assert.Equal(LineVerdict.Real, q.At(f, 3e3)!.Verdict); foreach (double f in new[] { 899e6, 902e6 }) Assert.Equal(LineVerdict.Receiver, q.At(f, 3e3)!.Verdict); Assert.InRange(q.Rise, 8, 16);
    }
    [Theory, InlineData(SimDut.SenderQpsk, DigitalKind.Qpsk, "NYQ F500k"), InlineData(SimDut.SenderQam, DigitalKind.Qam16, "NYQ F1M"), InlineData(SimDut.SenderFsk, DigitalKind.Fsk2, "NYQ F100k"), InlineData(SimDut.SenderOok, DigitalKind.Ook, "NYQ F50K")] public void Simulated_transmitters_are_demodulated(SimDut d, DigitalKind kind, string filter)
    {
        var (_, m) = Open(d); var s = new MeasureSetup(); (s.Signal.Center, s.Signal.Samples, s.Signal.Filter) = (433.9e6, 32768, filter); for (int i = 0; i < 4; i++) { var r = m.Signal(s).Record; var clock = System.Diagnostics.Stopwatch.StartNew(); var (q, why) = Digital.Analyze(r, new()); Assert.True(q != null, why); log.WriteLine($"{q!.Kind} {q.Rate:0.0} Bd, error {q.Error:0.0} %, doubt {q.Doubt:0.00}, {q.Frequency / 1e6:0.0000} MHz, {q.Filter}, {clock.ElapsedMilliseconds} ms"); Assert.Equal(kind, q.Kind); Assert.True(q.Sure); Assert.Equal(433.92e6, q.Frequency, 300.0); }
    }
    [Fact] public void Amplifier_curves_from_one_record()
    {
        var (sim, m) = Open(SimDut.Cable); var s = new MeasureSetup(); s.Generator.Level = -30; var a = m.AmRecord(s, 900e6, -2); sim.Dut = SimDut.Amplifier; var b = m.AmRecord(s, 900e6, -2); var q = AmPm.Of(a.Record, b.Record, a.Fm, -2 - AmPm.Above); for (int i = 0; i < q.In.Length; i += 6) log.WriteLine($"{q.In[i]:0.0} dBm: gain {q.Gain[i]:0.00} dB, phase {q.Phase[i]:0.0}°"); Assert.Equal(-2, q.Highest, .4); Assert.InRange(q.Gain[2], 19, 20.2); Assert.InRange(q.Gain[2] - q.Gain[^1], .5, 4); Assert.InRange(q.LargestPhase, 6, 24); Assert.True(q.PhaseAt(-20) < 2); Assert.True(s.Generator.Level == -30 && s.Generator.Modulation == Modulation.Off);
    }

    // ------------------------------------------------------------------ range table
    [Fact] public void Table_survives_its_file() { foreach (var t in RangeTable.Examples()) { t.FactorF = [3e7, 1e9]; t.Factor = [12.5, 27]; t.Note += " with a \"quote\", and a comma"; var q = RangeTable.Read(t.Csv()); Assert.Equal((t.Name, t.Note, t.Mask, t.Unit, t.Skip, t.Margin, t.Ranges.Count), (q.Name, q.Note, q.Mask, q.Unit, q.Skip, q.Margin, q.Ranges.Count)); Assert.Equal(t.Factor, q.Factor); for (int i = 0; i < t.Ranges.Count; i++) Assert.Equal((t.Ranges[i].Name, t.Ranges[i].Start, t.Ranges[i].Stop, t.Ranges[i].Rbw, t.Ranges[i].Detector, t.Ranges[i].Limit, t.Ranges[i].LimitEnd), (q.Ranges[i].Name, q.Ranges[i].Start, q.Ranges[i].Stop, q.Ranges[i].Rbw, q.Ranges[i].Detector, q.Ranges[i].Limit, q.Ranges[i].LimitEnd)); Assert.Equal("", t.Fault()); log.WriteLine($"{t.Name}: {t.Seconds:0.0} s, {t.Parts(5e8).Count} parts"); } Assert.Throws<FormatException>(() => RangeTable.Read("Frequency,Level\r\n1,2\r\n")); }
    private void Tell(RangeResult r) { log.WriteLine($"carrier {r.Carrier / 1e6:0.0000} MHz {r.CarrierLevel:0.0} dBm, level setting {r.Level}, {r.Verdict} {r.Worst:0.0} dB, noise too high in {string.Join(' ', r.TooNoisy)}"); foreach (var p in r.Points) log.WriteLine($"  range {p.Range + 1} {p.F / 1e6:0.0000} MHz {p.Level:0.0} limit {p.Limit:0.0} margin {p.Margin:0.0}{(p.Noise ? " noise" : "")}"); }
    [Fact] public void Harmonics_above_the_limit_are_found()
    {
        var (_, m) = Open(SimDut.Oscillator); var t = RangeTable.Examples()[2]; double last = 0; int curves = 0; var r = m.Ranges(new MeasureSetup(), t, 6, (p, _) => { Assert.InRange(p, last - 1e-6, 1); last = p; }, _ => curves++); Tell(r); Assert.Equal(RangeVerdict.Fail, r.Verdict); Assert.Equal(1.000012345e9, r.Carrier, 300.0); Assert.Equal(-6.2, r.CarrierLevel, .4); Assert.Equal(2.00002469e9, r.Points[0].F, 1e5); Assert.Equal(-25.2, r.Points[0].Margin, .8); Assert.Equal(1, r.Points[0].Range); Assert.Equal(curves, r.Curves.Count); Assert.DoesNotContain(r.Points, p => Math.Abs(p.F - 1e9) < 9e5); Assert.True(last > .5);
    }
    [Fact] public void Limits_in_dBm_with_a_gap_around_the_carrier() { var (_, m) = Open(SimDut.SenderQpsk); var r = m.Ranges(new MeasureSetup(), RangeTable.Examples()[1]); Tell(r); Assert.Equal(RangeVerdict.Pass, r.Verdict); Assert.Equal(433.92e6, r.Carrier, 3e3); Assert.Equal(-12, r.CarrierLevel, .5); Assert.Equal(867.84e6, r.Points[0].F, 2e5); Assert.Equal(20, r.Points[0].Margin, .8); }
    [Fact] public void Mask_is_measured_at_both_sides()
    {
        var (_, m) = Open(SimDut.Cable); var s = new MeasureSetup(); (s.Generator.On, s.Generator.Frequency, s.Generator.Level) = (true, 155e6, 0); (s.Generator.Modulation, s.Generator.FmFrequency, s.Generator.FmDeviation) = (Modulation.Fm, 1000, 2500); m.Generate(s); var t = RangeTable.Examples()[0]; var r = m.Ranges(s, t); Tell(r); Assert.Equal(RangeVerdict.Pass, r.Verdict); Assert.Equal(155e6, r.Carrier, 60.0); Assert.Equal(6, r.Curves.Count); Assert.Equal(3, r.Curves.Count(c => c.Part.Below)); var low = r.Curves.First(c => c.Part.Below && c.Part.Range == 1); Assert.True(low.Limit[0] < low.Limit[^1] - 40); Assert.True(r.Points.Any(p => p.F < r.Carrier) && r.Points.Any(p => p.F > r.Carrier)); double good = r.Points.Where(p => p.Range == 1).Min(p => p.Margin);
        s.Generator.FmDeviation = 9000; m.Generate(s); r = m.Ranges(s, t); Tell(r); Assert.Equal(RangeVerdict.Fail, r.Verdict); Assert.True(r.Points.Where(p => p.Range == 1).Min(p => p.Margin) < good - 20);
    }
    [Fact] public void Field_strength_with_an_antenna_factor()
    {
        var (_, m) = Open(SimDut.Antenna); var t = RangeTable.Examples()[3]; t.Antenna = AntennaKind.None; var a = m.Ranges(new MeasureSetup(), t); Tell(a); Assert.Equal("dBµV", t.UnitText); t.Antenna = AntennaKind.Factor; (t.FactorF, t.Factor) = ([3e7, 1e9], [8, 28]); Assert.Equal("dBµV/m", t.UnitText); var b = m.Ranges(new MeasureSetup(), t); Tell(b); var p = b.Points.First(q => Math.Abs(q.F - 947.4e6) < 1e6); var o = a.Points.First(q => Math.Abs(q.F - 947.4e6) < 1e6); Assert.Equal(t.FactorAt(947.4e6), p.Level - o.Level, 1.2); Assert.Equal(-52 + 107, o.Level, 2.5);
    }
    // ------------------------------------------------------------------ limits of a table as lines in the plot of a spectrum
    [Fact] public void A_mask_becomes_a_line_at_each_side_of_the_carrier()
    {
        var t = RangeTable.Examples()[0]; var l = t.Lines(446e6, 10); Assert.Equal(2, l.Count); Assert.All(l, q => { Assert.Equal(t.Name, q.Table); Assert.True(q.Carrier is { Mask: true, Relative: true, Fixed: false, Band: 12.5e3 }); Assert.True(q.F.Zip(q.F.Skip(1), (a, b) => b >= a).All(v => v)); });
        foreach (var (d, dbc) in new[] { (5.625e3, -20.0), (9.0625e3, -44.95), (30e3, -70.0) }) { Assert.Equal(10 + dbc, l[0].At(446e6 - d), 2); Assert.Equal(10 + dbc, l[1].At(446e6 + d), 2); } Assert.True(double.IsNaN(l[0].At(446e6)) && double.IsNaN(l[1].At(446e6)));
        // it goes along with the frequency and with the level, and stays without a carrier
        Assert.True(l[1].Follow(446.0125e6, 4)); Assert.Equal(-16, l[1].At(446.0125e6 + 5.625e3), 2); Assert.False(l[1].Follow(double.NaN, 4)); l[1].Carrier!.Follow = false; Assert.False(l[1].Follow(450e6, 0)); Assert.Equal(-16, l[1].At(446.0125e6 + 5.625e3), 2);
    }
    [Fact] public void Absolute_limits_and_harmonics_as_lines()
    {
        var spur = RangeTable.Examples()[1]; var one = spur.Lines(double.NaN, double.NaN); Assert.Single(one); Assert.Null(one[0].Carrier); Assert.Equal(-54, one[0].At(100e6), 2); Assert.Equal(-36, one[0].At(150e6), 2); var two = spur.Lines(433e6, 10); Assert.Equal(2, two.Count); Assert.True(two.All(q => double.IsNaN(q.At(433e6)))); Assert.Equal(433e6 - 500e3, two[0].F[^1], 0);
        // against the carrier, but at fixed frequencies: only the level moves
        var h = RangeTable.Examples()[2].Lines(100e6, 30); Assert.Equal(-30, h[^1].At(1.5e9), 2); double end = h[^1].F[^1]; h[^1].Follow(101e6, 20); Assert.Equal(-40, h[^1].At(1.5e9), 2); Assert.Equal(end, h[^1].F[^1]); // a typed frequency of the carrier stays too
        var m = RangeTable.Examples()[0]; m.Carrier = 446e6; var f = m.Lines(446e6, 0)[0]; double first = f.F[0]; f.Follow(446.001e6, -5); Assert.Equal(first, f.F[0]); Assert.Equal(-75, f.Level[0], 2);
    }
    [Fact] public void The_gain_of_an_antenna_gives_its_factor()
    {
        // a half-wave dipole (2.15 dBi) at 100 MHz has 8.1 dB/m; 10 dBi at 1 GHz 20.2 dB/m (tables of antenna makers)
        var t = RangeTable.Examples()[3]; Assert.False(t.HasAntenna); Assert.NotEmpty(t.Missing()); (t.Antenna, t.Gain) = (AntennaKind.Gain, 2.15); Assert.True(t.HasAntenna); Assert.Empty(t.Missing()); Assert.Equal("dBµV/m", t.UnitText); Assert.Equal(8.07, t.AntennaAt(100e6), 1); t.Gain = 10; Assert.Equal(20.2, t.AntennaAt(1e9), 1);
        // 43.5 dBµV/m at 100 MHz with that dipole: 43.5 - 8.1 - 107 = -71.6 dBm; at 1 m in place of 3 m the field is 9.5 dB stronger
        t.Gain = 2.15; var l = t.Lines(double.NaN, double.NaN); Assert.Single(l); Assert.Equal(43.5 - 8.07 - 106.99, l[0].At(100e6), 1); foreach (double f in new[] { 40e6, 150e6, 333e6, 812e6, 1.9e9 }) Assert.Equal(t.Ranges.First(r => f >= r.Start && f <= r.Stop).At(f) - t.Add(f, 0), l[0].At(f), .03); double far = l[0].At(100e6); t.Distance = 1; Assert.Equal(far + 9.54, t.Lines(0, 0)[0].At(100e6), 1); t.Antenna = AntennaKind.None; Assert.Empty(t.Missing()); Assert.Equal("dBµV", t.UnitText); Assert.Equal(43.5 - 106.99, t.Lines(0, 0)[0].At(100e6), 1);
    }
    [Fact] public void Radiated_power_is_measured_with_an_antenna()
    {
        // free space: the received power is the EIRP + gain - path loss of 20 log(4 pi d / wavelength)
        var t = RangeTable.Examples()[1]; double free = t.Lines(433e6, 10)[1].At(1.5e9); Assert.Equal(-30, free, 2); (t.Radiated, t.Antenna, t.Gain, t.Distance) = (Radiated.Eirp, AntennaKind.Gain, 6, 3); double loss = 20 * Math.Log10(4 * Math.PI * 3 * 1.5e9 / 299792458); double eirp = t.Lines(433e6, 10)[1].At(1.5e9); Assert.Equal(-30 + 6 - loss, eirp, .05); t.Radiated = Radiated.Erp; Assert.Equal(eirp + 2.15, t.Lines(433e6, 10)[1].At(1.5e9), .01); Assert.Equal("dBm", t.UnitText);
    }
    [Fact] public void Another_unit_keeps_the_meaning_of_the_limits()
    {
        // 40 dBµV/m = 100 µV/m at 3 m: 3 nW e.i.r.p. (−55.2 dBm); 100 µV at 50 Ω = −67 dBm
        Assert.Equal(-55.23, 40 + RangeTable.Between(LimitKind.Field, LimitKind.Eirp, 3, double.NaN), 2); Assert.Equal(-57.38, 40 + RangeTable.Between(LimitKind.Field, LimitKind.Erp, 3, double.NaN), 2); Assert.Equal(-66.99, 40 + RangeTable.Between(LimitKind.Microvolt, LimitKind.Dbm, 3, double.NaN), 2); Assert.Equal(-60, -20 + RangeTable.Between(LimitKind.Dbm, LimitKind.Dbc, 3, 40), 6); Assert.True(double.IsNaN(RangeTable.Between(LimitKind.Field, LimitKind.Dbm, 3, 0))); Assert.True(double.IsNaN(RangeTable.Between(LimitKind.Dbm, LimitKind.Dbc, 3, double.NaN)));
        // the same limit has the same height in the plot, whatever its unit is
        var t = RangeTable.Examples()[3]; (t.Antenna, t.Gain) = (AntennaKind.Gain, 2.15); double a = t.Lines(0, 0)[0].At(300e6); foreach (var k in new[] { LimitKind.Eirp, LimitKind.Erp, LimitKind.Field }) { Assert.True(t.Change(k, double.NaN)); Assert.Equal(k, t.Kind); Assert.Equal(a, t.Lines(0, 0)[0].At(300e6), .03); } Assert.Equal(40, t.Ranges[0].Limit, 2);
        var h = RangeTable.Examples()[2]; double b = h.Lines(100e6, 30)[^1].At(1.5e9); Assert.True(h.Change(LimitKind.Dbm, 30)); Assert.Equal(-30, h.Ranges[0].Limit, 2); Assert.Equal(b, h.Lines(100e6, 30)[^1].At(1.5e9), 2); Assert.True(h.Change(LimitKind.Microvolt, double.NaN)); Assert.False(h.NeedsAntenna && h.Antenna != AntennaKind.None); Assert.Equal(b, h.Lines(100e6, 30)[^1].At(1.5e9), 2); Assert.False(h.Change(LimitKind.Field, double.NaN)); Assert.Equal(AntennaKind.Factor, h.Antenna); Assert.NotEmpty(h.Missing());
    }
    [Fact] public void Strange_limits_are_doubted()
    {
        Assert.All(RangeTable.Examples(), e => Assert.Equal("", e.Doubt())); var t = RangeTable.Examples()[3]; t.Unit = RangeUnit.Dbm; Assert.Contains("W.", t.Doubt()); Assert.Contains("dBµV/m", t.Doubt()); var c = RangeTable.Examples()[2]; foreach (var r in c.Ranges) (r.Limit, r.LimitEnd) = (60, 60); Assert.Contains("above the carrier", c.Doubt()); var f = RangeTable.Examples()[1]; f.Unit = RangeUnit.Field; Assert.Contains("dBm", f.Doubt());
    }
    [Fact] public void Without_the_antenna_the_lines_are_an_indication()
    {
        var t = RangeTable.Examples()[3]; Assert.NotEmpty(t.Missing()); t.Antenna = AntennaKind.Unknown; Assert.Empty(t.Missing()); Assert.True(t.Guess); Assert.False(t.HasAntenna); var l = Assert.Single(t.Lines(double.NaN, double.NaN)); Assert.Equal(-66.99, l.At(50e6), 2); Assert.Contains("without the antenna", l.Name); Assert.Equal(t.Name, l.Table); Assert.Equal(AntennaKind.Unknown, RangeTable.Read(t.Csv()).Antenna);
        var (_, m) = Open(SimDut.Nothing); foreach (var r in t.Ranges) (r.Limit, r.LimitEnd) = (r.Limit + 40, r.LimitEnd + 40); Assert.Equal(RangeVerdict.Unsure, m.Ranges(new MeasureSetup(), t).Verdict); /* never a pass */
    }
    [Fact] public void A_table_with_the_wrong_unit_is_repaired()
    {
        static RangeTable Old() { var t = RangeTable.Examples()[3]; t.Ranges = [.. t.Ranges.Take(4)]; (t.Ranges[3].Name, t.Ranges[3].Stop, t.Ranges[3].Rbw) = ("Above 960 MHz", 2.7e9, 1e6); return t; }
        var a = Old(); a.Unit = RangeUnit.Dbm; Assert.Contains("were in dBm", a.Repair()); Assert.Equal(LimitKind.Field, a.Kind); Assert.Equal(6, a.Ranges.Count); Assert.Equal("", a.Repair()); var b = Old(); (b.FactorF, b.Factor) = ([1e8, 1e9], [10, 25]); Assert.Equal("", b.Repair()); Assert.Equal(6, b.Ranges.Count); Assert.Equal(2, b.Factor.Length);
        // what the user changed stays: another number, another detector
        var c = Old(); c.Unit = RangeUnit.Dbm; c.Ranges[0].Limit = c.Ranges[0].LimitEnd = 39; Assert.Equal("", c.Repair()); Assert.Equal(LimitKind.Dbm, c.Kind); var d = Old(); d.Ranges[0].Detector = Detector.Rms; Assert.Equal("", d.Repair()); Assert.Equal(4, d.Ranges.Count); foreach (var e in RangeTable.Examples()) { string was = e.Csv(); Assert.Equal("", e.Repair()); Assert.Equal(was, e.Csv()); }
    }
    [Fact] public void The_noise_of_the_receiver_is_known_before_a_measurement() { Assert.Equal(-112.7, ReceiverNoise.Density("RF4") + 50, 1); Assert.Equal(-101, ReceiverNoise.Highest("RF4", 1e5, Detector.Peak), .6); Assert.Equal(-94, ReceiverNoise.Highest("RF2", 1e4, Detector.Rms) + 2, 2.1); }
    [Fact] public void A_typed_level_of_the_carrier_counts()
    {
        var t = RangeTable.Examples()[0]; t.CarrierLevel = 37; var l = t.Lines(446e6, -12); Assert.Equal(37 - 70, l[1].At(446e6 + 30e3), 2); Assert.True(l[1].Carrier is { Relative: false, Mask: true }); Assert.True(l[1].Follow(446.01e6, -30)); Assert.Equal(37 - 70, l[1].At(446.01e6 + 30e3), 2); t.Carrier = 446e6; Assert.Null(t.Lines(446e6, -12)[0].Carrier);
        var (_, m) = Open(SimDut.Oscillator); var h = RangeTable.Examples()[2]; h.CarrierLevel = 20; Assert.Equal(20, m.Ranges(new MeasureSetup(), h).CarrierLevel);
    }
    [Fact] public void The_antenna_survives_the_file() { var t = RangeTable.Examples()[1]; (t.Radiated, t.Antenna, t.Gain, t.Distance, t.CarrierLevel) = (Radiated.Erp, AntennaKind.Gain, -2.5, 1.5, 14); var q = RangeTable.Read(t.Csv()); Assert.Equal((t.Radiated, t.Antenna, t.Gain, t.Distance, t.LimitDistance, t.CarrierLevel), (q.Radiated, q.Antenna, q.Gain, q.Distance, q.LimitDistance, q.CarrierLevel)); Assert.True(double.IsNaN(RangeTable.Read(RangeTable.Examples()[0].Csv()).CarrierLevel)); }
    [Fact] public void The_field_strength_as_a_line_takes_the_antenna_into_account() { var t = RangeTable.Examples()[3]; (t.FactorF, t.Factor) = ([30e6, 500e6, 1e9], [12, 18, 24]); var l = Assert.Single(t.Lines(double.NaN, double.NaN)); foreach (double f in new[] { 50e6, 150e6, 300e6, 700e6, 2e9 }) { double limit = t.Ranges.First(r => f >= r.Start && f <= r.Stop).At(f); Assert.Equal(limit - 106.99 - t.FactorAt(f), l.At(f), 1); } }
    [Fact] public void The_carrier_of_a_spectrum_is_found()
    {
        var r = new Random(4); double[] x = [.. Enumerable.Range(0, 561).Select(i => 446e6 - 40e3 + i * 80e3 / 560)]; double[] Noise() => [.. x.Select(_ => -100 + 6 * (r.NextDouble() - .5))]; void Add(double[] y, double f, double p, double rbw) { for (int i = 0; i < x.Length; i++) { double d = (x[i] - f) / (rbw / 2); double v = p - 3.01 * d * d; if (v > -140) y[i] = 10 * Math.Log10(Math.Pow(10, y[i] / 10) + Math.Pow(10, v / 10)); } }
        var y = Noise(); Assert.Null(SpectrumAnalysis.Carrier(x, y, 1e3)); Add(y, 446.0031e6, -20, 1e3); var c = SpectrumAnalysis.Carrier(x, y, 1e3)!.Value; Assert.Equal(446.0031e6, c.F, 50.0); Assert.Equal(-20, c.Level, .3); Assert.Null(SpectrumAnalysis.Carrier(x, y, 1e3, 446.02e6)); var b = SpectrumAnalysis.Carrier(x, y, 1e3, 0, 12.5e3)!.Value; Assert.Equal(-20, b.Level, .3);
        // a modulated signal: the middle of its power, and all of it
        y = Noise(); foreach (var (d, p) in new[] { (-3e3, -26.0), (0.0, -23.0), (3e3, -26.0) }) Add(y, 446e6 + d, p, 1e3); c = SpectrumAnalysis.Carrier(x, y, 1e3)!.Value; Assert.Equal(446e6, c.F, 60.0); Assert.Equal(-20, c.Level, .4);
        // only a part of it is visible
        y = Noise(); Add(y, x[0] + 200, -20, 1e3); Assert.Null(SpectrumAnalysis.Carrier(x, y, 1e3));
    }
    [Fact] public void A_line_far_above_the_limit_does_not_hide_the_others()
    {
        // as measured on 2026-12-28 with the images of a function generator: 44, 25 and 20 dB above the limit, and one only 3 dB above it
        var r = new Random(7); int n = 1120; double[] x = [.. Enumerable.Range(0, n).Select(i => 14e6 + i * 1e5)], y = [.. x.Select(_ => -82 + 3 * r.NextDouble())], limit = [.. x.Select(_ => -60.0)]; foreach (var (f, v) in new[] { (37.5e6, -16.0), (87.5e6, -35.0), (62.5e6, -40.0), (25e6, -57.0), (100e6, -66.0), (110e6, -81.0) }) { int k = (int)Math.Round((f - x[0]) / 1e5); y[k] = v; y[k - 1] = Math.Max(y[k - 1], v - 12); y[k + 1] = Math.Max(y[k + 1], v - 12); }
        var t = new RangeTable { Unit = RangeUnit.Dbc, Ranges = [new() { Name = "all", Start = x[0], Stop = x[^1], Rbw = 1e5, Limit = -60, LimitEnd = -60 }] }; var l = RangeResult.Find(t, [new(new(0, x[0], x[^1], 1e5, false), x, y, limit, 1e5, [.. x.Select(_ => -81.0)])], 12); Assert.Equal([37.5, 87.5, 62.5, 25, 100], l.Select(p => Math.Round(p.F / 1e6, 1))); Assert.Equal(4, l.Count(p => p.Margin < 0)); Assert.All(l, p => Assert.False(p.Noise));
    }
    [Fact] public void Wrong_tables_are_refused() { var (_, m) = Open(SimDut.Nothing); var t = new RangeTable(); Assert.Throws<CmuException>(() => m.Ranges(new MeasureSetup(), t)); t.Ranges.Add(new() { Start = 1e4, Stop = 5e4 }); Assert.Contains("100 kHz", t.Fault()); t.Ranges[0].Stop = 5e3; Assert.Contains("stop", t.Fault()); var x = RangeTable.Examples()[0]; Assert.Contains("no carrier", Assert.Throws<CmuException>(() => m.Ranges(new MeasureSetup(), x)).Message); }
    [Fact] public void Wide_ranges_with_a_narrow_filter_are_split() { var t = new RangeTable { Ranges = [new() { Start = 100e6, Stop = 200e6, Rbw = 1e3 }] }; var p = t.Parts(0); Assert.Equal(4, p.Count); Assert.Equal(100e6, p[0].Start); Assert.Equal(200e6, p[^1].Stop, 1.0); Assert.All(p, q => Assert.True(Cmu.SmallestRbw(q.Stop - q.Start) <= 1e3)); }
    [Fact] public void It_can_be_stopped() { var (_, m) = Open(SimDut.Oscillator); var stop = new CancellationTokenSource(); Assert.ThrowsAny<OperationCanceledException>(() => m.Ranges(new MeasureSetup(), RangeTable.Examples()[1], 6, null, _ => stop.Cancel(), stop.Token)); }
}
