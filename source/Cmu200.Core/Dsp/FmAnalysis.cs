// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>The filter behind the FM demodulator. Voice = 300 Hz to 3 kHz; Ccitt = the telephone filter of ITU-T O.41, 0 dB at 800 Hz; Wide = 50 Hz to 15 kHz.</summary>
public enum FmFilter { Wide, Voice, Ccitt }
/// <summary>What was found in an FM signal. Deviation and offset in Hz, distortion in %, SINAD in dB. <paramref name="Rms"/> is the deviation behind the filter; the peaks are measured there too.</summary>
public sealed record FmReading(DateTime Time, double Power, double Offset, double Plus, double Minus, double Rms, double Tone, double ToneRms, double Sinad, double Distortion, double[] F, double[] Db)
{
    /// <summary>Half of the distance between the highest and the lowest frequency.</summary>
    public double Peak => (Plus - Minus) / 2;
}

/// <summary>Measures an FM transmitter from a record of the I/Q recorder.</summary>
public static class FmAnalysis
{
    // ITU-T O.41, telephone circuits: frequency in Hz and weight in dB
    private static readonly double[] CcittF = [16.66, 50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000, 1200, 1400, 1600, 1800, 2000, 2500, 3000, 3500, 4000, 4500, 5000, 6000], CcittDb = [-85, -63, -41, -21, -10.6, -6.3, -3.6, -2, -.9, 0, .6, 1, 0, -.9, -1.7, -2.4, -3, -4.2, -5.6, -8.5, -15, -25, -36, -43];
    /// <summary>The weight of a filter at this frequency, as a voltage.</summary>
    public static double Weight(FmFilter k, double f)
    {
        if (f <= 0) return 0; if (k == FmFilter.Ccitt) { double db = f <= CcittF[0] ? CcittDb[0] : f >= CcittF[^1] ? CcittDb[^1] - 40 * Math.Log2(f / CcittF[^1]) : SpectrumAnalysis.Interpolate(CcittF, CcittDb, f); return Math.Pow(10, db / 20); }
        var (lo, hi) = k == FmFilter.Voice ? (300.0, 3000.0) : (50, 15000); return 1 / Math.Sqrt((1 + Math.Pow(lo / f, 8)) * (1 + Math.Pow(f / hi, 12)));
    }
    /// <summary>The weight of a de-emphasis with this time constant (seconds; 0 = none), 1 at low frequencies. The radio services use 6 dB per octave: that is 750 µs, 1 at 1 kHz.</summary>
    public static double DeEmphasis(double tau, double f) { if (tau <= 0) return 1; double At(double x) => 1 / Math.Sqrt(1 + Math.Pow(2 * Math.PI * x * tau, 2)); return tau >= 3e-4 ? At(f) / At(1000) : At(f); }

    /// <summary>The frequency against time in Hz from the center of the record.</summary>
    public static double[] Frequency(IqRecord r)
    {
        int n = r.Length; var y = new double[n]; for (int i = 1; i < n; i++) y[i] = Math.Atan2(r.Q[i] * r.I[i - 1] - r.I[i] * r.Q[i - 1], r.I[i] * r.I[i - 1] + r.Q[i] * r.Q[i - 1]) * r.SampleRate / (2 * Math.PI); if (n > 1) y[0] = y[1]; return y;
    }
    /// <summary>Filters a real signal in the frequency domain; the mean value is taken away.</summary>
    public static double[] Filter(double[] y, double fs, Func<double, double> weight)
    {
        // the signal is continued with its own mirror image, so there is no jump at its ends
        int n = y.Length, m = Fft.NextPower(2 * n); double mean = y.Average(); double[] re = new double[m], im = new double[m]; for (int i = 0; i < n; i++) { re[i] = y[i] - mean; } int gap = m - n; for (int i = 0; i < gap; i++) { int a = Math.Min(i, 2 * n - 1), k = a < n ? n - 1 - a : a - n; re[n + i] = i < gap / 2 ? re[Math.Max(0, n - 1 - i)] : re[Math.Min(n - 1, gap - 1 - i)]; }
        Fft.Run(re, im); for (int i = 0; i <= m / 2; i++) { double w = i == 0 ? 0 : weight(i * fs / m); re[i] *= w; im[i] *= w; if (i > 0 && i < m / 2) { re[m - i] *= w; im[m - i] *= w; } } Fft.Run(re, im, true); return re[..n];
    }
    /// <param name="tone">The frequency of the tone when it is known (Hz); 0 = the strongest line.</param>
    public static FmReading Read(IqRecord r, FmFilter filter, double deEmphasis = 0, double tone = 0)
    {
        double fs = r.SampleRate; var y = Frequency(r); int n = y.Length; double W(double f) => Weight(filter, f) * DeEmphasis(deEmphasis, f);
        // the spectrum of the frequency against time: a window with side lobes far below everything that is measured here
        int m = 1; while (2 * m <= n) m <<= 1; var (w, _, _) = Windows.Get(WindowKind.BlackmanHarris, m); double sq = 0, mean0 = 0, sw = 0; for (int i = 0; i < m; i++) { mean0 += w[i] * y[(n - m) / 2 + i]; sw += w[i]; } mean0 /= sw; /* the mean with the window: then nothing of the offset is left beside 0 Hz */ double[] re = new double[m], im = new double[m]; for (int i = 0; i < m; i++) { re[i] = (y[(n - m) / 2 + i] - mean0) * w[i]; sq += w[i] * w[i]; }
        Fft.Run(re, im); int half = m / 2; double df = fs / m; var raw = new double[half]; for (int i = 1; i < half; i++) raw[i] = 2 * (re[i] * re[i] + im[i] * im[i]) / (sq * m); /* mean square per bin */ const int Lobe = 4;
        double top = Math.Min(half - 1, 20000 / df); var p = new double[half]; double total = 0; for (int i = 1; i <= top; i++) { double q = W(i * df); p[i] = raw[i] * q * q; total += p[i]; }
        int k = 0; if (tone > 0) { int c = (int)Math.Round(tone / df); for (int i = Math.Max(1, c - 2); i <= Math.Min(top, c + 2); i++) if (k == 0 || p[i] > p[k]) k = i; } else for (int i = Math.Min(Lobe, (int)top); i <= top; i++) if (k == 0 || p[i] > p[k]) k = i;
        double Around(int c) { double s = 0; for (int i = Math.Max(1, c - Lobe); i <= Math.Min(top, c + Lobe); i++) s += p[i]; return s; } double sig = Around(k), rest = Math.Max(1e-30, total - sig); double a = 0, b = 0; for (int i = Math.Max(1, k - Lobe); i <= Math.Min(half - 1, k + Lobe); i++) { a += raw[i] * i; b += raw[i]; } double found = tone > 0 ? tone : b > 0 ? a / b * df : 0;
        // the noise below the line of the tone is as strong as beside it
        double beside = 0; int cnt = 0; foreach (int i in Enumerable.Range(k - 3 * Lobe, 2 * Lobe).Concat(Enumerable.Range(k + Lobe + 1, 2 * Lobe))) if (i >= 1 && i <= top) { beside += p[i]; cnt++; } if (cnt > 0) { double under = Math.Min(beside / cnt * (2 * Lobe + 1), sig); rest += under; sig -= under; }
        double harm = 0; for (int h = 2; h <= 9; h++) { double at = found * h / df; if (at + Lobe < top) harm += Around((int)Math.Round(at)); }
        // the carrier frequency is the mean over whole periods of the tone, by a fit of a constant and the tone. The tone is taken out before the filter and put back behind it: then the ends of the record do no harm
        bool has = sig > rest / 2; if (has && tone <= 0) found = Exact(y, fs, found); var fit = has ? Fit(y, fs, found, 0, n) : (C: mean0, A: 0.0, B: 0.0); double offset = fit.C, wt = W(found), ow = 2 * Math.PI * found / fs; var left = new double[n]; for (int i = 0; i < n; i++) { var (sn, cs) = Math.SinCos(ow * i); left[i] = y[i] - fit.C - fit.A * cs - fit.B * sn; }
        var z = Filter(left, fs, W); int cut = n / 16; double plus = double.MinValue, minus = double.MaxValue; for (int i = cut; i < n - cut; i++) { var (sn, cs) = Math.SinCos(ow * i); double v = z[i] + wt * (fit.A * cs + fit.B * sn); plus = Math.Max(plus, v); minus = Math.Min(minus, v); }
        double ratio = total / rest; double[] fx = new double[(int)top], db = new double[(int)top]; for (int i = 0; i < fx.Length; i++) { fx[i] = (i + 1) * df; db[i] = 20 * Math.Log10(Math.Sqrt(p[i + 1]) + 1e-6); }
        return new(r.Time, IqAnalysis.Average(r), offset, plus, minus, Math.Sqrt(total), found, Math.Sqrt(Math.Max(0, sig)), 10 * Math.Log10(ratio), sig > 0 ? 100 * Math.Sqrt(harm / sig) : double.NaN, fx, db);
    }
    /// <summary>A constant, a cosine and a sine of this frequency by least squares in a part of a signal; the time counts from its first sample.</summary>
    public static (double C, double A, double B) Fit(double[] y, double fs, double f, int from, int to)
    {
        var a = new double[3, 4]; double w = 2 * Math.PI * f / fs; Span<double> v = stackalloc double[3]; for (int i = from; i < to; i++) { var (s, c) = Math.SinCos(w * i); (v[0], v[1], v[2]) = (1, c, s); for (int j = 0; j < 3; j++) { for (int k = 0; k < 3; k++) a[j, k] += v[j] * v[k]; a[j, 3] += v[j] * y[i]; } }
        for (int j = 0; j < 3; j++) { if (Math.Abs(a[j, j]) < 1e-9) return (y.Average(), 0, 0); for (int i = 0; i < 3; i++) if (i != j) { double q = a[i, j] / a[j, j]; for (int k = j; k < 4; k++) a[i, k] -= q * a[j, k]; } } return (a[0, 3] / a[0, 0], a[1, 3] / a[1, 1], a[2, 3] / a[2, 2]);
    }
    /// <summary>The frequency of a tone from its phase in the two halves of the record.</summary>
    public static double Exact(double[] y, double fs, double f)
    {
        int n = y.Length, h = n / 2; for (int round = 0; round < 3; round++) { var a = Fit(y, fs, f, 0, h); var b = Fit(y, fs, f, h, n); double d = Math.Atan2(b.A * a.B - b.B * a.A, b.A * a.A + b.B * a.B); f += d / (2 * Math.PI) * fs / h; } return f;
    }
    /// <summary>The average of several readings: powers of the noise and the tone are added, not decibels.</summary>
    public static FmReading Mean(IReadOnlyList<FmReading> l)
    {
        if (l.Count == 1) return l[0]; double A(Func<FmReading, double> f) => l.Average(f); double sinad = 10 * Math.Log10(l.Sum(q => q.Rms * q.Rms) / l.Sum(q => q.Rms * q.Rms / Math.Pow(10, q.Sinad / 10)));
        return new(l[^1].Time, 10 * Math.Log10(A(q => Math.Pow(10, q.Power / 10))), A(q => q.Offset), A(q => q.Plus), A(q => q.Minus), Math.Sqrt(A(q => q.Rms * q.Rms)), A(q => q.Tone), Math.Sqrt(A(q => q.ToneRms * q.ToneRms)), sinad, A(q => q.Distortion), l[^1].F, [.. l[0].Db.Select((_, i) => 10 * Math.Log10(l.Average(q => Math.Pow(10, q.Db[i] / 10))))]);
    }
}
