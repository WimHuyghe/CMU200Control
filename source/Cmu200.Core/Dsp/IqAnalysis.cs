// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

public sealed record IqSpectrum(double[] F, double[] Dbm, double Rbw, float[][] Frames, double FrameTime);
/// <summary>Results of a demodulated signal (amplitude in %, frequency in Hz or phase in rad).</summary>
public sealed record Demodulated(double[] T, double[] Y, double Plus, double Minus, double Rms, double Rate, double Sinad, double Thd, double[] AudioF, double[] AudioDb) { public double Half => (Plus - Minus) / 2; }
public sealed record CcdfResult(double[] Db, double[] Percent, double Average, double Peak, double[] At, double[] Readouts) { public double PeakToAverage => Peak - Average; }
public sealed record Pulse(double Start, double Width, double Period, double Rise, double Fall, double Top, double Base) { public double Duty => Width / Period; }
public sealed record PhaseNoisePoint(double Offset, double Dbc);

/// <summary>Everything that is calculated from a record of the I/Q recorder.</summary>
public static class IqAnalysis
{
    public static double Dbm(double i, double q) { double p = i * i + q * q; return p > 0 ? 10 * Math.Log10(p / 50 * 1e3) : -200; }
    /// <summary>Removes the small direct voltage of the analog-to-digital converter.</summary>
    public static IqRecord WithoutOffset(IqRecord r, double i0, double q0) => i0 == 0 && q0 == 0 ? r : r with { I = [.. r.I.Select(v => v - i0)], Q = [.. r.Q.Select(v => v - q0)] };
    public static double[] Time(IqRecord r) { var t = new double[r.Length]; for (int i = 0; i < t.Length; i++) t[i] = i / r.SampleRate; return t; }
    public static double[] Level(IqRecord r) { var y = new double[r.Length]; for (int i = 0; i < y.Length; i++) y[i] = Dbm(r.I[i], r.Q[i]); return y; }
    public static double Average(IqRecord r) { double s = 0; for (int i = 0; i < r.Length; i++) s += r.I[i] * r.I[i] + r.Q[i] * r.Q[i]; return SpectrumAnalysis.Log(s / r.Length / 50 * 1e3); }
    public static IqRecord Cut(IqRecord r, double from, double to) { int a = Math.Clamp((int)Math.Round(from * r.SampleRate), 0, r.Length), b = Math.Clamp((int)Math.Round(to * r.SampleRate), a, r.Length); return b - a < 16 || (a == 0 && b == r.Length) ? r : r with { I = r.I[a..b], Q = r.Q[a..b] }; }

    /// <summary>Average spectrum of overlapping parts of the record, with the separate spectra for the persistence and spectrogram displays.</summary>
    public static IqSpectrum Spectrum(IqRecord r, int size, WindowKind w, bool frames = true, double overlap = .5)
    {
        int n = Fft.NextPower(Math.Max(32, Math.Min(size, r.Length))); if (n > r.Length) n = Math.Max(32, n / 2); var (win, enbw, gain) = Windows.Get(w, n); int hop = Math.Max(1, (int)(n * (1 - overlap))); double half = Math.Min(.5, .6 * r.Bandwidth / r.SampleRate); int k = Math.Max(4, (int)(half * n)), m = 2 * k + 1; if (m > n) { k = n / 2 - 1; m = 2 * k + 1; }
        var sum = new double[m]; var l = new List<float[]>(); double[] re = new double[n], im = new double[n]; double s = 1 / (gain * n), c = 1e3 / 50; int count = 0; for (int a = 0; a + n <= r.Length || count == 0; a += hop)
        {
            for (int i = 0; i < n; i++) { int j = a + i; if (j < r.Length) { re[i] = r.I[j] * win[i]; im[i] = r.Q[j] * win[i]; } else re[i] = im[i] = 0; } Fft.Run(re, im); var f = frames ? new float[m] : null; for (int i = 0; i < m; i++) { int b = (i - k + n) % n; double p = (re[b] * re[b] + im[b] * im[b]) * s * s * c; sum[i] += p; if (f != null) f[i] = (float)(10 * Math.Log10(Math.Max(p, 1e-20))); } if (f != null) l.Add(f); count++;
        }
        var x = new double[m]; for (int i = 0; i < m; i++) { x[i] = r.Center + (i - k) * r.SampleRate / n; sum[i] = SpectrumAnalysis.Log(sum[i] / count); } return new(x, sum, enbw * r.SampleRate / n, [.. l], hop / r.SampleRate);
    }
    /// <summary>Phase in radians without jumps.</summary>
    public static double[] Phase(IqRecord r) { var p = new double[r.Length]; double turn = 0, last = 0; for (int i = 0; i < p.Length; i++) { double a = Math.Atan2(r.Q[i], r.I[i]); if (i > 0) { double d = a - last; if (d > Math.PI) turn -= 2 * Math.PI; else if (d < -Math.PI) turn += 2 * Math.PI; } last = a; p[i] = a + turn; } return p; }
    /// <summary>Straight line through the points: offset and slope.</summary>
    public static (double A, double B) Line(double[] y) { int n = y.Length; double mx = (n - 1) / 2.0, my = y.Average(), s = 0, q = 0; for (int i = 0; i < n; i++) { s += (i - mx) * (y[i] - my); q += (i - mx) * (i - mx); } double b = q > 0 ? s / q : 0; return (my - b * mx, b); }
    /// <summary>Difference between the carrier and the center frequency in Hz. The phase is weighted with the amplitude, so gaps between pulses do no harm.</summary>
    public static double CarrierOffset(IqRecord r) { double a = 0, b = 0; int d = 1; for (int round = 0; round < 1; round++) { for (int i = d; i < r.Length; i++) { a += r.I[i] * r.I[i - d] + r.Q[i] * r.Q[i - d]; b += r.Q[i] * r.I[i - d] - r.I[i] * r.Q[i - d]; } } return Math.Atan2(b, a) / (2 * Math.PI) * r.SampleRate; }
    /// <summary>Low-pass filter with a sharp edge.</summary>
    public static double[] LowPass(double[] y, double fs, double limit)
    {
        if (!(limit > 0) || limit >= fs / 2) return y; int n = Fft.NextPower(y.Length + 64); var (a, b) = Line(y); using Fast.Room ra = new(n), rb = new(n); Span<double> re = ra.Span, im = rb.Span; for (int i = 0; i < y.Length; i++) re[i] = y[i] - a - b * i; Pass(re, im, limit / fs * n); var r = new double[y.Length]; for (int i = 0; i < r.Length; i++) r[i] = re[i] + a + b * i; return r;
    }
    /// <summary>The same filter for two signals at once, in the time of one: they are the two parts of a complex signal, and the filter does not mix them.</summary>
    public static (double[] A, double[] B) LowPass(double[] y, double[] z, double fs, double limit)
    {
        if (!(limit > 0) || limit >= fs / 2) return (y, z); int m = y.Length, n = Fft.NextPower(m + 64); var (a, b) = Line(y); var (c, d) = Line(z); using Fast.Room ra = new(n), rb = new(n); Span<double> re = ra.Span, im = rb.Span; for (int i = 0; i < m; i++) { re[i] = y[i] - a - b * i; im[i] = z[i] - c - d * i; } Pass(re, im, limit / fs * n); double[] p = new double[m], q = new double[m]; for (int i = 0; i < m; i++) { p[i] = re[i] + a + b * i; q[i] = im[i] + c + d * i; } return (p, q);
    }
    /// <param name="c">The limit in lines of the transform.</param>
    private static void Pass(Span<double> re, Span<double> im, double c)
    {
        int n = re.Length; Fft.Run(re, im); int all = Math.Min(n / 2, (int)(.95 * c)), none = Math.Min(n / 2 + 1, (int)Math.Ceiling(1.05 * c)); for (int i = all; i < none; i++) { double f = i / c, g = f <= .95 ? 1 : f >= 1.05 ? 0 : .5 * (1 + Math.Cos(Math.PI * (f - .95) / .1)); re[i] *= g; im[i] *= g; if (i > 0 && i < n - i) { re[n - i] *= g; im[n - i] *= g; } }
        if (none <= n / 2) { re[none..(n - none + 1)].Clear(); im[none..(n - none + 1)].Clear(); } Fft.Run(re, im, true);
    }
    public enum Kind { Am, Fm, Pm }
    /// <summary>Demodulates amplitude (percent of the average), frequency (Hz) or phase (rad) and measures the audio signal in it.</summary>
    public static Demodulated Demodulate(IqRecord r, Kind k, double audio)
    {
        int n = r.Length; double[] y = new double[n], t = Time(r); double fs = r.SampleRate;
        if (k == Kind.Am) { double m = 0; for (int i = 0; i < n; i++) m += y[i] = Math.Sqrt(r.I[i] * r.I[i] + r.Q[i] * r.Q[i]); m /= n; for (int i = 0; i < n; i++) y[i] = m > 0 ? 100 * (y[i] / m - 1) : 0; }
        else { var p = Phase(r); if (k == Kind.Pm) { var (a, b) = Line(p); for (int i = 0; i < n; i++) y[i] = p[i] - a - b * i; } else { for (int i = 1; i < n - 1; i++) y[i] = (p[i + 1] - p[i - 1]) / (4 * Math.PI) * fs; y[0] = y[1]; y[^1] = y[^2]; double m = y.Average(); for (int i = 0; i < n; i++) y[i] -= m; } }
        y = LowPass(y, fs, audio); int cut = Math.Min(n / 20, 200); double hi = double.MinValue, lo = double.MaxValue, q = 0, mean = 0; for (int i = cut; i < n - cut; i++) mean += y[i]; mean /= n - 2 * cut; for (int i = cut; i < n - cut; i++) { double v = y[i] - mean; hi = Math.Max(hi, v); lo = Math.Min(lo, v); q += v * v; } var (rate, sinad, thd, af, ad) = Audio(y, fs, audio); return new(t, y, hi, lo, Math.Sqrt(q / (n - 2 * cut)), rate, sinad, thd, af, ad);
    }
    /// <summary>Strongest tone, its distortion and the ratio of signal to noise and distortion (dB).</summary>
    public static (double Rate, double Sinad, double Thd, double[] F, double[] Db) Audio(double[] y, double fs, double audio)
    {
        int n = Fft.NextPower(y.Length); if (n > y.Length) n /= 2; if (n < 64) return (double.NaN, double.NaN, double.NaN, [], []); var (w, _, gain) = Windows.Get(WindowKind.BlackmanHarris, n); double m = 0; for (int i = 0; i < n; i++) m += y[i]; m /= n; double[] re = new double[n], im = new double[n]; for (int i = 0; i < n; i++) re[i] = (y[i] - m) * w[i]; Fft.Run(re, im); int top = Math.Clamp((int)(Math.Min(audio > 0 ? audio : fs / 2, fs / 2) / fs * n), 8, n / 2 - 1); var p = new double[top + 1]; for (int i = 0; i <= top; i++) p[i] = (re[i] * re[i] + im[i] * im[i]) / (gain * n * gain * n) * 4 / 2;
        int k = 4; for (int i = 4; i <= top; i++) if (p[i] > p[k]) k = i; double Line(int c, int s = 4) { double a = 0; for (int i = Math.Max(1, c - s); i <= Math.Min(top, c + s); i++) a += p[i]; return a; } double total = 0; for (int i = 4; i <= top; i++) total += p[i]; double f1 = Line(k), rest = Math.Max(1e-30, total - f1), h = 0; double num = 0; for (int i = Math.Max(1, k - 3); i <= Math.Min(top, k + 3); i++) num += i * p[i]; double kk = num / Math.Max(1e-300, Line(k, 3)); for (int j = 2; j <= 9 && kk * j <= top - 4; j++) h += Line((int)Math.Round(kk * j));
        var f = new double[top + 1]; var d = new double[top + 1]; for (int i = 0; i <= top; i++) { f[i] = i * fs / n; d[i] = 10 * Math.Log10(Math.Max(p[i], 1e-30)); } if (kk < 9.5) { var (at, sinad, thd) = FewPeriods(y, n, kk, top); return (at * fs / n, sinad, thd, f, d); } return (kk * fs / n, 10 * Math.Log10(total / rest), 100 * Math.Sqrt(h / f1), f, d);
    }
    /// <summary>
    /// With only a few periods in the record the lines of the tone and of its harmonics run into each other in the spectrum. Then a sine with its harmonics is fitted to the signal itself; what is left is noise.
    /// </summary>
    /// <param name="periods">About so many periods are in the first <paramref name="n"/> values.</param><param name="most">The highest number of periods that counts: the audio bandwidth.</param>
    private static (double Periods, double Sinad, double Thd) FewPeriods(double[] y, int n, double periods, int most)
    {
        int step = Math.Max(1, n / Math.Max(512, 4 * most)), m = n / step; var u = new double[m]; double all = 0, square = 0; for (int i = 0; i < m; i++) { double s = Math.Sin(Math.PI * (i + .5) / m), h = s * s, v = y[i * step]; all += h; u[i] = h * v; square += h * v * v; }
        // the sum of the weights times cos(l·x) and sin(l·x) over the whole record has a formula
        static (double C, double S) Row(double t, int m) { double d = Math.Sin(t / 2), g = Math.Abs(d) < 1e-9 ? m * Math.Cos(m * t / 2) / Math.Cos(t / 2) : Math.Sin(m * t / 2) / d; var (s, c) = Math.SinCos(t * (m - 1) / 2); return (g * c, g * s); }
        (double C, double S) Weight(double t) { double p = 2 * Math.PI / m; var (sp, cp) = Math.SinCos(p / 2); var a = Row(t, m); var b = Row(t + p, m); var c = Row(t - p, m); return (.5 * a.C - .25 * (b.C * cp - b.S * sp + c.C * cp + c.S * sp), .5 * a.S - .25 * (b.S * cp + b.C * sp + c.S * cp - c.C * sp)); }
        (double Noise, double[] A) Fit(double f)
        {
            int orders = Math.Clamp((int)(most / f), 1, 9), k = 2 * orders + 1; var a = new double[k, k + 1]; double x = 2 * Math.PI * f * step / n; var l = new (double C, double S)[2 * orders + 1]; for (int j = 0; j < l.Length; j++) l[j] = Weight(j * x); a[0, 0] = l[0].C; a[0, k] = Fast.Tone(u, 0).C; for (int j = 1; j <= orders; j++) { (a[0, 2 * j - 1], a[0, 2 * j]) = (a[2 * j - 1, 0], a[2 * j, 0]) = l[j]; (a[2 * j - 1, k], a[2 * j, k]) = Fast.Tone(u, j * x); }
            // products of two of them are sums of the tones with the sum and the difference of their numbers; row 2j − 1 is the cosine, row 2j the sine
            for (int j = 1; j <= orders; j++) for (int i = 1; i <= orders; i++) { var p = l[i + j]; var q = l[Math.Abs(i - j)]; double qs = i >= j ? q.S : -q.S; a[2 * j - 1, 2 * i - 1] = .5 * (q.C + p.C); a[2 * j, 2 * i] = .5 * (q.C - p.C); a[2 * j - 1, 2 * i] = .5 * (p.S + qs); a[2 * j, 2 * i - 1] = .5 * (p.S - qs); }
            var right = new double[k]; for (int r = 0; r < k; r++) right[r] = a[r, k]; for (int p = 0; p < k; p++) { double d = a[p, p]; if (Math.Abs(d) < 1e-12) continue; for (int r = p + 1; r < k; r++) { double q = a[r, p] / d; for (int c = p; c <= k; c++) a[r, c] -= q * a[p, c]; } }
            var o = new double[k]; for (int r = k - 1; r >= 0; r--) { double s = a[r, k]; for (int c = r + 1; c < k; c++) s -= a[r, c] * o[c]; o[r] = Math.Abs(a[r, r]) < 1e-12 ? 0 : s / a[r, r]; } double rest = square; for (int r = 0; r < k; r++) rest -= o[r] * right[r]; return (Math.Max(0, rest) / all, o);
        }
        double lo = Math.Max(1, periods - .7), hi = periods + .7; const double g = .6180339887; double x1 = hi - g * (hi - lo), x2 = lo + g * (hi - lo), r1 = Fit(x1).Noise, r2 = Fit(x2).Noise; for (int i = 0; i < 24; i++) if (r1 < r2) { (hi, x2, r2) = (x2, x1, r1); x1 = hi - g * (hi - lo); r1 = Fit(x1).Noise; } else { (lo, x1, r1) = (x1, x2, r2); x2 = lo + g * (hi - lo); r2 = Fit(x2).Noise; }
        double best = (lo + hi) / 2; var (noise, t) = Fit(best); double tone = (t[1] * t[1] + t[2] * t[2]) / 2, harmonics = 0; for (int j = 3; j < t.Length; j++) harmonics += t[j] * t[j] / 2; if (!(tone > 0)) return (best, 0, double.NaN); return (best, 10 * Math.Log10((tone + harmonics + noise) / Math.Max(1e-30, harmonics + noise)), 100 * Math.Sqrt(harmonics / tone));
    }
    private sealed class Power { public readonly double[] P; public readonly double Sum; public Power(IqRecord r) { P = new double[r.Length]; for (int i = 0; i < P.Length; i++) Sum += P[i] = r.I[i] * r.I[i] + r.Q[i] * r.Q[i]; Array.Sort(P); } }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IqRecord, Power> Powers = [];
    /// <summary>Sorts the powers of a record for the distribution, before it is needed.</summary>
    public static void Sort(IqRecord r) => Powers.GetValue(r, q => new(q));
    /// <summary>The place of the first value that is not lower than this one.</summary>
    private static int First(double[] sorted, double v) { int a = 0, b = sorted.Length; while (a < b) { int m = (a + b) / 2; if (sorted[m] < v) a = m + 1; else b = m; } return a; }
    /// <summary>How much of the time the power is higher than the average by a number of dB.</summary>
    public static CcdfResult Ccdf(IEnumerable<IqRecord> records)
    {
        // the sorted powers of a record are kept with it, so that only the newest record must be sorted
        var l = records.Select(r => Powers.GetValue(r, q => new(q))).ToArray(); int all = l.Sum(s => s.P.Length); double avg = l.Sum(s => s.Sum) / all, peak = l.Max(s => s.P[^1]); int n = 301; double[] x = new double[n], y = new double[n]; var under = new int[n]; for (int i = 0; i < n; i++) { x[i] = i * .05; double lim = avg * Math.Pow(10, x[i] / 10); foreach (var s in l) under[i] += First(s.P, lim); y[i] = 100.0 * (all - under[i]) / all; if (y[i] <= 0) y[i] = double.NaN; }
        // the value with this number in the order of all records: it is between two points of the curve, and only the values between them must be sorted
        double Number(int k) { int hi = Array.FindIndex(under, u => u > k), lo = hi < 0 ? n - 1 : hi - 1; double a = lo < 0 ? double.NegativeInfinity : avg * Math.Pow(10, x[lo] / 10), b = hi < 0 ? double.PositiveInfinity : avg * Math.Pow(10, x[hi] / 10); var some = new List<double>(); int before = 0; foreach (var s in l) { int i = First(s.P, a), j = First(s.P, b); before += i; some.AddRange(s.P.AsSpan(i..j)); } some.Sort(); return some[k - before]; }
        double[] at = [10, 1, .1, .01, .001]; var ro = at.Select(q => all * q / 100 < 3 ? double.NaN : 10 * Math.Log10(Number(Math.Clamp((int)Math.Ceiling(all * (1 - q / 100)) - 1, 0, all - 1)) / avg)).ToArray(); return new(x, y, SpectrumAnalysis.Log(avg / 50 * 1e3), SpectrumAnalysis.Log(peak / 50 * 1e3), at, ro);
    }
    /// <summary>The same curve for noise: the reference in the plot.</summary>
    public static double GaussCcdf(double db) => 100 * Math.Exp(-Math.Pow(10, db / 10));

    /// <summary>Pulses in a curve of power against time (dBm); widths at half of the voltage, edges between 10 and 90 %.</summary>
    public static List<Pulse> Pulses(double[] t, double[] dbm)
    {
        var l = new List<Pulse>(); int n = dbm.Length; if (n < 20) return l; var v = dbm.Select(d => double.IsNaN(d) ? 0 : SpectrumAnalysis.Volts(d)).ToArray(); var s = (double[])v.Clone(); Array.Sort(s); double top = s[(int)(n * .98)]; double bottom = s[(int)(n * .1)]; if (bottom > .7 * top) { bottom = s[0]; if (bottom > .7 * top) return l; } var high = v.Where(q => q > .6 * top).ToArray(); double on = high.Length > 0 ? high.OrderBy(q => q).ElementAt(high.Length / 2) : top;
        double half = (on + bottom) / 2, l10 = bottom + .1 * (on - bottom), l90 = bottom + .9 * (on - bottom); double Cross(int i, double lim) => t[i - 1] + (lim - v[i - 1]) / (v[i] - v[i - 1]) * (t[i] - t[i - 1]); var ups = new List<(double Mid, double Edge)>(); var downs = new List<(double Mid, double Edge)>(); bool is_on = v[0] > half;
        for (int i = 1; i < n; i++)
        {
            if (!is_on && v[i] > half && v[i - 1] <= half) { int a = i; while (a > 1 && v[a - 1] > l10) a--; int b = i; while (b < n - 1 && v[b] < l90) b++; ups.Add((Cross(i, half), Math.Max(0, Cross(b, l90) - Cross(a, l10)))); is_on = true; }
            else if (is_on && v[i] < half && v[i - 1] >= half) { int a = i; while (a > 1 && v[a - 1] < l90) a--; int b = i; while (b < n - 1 && v[b] > l10) b++; downs.Add((Cross(i, half), Math.Max(0, Cross(b, l10) - Cross(a, l90)))); is_on = false; }
        }
        double topDb = 20 * Math.Log10(on / Math.Sqrt(.05)), baseDb = 20 * Math.Log10(Math.Max(bottom, 1e-9) / Math.Sqrt(.05)); /* both lists are in the order of time */ int nd = 0, nu = 0; foreach (var (u, r) in ups) { while (nd < downs.Count && !(downs[nd].Mid > u)) nd++; while (nu < ups.Count && !(ups[nu].Mid > u)) nu++; int d = nd < downs.Count ? nd : -1; double w = d < 0 ? double.NaN : downs[d].Mid - u, next = nu < ups.Count ? ups[nu].Mid : double.NaN; l.Add(new(u, w, next - u, r, d < 0 ? double.NaN : downs[d].Edge, topDb, baseDb)); } return l;
    }

    // ------------------------------------------------------------------ phase noise
    /// <summary>Power density of the phase of one record in rad²/Hz; the carrier is taken out by a straight line.</summary>
    public static (double[] F, double[] S) PhaseDensity(IqRecord r)
    {
        int n = Fft.NextPower(r.Length); if (n > r.Length) n /= 2; var p = Phase(r with { I = r.I[..n], Q = r.Q[..n] }); var (a, b) = Line(p); var (w, _, _) = Windows.Get(WindowKind.Hann, n); double u = w.Sum(q => q * q); double[] re = new double[n], im = new double[n]; for (int i = 0; i < n; i++) re[i] = (p[i] - a - b * i) * w[i]; Fft.Run(re, im); int m = n / 2; double[] f = new double[m], s = new double[m]; for (int i = 0; i < m; i++) { f[i] = i * r.SampleRate / n; s[i] = 2 * (re[i] * re[i] + im[i] * im[i]) / (r.SampleRate * u); } return (f, s);
    }
    /// <summary>L(f) in dBc/Hz on logarithmic steps: the average of all points in a step. Lines (spurs) are taken out with <paramref name="hideSpurs"/>.</summary>
    public static List<PhaseNoisePoint> OffsetCurve(double[] f, double[] s, double lo, double hi, int perDecade, bool hideSpurs)
    {
        var l = new List<PhaseNoisePoint>(); int steps = (int)Math.Ceiling(Math.Log10(hi / lo) * perDecade); for (int k = 0; k < steps; k++) { double a = lo * Math.Pow(10, (double)k / perDecade), b = lo * Math.Pow(10, (k + 1.0) / perDecade), c = Math.Sqrt(a * b); if (c > hi) break; int i = SpectrumAnalysis.Index(f, a), j = SpectrumAnalysis.Index(f, b); double v; if (j - i < 1) { if (f.Length < 3 || c < f[2]) continue; v = SpectrumAnalysis.Interpolate(f, s, c); } else { var q = s[i..j]; if (hideSpurs && q.Length > 4) { var o = (double[])q.Clone(); Array.Sort(o); double med = o[o.Length / 2]; v = q.Where(z => z < 12 * med).Average(); } else v = q.Average(); } if (v > 0) l.Add(new(c, 10 * Math.Log10(v / 2))); } return l;
    }
    /// <summary>Phase error (rad, r.m.s.) and jitter (s, r.m.s.) between two offsets.</summary>
    public static (double Phase, double Jitter, double ResidualFm) Integrate(IReadOnlyList<PhaseNoisePoint> l, double lo, double hi, double carrier) { double a = 0, fm = 0; for (int i = 1; i < l.Count; i++) { double x0 = Math.Max(lo, l[i - 1].Offset), x1 = Math.Min(hi, l[i].Offset); if (x1 <= x0) continue; double p = 2 * (Math.Pow(10, l[i - 1].Dbc / 10) + Math.Pow(10, l[i].Dbc / 10)) / 2, f = Math.Sqrt(x0 * x1); a += p * (x1 - x0); fm += p * f * f * (x1 - x0); } double ph = Math.Sqrt(a); return (ph, ph / (2 * Math.PI * carrier), Math.Sqrt(fm)); }
}
/// <summary>Errors of an I/Q modulator or demodulator: difference of the amplitudes, error of the 90 degrees, direct voltages, and how much weaker the mirror signal is.</summary>
public sealed record IqImbalance(double GainDb, double PhaseDeg, double OffsetI, double OffsetQ, double ImageDb, double LeakDb)
{
    /// <summary>For one tone beside the center: the record must hold several periods.</summary>
    public static IqImbalance Of(IqRecord r)
    {
        // weighted with a Hann window, so it does not matter that the record holds a broken number of periods
        int n = r.Length; if (n < 64) throw new CmuException("The record is too short."); var w = new double[n]; double sum = 0; for (int i = 0; i < n; i++) sum += w[i] = .5 - .5 * Math.Cos(2 * Math.PI * (i + .5) / n); double mi = 0, mq = 0, ii = 0, qq = 0, iq = 0; for (int i = 0; i < n; i++) { mi += w[i] * r.I[i]; mq += w[i] * r.Q[i]; } mi /= sum; mq /= sum; for (int i = 0; i < n; i++) { double a = r.I[i] - mi, b = r.Q[i] - mq; ii += w[i] * a * a; qq += w[i] * b * b; iq += w[i] * a * b; }
        double g = Math.Sqrt(qq / ii), s = Math.Clamp(iq / Math.Sqrt(ii * qq), -1, 1), c = Math.Sqrt(1 - s * s); return new(20 * Math.Log10(g), Math.Asin(s) * 180 / Math.PI, mi, mq, 10 * Math.Log10((1 + 2 * g * c + g * g) / Math.Max(1e-12, 1 - 2 * g * c + g * g)), 10 * Math.Log10((mi * mi + mq * mq + 1e-18) / ((ii + qq) / sum)));
    }
}
