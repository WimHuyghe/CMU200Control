// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Numerics;

namespace Cmu200.Core.Dsp;

/// <summary>A peak. With a <paramref name="Width"/> it is a broad signal with ripple on its top: X is the center of the signal, Y its highest level. Width 0 = a line, X and Y are its top.</summary>
public sealed record SpectrumPeak(int Index, double X, double Y, double Prominence, double Width = 0);
public sealed record ChannelResult(string Name, double Offset, double Bandwidth, double Dbm, double Relative, double Density);
public sealed record OccupiedBand(double Low, double High, double Bandwidth, double Center, double Total);
public sealed record HarmonicResult(int Order, double Frequency, double Dbm, double Dbc)
{
    /// <summary>The place of its top on the curve.</summary>
    public double X { get; init; } = double.NaN; public double Y { get; init; } = double.NaN; /// <summary>It does not stand above the noise: the level is the one of the noise, the harmonic is weaker.</summary>
    public bool Weak { get; init; } /// <summary>Its frequency is not in the spectrum, so it has no level.</summary>
    public bool Outside => double.IsNaN(Dbm); /// <summary>Measured by itself, with a narrow span.</summary>
    public bool Own { get; init; } /// <summary>The level changes by so many dB with another level setting: the receiver makes a part of it.</summary>
    public double Uncertain { get; init; } public double Percent => SpectrumAnalysis.Percent(Dbc);
}
/// <summary>The harmonics in one spectrum. <paramref name="ThdN"/>: everything in the spectrum beside the signal, noise and harmonics together, compared with the signal in dB.</summary>
public sealed record DistortionResult(List<HarmonicResult> Lines, double ThdN, double Lo, double Hi)
{
    /// <summary>The noise of the whole spectrum together, in dB from the signal: it grows with the width of the spectrum.</summary>
    public double Noise { get; init; } = double.NaN;
    /// <summary>The lines that are no harmonics, together, in dB from the signal; NaN = none.</summary>
    public double Others { get; init; } = double.NaN;
}
/// <summary>A line that the receiver itself can make when a strong signal is present somewhere else.</summary>
public sealed record SpurHint(double At, double Source, string Text);

/// <summary>Measurements on a spectrum in dBm with equal steps.</summary>
public static class SpectrumAnalysis
{
    /// <summary>The noise bandwidth of the resolution filter (Gaussian) divided by its 3 dB width.</summary>
    public const double NoiseFactor = 1.0645;
    /// <summary>The width of a rectangular filter that lets the same noise power through. The width of the filter of 9 kHz for emissions is the one at 6 dB, so it is narrower than its name.</summary>
    public static double NoiseWidth(double rbw) => rbw == Instrument.LowRange.Emi ? .737 * rbw : NoiseFactor * rbw;
    public static double Lin(double db) => Math.Pow(10, db / 10); /* no value stays no value */ public static double Log(double p) => p > 0 ? 10 * Math.Log10(p) : double.IsNaN(p) ? p : -300;
    public static double Volts(double dbm) => Math.Sqrt(Lin(dbm) * 1e-3 * 50);

    /// <summary>Local maxima that stand at least <paramref name="excursion"/> dB above the valleys beside them, highest first. Ripple that is smaller makes no peaks of its own: such a broad signal is one peak, at its center. With the resolution bandwidth <paramref name="rbw"/>, valleys that the sweep of the receiver makes in a moving signal do not count either.</summary>
    public static List<SpectrumPeak> Peaks(double[] x, double[] y, double excursion = 6, double threshold = double.NegativeInfinity, int max = 50, bool dips = false, double rbw = 0)
    {
        int n = y.Length; var l = new List<SpectrumPeak>(); if (n < 3) return l; var full = dips ? y : Filled(x, y, rbw); double V(int i) => dips ? -y[i] : full[i];
        for (int i = 0; i < n; i++)
        {
            double v = V(i); if (double.IsNaN(v) || v < threshold && !dips || i > 0 && V(i - 1) >= v || i < n - 1 && V(i + 1) > v) continue; if (dips && (i == 0 || i == n - 1)) continue;
            double a = v, b = v; int p = i - 1; while (p >= 0 && V(p) < v) a = Math.Min(a, V(p--)); int q = i + 1; while (q < n && V(q) <= v) b = Math.Min(b, V(q++)); double prom = v - (p < 0 && q >= n ? Math.Min(a, b) : p < 0 ? b : q >= n ? a : Math.Max(a, b)); if (prom < excursion) continue;
            var (px, py) = Vertex(x, y, i); l.Add(Broad(x, full, i, excursion, prom, dips) is { } w ? new(i, w.Center, py, prom, w.Width) : new(i, px, py, prom));
        }
        l.Sort((a, b) => dips ? a.Y.CompareTo(b.Y) : b.Y.CompareTo(a.Y)); if (l.Count > max) l.RemoveRange(max, l.Count - max); return l;
    }
    /// <summary>
    /// The spectrum without valleys that cannot be there. The receiver sweeps: a signal that moves meanwhile (FM) is sometimes in the resolution filter and sometimes not, which cuts deep and very narrow valleys in the curve. Between two lines that
    /// are really there, a valley is never steeper than the filter; where the curve falls faster beside a top, it is filled up to a slope that is a little less steep than the filter.
    /// </summary>
    private static double[] Filled(double[] x, double[] y, double rbw)
    {
        int n = y.Length, w = rbw > 0 && n > 1 ? (int)Math.Min(600, 2.4 * rbw / ((x[^1] - x[0]) / (n - 1))) : 0; if (w < 1) return y; double step = (x[^1] - x[0]) / (n - 1); var below = new double[w + 1]; for (int k = 0; k <= w; k++) below[k] = 2 + 15 * Math.Pow(k * step / rbw, 2); var r = (double[])y.Clone();
        for (int i = 0; i < n; i++) { double v = r[i]; if (double.IsNaN(v)) continue; for (int k = Math.Max(0, i - w); k <= Math.Min(n - 1, i + w); k++) { double e = y[k] - below[Math.Abs(k - i)]; if (e > v) v = e; } r[i] = v; } return r;
    }
    /// <summary>
    /// The center and the width of a broad signal with ripple on its top, for example FM: <paramref name="i"/> is its highest point. Null for one line: when no second top almost as high belongs to it, or when the signal goes on outside the
    /// spectrum. A top belongs to it when the valley between them is less than <paramref name="excursion"/> deep. The center is the middle between the two flanks, so it does not depend on which ripple is the highest one at this moment.
    /// </summary>
    private static (double Center, double Width)? Broad(double[] x, double[] y, int i, double excursion, double prominence, bool dips)
    {
        int n = y.Length; double V(int k) => k < 0 || k >= n ? double.NegativeInfinity : dips ? -y[k] : y[k]; double v = V(i), top = v - Math.Min(5, excursion / 2), flank = v - Math.Min(excursion, prominence / 2);
        int Last(int way) { double low = v; int far = i; for (int k = i + way; k > 0 && k < n - 1; k += way) { double q = V(k); if (double.IsNaN(q)) break; if (q >= top && q > V(k - way) && q >= V(k + way)) { if (low <= q - excursion || q > v) break; far = k; } low = Math.Min(low, q); } return far; }
        int a = Last(-1), b = Last(1); if (a == b) return null; while (a >= 0 && V(a) > flank) a--; while (b < n && V(b) > flank) b++; if (a < 0 || b >= n || double.IsNaN(y[a]) || double.IsNaN(y[b])) return null; double At(int o, int k) => x[o] + (flank - V(o)) / (V(k) - V(o)) * (x[k] - x[o]); double lo = At(a, a + 1), hi = At(b, b - 1); return ((lo + hi) / 2, hi - lo);
    }
    /// <summary>The peak of which point <paramref name="i"/> is a part: its top, or its center for a broad signal (see <see cref="Peaks"/>).</summary>
    public static SpectrumPeak PeakAt(double[] x, double[] y, int i, double excursion, double rbw = 0)
    {
        var f = Filled(x, y, rbw); int n = f.Length; for (int turn = 0; turn < 8; turn++) { int m = i; for (int k = i - 1; k >= 0 && f[k] > f[i] - excursion; k--) if (f[k] > f[m]) m = k; for (int k = i + 1; k < n && f[k] > f[i] - excursion; k++) if (f[k] > f[m]) m = k; if (m == i) break; i = m; }
        double v = f[i], a = v, b = v; int p = i - 1, q = i + 1; while (p >= 0 && f[p] < v) a = Math.Min(a, f[p--]); while (q < n && f[q] <= v) b = Math.Min(b, f[q++]); double prom = v - (p < 0 && q >= n ? Math.Min(a, b) : p < 0 ? b : q >= n ? a : Math.Max(a, b)); var (px, py) = Vertex(x, y, i); return prom >= excursion && Broad(x, f, i, excursion, prom, false) is { } w ? new(i, w.Center, py, prom, w.Width) : new(i, px, py, prom);
    }
    /// <summary>The top of the parabola through three points: the resolution filter is a parabola on a dB scale.</summary>
    public static (double X, double Y) Vertex(double[] x, double[] y, int i) { if (i <= 0 || i >= y.Length - 1) return (x[i], y[i]); double a = y[i - 1], b = y[i], c = y[i + 1], d = a - 2 * b + c; if (Math.Abs(d) < 1e-9 || double.IsNaN(d) || d < -12) return (x[i], b); double t = Math.Clamp(.5 * (a - c) / d, -.5, .5); return (x[i] + t * (x[Math.Min(i + 1, x.Length - 1)] - x[i]), b - .25 * (a - c) * t); }
    public static int MaxIndex(double[] y, int from = 0, int to = int.MaxValue) { int m = -1; for (int i = Math.Max(0, from); i < Math.Min(y.Length, to); i++) if (!double.IsNaN(y[i]) && (m < 0 || y[i] > y[m])) m = i; return m; }
    /// <summary>Index of the first point at or above <paramref name="v"/>.</summary>
    public static int Index(double[] x, double v) { int i = Array.BinarySearch(x, v); return i >= 0 ? i : ~i; }
    public static int Nearest(double[] x, double v) { int i = Math.Clamp(Index(x, v), 0, x.Length - 1); return i > 0 && Math.Abs(x[i - 1] - v) < Math.Abs(x[i] - v) ? i - 1 : i; }
    public static double Interpolate(double[] x, double[] y, double v) { if (x.Length == 0 || v < x[0] || v > x[^1]) return double.NaN; int i = Index(x, v); if (i >= x.Length) return y[^1]; if (i == 0 || x[i] == v) return y[i]; double t = (v - x[i - 1]) / (x[i] - x[i - 1]); return y[i - 1] + t * (y[i] - y[i - 1]); }
    /// <summary>
    /// The carrier in a spectrum: the middle of its power, and its power. The signal is everything around the highest peak that is not more than 30 dB lower and above the noise, with small gaps; null = there is no signal, or only a part of it is visible.
    /// </summary>
    /// <param name="at">0 = the strongest signal, else the frequency of the carrier.</param>
    /// <param name="band">The level is the power in this bandwidth; 0 = the whole signal.</param>
    public static (double F, double Level)? Carrier(double[] x, double[] y, double rbw, double at = 0, double band = 0)
    {
        if (x.Length < 5 || !(rbw > 0)) return null; double step = (x[^1] - x[0]) / (x.Length - 1), floor = Floor(y); int top = -1; if (at > 0) { double near = Math.Max(Math.Max(2 * rbw, band / 2), 2 * step); if (at - near < x[0] || at + near > x[^1]) return null; for (int i = Math.Max(0, Index(x, at - near)); i < x.Length && x[i] <= at + near; i++) if (!double.IsNaN(y[i]) && (top < 0 || y[i] > y[top])) top = i; } else top = MaxIndex(y);
        if (top < 0 || !(y[top] > floor + 15)) return null; double least = Math.Max(floor + 6, y[top] - 30); int gap = Math.Max(3, (int)Math.Ceiling(3 * rbw / step)), a = top, b = top; for (int i = top - 1; i >= 0 && a - i <= gap; i--) if (y[i] > least) a = i; for (int i = top + 1; i < y.Length && i - b <= gap; i++) if (y[i] > least) b = i; if (a == 0 || b == y.Length - 1) return null;
        double sum = 0, mid = 0; for (int i = a; i <= b; i++) if (!double.IsNaN(y[i])) { double p = Lin(y[i]); sum += p; mid += p * x[i]; } double f = at > 0 ? at : b - a < 6 ? Vertex(x, y, top).X : mid / sum; double level = band > Math.Max(2 * step, rbw) ? BandPower(x, y, f - band / 2, f + band / 2, rbw) : BandPower(x, y, x[a] - rbw / 2, x[b] + rbw / 2, rbw); return (f, Math.Max(level, band > 0 ? double.NegativeInfinity : y[top]));
    }
    /// <summary>The noise level of a spectrum: the median, which lines do not change.</summary>
    public static double Floor(double[] y) { var s = y.Where(v => !double.IsNaN(v)).ToArray(); if (s.Length == 0) return double.NaN; Array.Sort(s); return s[s.Length / 3]; }

    /// <summary>
    /// Power in dBm of everything wide in a spectrum (noise, broadband signals), without the single lines. The input of the receiver gets all of it at once, although every point of the spectrum is much lower.
    /// </summary>
    public static double Broadband(double[] y, double step, double rbw, bool peakDetector)
    {
        const int half = 5; int n = y.Length; if (n < 4 * half) return double.NaN; double p = 0; for (int i = 0; i < n; i++) { double low = double.MaxValue; for (int k = Math.Max(0, i - half); k <= Math.Min(n - 1, i + half); k++) if (y[k] < low) low = y[k]; if (low < double.MaxValue) p += Lin(low); }
        return Log(p * step / NoiseWidth(rbw)) + (peakDetector ? -6 : 1.5); // the lowest of 11 points is about 1.5 dB lower than the average, but the peak detector reads noise about 8 dB too high
    }

    /// <summary>Power in a band in dBm. The spectrum must be measured with the RMS detector, otherwise noise-like signals read too high.</summary>
    public static double BandPower(double[] x, double[] y, double lo, double hi, double rbw)
    {
        double step = x.Length > 1 ? (x[^1] - x[0]) / (x.Length - 1) : 1, p = 0; bool any = false; for (int i = Math.Max(0, Index(x, lo - step / 2)); i < x.Length && x[i] <= hi + step / 2; i++) { double part = Math.Clamp(Math.Min(x[i] + step / 2, hi) - Math.Max(x[i] - step / 2, lo), 0, step) / step; if (part > 0 && !double.IsNaN(y[i])) { p += part * Lin(y[i]); any = true; } } return any ? Log(p * step / NoiseWidth(rbw)) : double.NaN;
    }
    /// <summary>
    /// How much the peak detector reads noise too high, in dB. That depends on how many independent values one point has seen, and the spread of the noise tells it: the more values, the smaller the spread and the higher the peak.
    /// Measured with a CMU 200: distance from the median to the lowest tenth 3.0 dB at an RBW of 20 kHz, 1.85 at 100 kHz, 1.1 at 1 MHz; peak above RMS 5.1, 6.2 and 8.1 dB.
    /// </summary>
    public static double PeakOverRms(double[] y)
    {
        const int size = 100; var all = new List<double>(); for (int a = 0; a + size <= y.Length; a += size) { var s = y.AsSpan(a, size).ToArray().Where(v => !double.IsNaN(v)).Order().ToArray(); if (s.Length > 50) all.Add(s[s.Length / 2] - s[s.Length / 10]); } if (all.Count == 0) return 7; all.Sort(); double d = all[all.Count / 2]; return d > .05 ? Math.Clamp(3.35 + 5.2 / d, 4.5, 8.5) : 7;
    }
    /// <summary>What the RMS detector would show, estimated from a spectrum with the peak detector: noise is 4.5 to 8.5 dB lower (see <see cref="PeakOverRms"/>), and a line fills only a part of a point.</summary>
    public static double[] AsRms(double[] x, double[] y, double rbw)
    {
        if (y.Length < 5) return y; double step = (x[^1] - x[0]) / (x.Length - 1), line = Math.Max(0, Log(step / NoiseWidth(rbw))), floor = Floor(y), noise = PeakOverRms(y); var r = new double[y.Length]; for (int i = 0; i < r.Length; i++) { double over = y[i] - floor; bool beside = line > 0 && (i > 0 && y[i - 1] > y[i] || i < r.Length - 1 && y[i + 1] > y[i]); r[i] = over < 15 || beside && over < 25 ? y[i] - noise : y[i] - line; } return r;
    }
    /// <summary>Channel power and the power in the channels beside it.</summary>
    public static List<ChannelResult> Channels(double[] x, double[] y, double center, double bandwidth, double rbw, IEnumerable<(double Offset, double Bandwidth)> beside)
    {
        double m = BandPower(x, y, center - bandwidth / 2, center + bandwidth / 2, rbw); var l = new List<ChannelResult> { new("Channel", 0, bandwidth, m, 0, m - Log(bandwidth)) }; int k = 1;
        foreach (var (o, b) in beside) { foreach (int s in new[] { -1, 1 }) { double c = center + s * o; if (c - b / 2 < x[0] - 1 || c + b / 2 > x[^1] + 1) continue; double p = BandPower(x, y, c - b / 2, c + b / 2, rbw); l.Add(new($"{(s < 0 ? "Lower" : "Upper")} {k}", s * o, b, p, p - m, p - Log(b))); } k++; } return l;
    }
    /// <summary>The band that holds a part of the total power, for example 99 %. The noise floor is subtracted first when wanted.</summary>
    public static OccupiedBand? Occupied(double[] x, double[] y, double percent, double rbw, bool withoutNoise = true)
    {
        int n = y.Length; if (n < 5) return null; double floor = withoutNoise ? Lin(Floor(y)) : 0; var c = new double[n]; double s = 0; for (int i = 0; i < n; i++) { s += Math.Max(0, Lin(y[i]) - floor); c[i] = s; } if (!(s > 0)) return null; double out_ = s * (1 - percent / 100) / 2, step = (x[^1] - x[0]) / (n - 1);
        double At(double w) { int i = Array.BinarySearch(c, w); if (i < 0) i = ~i; if (i >= n) return x[^1]; double prev = i == 0 ? 0 : c[i - 1], t = c[i] > prev ? (w - prev) / (c[i] - prev) : .5; return x[i] - step / 2 + t * step; } double lo = At(out_), hi = At(s - out_); return new(lo, hi, hi - lo, (lo + hi) / 2, Log(s * step / NoiseWidth(rbw)));
    }
    /// <summary>Width of the signal at <paramref name="db"/> below its top, around the highest point or around <paramref name="around"/>.</summary>
    public static (double Low, double High)? Width(double[] x, double[] y, double db, double around = double.NaN)
    {
        int m = double.IsNaN(around) ? MaxIndex(y) : Nearest(x, around); if (m < 0) return null; double top = double.IsNaN(around) ? Vertex(x, y, m).Y : y[m], lim = top - db; int a = m; while (a > 0 && y[a] > lim) a--; int b = m; while (b < y.Length - 1 && y[b] > lim) b++; if (y[a] > lim || y[b] > lim) return null;
        double lo = a == m ? x[m] : x[a] + (lim - y[a]) / (y[a + 1] - y[a]) * (x[a + 1] - x[a]), hi = b == m ? x[m] : x[b] - (lim - y[b]) / (y[b - 1] - y[b]) * (x[b] - x[b - 1]); return (lo, hi);
    }
    /// <summary>Noise density at a frequency in dBm/Hz: the average of the power over a part of the span around it.</summary>
    public static double NoiseDensity(double[] x, double[] y, double at, double rbw, bool peakDetector) { int i = Nearest(x, at), w = Math.Max(4, x.Length / 40); double s = 0; int n = 0; for (int k = Math.Max(0, i - w); k <= Math.Min(x.Length - 1, i + w); k++) { s += Lin(y[k]); n++; } return Log(s / n) - Log(NoiseWidth(rbw)) - (peakDetector ? 7 : 0); }
    /// <summary>The points that stand above their neighborhood in a spectrum that should only have noise. The noise itself may rise and fall over the range.</summary>
    public static List<int> Stands(double[] y, double above)
    {
        var l = new List<int>(); int w = Math.Max(10, y.Length / 40); for (int i = 0; i < y.Length; i++) { int a = Math.Max(0, i - w), b = Math.Min(y.Length, i + w + 1); if (!(y[i] > -300) || y[i] <= y[Math.Max(0, i - 1)] && i > 0 || i < y.Length - 1 && y[i] < y[i + 1]) continue; var q = y[a..b]; Array.Sort(q); if (y[i] > q[q.Length / 2] + above) l.Add(i); } return l;
    }
    /// <summary>A ratio in dB as a part of the voltage in percent: −40 dB is 1 %.</summary>
    public static double Percent(double db) => 100 * Math.Pow(10, db / 20);
    /// <summary>Total harmonic distortion in percent: the voltage of all harmonics together divided by the one of the signal (the fundamental). Harmonics below the noise do not count.</summary>
    public static double Thd(IReadOnlyList<HarmonicResult> h) => h.Skip(1).Any(q => !q.Weak && !q.Outside) ? 100 * Math.Sqrt(h.Skip(1).Where(q => !q.Weak && !q.Outside).Sum(q => Lin(q.Dbc))) : double.NaN;
    /// <summary>
    /// The strongest line of a spectrum with its harmonics, as they are in this spectrum. Null = there is no line, or its harmonics cannot be separated with this resolution bandwidth and these points.
    /// </summary>
    /// <param name="energy">The same spectrum for the power in a band (see <see cref="AsRms"/>).</param>
    public static DistortionResult? Harmonics(double[] x, double[] y, double[] energy, double rbw, bool peakDetector, int count)
    {
        int n = y.Length, k = MaxIndex(y); if (n < 20 || k < 0) return null; double step = (x[^1] - x[0]) / (n - 1), w = Math.Max(rbw, step), floor = Floor(y), need = peakDetector ? 6 : 8; bool coarse = !peakDetector && step > .7 * rbw; if (!(y[k] > floor + 15)) return null;
        // with the RMS detector a line fills only a part of a wide point, and it can stand between two points
        double Level(int i, double noise) { if (!coarse) return Vertex(x, y, i).Y; double p = 0; for (int m = Math.Max(0, i - 1); m <= Math.Min(n - 1, i + 1); m++) if (!double.IsNaN(y[m])) p += Math.Max(0, Lin(y[m]) - Lin(noise)); return Log(p * step / NoiseWidth(rbw)); }
        double f0 = Vertex(x, y, k).X, top = Level(k, floor); if (f0 < 5 * w) return null; var l = new List<HarmonicResult> { new(1, f0, top, 0) { X = x[k], Y = y[k] } };
        for (int o = 2; o <= count && o * f0 <= Instrument.LowRange.Highest; o++)
        {
            double f = o * f0, tol = step > rbw ? step / 2 * (o + 1) : Math.Max(step, rbw / 4) + o * step / 4; if (f > x[^1] + tol / 2 || f < x[0]) { l.Add(new(o, f, double.NaN, double.NaN)); continue; } tol = Math.Min(tol, f0 / 3);
            int a = Math.Max(0, Index(x, f - tol)), b = Math.Min(n - 1, Math.Max(a, Index(x, f + tol))), m = MaxIndex(y, a, b + 1); if (m < 0) { l.Add(new(o, f, double.NaN, double.NaN)); continue; } double far = Math.Min(12 * w + 10 * step, .45 * f0), near = tol + 3 * w; var beside = new List<double>(); for (int i = Math.Max(0, Index(x, f - far)); i < n && x[i] <= f + far; i++) if (Math.Abs(x[i] - f) > near && !double.IsNaN(y[i])) beside.Add(y[i]);
            beside.Sort(); double noise = beside.Count > 6 ? beside[beside.Count / 2] : floor; bool weak = y[m] < noise + need; double v = weak ? y[m] : Level(m, noise); l.Add(new(o, f, v, v - top) { X = x[m], Y = y[m], Weak = weak });
        }
        // everything beside the signal; its own flanks belong to the signal
        int p0 = k, p1 = k; while (p0 > 0 && x[k] - x[p0] < f0 / 2 && (y[p0] > floor + 4 || x[k] - x[p0] < 3 * w)) p0--; while (p1 < n - 1 && x[p1] - x[k] < f0 / 2 && (y[p1] > floor + 4 || x[p1] - x[k] < 3 * w)) p1++; double rest = 0, noisy = 0, other = 0; int quiet = 0, points = 0; var mine = l.Skip(1).Where(q => !q.Weak && !q.Outside).Select(q => q.Frequency).ToArray();
        for (int i = 0; i < n; i++) if ((i <= p0 || i >= p1) && !double.IsNaN(energy[i])) { double p = Lin(energy[i]); points++; rest += p; if (y[i] < floor + 10) { noisy += p; quiet++; } else if (!mine.Any(f => Math.Abs(x[i] - f) < 3 * w + f / f0 * step / 2)) other += p; }
        double per = step / NoiseWidth(rbw); rest *= per; other *= per; noisy = quiet > 0 ? noisy / quiet * points * per : 0; double lines = l.Skip(1).Where(q => !q.Weak && !q.Outside).Sum(q => Lin(q.Dbm)); return new(l, Log(Math.Max(rest, lines)) - top, x[0], x[^1]) { Noise = noisy > 0 ? Log(noisy) - top : double.NaN, Others = other > 0 ? Log(other) - top : double.NaN };
    }

    // the frequency plan of the receiver, from the service manual: tuned frequency and the signals that can appear there
    private static readonly (double Tuned, double Source)[] Plan = [(903e6, 1876.03e6), (903e6, 881.6e6), (200e6, 843.085e6), (200e6, 421.54e6), (300e6, 908.06e6), (300e6, 605.37e6), (2200e6, 1226.97e6), (2200e6, 843.085e6), (1800e6, 1821.4e6), (1250e6, 2936.17e6), (191.94e6, 2200e6)];
    /// <summary>Lines in a spectrum that are probably made by the receiver: 2nd to 5th harmonic of the strongest line and mirror images of its intermediate frequencies.</summary>
    public static List<SpurHint> Suspicious(IReadOnlyList<SpectrumPeak> p, double rbw, double step)
    {
        var l = new List<SpurHint>(); if (p.Count < 2) return l; var top = p[0]; double tol = Math.Max(2 * rbw, 2 * step);
        foreach (var q in p.Skip(1)) { double d = q.Y - top.Y; if (d > -30) continue; for (int k = 2; k <= 5; k++) if (Math.Abs(q.X - k * top.X) < tol * k) l.Add(new(q.X, top.X, $"harmonic {k} of the strongest line: of the source, or made in the input when the level setting is too low")); foreach (double i in new[] { 2 * 10.7e6, 2 * 486.515e6, 2 * 843.085e6, 2 * 1816.115e6 }) if (Math.Abs(Math.Abs(q.X - top.X) - i) < tol) l.Add(new(q.X, top.X, "mirror image of the strongest line through an intermediate frequency of the receiver")); foreach (double r in new[] { 110.8e6 }) if (Math.Abs(Math.Abs(q.X - top.X) - r) < tol) l.Add(new(q.X, top.X, "mixing product with the internal reference of 110.8 MHz")); foreach (var (t, s) in Plan) if (Math.Abs(q.X - t) < 1e6 && Math.Abs(top.X - s) < 1e6) l.Add(new(q.X, top.X, "known spurious response of the receiver (service manual)")); } return l;
    }

    // ------------------------------------------------------------------ calculations with traces
    public static double[] Resample(double[] x, double[] y, double[] to) { var r = new double[to.Length]; for (int i = 0; i < to.Length; i++) r[i] = Interpolate(x, y, to[i]); return r; }
    public static readonly (string Name, string Tip, Func<double, double, double> Do)[] Maths =
    [
        ("A − B", "difference in dB: gain, loss or change", (a, b) => a - b), ("A + B, power", "sum of the powers", (a, b) => Log(Lin(a) + Lin(b))), ("A − B, power", "power that is left without B, for example a signal without the noise floor", (a, b) => Lin(a) - Lin(b) is > 0 and var d ? Log(d) : double.NaN),
        ("Average of A and B", "average of the powers", (a, b) => Log((Lin(a) + Lin(b)) / 2)), ("Highest of A and B", "", Math.Max), ("Lowest of A and B", "", Math.Min),
    ];
    public static double[] Smooth(double[] y, int points) { if (points < 2) return (double[])y.Clone(); int h = points / 2, n = y.Length; var r = new double[n]; double s = 0; int c = 0; void Put(int i, int sign) { if (i >= 0 && i < n && !double.IsNaN(y[i])) { s += sign * y[i]; c += sign; } } for (int i = 0; i <= h; i++) Put(i, 1); for (int i = 0; i < n; i++) { r[i] = c > 0 && !double.IsNaN(y[i]) ? s / c : double.NaN; Put(i + h + 1, 1); Put(i - h, -1); } return r; }
}

/// <summary>
/// Lowest, highest and average of a series of traces; the average is of the power. All three are of the same traces: the last <see cref="Window"/> ones, or all since the reset. The last traces are kept, so another
/// number works at once.
/// </summary>
public sealed class TraceStatistics
{
    private const int Most = 500; private const long MostPoints = 16_000_000; private readonly List<float[]> _last = []; private double[] _lo = [], _hi = [], _all = [], _sum = []; private double _a, _b; private int _window; private bool _power = true;
    public double[]? Min { get; private set; } public double[]? Max { get; private set; } public double[]? Mean { get; private set; } public DateTime Since { get; private set; } = DateTime.Now; /// <summary>Traces since the reset.</summary>
    public int Count { get; private set; } /// <summary>Number of traces that the results are made of.</summary>
    public int Used => _window > 0 ? Math.Min(_window, _last.Count) : Count; /// <summary>The results are of this many last traces; 0 = all since the reset.</summary>
    public int Window { get => _window; set { value = Math.Clamp(value, 0, Most); if (value == _window) return; _window = value; Sum(); Results(); } }
    /// <summary>The last traces that are kept, the newest one at the end; <see cref="X"/> belongs to them.</summary>
    public IReadOnlyList<float[]> Last => _last; public double[] X { get; private set; } = []; /// <summary>Another number after every reset.</summary>
    public int Run { get; private set; } private readonly List<DateTime> _when = []; private DateTime _first; /// <summary>Time from the first to the last trace that the results are made of.</summary>
    public double Seconds => Used < 2 || _when.Count == 0 ? 0 : (_when[^1] - (_window > 0 && Used <= _when.Count ? _when[^Used] : _first)).TotalSeconds; /// <summary>Usual time between two traces; NaN = not known yet.</summary>
    public double Every { get { int n = Math.Min(_when.Count - 1, 20); return n < 1 ? double.NaN : (_when[^1] - _when[^(n + 1)]).TotalSeconds / n; } }
    public void Reset() { (Min, Max, Mean, Count, Since) = (null, null, null, 0, DateTime.Now); Run++; _last.Clear(); _when.Clear(); _lo = _hi = _all = _sum = []; }
    private double P(double v) => double.IsNaN(v) ? 0 : _power ? SpectrumAnalysis.Lin(v) : v;
    private void Sum() { _sum = new double[_lo.Length]; foreach (var t in _last.TakeLast(_window)) for (int i = 0; i < _sum.Length; i++) _sum[i] += P(t[i]); }
    public void Add(double[] x, double[] y, bool power = true, DateTime when = default)
    {
        if (y.Length == 0) return; int n = y.Length; _power = power; if (_lo.Length != n || x[0] != _a || x[^1] != _b) { Reset(); (_lo, _hi, _all, _sum) = ((double[])y.Clone(), (double[])y.Clone(), new double[n], new double[n]); (_a, _b) = (x[0], x[^1]); } X = x; if (when == default) when = DateTime.Now; if (Count == 0) _first = when; Count++; var old = _window > 0 && _last.Count >= _window ? _last[^_window] : null; var now = new float[n];
        for (int i = 0; i < n; i++) { double v = y[i]; now[i] = (float)v; if (!(_lo[i] <= v) && !double.IsNaN(v)) _lo[i] = v; if (!(_hi[i] >= v) && !double.IsNaN(v)) _hi[i] = v; double p = P(now[i]); _all[i] += p; if (_window > 0) _sum[i] += p - (old == null ? 0 : P(old[i])); }
        _last.Add(now); _when.Add(when); while (_last.Count > Most || (long)_last.Count * n > MostPoints && _last.Count > 1) { _last.RemoveAt(0); _when.RemoveAt(0); } if (_window > 0 && Count % 64 == 0) Sum(); /* no rounding errors that grow after a strong signal */ Results();
    }
    private void Results()
    {
        int n = _lo.Length; if (Count == 0 || n == 0) return; double[] mean = new double[n], lo = _lo, hi = _hi; if (_window > 0) { (lo, hi) = (new double[n], new double[n]); Array.Fill(lo, double.NaN); Array.Fill(hi, double.NaN); foreach (var t in _last.TakeLast(_window)) for (int i = 0; i < n; i++) { double v = t[i]; if (!(lo[i] <= v) && !double.IsNaN(v)) lo[i] = v; if (!(hi[i] >= v) && !double.IsNaN(v)) hi[i] = v; } } else (lo, hi) = ((double[])lo.Clone(), (double[])hi.Clone());
        var from = _window > 0 ? _sum : _all; int k = Used; for (int i = 0; i < n; i++) { double p = from[i] / k; mean[i] = double.IsNaN(lo[i]) ? double.NaN : _power ? SpectrumAnalysis.Log(p) : p; } (Min, Max, Mean) = (lo, hi, mean);
    }
}

/// <summary>
/// How often each level occurs at each frequency, as the intensity on the screen of an oscilloscope. Every spectrum is a line that is drawn from point to point and gives each column the same amount of light; a steep part spreads it.
/// It is made of the same spectra as the other statistics, so an old spectrum disappears when it is no longer one of the last ones.
/// </summary>
public sealed class Persistence
{
    /// <summary>Height of a row in dB.</summary>
    public const double Step = .2; private const int One = 1 << 16, Wide = 700, Widest = 1400;
    private int[] _hits = []; private int _cols, _rows, _points, _up = 1, _bin = 1, _seen, _window, _run; private double _bottom, _a, _b, _weight; private readonly Queue<float[]> _in = new(); private PersistenceMap? _map; private double _least;
    /// <summary>Number of spectra in the picture.</summary>
    public int Traces { get; private set; } public int Columns => _cols;
    public void Reset() { (_hits, _cols, _rows, _points, _seen, Traces, _weight, _map) = ([], 0, 0, 0, 0, 0, 0, null); _in.Clear(); }

    /// <summary>Takes the spectra that the statistics are made of: only the new one when there is one more, otherwise all of them again.</summary>
    public void Follow(TraceStatistics s)
    {
        var last = s.Last; if (last.Count == 0) { Reset(); return; } double[] x = s.X; bool same = _cols > 0 && _points == x.Length && _a == x[0] && _b == x[^1] && _window == s.Window && _run == s.Run; if (same && s.Count == _seen) return;
        if (same && s.Count == _seen + 1) Add(last[^1]); else
        {
            Reset(); (_points, _a, _b, _window, _run) = (x.Length, x[0], x[^1], s.Window, s.Run); _up = _points < Wide && _points > 1 ? (int)Math.Ceiling((Wide - 1.0) / (_points - 1)) : 1; _bin = (_points + Widest - 1) / Widest; _cols = _up > 1 ? (_points - 1) * _up + 1 : (_points + _bin - 1) / _bin;
            for (int i = _window > 0 ? Math.Max(0, last.Count - _window) : 0; i < last.Count; i++) Add(last[i]);
        }
        _seen = s.Count;
    }
    private void Add(float[] y)
    {
        double lo = double.MaxValue, hi = double.MinValue; foreach (float v in y) if (!float.IsNaN(v)) { if (v < lo) lo = v; if (v > hi) hi = v; } if (lo > hi) return; Room(Math.Max(lo, -200), Math.Min(hi, 200));
        Put(y, 1); Traces++; _weight++; _map = null; if (_window > 0) { _in.Enqueue(y); while (_in.Count > _window) { Put(_in.Dequeue(), -1); Traces--; _weight--; } } else if (_weight > 30000) { for (int i = 0; i < _hits.Length; i++) _hits[i] /= 2; _weight /= 2; }
    }
    /// <summary>More rows when a level is outside the ones that are there.</summary>
    private void Room(double lo, double hi)
    {
        if (_rows > 0 && lo - 1 >= _bottom && hi + 1 <= _bottom + (_rows - 1) * Step) return; double b = 20 * Math.Floor((lo - 5) / 20), t = 20 * Math.Ceiling((hi + 5) / 20); if (_rows > 0) (b, t) = (Math.Min(b, _bottom), Math.Max(t, _bottom + (_rows - 1) * Step)); int rows = (int)Math.Round((t - b) / Step) + 1, up = _rows > 0 ? (int)Math.Round((_bottom - b) / Step) : 0; var n = new int[rows * _cols]; for (int c = 0; c < _cols && _rows > 0; c++) Array.Copy(_hits, c * _rows, n, c * rows + up, _rows); (_hits, _rows, _bottom) = (n, rows, b);
    }
    private double Row(double v) => (Math.Clamp(v, -200, 200) - _bottom) / Step;
    /// <summary>One spectrum more (1) or less (−1). The numbers are whole, so nothing is left of a spectrum that is taken out.</summary>
    private void Put(float[] y, int way)
    {
        int n = y.Length; int w = way * One; double At(int i) => Row(y[i]);
        if (_up > 1)
        {
            for (int i = 0; i < n; i++)
            {
                if (float.IsNaN(y[i])) continue; double v = At(i), a = i > 0 && !float.IsNaN(y[i - 1]) ? At(i - 1) : v, b = i < n - 1 && !float.IsNaN(y[i + 1]) ? At(i + 1) : v, h = .5 / _up; Line(i * _up, v + (a - v) * h, v, w / 2); Line(i * _up, v, v + (b - v) * h, w / 2);
                if (i < n - 1 && !float.IsNaN(y[i + 1])) for (int k = 1; k < _up; k++) Line(i * _up + k, v + (b - v) * (k - .5) / _up, v + (b - v) * (k + .5) / _up, w);
            }
            return;
        }
        for (int c = 0; c < _cols; c++)
        {
            int p = c * _bin, q = Math.Min(n, p + _bin), one = w / (q - p); double before = p > 0 && !float.IsNaN(y[p - 1]) && !float.IsNaN(y[p]) ? (At(p - 1) + At(p)) / 2 : double.NaN; for (int i = p; i < q; i++) { if (float.IsNaN(y[i])) { before = double.NaN; continue; } double v = At(i), next = i < n - 1 && !float.IsNaN(y[i + 1]) ? (v + At(i + 1)) / 2 : v; Line(c, double.IsNaN(before) ? v : before, v, one / 2); Line(c, v, next, one / 2); before = next; }
        }
    }
    /// <summary>A straight part of a line in one column: its light is spread over the rows that it crosses.</summary>
    private void Line(int c, double a, double b, int w)
    {
        int at = c * _rows; if (a > b) (a, b) = (b, a); double len = b - a; if (len < 1) { double m = (a + b) / 2; int k = (int)m, u = (int)Math.Round(w * (m - k)); _hits[at + k] += w - u; if (u != 0) _hits[at + k + 1] += u; return; }
        int lo = (int)(a + .5), hi = (int)(b + .5); double d = w / len; for (int k = lo; k <= hi; k++) { double q = Math.Min(b, k + .5) - Math.Max(a, k - .5); if (q > 0) _hits[at + k] += (int)Math.Round(d * q); }
    }

    /// <summary>to += w · from, eight numbers at a time.</summary>
    private static void More(Span<float> to, ReadOnlySpan<float> from, float w)
    {
        int n = to.Length, k = Vector<float>.Count, i = 0; from = from[..n]; var m = new Vector<float>(w); for (; i <= n - k; i += k) (new Vector<float>(to[i..]) + m * new Vector<float>(from[i..])).CopyTo(to[i..]); for (; i < n; i++) to[i] += w * from[i];
    }
    /// <summary>Multiplies the numbers and gives the highest one.</summary>
    private static float Scaled(Span<float> v, float w)
    {
        int n = v.Length, k = Vector<float>.Count, i = 0; var top = Vector<float>.Zero; for (; i <= n - k; i += k) { var q = new Vector<float>(v[i..]) * w; q.CopyTo(v[i..]); top = Vector.Max(top, q); } float most = 0; for (int j = 0; j < k; j++) most = Math.Max(most, top[j]); for (; i < n; i++) most = Math.Max(most, v[i] *= w); return most;
    }
    /// <summary>The part of the color scale for each number: a · log2(v) + b between 0 and 1; nothing stays 0.</summary>
    private static void Shades(Span<float> v, float a, float b)
    {
        int n = v.Length, k = Vector<float>.Count, i = 0; Vector<float> va = new(a), vb = new(b), tiny = new(1e-30f); for (; i <= n - k; i += k) { var q = new Vector<float>(v[i..]); if (Vector.EqualsAll(q, Vector<float>.Zero)) continue; Vector.Max(Vector<float>.Zero, Vector.Min(Vector<float>.One, va * Vector.Log2(Vector.Max(q, tiny)) + vb)).CopyTo(v[i..]); }
        for (; i < n; i++) v[i] = v[i] > 0 ? Math.Clamp(a * MathF.Log2(v[i]) + b, 0, 1) : 0;
    }

    /// <summary>
    /// The picture. The counted levels are made smooth as far as the number of spectra asks for: with few spectra the levels of noise are far apart, and without this the picture would be grainy. Neighboring frequencies help each other where they have the same level.
    /// A steady line stays sharp.
    /// </summary>
    /// <param name="least">The smallest smoothing in dB: about the height of a dot on the screen.</param>
    public PersistenceMap? Map(double least = Step) { long from = System.Diagnostics.Stopwatch.GetTimestamp(); var was = _map; var m = Make(least); if (!ReferenceEquals(m, was)) MapTime = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds; return m; }
    /// <summary>The time in ms to make the last picture.</summary>
    public double MapTime { get; private set; }
    private PersistenceMap? Make(double least)
    {
        if (_cols == 0 || Traces == 0) return null; least = Math.Clamp(least, Step, 2); if (_map != null && Math.Abs(least - _least) < 1e-9) return _map; int cols = _cols, rows = _rows; double[] mean = new double[cols], dev = new double[cols], sum = new double[cols]; int[] from = new int[cols], to = new int[cols];
        Parallel.For(0, cols, c => { double s = 0, m = 0, q = 0; int a = -1, b = -2; int at = c * rows; for (int r = 0; r < rows; r++) { int h = _hits[at + r]; if (h <= 0) continue; if (a < 0) a = r; b = r; s += h; m += (double)h * r; q += (double)h * r * r; } (sum[c], from[c], to[c]) = (s, a, b); if (s > 0) { m /= s; mean[c] = m; dev[c] = Math.Sqrt(Math.Max(0, q / s - m * m)); } });
        var used = Enumerable.Range(0, cols).Where(c => sum[c] > 0).ToArray(); if (used.Length == 0) return null; double Median(IEnumerable<double> v) { var l = v.Order().ToArray(); return l[l.Length / 2]; }
        // smoothing in rows, after the rule of Silverman for the best estimate of a distribution
        double shrink = .9 * Math.Pow(Traces, -.2), usual = shrink * Median(used.Select(c => dev[c])), small = least / Step, big = Math.Clamp(usual, small, Math.Max(small, 2 / Step)); var h = new double[cols]; foreach (int c in used) h[c] = Math.Clamp(shrink * dev[c], small, big);
        int pad = (int)Math.Ceiling(3 * h.Max()) + 1, r0 = Math.Max(0, used.Min(c => from[c]) - pad), r1 = Math.Min(rows - 1, used.Max(c => to[c]) + pad), nr = r1 - r0 + 1; var one = new float[cols * nr];
        Parallel.For(0, cols, c =>
        {
            if (sum[c] <= 0) return; double g = h[c]; int k = (int)Math.Ceiling(3 * g); var f = new float[2 * k + 1]; double all = 0; for (int i = 0; i <= k; i++) { f[k + i] = f[k - i] = (float)Math.Exp(-.5 * i * i / (g * g)); all += i == 0 ? f[k] : 2 * f[k + i]; } double scale = 1 / (all * sum[c] * Step); int at = c * rows; var col = one.AsSpan(c * nr, nr);
            for (int r = from[c]; r <= to[c]; r++) { int v = _hits[at + r]; if (v <= 0) continue; int a = Math.Max(r0, r - k), b = Math.Min(r1, r + k); More(col.Slice(a - r0, b - a + 1), f.AsSpan(a - r + k), (float)(v * scale)); }
        });
        // the columns beside it, where they have about the same level
        int reach = _up > 1 ? Math.Max(2, _up * 3 / 2) : 2; double slack = .35 + 1 / Math.Sqrt(Traces); var two = new float[cols * nr]; var peak = new float[cols];
        Parallel.For(0, cols, c =>
        {
            if (sum[c] <= 0) return; var col = two.AsSpan(c * nr, nr); double all = 0, tol = h[c] + slack * dev[c]; for (int j = -reach; j <= reach; j++) { int q = c + j; if (q < 0 || q >= cols || sum[q] <= 0) continue; double d = (mean[q] - mean[c]) / tol, w = (1 - Math.Abs(j) / (reach + 1.0)) * Math.Exp(-.5 * d * d); if (w < .01) continue; all += w; int a = Math.Max(0, from[q] - r0 - pad), b = Math.Min(nr, to[q] - r0 + pad + 1); More(col[a..b], one.AsSpan(q * nr + a), (float)w); } peak[c] = Scaled(col, (float)(1 / all));
        });
        // colors from the level that occurs most down to a level that was there once; a steady line may not make everything else dark
        double high = Math.Min(peak.Max(), 2 * Median(used.Select(c => (double)peak[c]))), decades = Math.Clamp(Math.Log10(Traces) + .5, 1, 2.2); double[] low = new double[cols], up = new double[cols]; Array.Fill(low, double.NaN); Array.Fill(up, double.NaN);
        Parallel.For(0, cols, c =>
        {
            if (sum[c] <= 0) return; var col = two.AsSpan(c * nr, nr); /* never outside the levels that were there, so not outside the envelope: only the height of a dot, for a steady line */ int most = (int)Math.Ceiling(1.5 * small), start = Math.Max(0, from[c] - r0 - most), end = Math.Min(nr, to[c] - r0 + most + 1); col[..start].Clear(); col[end..].Clear(); Shades(col, (float)(1 / (decades * Math.Log2(10))), (float)(1 - Math.Log2(high) / (decades * Math.Log2(10)))); int a = 0, b = nr - 1; while (a < nr && col[a] < .1f) a++; if (a == nr) return; while (col[b] < .1f) b--; (low[c], up[c]) = (_bottom + (a + r0) * Step, _bottom + (b + r0) * Step);
        });
        double dx = (_b - _a) / Math.Max(1, _points - 1); (double first, double pitch) = _up > 1 ? (_a, dx / _up) : (_a + dx * (_bin - 1) / 2, dx * _bin); _least = least; return _map = new(two, cols, nr, first, pitch, _bottom + r0 * Step, Step, low, up, Traces);
    }
}

/// <summary>The picture of <see cref="Persistence"/>: for each column (frequency) its rows from the lowest level up, 0 = never, 1 = most of the time.</summary>
/// <param name="X">Frequency of the first column.</param><param name="Pitch">Distance of the columns.</param><param name="Bottom">Level of the first row.</param><param name="Step">Distance of the rows in dB.</param>
/// <param name="Low">Lowest level that is visible in each column.</param><param name="High">Highest level that is visible in each column.</param>
public sealed record PersistenceMap(float[] Part, int Columns, int Rows, double X, double Pitch, double Bottom, double Step, double[] Low, double[] High, int Traces)
{
    /// <summary>The visible levels between two frequencies.</summary>
    public (double Lo, double Hi)? Levels(double x0, double x1) { double lo = double.MaxValue, hi = double.MinValue; for (int c = 0; c < Columns; c++) { double x = X + c * Pitch; if (x < x0 || x > x1 || double.IsNaN(Low[c])) continue; lo = Math.Min(lo, Low[c]); hi = Math.Max(hi, High[c]); } return hi >= lo ? (lo, hi) : null; }
    /// <summary>Where a level is, 0 to 1.</summary>
    public double At(double x, double level) { int c = (int)Math.Round((x - X) / Pitch), r = (int)Math.Round((level - Bottom) / Step); return c < 0 || c >= Columns || r < 0 || r >= Rows ? 0 : Part[c * Rows + r]; }
}
