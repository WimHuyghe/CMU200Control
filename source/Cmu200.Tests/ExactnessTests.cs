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

/// <summary>Distortion, the average power of modulated signals, wide filters below 10 MHz, and the calibration of the own unit.</summary>
[Collection(TimeTests.Name)] public class ExactnessTests
{
    private static (SimCmu Sim, Meters M) Open(SimDut dut = SimDut.Cable) { var sim = new SimCmu { RealTime = false, Dut = dut }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    /// <summary>A spectrum with noise at −90 dBm and lines with the shape of the filter.</summary>
    private static (double[] X, double[] Y) Lines(double rbw, params (double F, double Dbm)[] l)
    {
        var r = new Random(5); int n = 5000; double[] x = [.. Enumerable.Range(0, n).Select(i => 1e6 + i * 1e4)], y = new double[n]; for (int i = 0; i < n; i++) { double p = Math.Pow(10, -9 + .05 * (r.NextDouble() - .5)); foreach (var (f, d) in l) { double u = (x[i] - f) / rbw; p += Math.Pow(10, d / 10 - 1.204 * u * u); } y[i] = 10 * Math.Log10(p); } return (x, y);
    }
    [Fact] public void The_total_distortion_is_the_voltage_of_all_harmonics()
    {
        // −40 dBc is 1 % and −46.02 dBc is 0.5 %: together 1.118 %
        var (x, y) = Lines(3e4, (5e6, -10), (10e6, -50), (15e6, -56.02)); var d = SpectrumAnalysis.Harmonics(x, y, y, 3e4, true, 5)!; Assert.Equal(5, d.Lines.Count); Assert.Equal(-40, d.Lines[1].Dbc, .1); Assert.Equal(-46, d.Lines[2].Dbc, .15); Assert.True(d.Lines[3].Weak && d.Lines[4].Weak); Assert.Equal(1.118, SpectrumAnalysis.Thd(d.Lines), .02); Assert.Equal(1, SpectrumAnalysis.Percent(-40), 6);
        Assert.Equal(10e6, d.Lines[1].X, 2e4); Assert.Equal(-50, d.Lines[1].Y, .1); /* the arrow stands on the line of the curve */ Assert.True(d.ThdN >= 20 * Math.Log10(SpectrumAnalysis.Thd(d.Lines) / 100) - .01, $"{d.ThdN}");
        // another line belongs to THD+N and not to THD
        (x, y) = Lines(3e4, (5e6, -10), (10e6, -50), (15e6, -56.02), (12.3e6, -40)); var e = SpectrumAnalysis.Harmonics(x, y, y, 3e4, true, 5)!; Assert.Equal(SpectrumAnalysis.Thd(d.Lines), SpectrumAnalysis.Thd(e.Lines), .02); Assert.Equal(-29.8, e.ThdN, .5); Assert.Equal(-30, e.Others, .5);
    }
    [Fact] public void Noise_of_a_wide_spectrum_adds_up()
    {
        // 25000 steps of 20 kHz with a noise of -82 dBm each are together 43.7 dB more
        var rnd = new Random(3); int n = 25000; var x = new double[n]; var y = new double[n]; for (int i = 0; i < n; i++) { x[i] = 1e5 + i * 2e4; double p = 0; for (int k = 0; k < 10; k++) p -= Math.Log(1 - rnd.NextDouble()) / 10; y[i] = -82 + 10 * Math.Log10(p); }
        void Line(double f, double dbm) { for (int i = 0; i < n; i++) { double v = dbm - 12.04 * Math.Pow((x[i] - f) / 2e4, 2); if (v > y[i]) y[i] = v; } } Line(50e6, 0); Line(100e6, -50); Line(64e6, -53); var d = SpectrumAnalysis.Harmonics(x, y, y, 2e4, false, 5)!;
        Assert.Equal(-38.3, d.Noise, .3); Assert.Equal(-53, d.Others, 1.5); Assert.Equal(SpectrumAnalysis.Log(SpectrumAnalysis.Lin(d.Noise) + SpectrumAnalysis.Lin(d.Others) + SpectrumAnalysis.Lin(-50)), d.ThdN, .3);
        // the spread of the noise tells how much the peak detector reads too high: the more values in one point, the more
        double Peak(int values) { var q = new double[20000]; for (int i = 0; i < q.Length; i++) { double m = 0; for (int k = 0; k < values; k++) m = Math.Max(m, -Math.Log(1 - rnd.NextDouble())); q[i] = 10 * Math.Log10(m); } return SpectrumAnalysis.PeakOverRms(q); } double a = Peak(5), b = Peak(30), c = Peak(1000); Assert.True(a < b && b < c && a >= 4.5 && c <= 8.5, $"{a:0.0} {b:0.0} {c:0.0}");
    }
    [Fact] public void Harmonics_in_the_noise_do_not_count() { var (x, y) = Lines(3e4, (5e6, -10)); var d = SpectrumAnalysis.Harmonics(x, y, y, 3e4, true, 5)!; Assert.All(d.Lines.Skip(1), h => Assert.True(h.Weak)); Assert.True(double.IsNaN(SpectrumAnalysis.Thd(d.Lines))); (x, y) = Lines(3e4); Assert.Null(SpectrumAnalysis.Harmonics(x, y, y, 3e4, true, 5)); }
    [Theory, InlineData(0.0), InlineData(80.0)] public void The_selective_power_is_the_average_of_a_modulated_signal(double depth)
    {
        // the unit gives the power of one moment: with AM of 1 kHz it jumped 6 dB
        var (_, m) = Open(); var s = new MeasureSetup(); (s.Generator.On, s.Generator.Frequency, s.Generator.Level) = (true, 4e8, -20); if (depth > 0) (s.Generator.Modulation, s.Generator.AmDepth, s.Generator.ModFrequency) = (Modulation.Am, depth, 1000); m.Generate(s); s.Power.Mode = PowerMode.Selective; s.Power.Frequency = 4e8; s.Power.Bandwidth = 1e6; s.Power.Averages = 1; Assert.True(s.Power.Averaging);
        double[] v = [.. Enumerable.Range(0, 8).Select(_ => m.Power(s).Dbm)]; Assert.True(v.Max() - v.Min() < .5, $"{v.Min()} to {v.Max()}"); s.Power.Momentary = true; Assert.False(s.Power.Averaging); double one = m.Power(s).Dbm; if (depth == 0) Assert.Equal(v.Average(), one, .3);
    }
    [Theory, InlineData(3e5), InlineData(1e6)] public void A_wide_filter_below_10_MHz_gives_a_smooth_noise(double rbw)
    {
        // the parts of 1.7 MHz with their own shape stood in the curve as scallops of 2 to 3 dB
        var (_, m) = Open(SimDut.Nothing); var s = new MeasureSetup(); s.Sweep.Set(1e6, 9.9e6); (s.Sweep.AutoRbw, s.Sweep.Rbw, s.Sweep.AutoDetector, s.Sweep.Detector) = (false, rbw, false, Detector.Rms); double[]? sum = null; for (int i = 0; i < 12; i++) { var y = m.Spectrum(s).Y; sum ??= new double[y.Length]; for (int k = 0; k < y.Length; k++) sum[k] += Math.Pow(10, y[k] / 10) / 12; }
        double[] db = [.. sum!.Select(v => 10 * Math.Log10(v))]; int w = db.Length / 40; double[] part = [.. Enumerable.Range(2, 36).Select(i => db[(i * w)..((i + 1) * w)].Average())]; for (int i = 1; i < part.Length; i++) Assert.True(Math.Abs(part[i] - part[i - 1]) < 1, $"step {part[i] - part[i - 1]:0.0} dB at part {i}");
    }
    [Fact] public void The_own_unit_can_be_calibrated_below_10_MHz()
    {
        var (_, m) = Open(); double last = 0; var c = m.CalibrateLow("RF1", "RF1", p => { Assert.True(p >= last); last = p; }); Assert.Equal(LowRange.CalPoints.Length, c.F.Length); Assert.Equal(1, last, 6); Assert.All(c.Db, v => Assert.InRange(v, -2, 2)); var (_, none) = Open(SimDut.Nothing); Assert.Throws<CmuException>(() => none.CalibrateLow("RF3", "RF2")); using var stop = new CancellationTokenSource(); stop.Cancel(); Assert.Throws<OperationCanceledException>(() => m.CalibrateLow("RF2", "RF2", null, stop.Token));
    }
    [Fact] public void All_levels_that_the_automatic_can_choose()
    {
        var (_, m) = Open(); var s = new MeasureSetup(); s.Sweep.Set(1e8, 2e8); var l = m.SpectrumLevels(s); Assert.True(l.Length > 5); for (int i = 1; i < l.Length; i++) Assert.True(l[i] > l[i - 1]); foreach (double g in new[] { -60.0, -30, -12, 0 }) { (s.Generator.On, s.Generator.Frequency, s.Generator.Level) = (true, 1.5e8, g); m.Generate(s); for (int i = 0; i < 6; i++) { var d = m.Spectrum(s); Assert.Contains(l, v => Math.Abs(v - d.Level) < .06); } }
    }
    [Fact] public void A_signal_in_the_noise_is_seen_also_when_the_noise_slopes() { var r = new Random(2); double[] y = [.. Enumerable.Range(0, 1000).Select(i => -100 + 12 * i / 1000.0 + r.NextDouble())]; Assert.Empty(SpectrumAnalysis.Stands(y, 10)); y[400] += 15; Assert.Equal([400], SpectrumAnalysis.Stands(y, 10)); }
    [Fact] public void A_reserve_puts_the_level_setting_higher() { var (_, m) = Open(); var s = new MeasureSetup(); s.Sweep.Set(1e8, 2e8); (s.Generator.On, s.Generator.Frequency, s.Generator.Level) = (true, 1.5e8, -10); m.Generate(s); double At(double reserve) { s.Reserve = reserve; double v = 0; for (int i = 0; i < 6; i++) v = m.Spectrum(s).Level; return v; } double a = At(0), b = At(Meters.Clean - 2); Assert.InRange(b - a, 5, 20); Assert.True(b >= -12.5 + Meters.Clean - 1, $"{a} and {b}"); }

    [Fact]
    public void The_return_loss_gives_only_the_limits_of_the_impedance()
    {
        foreach (double z in new[] { 5.0, 33, 50.5, 75, 200, 2000 }) { double rl = -20 * Math.Log10(Math.Abs((z - 50) / (z + 50))); var (lo, hi) = ResponseAnalysis.ImpedanceLimits(rl); Assert.InRange(z, lo * .999999, hi * 1.000001); Assert.Equal(2500, lo * hi, 6); Assert.True(Math.Abs(z - lo) < 1e-6 * z || Math.Abs(z - hi) < 1e-6 * z); /* a resistor is exactly one of the two */ }
        foreach (var (r, x) in new[] { (30.0, 40.0), (50, -60), (0, 70), (120, 15) }) { double rl = -10 * Math.Log10(((r - 50) * (r - 50) + x * x) / ((r + 50) * (r + 50) + x * x)); var (lo, hi) = ResponseAnalysis.ImpedanceLimits(rl); Assert.InRange(Math.Sqrt(r * r + x * x), lo, hi); }
        var exact = ResponseAnalysis.ImpedanceLimits(14); var bridge = ResponseAnalysis.ImpedanceLimits(14, 30); Assert.True(bridge.Low < exact.Low && bridge.High > exact.High); var open = ResponseAnalysis.ImpedanceLimits(0, 20); Assert.True(open.Low > 0 && open.High < 1e8);
    }
}
