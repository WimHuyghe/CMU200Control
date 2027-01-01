// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Dsp;

public enum DeviceKind { Automatic, BandPass, LowPass, HighPass, Notch, Flat, Amplifier }
public enum Certainty { Low, Medium, High }
/// <summary>One thing that was compared: with what the user knows, or with what a good measurement needs.</summary>
public sealed record Check(bool Ok, string Text);

/// <summary>What the user knows about the device; 0 = not known. The analysis looks there, and tells whether the curve agrees.</summary>
public sealed class DeviceKnown
{
    public DeviceKind Kind { get; set; } public double Frequency { get; set; } public double Bandwidth { get; set; } /// <summary>The edges are where the gain is this many dB lower.</summary>
    public double Edge { get; set; } = 3; public DeviceKnown Copy() => (DeviceKnown)MemberwiseClone();
    /// <summary>A sweep that shows everything of this device; null = the frequency is not known.</summary>
    public (double Start, double Stop)? Sweep()
    {
        if (!(Frequency > 0)) return null; double f = Frequency, h = Bandwidth > 0 ? 3 * Bandwidth : .2 * f; var (a, b) = Kind switch { DeviceKind.LowPass => (f / 10, 4 * f), DeviceKind.HighPass => (f / 4, 4 * f), DeviceKind.Flat or DeviceKind.Amplifier => Bandwidth > 0 ? (f - Bandwidth, f + Bandwidth) : (f / 2, 2 * f), _ => (f - h, f + h) }; return (Math.Round(Math.Max(Instrument.LowRange.Lowest, a)), Math.Round(Math.Min(2.7e9, b)));
    }
}
/// <summary>A device as seen in a response curve. Values that this kind does not have, or that are outside of the sweep, are NaN.</summary>
public sealed record DeviceResult(DeviceKind Kind, bool Chosen, double Edge)
{
    /// <summary>The level (dB) of the pass band that the edges are measured from, and where it is.</summary>
    public double Reference { get; init; } = double.NaN; public double ReferenceAt { get; init; } = double.NaN; public double Low { get; init; } = double.NaN; public double High { get; init; } = double.NaN; public double Bandwidth => High - Low;
    public double Center { get; init; } = double.NaN; public double Q => Center / Bandwidth; /// <summary>Highest minus lowest point in the inner 80 % of the pass band.</summary>
    public double Ripple { get; init; } = double.NaN; /// <summary>Lowest point below the reference; of a notch its depth.</summary>
    public double Attenuation { get; init; } = double.NaN; public double Bandwidth60 { get; init; } = double.NaN; /// <summary>Gain at the known frequency.</summary>
    public double AtKnown { get; init; } = double.NaN; public double Mean { get; init; } = double.NaN; /// <summary>Slope in dB per GHz.</summary>
    /// <summary>An amplifier with a dip in its range: the part on the other side of the dip where the gain is above the edge again; null = none.</summary>
    public (double From, double To)? AgainBelow { get; init; } public (double From, double To)? AgainAbove { get; init; }
    public double Slope { get; init; } = double.NaN; public double Noise { get; init; } public int Points { get; init; } public IReadOnlyList<PassBand> Others { get; init; } = []; public IReadOnlyList<Check> Checks { get; init; } = []; public Certainty Certainty { get; init; }
    /// <summary>Low-pass and high-pass: how steep the curve falls beyond the edge, in dB per octave, between the two levels (dB below the pass band).</summary>
    public double Steepness { get; init; } = double.NaN; public double SteepFrom { get; init; } = double.NaN; public double SteepTo { get; init; } = double.NaN; /// <summary>The points are too far apart: the real slope can be steeper.</summary>
    public bool SteepLeast { get; init; } /// <summary>Why there is no slope.</summary>
    public string SteepWhy { get; init; } = ""; public double PerDecade => Steepness * 3.32193; /// <summary>A filter of order n falls 6 dB per octave for every order.</summary>
    public int Order => double.IsNaN(Steepness) ? 0 : Math.Max(1, (int)Math.Round(Steepness / 6.0206));
    public string KindText => DeviceAnalysis.Name(Kind);
}

/// <summary>Finds the properties of a filter, cable, attenuator or amplifier in a curve of the gain (dB) against the frequency (Hz).</summary>
public static class DeviceAnalysis
{
    public static string Name(DeviceKind k) => k switch { DeviceKind.BandPass => "Band-pass filter", DeviceKind.LowPass => "Low-pass filter", DeviceKind.HighPass => "High-pass filter", DeviceKind.Notch => "Notch filter", DeviceKind.Flat => "Cable or attenuator", DeviceKind.Amplifier => "Amplifier", _ => "Automatic" };
    private static string Hz(double f) { double a = Math.Abs(f); var (d, u) = a >= 1e9 ? (1e9, "GHz") : a >= 1e6 ? (1e6, "MHz") : a >= 1e3 ? (1e3, "kHz") : (1.0, "Hz"); double v = a / d; int n = v >= 100 ? 2 : v >= 10 ? 3 : 4; return v.ToString("0." + new string('#', n), System.Globalization.CultureInfo.InvariantCulture) + " " + u; }

    public static DeviceResult? Analyze(double[] freq, double[] gain, DeviceKnown k)
    {
        var ok = Enumerable.Range(0, Math.Min(freq.Length, gain.Length)).Where(i => !double.IsNaN(gain[i]) && !double.IsInfinity(gain[i])).ToArray(); int n = ok.Length; if (n < 5) return null; double[] x = [.. ok.Select(i => freq[i])], y = [.. ok.Select(i => gain[i])]; double edge = Math.Clamp(k.Edge, .1, 40), f0 = k.Frequency; bool inside = f0 >= x[0] && f0 <= x[^1];
        int top = SpectrumAnalysis.MaxIndex(y), seed = inside ? Near(x, y, f0, k.Bandwidth, 1) : top; var guess = Guess(x, y, seed, inside ? f0 : 0, k.Bandwidth); var kind = k.Kind == DeviceKind.Automatic ? guess : k.Kind; var checks = new List<Check>(); double min = y.Min();
        var r = new DeviceResult(kind, k.Kind != DeviceKind.Automatic, edge) { Mean = y.Average(), AtKnown = inside ? SpectrumAnalysis.Interpolate(x, y, f0) : double.NaN };
        double mx = x.Average(), sxy = 0, sxx = 0; for (int i = 0; i < n; i++) { sxy += (x[i] - mx) * (y[i] - r.Mean); sxx += (x[i] - mx) * (x[i] - mx); } r = r with { Slope = sxx > 0 ? sxy / sxx * 1e9 : double.NaN };
        switch (kind)
        {
            case DeviceKind.LowPass or DeviceKind.HighPass:
            {
                bool low = kind == DeviceKind.LowPass; var pass = Enumerable.Range(0, n).Where(i => !inside || (low ? x[i] <= .9 * f0 : x[i] >= f0 / .9)).ToArray(); if (pass.Length < 3) pass = [.. Enumerable.Range(0, n)]; int m = pass.MaxBy(i => y[i]); double lim = y[m] - edge; double best = double.NaN; int at = -1;
                for (int i = low ? 0 : 1; low ? i < n - 1 : i < n; i++) { int j = low ? i + 1 : i - 1, j2 = low ? i + 2 : i - 2; if (y[i] < lim || y[j] >= lim || j2 >= 0 && j2 < n && y[j2] >= lim) continue; if (low ? i < m : i > m) { if (!inside) continue; } double f = Cross(x, y, i, j, lim); if (double.IsNaN(best) || (inside ? Math.Abs(Math.Log(f / f0)) < Math.Abs(Math.Log(best / f0)) : low ? f < best : f > best)) (best, at) = (f, i); }
                r = low ? r with { High = best } : r with { Low = best }; int a = low ? 0 : at < 0 ? 0 : at, b = low ? at < 0 ? n - 1 : at : n - 1; r = r with { Reference = y[m], ReferenceAt = x[m], Center = best, Points = b - a + 1, Attenuation = y[m] - (low ? y[b..].Min() : y[..(a + 1)].Min()), Ripple = Ripple(x, y, x[a], x[b], !low, low) }; r = Steep(r, x, y, at, low, y[m]); break;
            }
            case DeviceKind.Notch:
            {
                int d = inside ? Near(x, y, f0, k.Bandwidth, -1) : Dip(y); if (inside) while (d > 0 && y[d - 1] < y[d]) d--; if (inside) while (d < n - 1 && y[d + 1] < y[d]) d++; double hi = y.Max(); var up = y.Where(v => v > hi - 3).Order().ToArray(); double re = up[up.Length / 2], lim = re - edge; int a = d, b = d; while (a > 0 && y[a] < lim) a--; while (b < n - 1 && y[b] < lim) b++;
                r = r with { Reference = re, ReferenceAt = x[d], Center = x[d], Attenuation = re - y[d], Low = y[a] >= lim && a < d ? Cross(x, y, a, a + 1, lim) : double.NaN, High = y[b] >= lim && b > d ? Cross(x, y, b, b - 1, lim) : double.NaN, Points = b - a - 1 }; break;
            }
            case DeviceKind.Flat: r = r with { Reference = y[top], ReferenceAt = x[top], Ripple = Residual(x, y), Attenuation = y[top] - min, Points = n }; break;
            default:
            {
                var (a, b, m) = Region(y, seed, edge); double lim = y[m] - edge, lo = a > 0 ? Cross(x, y, a, a - 1, lim) : double.NaN, hi = b < n - 1 ? Cross(x, y, b, b + 1, lim) : double.NaN; var (a6, b6, _) = Region(y, m, 60); double w60 = a6 > 0 && b6 < n - 1 ? Cross(x, y, b6, b6 + 1, y[m] - 60) - Cross(x, y, a6, a6 - 1, y[m] - 60) : double.NaN;
                r = r with { Reference = y[m], ReferenceAt = x[m], Low = lo, High = hi, Center = Math.Sqrt(lo * hi), Points = b - a + 1, Attenuation = y[m] - min, Bandwidth60 = w60, Ripple = Ripple(x, y, double.IsNaN(lo) ? x[0] : lo, double.IsNaN(hi) ? x[^1] : hi, a > 0, b < n - 1) }; if (kind == DeviceKind.Amplifier) r = r with { AgainBelow = Again(x, y, a, -1, lim, edge), AgainAbove = Again(x, y, b, 1, lim, edge) }; if (seed == top || y[top] - y[m] < 3) r = r with { Others = ResponseAnalysis.Filter(x, y).Others };
                break;
            }
        }
        double noise = Noise(y, kind == DeviceKind.Flat ? double.NegativeInfinity : r.Reference - Math.Max(12, edge + 6)); r = r with { Noise = noise };
        // ------------------------------------------------------------ does it agree?
        int bad = 0; void C(bool good, string text, int weight = 1) { checks.Add(new(good, text)); if (!good) bad += weight; }
        if (r.Chosen && guess != kind && !(kind == DeviceKind.Amplifier && r.Reference > 0) && !(kind == DeviceKind.BandPass && guess == DeviceKind.Amplifier) && !(kind == DeviceKind.Flat && y[top] - min < 6)) C(false, $"The curve looks more like: {Name(guess).ToLowerInvariant()}", 2); else if (r.Chosen) C(true, "The shape of the curve agrees with the chosen kind");
        if (f0 > 0 && !inside) C(false, $"The expected frequency {Hz(f0)} is outside of the sweep", 2);
        else if (f0 > 0 && kind is not (DeviceKind.Flat or DeviceKind.Amplifier))
        {
            double c = r.Center, tol = kind is DeviceKind.LowPass or DeviceKind.HighPass ? .1 * f0 : Math.Max(Math.Max(double.IsNaN(r.Bandwidth) ? 0 : r.Bandwidth / 4, .01 * f0), 2 * (x[^1] - x[0]) / n); string what = kind is DeviceKind.LowPass or DeviceKind.HighPass ? "The edge" : kind == DeviceKind.Notch ? "The notch" : "The center";
            if (double.IsNaN(c)) C(false, $"{what} was not found near {Hz(f0)}", 2); else C(Math.Abs(c - f0) <= tol, $"{what} is {Hz(c - f0)} ({100 * Math.Abs(c / f0 - 1):0.##} %) {(c < f0 ? "below" : "above")} the expected frequency", 1);
        }
        if (k.Bandwidth > 0 && kind is DeviceKind.BandPass or DeviceKind.Notch or DeviceKind.Amplifier && k.Bandwidth > 0) if (double.IsNaN(r.Bandwidth)) C(false, "The bandwidth cannot be compared: not both edges are in the sweep"); else C(Math.Abs(r.Bandwidth / k.Bandwidth - 1) < .25, $"The bandwidth is {100 * r.Bandwidth / k.Bandwidth:0} % of the expected {Hz(k.Bandwidth)}");
        if (kind is DeviceKind.BandPass or DeviceKind.Notch) { if (double.IsNaN(r.Low) || double.IsNaN(r.High)) C(false, $"The sweep does not show the {(double.IsNaN(r.Low) ? double.IsNaN(r.High) ? "edges" : "lower edge" : "upper edge")}: make it wider"); else C(true, "Both edges are in the sweep"); }
        else if (kind is DeviceKind.LowPass or DeviceKind.HighPass && double.IsNaN(r.Center) && f0 <= 0) C(false, "The edge is not in the sweep: make it wider", 2);
        if (kind != DeviceKind.Flat) { int need = kind == DeviceKind.Notch ? 4 : 6; C(r.Points >= need, r.Points >= need ? $"{r.Points} points in the {(kind == DeviceKind.Notch ? "notch" : "pass band")}" : $"Only {Math.Max(0, r.Points)} points in the {(kind == DeviceKind.Notch ? "notch" : "pass band")}: use a narrower sweep or more points"); }
        if (noise > edge / 6) C(false, $"The points vary by {noise:0.0} dB (noise): use a narrower bandwidth, averages or a higher level");
        if (kind is DeviceKind.BandPass or DeviceKind.Amplifier && y[top] > r.Reference + 3) C(false, $"The highest gain is somewhere else: {y[top] - r.Reference:0} dB more at {Hz(x[top])}", y[top] > r.Reference + 15 ? 2 : 1);
        if (kind == DeviceKind.Amplifier && r.Reference <= 0) C(false, "There is no gain: the highest value is below 0 dB. Is the supply on, and is the loss of the cables calibrated?");
        return r with { Checks = checks, Certainty = bad == 0 ? Certainty.High : bad == 1 ? Certainty.Medium : Certainty.Low };
    }

    /// <summary>How much the points vary, from the second differences, so a slope does not count. Only the points above a level: far below the pass band the curve of a filter goes up and down by itself. 0 = too few points to tell.</summary>
    private static double Noise(double[] y, double above)
    {
        var dd = Enumerable.Range(1, y.Length - 2).Where(i => y[i - 1] >= above && y[i] >= above && y[i + 1] >= above).Select(i => Math.Abs(y[i - 1] - 2 * y[i] + y[i + 1])).Order().ToArray(); return dd.Length < 8 && dd.Length < y.Length - 2 ? 0 : dd[dd.Length / 2] / .6745 / Math.Sqrt(6);
    }
    /// <summary>What the curve looks like, near the frequency <paramref name="f0"/> (0 = everywhere).</summary>
    private static DeviceKind Guess(double[] x, double[] y, int seed, double f0, double bw)
    {
        int n = y.Length; double hi = y.Max(), lo = y.Min(); if (hi - lo < 3) return y.Average() > 3 ? DeviceKind.Amplifier : DeviceKind.Flat; if (hi - lo < 30 && hi <= 1 && Residual(x, y) < Math.Max(.6, .12 * (hi - lo))) return DeviceKind.Flat;
        int d = f0 > 0 ? Near(x, y, f0, bw, -1) : Dip(y); double left = d > 0 ? y[..d].Max() : -999, right = d < n - 1 ? y[(d + 1)..].Max() : -999; if (Math.Min(left, right) > Math.Max(y[d] + 6, hi - 6) && y.Count(v => v > hi - 6) > .4 * n && (f0 <= 0 || y[SpectrumAnalysis.Index(x, f0)] < hi - 6)) return DeviceKind.Notch;
        var (a, b, m) = Region(y, seed, 3); if (y[m] > 3) return DeviceKind.Amplifier; bool l = a > 0, h = b < n - 1; return l && h ? DeviceKind.BandPass : h ? DeviceKind.LowPass : l ? DeviceKind.HighPass : DeviceKind.Flat;
    }
    /// <summary>The highest (way 1) or lowest (way −1) point near a frequency: in half of the known bandwidth, or in 5 %.</summary>
    private static int Near(double[] x, double[] y, double f0, double bw, int way) { double h = bw > 0 ? bw / 2 : .05 * f0; int c = SpectrumAnalysis.Index(x, f0), best = c; for (int i = 0; i < x.Length; i++) if ((Math.Abs(x[i] - f0) <= h || Math.Abs(i - c) <= 2) && way * y[i] > way * y[best]) best = i; return best; }
    /// <summary>The slope beyond the edge: a straight line through the points between two levels, against the logarithm of the frequency. Not too near the edge, where the curve still bends, and not in the noise at the bottom.</summary>
    private static DeviceResult Steep(DeviceResult r, double[] x, double[] y, int at, bool low, double top)
    {
        if (at < 0) return r with { SteepWhy = "the edge is not in the sweep" }; int n = x.Length, step = low ? 1 : -1, bottom = at, end = at; for (int i = at; i >= 0 && i < n; i += step) { if (y[i] < y[bottom]) bottom = i; else if (y[i] > y[bottom] + 10 && top - y[bottom] > 20) break; end = i; }
        double depth = top - y[bottom]; double Lx(double f) => Math.Log2(f); (double At, int Next) Level(double d) { for (int i = at; i + step >= 0 && i + step < n; i += step) if (y[i + step] <= top - d && y[i] > top - d) return (Cross(x, y, i, i + step, top - d), i + step); return (double.NaN, -1); }
        (double S, bool Least) Line(double from, double to)
        {
            var (f1, a) = Level(from); var (f2, b) = Level(to); if (a < 0 || b < 0 || (b - a) * step < 0 /* a small or uneven fall: the lower level comes first */) return (double.NaN, false); var p = new List<(double X, double Y)> { (Lx(f1), from) }; for (int i = a; i != b; i += step) if (top - y[i] >= from && top - y[i] <= to) p.Add((Lx(x[i]), top - y[i])); p.Add((Lx(f2), to));
            double mx = p.Average(q => q.X), my = p.Average(q => q.Y), xx = p.Sum(q => (q.X - mx) * (q.X - mx)); return xx > 0 ? (Math.Abs(p.Sum(q => (q.X - mx) * (q.Y - my)) / xx), a == b) : (double.NaN, false);
        }
        double to = depth - 1; var (rough, _) = Line(Math.Min(r.Edge, depth / 3), depth - 6); double knee = Level(depth - 6).At, tail = double.IsNaN(knee) ? 0 : Math.Abs(Lx(x[end]) - Lx(knee)); if (tail > .25 && 6 / tail < rough / 3) to = depth - 12; to = Math.Min(60, to);
        double from = Math.Max(r.Edge, 10); if (to - from < 6) from = Math.Max(r.Edge, 3); if (to - from < 6) return r with { SteepWhy = $"the curve falls only {depth:0} dB below the pass band: make the sweep wider" }; var (s, least) = Line(from, to); return double.IsNaN(s) ? r with { SteepWhy = "the curve does not fall evenly beyond the edge" } : r with { Steepness = s, SteepFrom = from, SteepTo = to, SteepLeast = least };
    }
    private static int Dip(double[] y) { int d = 0; for (int i = 1; i < y.Length; i++) if (y[i] < y[d]) d = i; return d; }
    /// <summary>The range around a point that is not more than <paramref name="edge"/> dB below its highest point. One single low point does not end it.</summary>
    private static (int A, int B, int Top) Region(double[] y, int m, double edge) { int n = y.Length, a, b; while (true) { double lim = y[m] - edge; a = b = m; while (a > 0 && (y[a - 1] >= lim || a > 1 && y[a - 2] >= lim)) a--; while (b < n - 1 && (y[b + 1] >= lim || b < n - 2 && y[b + 2] >= lim)) b++; int t = m; for (int i = a; i <= b; i++) if (y[i] > y[t]) t = i; if (t == m) break; m = t; } while (a < m && y[a] < y[m] - edge) a++; while (b > m && y[b] < y[m] - edge) b--; return (a, b, m); }
    /// <summary>Behind a dip that is not deeper than the edge once more: the range where the curve is at least half a dB above the limit again.</summary>
    private static (double, double)? Again(double[] x, double[] y, int last, int step, double lim, double edge)
    {
        bool In(int i) => i >= 0 && i < y.Length; int j = last + step; while (In(j) && y[j] < lim) { if (y[j] < lim - edge) return null; j += step; } if (!In(j)) return null; int k = j; double peak = y[j]; while (In(k + step) && y[k + step] >= lim) peak = Math.Max(peak, y[k += step]); if (k == j || peak < lim + .5) return null;
        double p = Cross(x, y, j, j - step, lim), q = In(k + step) ? Cross(x, y, k, k + step, lim) : x[k]; return (Math.Min(p, q), Math.Max(p, q));
    }
    private static double Cross(double[] x, double[] y, int i, int j, double lim) => y[j] == y[i] ? x[i] : x[i] + (lim - y[i]) / (y[j] - y[i]) * (x[j] - x[i]);
    private static double Ripple(double[] x, double[] y, double lo, double hi, bool cutLow, bool cutHigh) { double w = hi - lo; if (cutLow) lo += .1 * w; if (cutHigh) hi -= .1 * w; var p = Enumerable.Range(0, x.Length).Where(i => x[i] >= lo && x[i] <= hi).Select(i => y[i]).ToArray(); return p.Length < 2 ? double.NaN : p.Max() - p.Min(); }
    /// <summary>Largest difference (peak to peak, dB) from a smooth loss a + b·√f + c·f: how a cable or an attenuator behaves.</summary>
    private static double Residual(double[] x, double[] y)
    {
        int n = x.Length; double s = x[^1]; var m = new double[3, 4]; for (int i = 0; i < n; i++) { double[] v = [1, Math.Sqrt(x[i] / s), x[i] / s]; for (int a = 0; a < 3; a++) { for (int b = 0; b < 3; b++) m[a, b] += v[a] * v[b]; m[a, 3] += v[a] * y[i]; } } for (int a = 0; a < 3; a++) m[a, a] += 1e-9 * n;
        for (int a = 0; a < 3; a++) { int p = a; for (int q = a + 1; q < 3; q++) if (Math.Abs(m[q, a]) > Math.Abs(m[p, a])) p = q; for (int c = 0; c < 4; c++) (m[a, c], m[p, c]) = (m[p, c], m[a, c]); for (int q = 0; q < 3; q++) if (q != a) { double t = m[q, a] / m[a, a]; for (int c = 0; c < 4; c++) m[q, c] -= t * m[a, c]; } } double A = m[0, 3] / m[0, 0], B = m[1, 3] / m[1, 1], C = m[2, 3] / m[2, 2]; var e = Enumerable.Range(0, n).Select(i => y[i] - A - B * Math.Sqrt(x[i] / s) - C * x[i] / s).ToArray(); return e.Max() - e.Min();
    }
}
