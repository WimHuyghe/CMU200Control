// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Xunit;
using Xunit.Abstractions;

namespace Cmu200.Tests;

/// <summary>The time of the calculations of the page Signal, and their results in a file: after a change for speed the results must be the same.</summary>
[Collection(TimeTests.Name)] public class SpeedTests(ITestOutputHelper log)
{
    private const double Two = 2 * Math.PI;
    /// <summary>Records like the real ones: noise and a signal that fills the band (Wi-Fi), every kind of digital signal, tones.</summary>
    internal static IEnumerable<(string Name, IqRecord R)> Records(int n)
    {
        var r = new Random(3); double Gauss() => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(Two * r.NextDouble()); IqRecord Rec(double[] a, double[] b, double fs, double noise) { for (int i = 0; i < n; i++) { a[i] = .1 * a[i] + .1 * noise * Gauss(); b[i] = .1 * b[i] + .1 * noise * Gauss(); } return new(a, b, fs, fs / 2, 2.432e9, new DateTime(2026, 12, 28)); }
        double[] Noise() => [.. Enumerable.Range(0, n).Select(_ => Gauss())]; double fs = 4e6;
        yield return ("noise", Rec(new double[n], new double[n], fs, .01)); yield return ("wide", Rec(IqAnalysis.LowPass(Noise(), fs, 9e5), IqAnalysis.LowPass(Noise(), fs, 9e5), fs, .01));
        { var a = Noise(); var b = Noise(); for (int i = 0; i < n; i++) if (i % 3000 < 1300) a[i] = b[i] = 0; yield return ("bursts", Rec(IqAnalysis.LowPass(a, fs, 9e5), IqAnalysis.LowPass(b, fs, 9e5), fs, .01)); }
        (double[], double[]) Linear(int m, double rate) { double T = fs / rate; var da = Enumerable.Range(0, (int)(n / T) + 4).Select(_ => 2.0 * r.Next(m) / Math.Max(1, m - 1) - 1).ToArray(); var db = da.Select(_ => 2.0 * r.Next(m) / Math.Max(1, m - 1) - 1).ToArray(); double[] a = new double[n], b = new double[n]; for (int i = 0; i < n; i++) (a[i], b[i]) = (da[(int)(i / T)], db[(int)(i / T)]); return (IqAnalysis.LowPass(a, fs, .7 * rate), IqAnalysis.LowPass(b, fs, .7 * rate)); }
        { var (a, b) = Linear(2, 5e5); yield return ("qpsk", Rec(a, b, fs, .03)); } { var (a, b) = Linear(4, 4e5); yield return ("qam16", Rec(a, b, fs, .01)); } { var (a, _) = Linear(2, 3e5); yield return ("bpsk", Rec(a, new double[n], fs, .03)); }
        IqRecord Fm(double[] y, double dev) { double p = 0; double[] a = new double[n], b = new double[n]; for (int i = 0; i < n; i++) { p += Two * dev * y[i] / fs; (b[i], a[i]) = Math.SinCos(p); } return Rec(a, b, fs, .02); }
        { var (a, _) = Linear(2, 1e6); yield return ("bluetooth", Fm(a, 1.6e5)); } { var (a, _) = Linear(4, 2e5); yield return ("fsk4", Fm(a, 1.5e5)); } { var (a, _) = Linear(2, 5e4); yield return ("ook", Rec([.. a.Select(v => Math.Max(0, (v + 1) / 2))], new double[n], fs, .01)); }
        yield return ("tone", Fm([.. Enumerable.Range(0, n).Select(i => Math.Sin(Two * 1e4 * i / fs))], 5e4)); yield return ("carrier", Rec([.. Enumerable.Repeat(1.0, n)], new double[n], fs, .003));
    }
    [Theory, InlineData(2), InlineData(4), InlineData(8), InlineData(16), InlineData(64), InlineData(1024), InlineData(4096)] public void The_fourier_transform_is_the_sum_of_its_definition(int n)
    {
        var r = new Random(n); double[] a = [.. Enumerable.Range(0, n).Select(_ => r.NextDouble() - .5)], b = [.. a.Select(_ => r.NextDouble() - .5)], re = [.. a], im = [.. b]; Fft.Run(re, im); foreach (int k in new[] { 0, 1, n / 2, n / 3, n - 1 }) { double x = 0, y = 0; for (int i = 0; i < n; i++) { var (s, c) = Math.SinCos(-Two * ((long)i * k % n) / n); x += a[i] * c - b[i] * s; y += a[i] * s + b[i] * c; } Assert.Equal(x, re[k], 1e-9); Assert.Equal(y, im[k], 1e-9); }
        Fft.Run(re, im, true); for (int i = 0; i < n; i++) { Assert.Equal(a[i], re[i], 1e-12); Assert.Equal(b[i], im[i], 1e-12); }
    }
    [Theory, InlineData(5), InlineData(256), InlineData(1000), InlineData(8192)] public void Fast_sums_are_the_plain_sums(int n)
    {
        var r = new Random(n); double[] a = [.. Enumerable.Range(0, n).Select(_ => r.NextDouble() - .5)], b = [.. a.Select(_ => r.NextDouble() - .5)]; foreach (double w in new[] { 0, .0123, 1.7, -3.1 })
        {
            double c = 0, s = 0; for (int i = 0; i < n; i++) { c += a[i] * Math.Cos(w * i); s += a[i] * Math.Sin(w * i); } var q = Fast.Tone(a, w); Assert.Equal(c, q.C, 1e-9); Assert.Equal(s, q.S, 1e-9); var (x, y) = Fast.Turn(a, b, w, .4); for (int i = 0; i < n; i += 7) { var (si, co) = Math.SinCos(.4 + w * i); Assert.Equal(a[i] * co - b[i] * si, x[i], 1e-11); Assert.Equal(a[i] * si + b[i] * co, y[i], 1e-11); }
        }
        foreach (double lim in new[] { -1, -.2, .1, 2 }) Assert.Equal(a.Count(v => v < lim), Fast.Below(a, lim));
    }
    [Fact] public void Parts_of_the_report()
    {
        double Time(Action a) { for (int i = 0; i < 4; i++) a(); double best = 1e9; for (int i = 0; i < 5; i++) { var t = Stopwatch.StartNew(); a(); best = Math.Min(best, t.Elapsed.TotalMilliseconds); } return best; }
        foreach (var (name, r) in Records(8192)) { Demodulated? fm = null; double am = Time(() => IqAnalysis.Demodulate(r, IqAnalysis.Kind.Am, 1e6)), f = Time(() => fm = IqAnalysis.Demodulate(r, IqAnalysis.Kind.Fm, 1e6)), pm = Time(() => IqAnalysis.Demodulate(r, IqAnalysis.Kind.Pm, 1e6)), k = Time(() => Fsk.Of(fm!, r.SampleRate)), ph = Time(() => IqAnalysis.Phase(r)), lp = Time(() => IqAnalysis.LowPass(r.I, r.SampleRate, 1e6)), pu = Time(() => IqAnalysis.Pulses(IqAnalysis.Time(r), IqAnalysis.Level(r))), v = Time(() => SignalPictures.Vector(r.I, r.Q, .5)), g = Time(() => SignalPictures.Spectrogram(r, 1024, WindowKind.BlackmanHarris)), iso = Time(() => SignalAnalysis.Isolate(r, r.Center + 1e4, 5e5));
            log.WriteLine($"{name,-10} AM {am,6:0.0}  FM {f,6:0.0}  PM {pm,6:0.0}  FSK {k,5:0.0}  phase {ph,5:0.00}  low-pass {lp,5:0.00}  pulses {pu,6:0.0}  isolate {iso,5:0.0}  vector {v,5:0.0}  spectrogram {g,5:0.0} ms"); }
    }
    /// <summary>The page Signal must follow the records: with 8192 samples everything together takes some milliseconds. The limit is generous, for a slow or busy computer.</summary>
    [Fact] public void The_calculations_of_a_record_are_fast()
    {
        double Time(Action a) { for (int i = 0; i < 3; i++) a(); double best = 1e9; for (int i = 0; i < 5; i++) { var t = Stopwatch.StartNew(); a(); best = Math.Min(best, t.Elapsed.TotalMilliseconds); } return best; }
        foreach (var (name, r) in Records(8192).Where(q => q.Name is "wide" or "bursts" or "qpsk")) { double report = Time(() => SignalAnalysis.Analyze(r, new())), digital = Time(() => Digital.Analyze(r, new())), pictures = Time(() => { SignalPictures.Vector(r.I, r.Q, .5); SignalPictures.Spectrogram(r, 1024, WindowKind.BlackmanHarris); }); log.WriteLine($"{name}: report {report:0.0}, digital {digital:0.0}, pictures {pictures:0.0} ms"); Assert.True(report < 40 * TestPc.Slow, $"{name}: report {report:0.0} ms"); Assert.True(digital < 100 * TestPc.Slow, $"{name}: digital {digital:0.0} ms"); Assert.True(pictures < 100 * TestPc.Slow, $"{name}: pictures {pictures:0.0} ms"); }
    }
    [Theory, InlineData(8192), InlineData(32768)] public void Times_and_results(int n)
    {
        var ci = CultureInfo.InvariantCulture; var o = new List<string>(); double Time(Action a) { a(); double best = 1e9; for (int i = 0; i < (n < 10000 ? 3 : 1); i++) { var t = Stopwatch.StartNew(); a(); best = Math.Min(best, t.Elapsed.TotalMilliseconds); } return best; }
        foreach (var (name, r) in Records(n))
        {
            DigitalResult? q = null; string why = ""; SignalReport? s = null; double d = Time(() => (q, why) = Digital.Analyze(r, new())), a = Time(() => s = SignalAnalysis.Analyze(r, new())), f = Time(() => IqAnalysis.Spectrum(r, 1024, WindowKind.BlackmanHarris)), m = Time(() => IqAnalysis.Demodulate(r, IqAnalysis.Kind.Fm, 20e3)), c = Time(() => IqAnalysis.Ccdf([r]));
            log.WriteLine($"{n} {name,-10} digital {d,8:0.0} ms   report {a,7:0.0}   spectrum {f,6:0.0}   demodulate {m,6:0.0}   ccdf {c,6:0.0}");
            o.Add(q == null ? $"{n} {name} none: {why}" : string.Create(ci, $"{n} {name} {q.Kind} {q.Rate:0.000} err {q.Error:0.0000} worst {q.WorstError:0.000} doubt {q.Doubt:0.0000} f {q.Frequency - r.Center:0.00} dev {q.Deviation:0.0} {q.Filter} {q.Symbols.Length} {q.Bits}")); o.Add(string.Create(ci, $"{n} {name} report {s!.Kind} {s.Certainty} {s.Frequency - r.Center:0.000} {string.Join(" / ", s.Checks)}"));
        }
        if (Environment.GetEnvironmentVariable("CMU200_RESULTS") is { Length: > 0 } file) File.WriteAllLines(file + n + ".txt", o);
    }
}
