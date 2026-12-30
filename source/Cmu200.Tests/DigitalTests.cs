// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Xunit;
using Xunit.Abstractions;

namespace Cmu200.Tests;

/// <summary>Digital signals that are made here: the demodulator must find the kind, the clock, the carrier and the bits.</summary>
public class DigitalTests(ITestOutputHelper log)
{
    private const double F0 = 433.92e6, Two = 2 * Math.PI; private readonly Random _r = new(11); private double Gauss() => Math.Sqrt(-2 * Math.Log(1 - _r.NextDouble())) * Math.Cos(Two * _r.NextDouble());
    private static double Rrc(double t, double a) { if (Math.Abs(t) < 1e-9) return 1 - a + 4 * a / Math.PI; if (a > 0 && Math.Abs(Math.Abs(4 * a * t) - 1) < 1e-6) return a / Math.Sqrt(2) * ((1 + 2 / Math.PI) * Math.Sin(Math.PI / 4 / a) + (1 - 2 / Math.PI) * Math.Cos(Math.PI / 4 / a)); return (Math.Sin(Math.PI * t * (1 - a)) + 4 * a * t * Math.Cos(Math.PI * t * (1 + a))) / (Math.PI * t * (1 - 16 * a * a * t * t)); }
    private IqRecord Record(double[] i, double[] q, double fs, double offset, double noise) { int n = i.Length; double p = 0, ph = _r.NextDouble() * Two; for (int k = 0; k < n; k++) p += i[k] * i[k] + q[k] * q[k]; double g = .1 / Math.Sqrt(p / n), s = .1 * noise / Math.Sqrt(2); double[] a = new double[n], b = new double[n]; for (int k = 0; k < n; k++) { var (y, x) = Math.SinCos(ph + Two * offset * k / fs); a[k] = g * (i[k] * x - q[k] * y) + s * Gauss(); b[k] = g * (i[k] * y + q[k] * x) + s * Gauss(); } return new(a, b, fs, fs / 2, F0, DateTime.Now); }
    /// <summary>PSK or QAM; <paramref name="alpha"/> = 0: hard steps through a filter of one half symbol.</summary>
    private (IqRecord R, int[] D) Linear(DigitalKind k, double rate, double fs, double alpha, double noise, double offset, int n = 16384, double clock = .3, int period = 0)
    {
        var place = Digital.Places(k); double T = fs / rate; int m = (int)(n / T) + 24; var d = Enumerable.Range(0, m).Select(_ => _r.Next(place.Length)).ToArray(); if (period > 0) for (int c = period; c < m; c++) d[c] = d[c - period]; double[] i = new double[n], q = new double[n]; for (int x = 0; x < n; x++) { double t = x / T + 10 - clock; if (alpha <= 0) { int c = (int)Math.Round(t); (i[x], q[x]) = At(c); continue; } for (int c = Math.Max(0, (int)t - 10); c <= Math.Min(m - 1, (int)t + 10); c++) { double h = Rrc(t - c, alpha); var (a, b) = At(c); i[x] += h * a; q[x] += h * b; } }
        if (alpha <= 0) (i, q) = (IqAnalysis.LowPass(i, fs, rate), IqAnalysis.LowPass(q, fs, rate)); return (Record(i, q, fs, offset, noise), d); (double, double) At(int c) { var (a, b) = place[d[c]]; if (k != DigitalKind.Pi4Dqpsk) return (a, b); var (s, o) = Math.SinCos(Math.PI / 4 * (c % 8)); return (a * o - b * s, a * s + b * o); }
    }
    private DigitalResult Go(IqRecord r, DigitalKnown? k = null) { var (q, why) = Digital.Analyze(r, k ?? new()); Assert.True(q != null, why); log.WriteLine($"{q!.Kind}, {q.Rate:0.00} Bd, {q.Frequency - F0:0.0} Hz, error {q.Error:0.00} % (worst {q.WorstError:0.0}), doubt {q.Doubt:0.00}, {q.Filter}, clock {q.Clock}, {q.Symbols.Length} symbols, on {q.OnLevel:0.0} off {q.OffLevel:0.0} dev {q.Deviation:0}"); return q; }

    [Theory]
    [InlineData(DigitalKind.Bpsk, 9600, .35, 200e3)] [InlineData(DigitalKind.Qpsk, 20000, .35, 200e3)] [InlineData(DigitalKind.Qpsk, 100000, .5, 1e6)] [InlineData(DigitalKind.Pi4Dqpsk, 18000, .35, 200e3)] [InlineData(DigitalKind.Pi4Dqpsk, 24300, .35, 400e3)]
    [InlineData(DigitalKind.Psk8, 20000, .35, 200e3)] [InlineData(DigitalKind.Qam16, 25000, .35, 200e3)] [InlineData(DigitalKind.Qam64, 50000, .35, 400e3)] [InlineData(DigitalKind.Qpsk, 5000, 0, 200e3)] [InlineData(DigitalKind.Bpsk, 31250, 0, 1e6)]
    public void Psk_and_qam_are_found_without_help(DigitalKind kind, double rate, double alpha, double fs)
    {
        double noise = kind == DigitalKind.Qam64 ? .02 : .05; var (r, _) = Linear(kind, rate, fs, alpha, noise, .013 * rate + 77); var q = Go(r); Assert.Equal(kind, q.Kind); Assert.Equal(rate, q.Rate, rate * 2e-4); Assert.Equal(F0 + .013 * rate + 77, q.Frequency, Math.Max(3, rate * 2e-3)); Assert.InRange(q.Error, 0, alpha > 0 ? 6 : 12); Assert.True(q.Sure); Assert.Equal(q.Symbols.Length * q.BitsPerSymbol, q.Bits.Length);
    }
    [Theory, InlineData(DigitalKind.Qpsk), InlineData(DigitalKind.Bpsk), InlineData(DigitalKind.Qam16)] public void The_symbols_are_right_except_for_the_turn(DigitalKind kind)
    {
        var (r, d) = Linear(kind, 20000, 200e3, .35, .05, 300); var place = Digital.Places(kind); int best = 0; for (int turn = 0; turn < Digital.Turns(kind); turn++) { var q = Go(r, new() { Kind = kind, Rate = 20000, Turn = turn }); for (int s = 0; s < 24; s++) { int same = 0; for (int i = 0; i < q.Symbols.Length && i + s < d.Length; i++) if (q.Symbols[i] == Digital.Gray(kind, d[i + s])) same++; best = Math.Max(best, same * 1000 / q.Symbols.Length); } } Assert.Equal(1000, best);
    }
    [Fact] public void The_error_is_the_noise_that_was_added() { var (r, _) = Linear(DigitalKind.Qpsk, 25000, 200e3, .35, .1, 100); var q = Go(r, new() { Kind = DigitalKind.Qpsk, Rate = 25000, Filter = SymbolFilter.RootCosine, RollOff = .35 }); /* noise of 10 % in 200 kHz, of which the matched filter passes 25 kHz */ Assert.InRange(q.Error, 2.9, 4.3); Assert.InRange(q.Mer, 27, 31); }
    private double[] Steps(double rate, double fs, int n, int levels, out int[] d, double soft) { double T = fs / rate; var s = Enumerable.Range(0, (int)(n / T) + 4).Select(_ => 2.0 * _r.Next(levels) / (levels - 1) - 1).ToArray(); d = [.. s.Select(v => (int)Math.Round((v + 1) / 2 * (levels - 1)))]; var y = new double[n]; for (int i = 0; i < n; i++) y[i] = s[(int)(i / T + .37)]; return soft > 0 ? IqAnalysis.LowPass(y, fs, soft * rate) : y; }
    private IqRecord Fm(double[] y, double dev, double fs, double offset, double noise) { double p = 0; double[] a = new double[y.Length], b = new double[y.Length]; for (int i = 0; i < y.Length; i++) { p += Two * dev * y[i] / fs; (b[i], a[i]) = Math.SinCos(p); } return Record(a, b, fs, offset, noise); }
    [Theory]
    [InlineData(1200, 2400, 200e3, 0.0, 2)] [InlineData(9600, 4800, 200e3, .7, 2)] [InlineData(9600, 2400, 200e3, .6, 2)] [InlineData(4800, 25000, 200e3, 0.0, 2)] [InlineData(38400, 20000, 400e3, 1.0, 2)] [InlineData(270833, 67708, 2e6, .5, 2)] [InlineData(4800, 1944, 200e3, .8, 4)] [InlineData(9600, 9600, 200e3, 1.0, 4)]
    public void Fsk_is_found_without_help(double rate, double dev, double fs, double soft, int levels)
    {
        var y = Steps(rate, fs, 16384, levels, out var d, soft); var q = Go(Fm(y, dev, fs, 900, .03)); Assert.Equal(levels == 2 ? DigitalKind.Fsk2 : DigitalKind.Fsk4, q.Kind); Assert.Equal(rate, q.Rate, rate * 3e-3); Assert.True(q.Sure); if (soft == 0 || soft >= .8) Assert.Equal(dev, q.Deviation, dev * .12);
        int best = 0; int[] map = levels == 2 ? [0, 1] : [3, 2, 0, 1]; for (int s = 0; s < 6; s++) { int same = 0, n = Math.Min(q.Symbols.Length, d.Length - s); for (int i = 0; i < n; i++) if (q.Symbols[i] == map[d[i + s]]) same++; best = Math.Max(best, same * 1000 / n); } Assert.InRange(best, 990, 1000);
    }
    [Theory, InlineData(2000, 200e3, .002), InlineData(4800, 200e3, .05), InlineData(20000, 400e3, .03)] public void On_off_keying_is_found_without_help(double rate, double fs, double noise)
    {
        var y = Steps(rate, fs, 16384, 2, out var d, 1.5); var q = Go(Record([.. y.Select(v => Math.Max(0, (v + 1) / 2))], new double[y.Length], fs, 1500, noise)); Assert.Equal(DigitalKind.Ook, q.Kind); Assert.Equal(rate, q.Rate, rate * 2e-3); Assert.True(q.Sure); Assert.Equal(F0 + 1500, q.Frequency, 30.0); int best = 0; for (int s = 0; s < 8; s++) { int same = 0, n = Math.Min(q.Symbols.Length, d.Length - s); for (int i = 0; i < n; i++) if (q.Symbols[i] == d[i + s]) same++; best = Math.Max(best, same * 1000 / n); } Assert.InRange(best, 995, 1000);
    }
    [Fact] public void Remote_control_with_pulse_width_code() { /* every bit is three steps of 350 µs: 100 or 110; then a pause of 31 steps, as many cheap remote controls do */ string code = string.Concat("101100111000110010101101".Select(c => c == '1' ? "110" : "100")) + "1" + new string('0', 31); double fs = 200e3; int n = 32768; var y = new double[n]; for (int i = 0; i < n; i++) y[i] = code[(int)(i / fs / 350e-6) % code.Length] - '0'; var q = Go(Record(y, new double[n], fs, 4000, .02)); Assert.Equal(DigitalKind.Ook, q.Kind); Assert.Equal(1 / 350e-6, q.Rate, 6.0); Assert.Contains(code[..72], q.Bits); }
    [Fact] public void Noise_and_a_carrier_are_no_digital_signal() { int n = 8192; double[] a = new double[n], b = new double[n]; var (q, why) = Digital.Analyze(Record([.. a.Select(_ => Gauss())], [.. b.Select(_ => Gauss())], 200e3, 0, 0), new()); log.WriteLine($"noise: {q?.Kind} {q?.Doubt} {why}"); Assert.True(q == null || !q.Sure); (q, why) = Digital.Analyze(Record([.. a.Select(_ => 1.0)], b, 200e3, 500, .02), new()); log.WriteLine($"carrier: {q?.Kind} {q?.Doubt} {why}"); Assert.True(q == null || !q.Sure); }
    [Fact] public void Voice_like_modulation_is_no_digital_signal() { int n = 16384; double[] y = new double[n]; for (int i = 0; i < n; i++) y[i] = .6 * Math.Sin(Two * 700 * i / 200e3) + .4 * Math.Sin(Two * 1130 * i / 200e3); var (q, why) = Digital.Analyze(Fm(y, 3000, 200e3, 100, .02), new()); log.WriteLine($"{q?.Kind} {q?.Doubt} {why}"); /* a tone in FM looks like the bits 1010; it is never very sure */ Assert.True(q == null || q.Doubt > .2); }
    [Theory, InlineData(200e3, 1000), InlineData(1e6, 1000), InlineData(200e3, 3000)] public void A_tone_in_am_or_fm_is_no_digital_signal(double fs, double tone)
    {
        int n = 32768; double[] a = new double[n], y = new double[n]; for (int i = 0; i < n; i++) (a[i], y[i]) = (1 + .8 * Math.Sin(Two * tone * i / fs), Math.Sin(Two * tone * i / fs)); foreach (var (name, r) in new[] { ("AM", Record(a, new double[n], fs, 20, .003)), ("FM", Fm(y, 5000, fs, 20, .003)) }) { var (q, why) = Digital.Analyze(r, new()); log.WriteLine($"{name}: {q?.Kind} {q?.Rate} {q?.Doubt} {why}"); Assert.True(q == null || q.Doubt >= .35); }
        // the same as a test pattern: only when the kind is chosen
        var chosen = Go(Fm(y, 5000, fs, 20, .003), new() { Kind = DigitalKind.Fsk2 }); Assert.Equal(2 * tone, chosen.Rate, 2.0); Assert.Contains("10101010", chosen.Bits);
    }
    [Fact] public void An_unquiet_carrier_is_no_digital_signal() { int n = 32768; double fs = 200e3; for (int turn = 0; turn < 6; turn++) { var y = IqAnalysis.LowPass([.. Enumerable.Range(0, n).Select(_ => Gauss())], fs, 500 + 700 * turn); var (q, why) = Digital.Analyze(Fm(y, 60, fs, 3, .002), new()); log.WriteLine($"{q?.Kind} {q?.Rate:0} Bd, shift {2 * q?.Deviation:0} Hz, doubt {q?.Doubt:0.00} {why}"); Assert.True(q == null || q.Doubt >= .35); } }
    // ------------------------------------------------------------ what was found with a generator at the unit: steep filters, short patterns that repeat, noise, phase steps without a filter
    [Theory]
    [InlineData(DigitalKind.Bpsk, 5e5, .22, .03, 0)] [InlineData(DigitalKind.Qpsk, 1e6, .15, .03, 0)] [InlineData(DigitalKind.Pi4Dqpsk, 5e5, .22, .03, 0)] [InlineData(DigitalKind.Psk8, 5e5, .22, .03, 0)] [InlineData(DigitalKind.Qam16, 1e6, .15, .02, 0)] [InlineData(DigitalKind.Qam64, 1e6, .15, .01, 0)]
    [InlineData(DigitalKind.Bpsk, 1e6, .15, .03, 330)] [InlineData(DigitalKind.Qpsk, 5e5, .22, .03, 164)] [InlineData(DigitalKind.Qam16, 5e5, .2, .02, 164)] [InlineData(DigitalKind.Bpsk, 5e5, .35, .7, 164)] [InlineData(DigitalKind.Qpsk, 5e5, .35, .4, 164)] [InlineData(DigitalKind.Pi4Dqpsk, 5e5, .35, .4, 0)]
    [InlineData(DigitalKind.Bpsk, 2.5e5, 0, .03, 80)] [InlineData(DigitalKind.Qpsk, 2.5e5, 0, .03, 80)] [InlineData(DigitalKind.Pi4Dqpsk, 2.5e5, 0, .03, 80)] [InlineData(DigitalKind.Psk8, 2.5e5, 0, .03, 80)]
    public void Difficult_psk_and_qam(DigitalKind kind, double rate, double alpha, double noise, int period)
    {
        for (int n = 4096; n <= 8192; n *= 2) { var q = Go(Linear(kind, rate, 4e6, alpha, noise, 1234, n, .41, period).R); Assert.Equal(kind, q.Kind); Assert.Equal(rate, q.Rate, rate * 3e-4); Assert.Equal(F0 + 1234, q.Frequency, rate * 2e-3); Assert.InRange(q.Doubt, 0, .4); }
    }
    /// <summary>FSK through a Gaussian filter with this bandwidth × symbol time.</summary>
    private IqRecord Gaussian(double rate, double dev, double fs, double bt, double noise, int n = 8192) { var y = Steps(rate, fs, n + 400, 2, out _, 0); double sigma = Math.Sqrt(Math.Log(2)) / (2 * Math.PI * bt) * fs / rate; int w = (int)(4 * sigma) + 1; var h = Enumerable.Range(-w, 2 * w + 1).Select(i => Math.Exp(-i * i / (2 * sigma * sigma))).ToArray(); double sum = h.Sum(); return Fm([.. Enumerable.Range(200, n).Select(i => { double v = 0; for (int k = -w; k <= w; k++) v += h[k + w] * y[i + k]; return v / sum; })], dev, fs, -2100, noise); }
    [Theory, InlineData(270833, 67708, 4e6, .3), InlineData(1e6, 160e3, 8e6, .5), InlineData(9600, 2400, 100e3, .4), InlineData(1e5, 5e4, 1e6, .5), InlineData(1.152e6, 288e3, 8e6, .5)] public void The_filter_of_gmsk_is_no_error_of_the_transmitter(double rate, double dev, double fs, double bt)
    {
        var q = Go(Gaussian(rate, dev, fs, bt, .02)); log.WriteLine($"BT {q.BandwidthTime:0.000}"); Assert.Equal(DigitalKind.Fsk2, q.Kind); Assert.Equal(rate, q.Rate, rate * 1e-3); Assert.Equal(dev, q.Deviation, dev * .05); Assert.InRange(q.Error, 0, 6); Assert.InRange(q.BandwidthTime, bt * .8, bt * 1.25);
    }
    [Theory, InlineData(1e5, .5, .03, 2e6), InlineData(1e5, .2, .03, 2e6), InlineData(1e5, 0, .6, 2e6), InlineData(4800, .4, .03, 1e5)] public void On_off_keying_that_is_not_off_or_with_noise(double rate, double off, double noise, double fs)
    {
        var y = Steps(rate, fs, 8192, 2, out _, 0); var q = Go(Record([.. y.Select(v => v > 0 ? 1 : off)], new double[y.Length], fs, 700, noise)); Assert.Equal(DigitalKind.Ook, q.Kind); Assert.Equal(rate, q.Rate, rate * 2e-3); if (noise < .1) Assert.Equal(-20 * Math.Log10(Math.Max(off, 1e-3)), q.OnLevel - q.OffLevel, 1.0);
    }
    [Fact] public void Regular_signals_are_no_data()
    {
        void No(IqRecord r, string name) { var (q, why) = Digital.Analyze(r, new()); log.WriteLine($"{name}: {q?.Kind} {q?.Rate:0} {q?.Doubt:0.00} {why}"); Assert.True(q == null || !q.Sure, name); } double fs = 1e6; int n = 8192; double[] t = [.. Enumerable.Range(0, n).Select(i => i / fs)];
        foreach (double f in new[] { 3051.7, 5000, 6103.5 }) No(Record([.. t.Select(v => Math.Cos(5 * Math.Sin(Two * 3 * f * v) + 3 * Math.Sin(Two * 7 * f * v)))], [.. t.Select(v => Math.Sin(5 * Math.Sin(Two * 3 * f * v) + 3 * Math.Sin(Two * 7 * f * v)))], fs, 0, .01), $"FM with two tones {f}");
        foreach (double duty in new[] { .1, .5 }) No(Record([.. t.Select(v => v * 20e3 % 1 < duty ? 1.0 : 0)], new double[n], fs, 300, .02), $"pulses {duty}"); No(Record([.. t.Select(v => Math.Cos(Two * 40e3 * v))], new double[n], fs, 300, .02), "two carriers"); No(Record([.. t.Select(v => Math.Cos(Two * 2e7 * v * v))], [.. t.Select(v => Math.Sin(Two * 2e7 * v * v))], fs, 0, .02), "sweep");
    }
    [Fact] public void Noise_alone_has_no_symbols() { for (int n = 1024, k = 0; k < 24; k++, n = n == 8192 ? 1024 : 2 * n) { double wide = 60e3 * (1 + k % 8); var (q, _) = Digital.Analyze(Record(IqAnalysis.LowPass([.. Enumerable.Range(0, n).Select(_ => Gauss())], 1e6, wide), IqAnalysis.LowPass([.. Enumerable.Range(0, n).Select(_ => Gauss())], 1e6, wide), 1e6, 0, .01), new()); log.WriteLine($"{n} samples, {2 * wide / 1e3:0} kHz: {q?.Kind} {q?.Rate:0} {q?.Doubt:0.00}"); Assert.True(q == null || !q.Sure); } }
    [Fact] public void The_analysis_tells_the_digital_kind()
    {
        var r = Linear(DigitalKind.Qam16, 5e5, 4e6, .22, .02, 500, 8192).R; var a = SignalAnalysis.Analyze(r, new()); Assert.True(SignalAnalysis.MayBeDigital(a)); Assert.Null(a.Digital); var b = SignalAnalysis.With(a, Go(r)); Assert.Equal("16-QAM", SignalAnalysis.Name(b)); Assert.True(b.Present); Assert.Equal(5e5, b["Symbol rate"]!.Value, 200.0); Assert.NotNull(b["EVM"]); Assert.Equal(Certainty.High, b.Certainty);
        var c = SignalAnalysis.Analyze(Record([.. Enumerable.Repeat(1.0, 8192)], new double[8192], 1e6, 0, .001), new()); Assert.Equal(SignalKind.Carrier, c.Kind); Assert.False(SignalAnalysis.MayBeDigital(c)); Assert.False(SignalAnalysis.MayBeDigital(SignalAnalysis.Analyze(r, new() { Kind = SignalKind.Wideband })));
    }
    [Fact] public void Invert_and_differential() { var (r, _) = Linear(DigitalKind.Bpsk, 9600, 200e3, .35, .03, 50); var a = Go(r, new() { Kind = DigitalKind.Bpsk }); var b = Go(r, new() { Kind = DigitalKind.Bpsk, Invert = true }); Assert.Equal(a.Bits, string.Concat(b.Bits.Select(c => c == '1' ? '0' : '1'))); var c = Go(r, new() { Kind = DigitalKind.Bpsk, Differential = true }); var d = Go(r, new() { Kind = DigitalKind.Bpsk, Differential = true, Turn = 1 }); Assert.Equal(c.Bits, d.Bits); Assert.Equal(a.Bits.Length - 1, c.Bits.Length); }
}

public class LineCheckTests(ITestOutputHelper log)
{
    private readonly Random _r = new(5); private double[] Make(double[] x, double floor, params (double F, double Dbm)[] l) { var y = new double[x.Length]; for (int i = 0; i < y.Length; i++) { double p = SpectrumAnalysis.Lin(floor) * (.8 + .4 * _r.NextDouble()); foreach (var (f, d) in l) { double u = (x[i] - f) / 1e5; p += SpectrumAnalysis.Lin(d - 12 * u * u); } y[i] = SpectrumAnalysis.Log(p); } return y; }
    [Fact] public void Lines_of_the_receiver_are_found()
    {
        var x = Enumerable.Range(0, 1120).Select(i => 400e6 + 5e4 * i).ToArray(); var a = Make(x, -90, (410e6, -10), (415e6, -72), (420e6, -65), (430e6, -86), (440e6, -50)); var b = Make(x, -80, (410e6, -10.1), (415e6, -92), (420e6, -65.2), (430e6, -86), (440e6, -50)); var c = Make(x, -90, (410e6, -10), (415e6, -72), (420e6, -65), (430e6, -86), (440e6, -38));
        var q = LineCheck.Of(x, a, b, c, 1e5, 3, -200, 20, 0, 10); foreach (var l in q.Lines) log.WriteLine($"{l.F / 1e6:0.0} MHz {l.Level:0.0} {l.Change:0.0} {l.Verdict} {l.Text}"); LineVerdict At(double f) => q.At(f, 1e5)!.Verdict;
        Assert.Equal(LineVerdict.Real, At(410e6)); Assert.Equal(LineVerdict.Receiver, At(415e6)); Assert.Equal(LineVerdict.Real, At(420e6)); Assert.Equal(LineVerdict.Unsure, At(430e6)); Assert.Equal(LineVerdict.Moves, At(440e6)); Assert.Null(q.At(425e6, 1e5)); Assert.InRange(q.Rise, 9, 11);
    }
}

public class AmPmTests(ITestOutputHelper log)
{
    /// <summary>A record with 100 % AM that went through an amplifier with known curves.</summary>
    private static IqRecord Make(double fm, Func<double, (double Gain, double Phase)>? amp, double carrier, double delay = 0, double seed = 1, double drift = 20) { int n = 32768; double fs = 1e6; double[] a = new double[n], b = new double[n]; var r = new Random((int)seed); double t0 = r.NextDouble() / fm; for (int i = 0; i < n; i++) { double t = i / fs + t0 - delay, e = 1 + .99 * Math.Sin(2 * Math.PI * fm * t), dbm = carrier + 20 * Math.Log10(Math.Max(e, 1e-6)); var (g, p) = amp?.Invoke(dbm) ?? (0, 0); double v = Math.Sqrt(Math.Pow(10, carrier / 10) * .05) * e * Math.Pow(10, g / 20); var (s, c) = Math.SinCos(2 * Math.PI * drift * t + seed + p * Math.PI / 180); a[i] = v * c + 1e-5 * (r.NextDouble() - .5); b[i] = v * s + 1e-5 * (r.NextDouble() - .5); } return new(a, b, fs, 1e6, 500e6, DateTime.Now); }
    [Theory, InlineData(0), InlineData(3e-6)] public void Curves_of_a_known_amplifier(double delay)
    {
        static (double, double) Amp(double dbm) { double u = Math.Pow(10, (dbm + 6) / 10); return (20 - 10 * Math.Log10(1 + u), 25 * u / (1 + u)); } var q = AmPm.Of(Make(1000, null, -12, seed: 1), Make(1000, Amp, -12, delay, 2), 1000, -12); log.WriteLine($"{q.In.Length} points, {q.In[0]:0.0} … {q.In[^1]:0.0} dBm, loop {q.Loop}"); Assert.Equal(-12 + AmPm.Above, q.Highest, .3);
        double zero = Amp(q.In[0]).Item2; for (int i = 0; i < q.In.Length; i++) { var (g, p) = Amp(q.In[i]); Assert.Equal(g, q.Gain[i], .12); Assert.InRange(q.Phase[i] - p, -1.2 - zero, 1.2); } Assert.InRange(q.LargestPhase, 10, 14); Assert.True(q.Loop.Db < .1 && q.Loop.Degrees < 1);
    }
    [Fact] public void A_cable_is_a_straight_line() { var q = AmPm.Of(Make(1000, null, -12), Make(1000, _ => (-3, 40), -12, 0, 3), 1000, -12); Assert.All(q.Gain, v => Assert.Equal(-3, v, .05)); Assert.All(q.Phase, v => Assert.InRange(v, -.4, .4)); }
    [Fact] public void Too_short_or_empty_records_are_refused() { Assert.Throws<CmuException>(() => AmPm.Of(Make(40, null, -12), Make(40, null, -12), 20, -12)); var z = new IqRecord(new double[32768], new double[32768], 1e6, 1e6, 1e9, DateTime.Now); Assert.Throws<CmuException>(() => AmPm.Of(z, z, 1000, -12)); }
}
