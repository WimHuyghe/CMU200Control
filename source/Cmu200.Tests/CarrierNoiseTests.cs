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

/// <summary>The carrier of an oscillator and the noise beside it.</summary>
public class CarrierNoiseTests
{
    /// <summary>A carrier with white noise in its phase and in its amplitude (dBc/Hz, one side), white noise that is added (dBc/Hz), and a second signal.</summary>
    private static IqRecord Make(double offset, double phase = -200, double amplitude = -200, double added = -200, double second = -200, double at = 0, int n = 32768, double fs = 4e6)
    {
        var r = new Random(5); double g() => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); double S(double db) => Math.Sqrt(Math.Pow(10, db / 10) * fs); double a = Math.Sqrt(.05 * 1e-2), sp = S(phase), sa = S(amplitude), sn = S(added) / Math.Sqrt(2), s2 = Math.Pow(10, second / 20); double[] i = new double[n], q = new double[n];
        for (int k = 0; k < n; k++) { double p = 2 * Math.PI * offset * k / fs + sp * g(), e = 1 + sa * g(), p2 = 2 * Math.PI * at * k / fs + 1; i[k] = a * (e * Math.Cos(p) + s2 * Math.Cos(p2) + sn * g()); q[k] = a * (e * Math.Sin(p) + s2 * Math.Sin(p2) + sn * g()); } return new(i, q, fs, 2e6, 10e6, default);
    }
    private static double Mean(double[] f, double[] s, double lo, double hi) => 10 * Math.Log10(s[SpectrumAnalysis.Index(f, lo)..SpectrumAnalysis.Index(f, hi)].Average() / 2);
    [Theory, InlineData(0, -200, 0), InlineData(120, -3.7, 7e5), InlineData(-35000, -1, -6e5)] public void The_carrier_is_the_strongest_line(double offset, double second, double at)
    {
        var c = CarrierNoise.Strongest(Make(offset, -110, second: second, at: at)); Assert.Equal(offset, c.Offset, 40.0); Assert.Equal(-20, c.Dbm, .2); Assert.True(c.Clear > 40, $"{c.Clear}");
    }
    [Fact] public void Phase_and_amplitude_are_divided()
    {
        var (f, p, a) = CarrierNoise.Density(Make(3000, -110, -125)); Assert.Equal(-110, Mean(f, p, 5e4, 9e5), .3); Assert.Equal(-125, Mean(f, a, 5e4, 9e5), .3); var (x, y) = IqAnalysis.PhaseDensity(Make(3000, -110, -125)); Assert.Equal(f[500], x[500]); for (int i = 1; i < 2000; i += 37) Assert.Equal(y[i], p[i], y[i] * 1e-6);
    }
    private static (Cmu C, Meters M, MeasureSetup S) Open(double f, double level)
    {
        var sim = new SimCmu { RealTime = false, Dut = SimDut.Cable }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); var s = new MeasureSetup(); s.Generator.On = true; s.Generator.Output = "RF3"; s.Generator.Frequency = f; s.Generator.Level = level; m.Generate(s); return (c, m, s);
    }
    [Theory, InlineData(433.5e6, 0), InlineData(433.5e6, -20), InlineData(433.5e6, -45), InlineData(10e6, -20)] public void The_curve_of_the_simulated_generator(double f, double level)
    {
        // a strong signal before it: the high level setting must not stay
        var (_, m, s) = Open(f - 2500, 10); m.BesideCarrier(s, f, 1, _ => { }, default); s.Generator.Frequency = f + 1234; s.Generator.Level = level; m.Generate(s); var d = m.BesideCarrier(s, f, 3, _ => { }, default); Assert.Equal(f + 1234, d.Frequency, 1.5); Assert.InRange(d.Setting, d.Dbm + 2, d.Dbm + 6); Assert.True(s.Input.AutoLevel);
        // its own noise falls with 20 dB per decade; the receiver adds the rest
        var l = d.Curve(false); foreach (double q in new[] { 200, 1e3, 5e3, 2e4, 4e4, 1e5, 2e5, 5e5 }) { double own = -111 - 20 * Math.Log10(q / 2e4), want = CarrierNoise.Sum(own, d.Limit(q)), got = SpectrumAnalysis.Interpolate([.. l.Select(p => Math.Log10(p.Offset))], [.. l.Select(p => p.Dbc)], Math.Log10(q)); Assert.True(Math.Abs(got - want) < 2.5, $"{q} Hz: {got:0.0}, expected {want:0.0}, limit {d.Limit(q):0.0}"); }
    }
    [Theory, InlineData(5, 0), InlineData(-11, -10)] public void A_strong_signal_beside_the_measured_part_raises_the_level(double level, double least)
    {
        // the generator has harmonics of -38 and -46 dB; the sweep shows only the 3rd one, and the signal itself must not overdrive the input
        var (c, m, s) = Open(100e6, level); s.Sweep.Set(299.9e6, 300.1e6); s.Sweep.AutoRbw = false; s.Sweep.Rbw = 1e3; (s.Input.AutoLevel, s.Input.Level) = (false, 15); double third = m.Spectrum(s).Y.Max(); (s.Input.Level, s.Input.AutoLevel) = (-25, false); Assert.True(m.Spectrum(s).Y.Max() < third - 2 && m.Spectrum(s).State == InputState.Ok, "the simulator gives no message, as the unit"); s.Input.AutoLevel = true; var q = m.Spectrum(s); Assert.True(q.Level >= least, $"spectrum: setting {q.Level}"); Assert.InRange(q.Y.Max(), third - 1.5, third + 1.5);
        s.Power = new() { Mode = PowerMode.Selective, Frequency = 300e6, Bandwidth = 1e3 }; Assert.InRange(m.Power(s).Dbm, third - 1.5, third + 1.5); s.Signal.Center = 300e6; s.Signal.Filter = "NYQ F50K"; Assert.True(m.Signal(s).Level >= least);
        // without the strong signal the setting goes down again
        s.Generator.On = false; m.Generate(s); m.NewSignal(); Assert.True(m.Spectrum(s).Level <= -25);
    }
    [Fact] public void What_counts_for_the_input()
    {
        const int n = 551; const double step = 2.69e9 / (n - 1); double[] y = [.. Enumerable.Range(0, n).Select(i => -75 + 2 * Math.Sin(i * 1.7))]; Assert.True(Meters.Together(y, step, 1e6, double.NaN) < -45); y[10] = 0; y[30] = 0; Assert.InRange(Meters.Together(y, step, 1e6, double.NaN), 2.9, 3.2); /* a signal below 10 MHz: only the wideband power meter sees it */ Assert.Equal(12, Meters.Together(y, step, 1e6, 12), .01);
        for (int i = 0; i < n; i++) y[i] = -20 + 2 * Math.Sin(i * 1.7); double all = SpectrumAnalysis.Broadband(y, step, 1e6, true); Assert.Equal(all - Meters.Headroom, Meters.Together(y, step, 1e6, all + 2), .01);
    }
    [Fact] public void A_modulated_signal_is_refused() { var (_, m, s) = Open(433.5e6, -10); s.Generator.Modulation = Modulation.Fm; s.Generator.FmDeviation = 80e3; s.Generator.FmFrequency = 1000; m.Generate(s); var e = Assert.Throws<CmuException>(() => m.BesideCarrier(s, 433.5e6, 1, _ => { }, default)); Assert.Contains("not steady", e.Message); }
    [Fact] public void The_first_record_after_a_change_is_right()
    {
        var (c, _, _) = Open(20e6, -20); var wide = Cmu.Filters[6]; var narrow = Cmu.Filters[0]; double At(IqRecord r, int k) => IqAnalysis.Average(r with { I = r.I[(k * 512)..((k + 1) * 512)], Q = r.Q[(k * 512)..((k + 1) * 512)] });
        c.SetLevel(-15, false); c.Record(20e6, wide, 4096, 0); c.SetLevel(0, false); var r = c.Record(20e6, narrow, 4096, 0)!; Assert.Equal(At(r, 7), At(r, 0), .3); c.Record(9.9e6, wide, 4096, 0); r = c.Record(20e6, wide, 4096, 0)!; Assert.Equal(0, IqAnalysis.CarrierOffset(r), 100.0);
    }
    [Fact] public void The_limit_depends_on_the_level()
    {
        CarrierNoiseData D(double dbm, double setting, string input = "RF2") => new(1e7, dbm, input, setting, []); Assert.Equal(CarrierNoise.Receiver(1e4), D(20, 23).Limit(1e4), .2); /* measured with the Rigol on 2026-12-31 */ Assert.Equal(-126.5, D(20, 24).Limit(4e5), 1.0); Assert.Equal(-123.3, D(-20, -17).Limit(4e5), 1.0); Assert.Equal(-105.5, D(-40, -37).Limit(4e5), 1.0); Assert.Equal(-102.7, D(-40, -37).Limit(1e4), 1.0); Assert.True(D(-40, -37, "RF4").Limit(4e5) < -120);
    }
    [Fact] public void Added_noise_is_half_in_the_phase() { var (f, p, a) = CarrierNoise.Density(Make(0, added: -100)); Assert.Equal(-103, Mean(f, p, 5e4, 9e5), .3); Assert.Equal(-103, Mean(f, a, 5e4, 9e5), .3); }
}
