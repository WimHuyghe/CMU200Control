// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;
using Xunit.Abstractions;

namespace Cmu200.Tests;

public class SignalAnalysisTests(ITestOutputHelper log)
{
    private const double Fs = 400e3, F0 = 169.62e6, Two = 2 * Math.PI; private static readonly Random R = new(7);
    private static double Gauss() => Math.Sqrt(-2 * Math.Log(1 - R.NextDouble())) * Math.Cos(Two * R.NextDouble());
    /// <summary>A record with a signal of 0.1 V, noise and the given offset from the center.</summary>
    private static IqRecord Make(Func<int, double, (double A, double P)> z, double offset = 1200, double noise = 3e-4, int n = 16384, double level = .1) { double[] i = new double[n], q = new double[n]; for (int k = 0; k < n; k++) { var (a, p) = z(k, k / Fs); p += Two * offset * k / Fs; i[k] = level * a * Math.Cos(p) + noise * Gauss(); q[k] = level * a * Math.Sin(p) + noise * Gauss(); } return new(i, q, Fs, 200e3, F0, DateTime.Now); }
    private static double[] Bits(double rate, double dev, int n, double soft = .15) { var bits = Enumerable.Range(0, (int)(n / Fs * rate) + 3).Select(_ => R.Next(2) * 2 - 1).ToArray(); var p = new double[n]; double sum = 0, f = bits[0]; for (int k = 0; k < n; k++) { double goal = bits[(int)(k / Fs * rate)]; f += (goal - f) * Math.Min(1, rate / Fs / soft); sum += Two * dev * f / Fs; p[k] = sum; } return p; }
    private SignalReport Go(IqRecord r, SignalKnown? k = null) { var s = SignalAnalysis.Analyze(r, k ?? new()); log.WriteLine($"{s.Kind} (looks like {s.Guess}), {s.Frequency:0.0} Hz, {s.Power:0.00} dBm, {s.Certainty}"); foreach (var f in s.Findings) log.WriteLine($"   {f.Name} = {f.Value:G6} {f.Unit}   {f.Remark}"); foreach (var c in s.Checks) log.WriteLine($"   {(c.Ok ? "ok" : "??")} {c.Text}"); return s; }
    private static readonly double Dbm = IqAnalysis.Dbm(.1, 0);

    [Fact] public void Carrier() { var s = Go(Make((_, _) => (1, 0))); Assert.Equal(SignalKind.Carrier, s.Guess); Assert.Equal(F0 + 1200, s.Frequency, 1.0); Assert.Equal(Dbm, s.Power, .2); Assert.Equal(Certainty.High, s.Certainty); }
    [Fact] public void Noise_of_an_oscillator_is_no_modulation() { double p = 0; var walk = Enumerable.Range(0, 16384).Select(_ => p += .0015 * Gauss()).ToArray(); var s = Go(Make((k, _) => (1, walk[k]))); Assert.Equal(SignalKind.Carrier, s.Guess); Assert.Equal(Certainty.High, s.Certainty); }
    [Theory, InlineData(5), InlineData(50), InlineData(95)] public void Am(double m) { var s = Go(Make((_, t) => (1 + m / 100 * Math.Sin(Two * 1000 * t), 0)), new() { Frequency = F0 + 1200, Rate = 1000 }); Assert.Equal(SignalKind.Am, s.Guess); Assert.Equal(m, s["Modulation depth"]!.Value, m * .06 + .5); Assert.Equal(1000, s["Modulation frequency"]!.Value, 5.0); Assert.Equal(Certainty.High, s.Certainty); }
    [Theory, InlineData(200, 1000, 3e-4), InlineData(3000, 1000, 3e-4), InlineData(25000, 5000, 3e-4), InlineData(10000, 2000, 5e-3), InlineData(10000, 2000, 3e-4)] public void Fm(double dev, double rate, double noise) { var s = Go(Make((_, t) => (1, dev / rate * Math.Sin(Two * rate * t)), noise: noise)); Assert.Equal(SignalKind.Fm, s.Guess); Assert.Equal(dev, s["Deviation"]!.Value, dev * .06); Assert.Equal(rate, s["Modulation frequency"]!.Value, rate * .01); Assert.Equal(F0 + 1200, s.Frequency, 60.0); }
    [Fact] public void Pm_as_the_user_knows() { var s = Go(Make((_, t) => (1, .8 * Math.Sin(Two * 2000 * t))), new() { Kind = SignalKind.Pm, Rate = 2000 }); Assert.Equal(.8, s["Phase deviation"]!.Value, .03); Assert.Equal(Certainty.High, s.Certainty); }
    [Theory, InlineData(4800, 2400), InlineData(2400, 4500), InlineData(19200, 9600)] public void Fsk_with_random_bits(double rate, double dev) { var p = Bits(rate, dev, 16384); var s = Go(Make((k, _) => (1, p[k]))); Assert.Equal(SignalKind.Fsk, s.Guess); Assert.Equal(dev, s["Deviation"]!.Value, dev * .12); Assert.Equal(rate, s["Symbol rate"]!.Value, rate * .02); Assert.Equal(F0 + 1200, s.Frequency, dev * .15); }
    [Fact] public void Pulses() { var s = Go(Make((_, t) => (t % 2e-3 < 5e-4 ? 1 : 1e-3, 0)), new() { Rate = 500 }); Assert.Equal(SignalKind.Pulses, s.Guess); Assert.Equal(5e-4, s["Pulse width"]!.Value, 1e-5); Assert.Equal(500, s["Repetition rate"]!.Value, 2.0); Assert.Equal(Dbm, s["Power while on"]!.Value, .3); Assert.Equal(F0 + 1200, s.Frequency, 20.0); }
    [Fact] public void Two_carriers() { var r = Make((_, t) => (1, 0)); var q = Make((_, t) => (.8, Two * 9000 * t)); var s = Go(r with { I = [.. r.I.Zip(q.I, (a, b) => a + b)], Q = [.. r.Q.Zip(q.Q, (a, b) => a + b)] }); Assert.Equal(SignalKind.TwoTones, s.Guess); Assert.Equal(9000, s["Distance"]!.Value, 20.0); Assert.Equal(1.94, s["Difference in level"]!.Value, .5); }
    [Fact] public void Wideband() { var raw = Make((_, _) => (0, 0), 0, .1); var r = SignalAnalysis.Isolate(raw, F0, 25e3); var w = Make((_, _) => (0, 0), 0, 2e-4); var s = Go(r with { Bandwidth = 200e3, I = [.. r.I.Zip(w.I, (a, b) => a + b)], Q = [.. r.Q.Zip(w.Q, (a, b) => a + b)] }); Assert.Equal(SignalKind.Wideband, s.Guess); Assert.InRange(s["Occupied bandwidth"]!.Value, 46e3, 53e3); Assert.Equal(F0, s.Frequency, 1500.0); }
    [Fact] public void Only_noise() { var s = Go(Make((_, _) => (0, 0), 0, 1e-4), new() { Frequency = F0 }); Assert.Equal(SignalKind.Wideband, s.Guess); Assert.NotEqual(Certainty.High, s.Certainty); }
    [Fact] public void Weak_signal_beside_a_strong_one() { var strong = Make((_, _) => (1, 0), 60e3); var weak = Make((_, t) => (.01 * (1 + .6 * Math.Sin(Two * 800 * t)), 0), -20e3, 2e-5); var r = strong with { I = [.. strong.I.Zip(weak.I, (a, b) => a + b)], Q = [.. strong.Q.Zip(weak.Q, (a, b) => a + b)] }; var s = Go(r, new() { Frequency = F0 - 20e3, Bandwidth = 5e3 }); Assert.Equal(SignalKind.Am, s.Guess); Assert.Equal(60, s["Modulation depth"]!.Value, 8.0); Assert.Equal(F0 - 20e3, s.Frequency, 20.0); }
    [Fact] public void Tells_when_the_user_is_wrong() { var s = Go(Make((_, t) => (1 + .5 * Math.Sin(Two * 1000 * t), 0)), new() { Kind = SignalKind.Fsk }); Assert.Equal(SignalKind.Am, s.Guess); Assert.Equal(Certainty.Low, s.Certainty); s = Go(Make((_, t) => (1, 0)), new() { Frequency = F0 + 40e3 }); Assert.Contains(s.Checks, c => !c.Ok && c.Text.Contains("strongest one is 38.8 kHz below")); }
}

public class DeviceAnalysisTests(ITestOutputHelper log)
{
    private static readonly double[] X = Cmu.Axis(100e6, 900e6, 401); private static readonly Random R = new(3); private static double[] Curve(Func<double, double> g, double noise = .02) => [.. X.Select(f => g(f) + noise * (R.NextDouble() - .5) * 3)];
    private static double Pole(double f, double fc, int n) => -10 * Math.Log10(1 + Math.Pow(f / fc, 2 * n)); private static double Band(double f, double f0, double bw, int n, double max = 60) => Math.Max(-max, -10 * Math.Log10(1 + Math.Pow(Math.Abs((f / f0 - f0 / f) * f0 / bw), 2 * n)));
    private DeviceResult Go(double[] y, DeviceKnown? k = null) { var r = DeviceAnalysis.Analyze(X, y, k ?? new())!; log.WriteLine($"{r.Kind}, ref {r.Reference:0.00} dB, {r.Low / 1e6:0.0} to {r.High / 1e6:0.0} MHz, center {r.Center / 1e6:0.0}, ripple {r.Ripple:0.00}, attenuation {r.Attenuation:0.0}, {r.Certainty}"); foreach (var c in r.Checks) log.WriteLine($"   {(c.Ok ? "ok" : "??")} {c.Text}"); return r; }

    [Fact] public void Band_pass() { var r = Go(Curve(f => -1.5 + Band(f, 434e6, 40e6, 3)), new() { Kind = DeviceKind.BandPass, Frequency = 434e6, Bandwidth = 40e6 }); Assert.Equal(40e6, r.Bandwidth, 2e6); Assert.Equal(434e6, r.Center, 2e6); Assert.Equal(-1.5, r.Reference, .1); Assert.Equal(Certainty.High, r.Certainty); r = Go(Curve(f => -1.5 + Band(f, 434e6, 40e6, 3)), new() { Edge = 1 }); Assert.Equal(DeviceKind.BandPass, r.Kind); Assert.InRange(r.Bandwidth, 28e6, 36e6); }
    [Fact] public void The_known_frequency_chooses_the_pass_band() { var y = Curve(f => 10 * Math.Log10(Math.Pow(10, (-1 + Band(f, 700e6, 30e6, 3)) / 10) + Math.Pow(10, (-6 + Band(f, 300e6, 20e6, 3)) / 10))); Assert.Equal(700e6, Go(y).Center, 2e6); var r = Go(y, new() { Frequency = 300e6 }); Assert.Equal(300e6, r.Center, 2e6); Assert.Equal(20e6, r.Bandwidth, 2e6); Assert.Contains(r.Checks, c => !c.Ok && c.Text.Contains("somewhere else")); }
    [Fact] public void Low_and_high_pass() { var r = Go(Curve(f => -.5 + Pole(f, 400e6, 5))); Assert.Equal(DeviceKind.LowPass, r.Kind); Assert.Equal(400e6, r.High, 5e6); r = Go(Curve(f => -.5 + Pole(400e6, f, 5)), new() { Kind = DeviceKind.HighPass, Frequency = 410e6 }); Assert.Equal(400e6, r.Low, 5e6); Assert.Equal(Certainty.High, r.Certainty); }
    [Fact] public void Low_pass_with_a_second_range() { var r = Go(Curve(f => f > 700e6 && f < 760e6 ? -2 : -.5 + Pole(f, 400e6, 6)), new() { Kind = DeviceKind.LowPass, Frequency = 400e6 }); Assert.Equal(400e6, r.High, 5e6); }
    [Fact] public void Notch() { double N(double f) => -.4 - 35 / (1 + Math.Pow((f - 600e6) / 6e6, 2)); var r = Go(Curve(N)); Assert.Equal(DeviceKind.Notch, r.Kind); Assert.Equal(600e6, r.Center, 2e6); Assert.InRange(r.Attenuation, 30, 36); r = Go(Curve(N), new() { Kind = DeviceKind.Notch, Frequency = 598e6 }); Assert.Equal(Certainty.High, r.Certainty); }
    [Fact] public void Cable_and_attenuator() { var r = Go(Curve(f => -.2 - 9 * Math.Sqrt(f / 1e9))); Assert.Equal(DeviceKind.Flat, r.Kind); Assert.InRange(r.Ripple, 0, .3); r = Go(Curve(_ => -20), new() { Kind = DeviceKind.Flat, Frequency = 500e6 }); Assert.Equal(-20, r.AtKnown, .1); Assert.Equal(Certainty.High, r.Certainty); }
    [Fact] public void Amplifier() { var r = Go(Curve(f => 20 + Band(f, 400e6, 500e6, 2))); Assert.Equal(DeviceKind.Amplifier, r.Kind); Assert.Equal(20, r.Reference, .2); r = Go(Curve(f => -3), new() { Kind = DeviceKind.Amplifier }); Assert.NotEqual(Certainty.High, r.Certainty); }
    [Fact] public void Outside_the_sweep() { var r = Go(Curve(f => -1.5 + Band(f, 434e6, 40e6, 3)), new() { Frequency = 1.2e9 }); Assert.Equal(Certainty.Low, r.Certainty); Assert.Equal((960e6, 1.44e9), new DeviceKnown { Frequency = 1.2e9 }.Sweep()); }
}

[Collection(TimeTests.Name)] public class SweepRules
{
    [Theory, InlineData(280e3, 10), InlineData(281e3, 20), InlineData(2.8e6, 100), InlineData(28e6, 1e3), InlineData(2.69e9, 1e5)] public void Narrowest_resolution(double span, double rbw) => Assert.Equal(rbw, Cmu.SmallestRbw(span));
    [Fact] public void Points_follow_from_span_and_resolution() { var s = new SweepSettings { AutoRbw = false, Rbw = 1e5 }; s.Set(950e6, 1050e6); Assert.Equal((2, 1120), (s.Parts, s.Points)); s.Rbw = 10; Assert.Equal(5e3, s.UsedRbw); s.Set(1e9 - 140e3, 1e9 + 140e3); s.Rbw = 10; Assert.Equal((50, 28000), (s.Parts, s.Points)); s.Set(1e9 - 1e6, 1e9 + 1e6); Assert.Equal(100, s.Rbw); foreach (double span in new[] { 100, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 2.69e9 }) { s.Set(1.3e9 - span / 2, 1.3e9 + span / 2); foreach (bool auto in new[] { true, false }) { s.AutoRbw = auto; Assert.InRange(s.Points, 560, 28000); } } }
    private static (SimCmu, Meters) Open(bool real) { var sim = new SimCmu { RealTime = real, Dut = SimDut.Cable }; var c = new Cmu(new() { Backend = Core.Comm.GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    [Fact] public void A_long_sweep_stops_at_once() { var (sim, m) = Open(true); var s = new MeasureSetup(); s.Sweep.Set(1e9 - 5e3, 1e9 + 5e3); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, 10); Assert.InRange(s.Sweep.Seconds, 200, 400); using var stop = new CancellationTokenSource(); var l = new List<SweepProgress>(); var t = System.Diagnostics.Stopwatch.StartNew(); double at = 0; Assert.Throws<OperationCanceledException>(() => m.Spectrum(s, stop.Token, p => { l.Add(p); if (t.Elapsed.TotalSeconds > 1 && !stop.IsCancellationRequested) { at = t.Elapsed.TotalSeconds; stop.Cancel(); } })); Assert.InRange(t.Elapsed.TotalSeconds - at, 0, .5); Assert.Equal(1, sim.Aborted); Assert.InRange(l[^1].Left, 200, 400); }
    [Fact] public void Parts_arrive_during_the_sweep() { var (_, m) = Open(false); var s = new MeasureSetup(); s.Sweep.Set(1e9 - 25e6, 1e9 + 25e6); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, 1e4); var l = new List<SweepProgress>(); var d = m.Spectrum(s, default, l.Add); Assert.Equal(5040, d.X.Length); var got = l.Where(p => p.Y != null).ToList(); Assert.Equal(8, got.Count); Assert.Equal(560, got[0].Got); Assert.True(double.IsNaN(got[0].Y![560]) && !double.IsNaN(got[0].Y![559])); }
    [Fact] public void Weak_noise_has_no_holes() { var (_, m) = Open(false); var s = new MeasureSetup(); s.Sweep.Set(169.62e6 - 25e3, 169.62e6 + 25e3); var d = m.Spectrum(s); Assert.True(d.Below < 6, $"{d.Below} points at the limit, level {d.Level}"); Assert.True(d.Y.Min() > -150, $"{d.Y.Min()}"); s.Input.AutoLevel = false; s.Input.Level = 10; d = m.Spectrum(s); Assert.True(d.Below > 100); Assert.Equal(10 - Cmu.SmallestStep - 3, d.Y.Min(), .1); }
    [Fact] public void Statistics_are_of_the_last_spectra() { var t = new TraceStatistics { Window = 3 }; double[] x = [1, 2]; foreach (double v in new[] { 0.0, -50, -20, -30, -40 }) t.Add(x, [v, v]); Assert.Equal((3, 5), (t.Used, t.Count)); Assert.Equal(-20, t.Max![0], .001); Assert.Equal(-40, t.Min![0], .001); Assert.Equal(10 * Math.Log10((1e-2 + 1e-3 + 1e-4) / 3), t.Mean![0], .001); t.Window = 0; Assert.Equal(0, t.Max![0], .001); Assert.Equal(-50, t.Min![0], .001); t.Window = 2; Assert.Equal(-30, t.Max![0], .001); }
    [Fact] public async Task The_screen_is_on_again_at_the_end() { var sim = Core.Comm.GpibFactory.Simulator; sim.RealTime = false; using (var e = new Engine()) { await e.Connect(new() { Backend = Core.Comm.GpibBackend.Simulator }); await e.Run(m => m.Unit.ShowDisplay(false)); Assert.False(sim.ScreenOn); await e.Disconnect(); Assert.True(sim.ScreenOn); } using (var e = new Engine()) { await e.Connect(new() { Backend = Core.Comm.GpibBackend.Simulator }); await e.Run(m => m.Unit.ShowDisplay(false)); } Assert.True(sim.ScreenOn); }
    [Theory, InlineData(50e6, true), InlineData(50.02e6, true), InlineData(50.1e6, false), InlineData(100e6, true), InlineData(149.98e6, true), InlineData(48e6, false), InlineData(2e6, false), InlineData(550e6, false)]
    public void Behind_a_mixer_the_points_on_the_oscillator_do_not_count(double receiver, bool on) { Assert.Equal(on, ResponseAnalysis.OnOscillator(receiver, 50e6, 1e4)); Assert.False(ResponseAnalysis.OnOscillator(receiver, 0, 1e4)); }

    [Fact] public void An_amplifier_with_a_dip_also_gets_the_range_behind_it()
    {
        // like the amplifier that was measured: 48.6 dB at 13 MHz, 45.1 dB at 58 MHz, 47.9 dB at 90 MHz
        double[] f = [1e6, 2e6, 3e6, 4e6, 5e6, 8e6, 13e6, 20e6, 30e6, 40e6, 50e6, 58e6, 65e6, 75e6, 90e6, 100e6, 120e6, 150e6, 200e6], g = [0, 27, 38, 44, 46, 48, 48.6, 48.3, 47.2, 46.2, 45.3, 45.1, 45.3, 46.3, 47.9, 46.5, 38, 25, 5];
        var r = DeviceAnalysis.Analyze(f, g, new() { Kind = DeviceKind.Amplifier })!; Assert.InRange(r.High, 40e6, 50e6); Assert.NotNull(r.AgainAbove); Assert.InRange(r.AgainAbove!.Value.From, 65e6, 75e6); Assert.InRange(r.AgainAbove.Value.To, 100e6, 105e6); Assert.Null(r.AgainBelow);
        for (int i = 9; i < 13; i++) g[i] = 47; r = DeviceAnalysis.Analyze(f, g, new() { Kind = DeviceKind.Amplifier })!; Assert.InRange(r.High, 100e6, 105e6); Assert.Null(r.AgainAbove);
    }

    /// <summary>Like the 10.7 MHz filter that was measured: 21 dB loss, and far below the pass band a curve that goes up and down by itself.</summary>
    private static (double[] X, double[] Y) Ceramic(double step, double noise) { var r = new Random(4); double[] x = [.. Enumerable.Range(0, (int)(15e6 / step) + 1).Select(i => 5e6 + i * step)]; return (x, [.. x.Select((f, i) => { double u = Math.Pow((f - 10.65e6) / 108e3, 2), pass = -21 - 3 * (u < 1 ? u : Math.Pow(u, 1.25)); return Math.Max(pass, -75 + 5 * Math.Sin(i * 2.1) + 2 * Math.Cos(i * .9)) + noise * (r.NextDouble() - .5); })]); }
    [Fact] public void The_curve_far_below_the_pass_band_is_not_noise()
    {
        var (x, y) = Ceramic(1e5, 0); var r = DeviceAnalysis.Analyze(x, y, new())!; Assert.Equal(DeviceKind.BandPass, r.Kind); Assert.DoesNotContain(r.Checks, c => c.Text.Contains("noise")); Assert.Contains(r.Checks, c => !c.Ok && c.Text.StartsWith("Only ")); // too few points is the only problem
        (x, y) = Ceramic(1e4, 0); r = DeviceAnalysis.Analyze(x, y, new())!; Assert.Equal(Certainty.High, r.Certainty); Assert.InRange(r.Bandwidth, 205e3, 227e3); (x, y) = Ceramic(1e4, 5); Assert.Contains(DeviceAnalysis.Analyze(x, y, new())!.Checks, c => !c.Ok && c.Text.Contains("noise"));
    }
    [Fact] public void A_reference_is_right_between_its_points_at_a_step_of_the_unit()
    {
        // measured with 10 MHz between the points: the step is exactly above 1200 and above 2200 MHz
        double[] x = [1.19e9, 1.2e9, 1.21e9, 1.22e9], y = [-4.24, -4.27, -5.86, -5.89]; Assert.Equal(-4.27, ResponseAnalysis.Between(x, y, 1.2e9)); Assert.Equal(-5.84, ResponseAnalysis.Between(x, y, 1.2005e9), .05); Assert.Equal(-5.85, ResponseAnalysis.Between(x, y, 1.206e9), .05); Assert.Equal(-5.86, ResponseAnalysis.Between(x, y, 1.21e9)); Assert.Equal(-4.255, ResponseAnalysis.Between(x, y, 1.195e9), 3);
        x = [2.0e9, 2.1e9, 2.25e9, 2.35e9]; y = [-7.0, -7.3, -6.37, -6.67]; Assert.Equal(-7.57, ResponseAnalysis.Between(x, y, 2.19e9), .05); Assert.Equal(-7.6, ResponseAnalysis.Between(x, y, 2.2e9), .05); Assert.Equal(-6.25, ResponseAnalysis.Between(x, y, 2.21e9), .05);
        y = [-7.0, -7.3, -7.75, -8.05]; Assert.Equal(-7.6, ResponseAnalysis.Between(x, y, 2.2e9), 6); Assert.Equal(-7.63, ResponseAnalysis.Between(x, y, 2.21e9), 6); // a unit without the step: a straight line
        Assert.True(double.IsNaN(ResponseAnalysis.Between(x, y, 1.9e9))); Assert.Equal(-7.5, ResponseAnalysis.Between([1.1e9, 1.3e9], [-7, -8], 1.2e9), 2); // two points: no slope to compare with
    }
    [Fact] public void A_single_wrong_point_of_a_reference_is_measured_again()
    {
        double[] y = [.. Enumerable.Range(0, 146).Select(i => -.5 - .002 * i)]; y[90] -= .75; y[120] += .5; Assert.Equal([90, 120], ResponseAnalysis.Odd(y)); Assert.Equal(1, ResponseAnalysis.Mend(y, [90, 120], [-.68, -.24])); Assert.Equal(-.68, y[90]); Assert.Equal(-.24, y[120], 6); // the second one was really there
        double[] step = [.. Enumerable.Range(0, 50).Select(i => i < 25 ? -4.3 : -5.9)]; Assert.Empty(ResponseAnalysis.Odd(step)); var r = new Random(1); Assert.Empty(ResponseAnalysis.Odd([.. Enumerable.Range(0, 200).Select(_ => 3 * r.NextDouble())])); Assert.Empty(ResponseAnalysis.Odd([1, 2]));
    }

    [Fact] public void A_match_that_only_the_error_of_the_bridge_makes_is_not_the_best_one()
    {
        // 33 ohm at the bridge of the user: at 1.24 GHz the error of the bridge cancels the reflection, and the curve goes up to 39 dB
        double[] loss = [14.0, 14.1, 14.4, 16.8, 14.0, 20, 39.3, 21, 12.4, 8.3, 11.4], dir = [48, 47, 34, 25.8, 26, 17, 15.5, 15, 17, 11, 8]; var m = ResponseAnalysis.Match(loss, dir, 10)!; Assert.Equal(3, m.Best); Assert.Equal(16.8, m.Value); Assert.False(m.AtLeast); Assert.Equal((0, 8), (m.Low, m.High)); Assert.True(m.PoorAbove); Assert.False(m.PoorBelow); Assert.Equal((0, 4), (m.From, m.To));
        m = ResponseAnalysis.Match(loss, [.. loss.Select(_ => double.NaN)], 10)!; Assert.Equal(6, m.Best); Assert.False(m.AtLeast); Assert.False(m.PoorAbove); Assert.Equal(-1, m.From); // without the measurement with a load nothing is known about the bridge
        m = ResponseAnalysis.Match([44, 46, 43], [45, 45, 45], 10)!; Assert.True(m.AtLeast); Assert.InRange(m.Value, 38, 40); Assert.Equal((0, 2), (m.Low, m.High)); Assert.Equal((0, 2), (m.From, m.To)); // a good load
        m = ResponseAnalysis.Match([3, 4, double.NaN, 2], [40, 40, 40, 40], 10)!; Assert.Equal(1, m.Best); Assert.False(m.Reaches); Assert.Null(ResponseAnalysis.Match([double.NaN], [40], 10));
    }
}
