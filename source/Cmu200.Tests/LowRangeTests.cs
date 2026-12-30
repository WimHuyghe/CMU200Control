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

/// <summary>Spectra below 10 MHz: the program makes them from I/Q records.</summary>
[Collection(TimeTests.Name)] public class LowRangeTests
{
    private static (SimCmu Sim, Meters M) Open(SimDut dut = SimDut.Cable, bool real = false) { var sim = new SimCmu { RealTime = real, Dut = dut }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    private static MeasureSetup Setup(double start, double stop, double rbw = 0) { var s = new MeasureSetup(); s.Sweep.Set(start, stop); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (rbw <= 0, rbw > 0 ? rbw : s.Sweep.Rbw); return s; }
    private static void Tone(Meters m, MeasureSetup s, double f, double level) { (s.Generator.On, s.Generator.Frequency, s.Generator.Level) = (true, f, level); m.Generate(s); }
    /// <summary>The level of the simulated cable, which the spectrum must show.</summary>
    private static double Cable(double f) => -(2.2 + 1.7 * Math.Sqrt(f / 1e9) + .5 * Math.Sin(f / 7.3e7) + .3 * Math.Sin(f / 2.1e8 + 1));

    [Theory, InlineData(100e3, 10e6), InlineData(150e3, 30e6), InlineData(1e6, 1.1e6), InlineData(7e6, 7.2e6), InlineData(9.9e6, 10.4e6), InlineData(100e3, 2.7e9), InlineData(5e6, 50e6), InlineData(9.99e6, 31e6)]
    public void The_points_are_at_equal_distances(double start, double stop)
    {
        foreach (double rbw in new[] { 0.0, 1e4 }) { var w = Setup(start, stop, rbw).Sweep; Assert.True(w.Low); var (x, low) = w.Grid(); Assert.Equal(w.Points, x.Length); Assert.Equal(start, x[0]); Assert.Equal(stop, x[^1], 1.0); if (w.FromRecords) { Assert.Equal(x.Length, low); continue; } Assert.Equal(0, (x.Length - low) % 560); Assert.True(x[low] >= 10e6 && x[low - 1] < 10e6); Assert.InRange(x.Length, 561, 44000); }
    }
    [Fact] public void Above_10_MHz_nothing_changes() { var w = Setup(10e6, 2.7e9).Sweep; Assert.False(w.Low); Assert.Equal(2800, w.Points); Assert.Equal(0, w.Grid().Low); w = Setup(10e6, 30e6, 1e4).Sweep; Assert.False(w.Low); }
    [Fact] public void The_filter_for_emissions_needs_records()
    {
        var w = Setup(10e6, 30e6, 9e3).Sweep; Assert.True(w.FromRecords); Assert.Equal(9e3, w.UsedRbw); w.Set(20e6, 40e6); Assert.False(w.Low); Assert.Equal(1e4, w.UsedRbw); w.Set(150e3, 30e6); Assert.Equal(9e3, w.UsedRbw); w.Set(5e6, 100e6); Assert.True(w.Low); Assert.False(w.FromRecords); Assert.Equal(1e4, w.UsedRbw);
    }
    [Theory, InlineData(1e3), InlineData(2e4), InlineData(1e5), InlineData(1e6), InlineData(29.9e6)] public void The_narrowest_filters_fit_in_a_record(double span) { var w = Setup(1e5, 1e5 + span, 10).Sweep; Assert.True(w.UsedRbw >= 20); var p = w.Records(); Assert.True(p.Window <= p.Samples && p.Samples <= 32768); }
    [Theory, InlineData(100e3), InlineData(153e3), InlineData(700e3), InlineData(1.51e6), InlineData(2.27e6), InlineData(3.65e6), InlineData(7.1e6), InlineData(9.95e6)]
    public void A_line_has_the_right_level_and_place(double f)
    {
        var (_, m) = Open(); var s = Setup(100e3, 10e6, 1e4); Tone(m, s, f, -20); var d = m.Spectrum(s); int i = SpectrumAnalysis.MaxIndex(d.Y); Assert.InRange(d.X[i], f - 1e4, f + 1e4); Assert.Equal(-20 + Cable(f), d.Y[i], .6);
        // and with a narrow span, where one record is enough
        s.Sweep.Set(f - 2e4, f + 2e4); s.Sweep.AutoRbw = true; d = m.Spectrum(s); i = SpectrumAnalysis.MaxIndex(d.Y); Assert.Equal(f, SpectrumAnalysis.Vertex(d.X, d.Y, i).X, 100.0); Assert.Equal(-20 + Cable(f), d.Y[i], .3);
    }
    [Theory, InlineData(1e3), InlineData(1e4), InlineData(9e3), InlineData(1e5)] public void The_filter_is_as_wide_as_its_name(double rbw)
    {
        var (_, m) = Open(); var s = Setup(5e6 - 6 * rbw, 5e6 + 6 * rbw, rbw); s.Sweep.FixedParts = 1; (s.Sweep.AutoDetector, s.Sweep.Detector) = (false, Detector.Rms); Tone(m, s, 5e6, -20); var d = m.Spectrum(s); Assert.Equal(rbw, d.Rbw); double top = d.Y.Max(), down = rbw == 9e3 ? 6 : 3; int a = Array.FindIndex(d.Y, v => v > top - down), b = Array.FindLastIndex(d.Y, v => v > top - down); Assert.InRange((d.X[b] - d.X[a]) / rbw, .93, 1.07);
        // far away there is nothing of the line, only noise
        Assert.True(d.Y[0] < top - 50, $"{d.Y[0]:0.0} {top:0.0}");
    }
    [Fact] public void The_noise_is_the_same_on_both_sides_of_10_MHz()
    {
        var (_, m) = Open(SimDut.NoiseSource); var s = Setup(2e6, 40e6, 1e4); (s.Sweep.AutoDetector, s.Sweep.Detector) = (false, Detector.Rms); var d = m.Spectrum(s); double Mean(double lo, double hi) => 10 * Math.Log10(d.X.Zip(d.Y).Where(p => p.First > lo && p.First < hi).Average(p => Math.Pow(10, p.Second / 10))); Assert.Equal(Mean(11e6, 18e6), Mean(6e6, 9e6), 1.0); Assert.DoesNotContain(d.Y, double.IsNaN);
        // and in dB per hertz with every filter, also the one of 9 kHz
        foreach (double rbw in new[] { 9e3, 3e4 }) { s = Setup(5e6, 8e6, rbw); (s.Sweep.AutoDetector, s.Sweep.Detector) = (false, Detector.Rms); d = m.Spectrum(s); Assert.Equal(Mean(5e6, 8e6) - 10 * Math.Log10(SpectrumAnalysis.NoiseWidth(rbw)), SpectrumAnalysis.BandPower(d.X, d.Y, 5.5e6, 7.5e6, d.Rbw) - 63, .5); }
    }
    [Fact] public void The_edges_of_the_records_are_not_visible() { var (_, m) = Open(SimDut.NoiseSource); var s = Setup(1e6, 9e6, 5e4); (s.Sweep.AutoDetector, s.Sweep.Detector) = (false, Detector.Rms); double[]? sum = null; for (int i = 0; i < 40; i++) { var d = m.Spectrum(s); sum ??= new double[d.Y.Length]; for (int k = 0; k < sum.Length; k++) sum[k] += Math.Pow(10, d.Y[k] / 10) / 40; } var l = sum!.Select(v => 10 * Math.Log10(v)).ToArray(); double mean = l.Average(); Assert.All(l, v => Assert.InRange(v, mean - 1.6, mean + 1.6 + 1.5 /* the correction at 1 MHz also lifts the noise */)); }
    [Theory, InlineData(200e3), InlineData(4.2e6), InlineData(9.6e6), InlineData(12e6), InlineData(900e6)] public void A_line_is_visible_in_the_whole_range(double f)
    {
        var (_, m) = Open(); var s = Setup(100e3, 2.7e9); Tone(m, s, f, -10); var d = m.Spectrum(s); Assert.Equal(Detector.Peak, d.Detector); int i = SpectrumAnalysis.MaxIndex(d.Y); double step = d.X[1] - d.X[0]; Assert.InRange(d.X[i], f - step, f + step); Assert.Equal(-10 + Cable(f), d.Y[i], 1.0);
    }
    [Fact] public void A_strong_signal_raises_the_level_setting() { var (_, m) = Open(); var s = Setup(100e3, 10e6); Tone(m, s, 3e6, 10); var d = m.Spectrum(s); Assert.True(d.Level >= 10); Assert.Equal(10 + Cable(3e6), d.Y.Max(), .7); Tone(m, s, 3e6, -50); m.Spectrum(s); d = m.Spectrum(s); Assert.True(d.Level <= -20, $"{d.Level}"); Assert.Equal(-50 + Cable(3e6), d.Y.Max(), 1.5); }
    [Fact] public void A_level_that_is_too_low_is_told() { var (_, m) = Open(); var s = Setup(100e3, 10e6); s.Input.AutoLevel = false; s.Input.Level = -30; Tone(m, s, 3e6, 10); Assert.True(m.Spectrum(s).State.HasFlag(InputState.Overload)); }
    [Theory, InlineData("RF2", -20), InlineData("RF4", -40), InlineData("RF4", -14), InlineData("RF1", 0)]
    public void Every_input_has_its_own_correction(string input, double dbm)
    {
        var (_, m) = Open(); var s = Setup(100e3, 10e6); s.Input.Connector = input; foreach (double f in new[] { 300e3, 1e6, 9e6 }) { Tone(m, s, f, dbm); var d = m.Spectrum(s); d = m.Spectrum(s); Assert.Equal(dbm + Cable(f), d.Y.Max(), .7); s.Power.Frequency = s.Signal.Center = f; s.Power.Mode = PowerMode.Selective; s.Power.Bandwidth = 1e4; Assert.Equal(dbm + Cable(f), m.Power(s).Dbm, .5); }
    }
    [Fact] public void RF4_has_two_signal_paths()
    {
        Assert.Equal(0, LowRange.Loss("RF4", 9e6, 11e6, -5)); Assert.InRange(LowRange.Loss("RF4", 1e6, 1e6, -10) - LowRange.Loss("RF4", 1e6, 1e6, -5), 1, 1.3); Assert.Equal(LowRange.Loss("RF4", 9e6, 9e6, -40), LowRange.Loss("RF4", 9e6, 9e6, 0)); Assert.Equal(LowRange.Loss("RF2", 1e6, 1e6, -40), LowRange.Loss("RF2", 1e6, 1e6, 10));
        foreach (string c in new[] { "RF1", "RF2", "RF4" }) foreach (double l in new[] { -40.0, -5 }) for (double f = 1e5; f < 9e6; f *= 1.05) Assert.InRange(LowRange.Loss(c, f, f, l) - LowRange.Loss(c, f * 1.05, f * 1.05, l), -.12, .5);
    }
    [Fact] public void Power_and_signal_have_the_same_correction()
    {
        var (_, m) = Open(); var s = Setup(100e3, 10e6); Tone(m, s, 300e3, -20); s.Signal.Center = 300e3; var r = m.Signal(s).Record; Assert.Equal(-20 + Cable(300e3), IqAnalysis.Average(r), .5);
    }
    [Fact] public void Tables_for_the_loss_count_too() { var (_, m) = Open(); var s = Setup(100e3, 10e6); s.Corrections = [new() { Name = "a", Connector = s.Input.Connector, F = [1e5, 1e7], Loss = [3, 3] }]; Tone(m, s, 2e6, -20); Assert.Equal(-17 + Cable(2e6), m.Spectrum(s).Y.Max(), .6); }
    [Fact] public void The_time_is_known_and_a_stop_works()
    {
        var (_, m) = Open(real: true); var s = Setup(100e3, 2.7e9, 1e5); var l = new List<SweepProgress>(); using var stop = new CancellationTokenSource(); Assert.True(s.Sweep.Seconds > 1); Assert.ThrowsAny<OperationCanceledException>(() => m.Spectrum(s, stop.Token, p => { l.Add(p); if (p.Y != null) stop.Cancel(); })); var q = l.Last(); Assert.NotNull(q.Y); Assert.InRange(q.Got, 1, q.Y!.Length - 1); Assert.True(double.IsNaN(q.Y[q.Got]) && !double.IsNaN(q.Y[q.Got - 1])); Assert.StartsWith("Record", q.Stage);
    }
    [Fact] public void A_table_begins_at_150_kHz() { var (_, m) = Open(SimDut.Antenna); var t = RangeTable.Examples().Single(q => q.Name.StartsWith("Mains")); Assert.Equal("", t.Fault()); Assert.Equal(150e3, t.Ranges[0].Start); var r = m.Ranges(new MeasureSetup(), t); Assert.All(r.Curves, c => Assert.Equal(9e3, c.Rbw)); Assert.Equal(150e3, r.Curves[0].X[0]); Assert.Contains(r.Curves, c => c.X[^1] > 29.9e6); }
    [Fact] public void Harmonics_of_a_transmitter_for_the_short_wave() { var (_, m) = Open(); var s = Setup(100e3, 100e6); Tone(m, s, 7.05e6, 0); var h = m.Harmonics(s, 7.05e6, 3, 1e5); Assert.Equal(3, h.Count); Assert.Equal(7.05e6, h[0].Frequency, 200.0); Assert.Equal(Cable(7.05e6), h[0].Dbm, .5); Assert.InRange(h[1].Dbm - h[0].Dbm, -39.5, -36.5); Assert.InRange(h[2].Dbm - h[0].Dbm, -48, -44); }
    [Fact] public void A_carrier_on_the_short_wave_is_found() { var (_, m) = Open(); var s = Setup(100e3, 2.7e9); Tone(m, s, 3.65e6, 0); var t = new RangeTable { Name = "a", Unit = RangeUnit.Dbc, Skip = 1e5, Ranges = [new() { Start = 1e6, Stop = 30e6, Rbw = 1e4, Limit = -43, LimitEnd = -43 }] }; var r = m.Ranges(s, t); Assert.Equal(3.65e6, r.Carrier, 500.0); Assert.Equal(Cable(3.65e6), r.CarrierLevel, .7); }
    // ------------------------------------------------------------ generator and response
    private static ResponseData Response(Meters m, MeasureSetup s, double a, double b, double level, SimDut dut = SimDut.Cable) { s.Response = new() { Start = a, Stop = b, Log = true, Points = 80, Level = level, Bandwidth = 1e5, Factor = s.Response.Factor, Offset = s.Response.Offset }; double[] x = s.Response.Grid(); var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = level }; m.Response(s, d, default, () => { }); return d; }
    [Theory, InlineData("RF2", -10), InlineData("RF2", -50), InlineData("RF4", -20), InlineData("RF4", 0), InlineData("RF1", 0)] public void A_response_begins_at_100_kHz(string input, double level)
    {
        var (_, m) = Open(); var s = Setup(100e3, 10e6); s.Input.Connector = input; var d = Response(m, s, 100e3, 100e6, level); Assert.Equal(100e3, d.X[0]); Assert.All(d.X.Zip(d.Dbm), q => Assert.Equal(level + Cable(q.First), q.Second, .35));
    }
    [Fact] public void A_weak_response_is_measured_with_a_lower_level_setting() { var (_, m) = Open(SimDut.Amplifier); var s = Setup(100e3, 10e6); var d = Response(m, s, 1e6, 100e6, -20); Assert.All(d.X.Zip(d.Dbm), q => Assert.Equal(-20 + Cable(q.First) + 20 - 10 * Math.Log10(1 + Math.Pow(3e7 / q.First, 4)), q.Second, .6)); }
    [Fact] public void The_generator_gives_the_level_that_was_typed()
    {
        var (_, m) = Open(); var s = Setup(100e3, 10e6); Tone(m, s, 100e3, -20); Assert.Equal(-17.6, m.Unit.Num("SOUR:RFG:TX:LEV?"), .01); Assert.Equal(-20, m.ReadGenerator(s.Generator, s).Level); Assert.Equal(-17.6, m.ReadGenerator(s.Generator).Level, .01); s.Power.Mode = PowerMode.Selective; (s.Power.Frequency, s.Power.Bandwidth) = (100e3, 1e4); Assert.Equal(-20 + Cable(100e3), m.Power(s).Dbm, .3);
        Tone(m, s, 300e3, -20); Assert.Equal(-20, m.Unit.Num("SOUR:RFG:TX:LEV?"), .01); Assert.Contains("range of this output", Assert.Throws<CmuException>(() => Tone(m, s, 100e3, 12)).Message);
    }
    [Theory, InlineData(100e3, 1e5, 2e4), InlineData(100e3, 1e3, 1e3), InlineData(1e6, 1e6, 2e5), InlineData(9.9e6, 1e6, 1e6), InlineData(10e6, 1e6, 1e6), InlineData(1e9, 1e6, 1e6)] public void The_receiver_stays_away_from_0_Hz(double f, double wanted, double used) => Assert.Equal(used, LowRange.Bandwidth(f, wanted));
    [Fact] public void Behind_a_mixer_nothing_is_measured_below_100_kHz() { var (_, m) = Open(SimDut.Mixer); var s = Setup(100e3, 10e6); s.Response.Offset = -8e8; var d = Response(m, s, 800.05e6, 801e6, -20); Assert.All(d.X.Zip(d.Dbm), q => Assert.Equal(q.First - 8e8 < 1e5 - 1, double.IsNaN(q.Second))); Assert.Contains(d.Dbm, double.IsNaN); Assert.True(double.IsFinite(d.Dbm[^1])); }
    [Fact] public void A_direct_connection_is_judged_when_the_whole_range_is_low() { double[] x = [.. Enumerable.Range(0, 50).Select(i => 1e5 + 1e5 * i)], y = [.. x.Select((_, i) => i == 20 ? -9.0 : -.5)]; Assert.Equal(9, DirectCheck.Judge(x, y)!.Most, 6); double[] wide = [.. x, .. Enumerable.Range(1, 50).Select(i => 2e7 * i)]; Assert.Equal(.5, DirectCheck.Judge(wide, [.. y, .. Enumerable.Repeat(-.5, 50)])!.Most, 6); }
    /// <summary>Any curve can come from a measurement: flat, noisy, with only a small fall, with one low point, or a few points long. The analysis may say that it does not know, but it may not fail.</summary>
    [Fact] public void No_curve_makes_the_analysis_fail()
    {
        var r = new Random(7); var wrong = new List<string>(); for (int round = 0; round < 20000; round++)
        {
            int n = r.Next(5) switch { 0 => r.Next(1, 8), 1 => r.Next(8, 30), _ => r.Next(30, 202) }; double a = 1e5 * Math.Pow(10, 3 * r.NextDouble()), b = a * (1 + Math.Pow(10, 3 * r.NextDouble() - 1)), noise = Math.Pow(10, 2.5 * r.NextDouble() - 1.7), depth = 80 * Math.Pow(r.NextDouble(), 2), order = 1 + r.Next(6), at = r.NextDouble(); int shape = r.Next(6); double[] x = [.. Enumerable.Range(0, n).Select(i => a + (b - a) * i / Math.Max(1, n - 1))];
            double Y(double t) => shape switch { 0 => 0, 1 => -Math.Min(depth, 10 * Math.Log10(1 + Math.Pow(t / at, 2 * order))), 2 => -Math.Min(depth, 10 * Math.Log10(1 + Math.Pow(at / Math.Max(t, 1e-3), 2 * order))), 3 => -Math.Min(depth, 10 * Math.Log10(1 + Math.Pow(10 * Math.Abs(t - at), 2 * order))), 4 => -depth / (1 + Math.Pow(20 * (t - at), 2)), _ => -depth * t }; double[] y = [.. x.Select(f => Y((f - a) / (b - a)) + noise * (r.NextDouble() + r.NextDouble() - 1))]; if (r.Next(10) == 0) y[r.Next(n)] -= 40; if (r.Next(10) == 0) for (int i = r.Next(n); i < n; i++) y[i] = double.NaN;
            var k = new DeviceKnown { Kind = r.Next(2) == 0 ? DeviceKind.Automatic : (DeviceKind)r.Next(Enum.GetValues<DeviceKind>().Length), Edge = new[] { 1.0, 3, 6, 10 }[r.Next(4)], Frequency = r.Next(3) == 0 ? a + (b - a) * r.NextDouble() : 0, Bandwidth = r.Next(3) == 0 ? (b - a) * r.NextDouble() : 0 };
            try { DeviceAnalysis.Analyze(x, y, k); ResponseAnalysis.Filter(x, y); } catch (Exception e) { wrong.Add($"round {round}, shape {shape}, {n} points, {k.Kind}, edge {k.Edge}: {e.Message} {e.StackTrace!.Split('\n')[0].Trim()}"); }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong:\n" + string.Join("\n", wrong.Take(12)));
    }
}
