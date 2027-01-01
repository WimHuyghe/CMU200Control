// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Dsp;

public enum FilterShape { BandPass, LowPass, HighPass, Notch, Flat, Unknown }
/// <summary>A further range within 3 dB of the highest point, behind a dip of more than 6 dB. Low or High is NaN when the sweep ends inside the range. Dip is the lowest point between this range and the one before it.</summary>
public sealed record PassBand(double Low, double High, double Best, double BestAt, double Dip, double DipAt);
/// <summary>What a response curve says about a filter or an amplifier.</summary>
public sealed record FilterResult(FilterShape Shape, double Best, double BestAt, double Low3, double High3, double Bandwidth3, double Center, double Q, double Ripple, double Low6, double High6, double Bandwidth60, double ShapeFactor, double Stop, double Flatness)
{
    /// <summary>Other pass bands than the one with the highest point.</summary>
    public IReadOnlyList<PassBand> Others { get; init; } = [];
    public string ShapeText => Shape switch { FilterShape.BandPass => "Band-pass filter", FilterShape.LowPass => "Low-pass filter", FilterShape.HighPass => "High-pass filter", FilterShape.Notch => "Notch filter", FilterShape.Flat => "Flat", _ => "Response" };
}
public sealed record CompressionResult(double Gain, double InputP1, double OutputP1, double MaxOutput);
public sealed record NoiseFigurePoint(double F, double Gain, double Nf, double Te);
public enum FixtureKind { Series, Shunt }

/// <summary>Calculations on frequency responses (dB against Hz) and level sweeps.</summary>
public static class ResponseAnalysis
{
    /// <summary>The level of the unit has a step at these frequencies: up to there one value, just above it another one, 1.4 to 1.6 dB apart (measured from RF 3 OUT to RF 2).</summary>
    public static readonly double[] Steps = [1.2e9, 2.2e9];
    /// <summary>A reference between its points. Where the unit has a step between two points, each side gets its own value; a straight line would be up to 1.5 dB wrong there.</summary>
    public static double Between(double[] x, double[] y, double f)
    {
        double v = SpectrumAnalysis.Interpolate(x, y, f); int i = double.IsNaN(v) ? 0 : SpectrumAnalysis.Index(x, f); if (i <= 0 || i >= x.Length || x[i] == f) return v; double at = Steps.FirstOrDefault(q => x[i - 1] <= q && q < x[i]); if (at == 0) return v;
        double Slope(int a) => a >= 1 && a < x.Length ? (y[a] - y[a - 1]) / (x[a] - x[a - 1]) : double.NaN; var near = new[] { Slope(i - 1), Slope(i + 1) }.Where(q => !double.IsNaN(q)).ToArray(); if (near.Length == 0) return v; double slope = near.Average(), step = y[i] - y[i - 1] - slope * (x[i] - x[i - 1]);
        return double.IsNaN(step) || Math.Abs(step) < .5 ? v : y[i - 1] + slope * (f - x[i - 1]) + (f > at ? step : 0);
    }
    /// <summary>Single points of a reference that are different from both of their neighbors, while these agree with each other. A direct connection does not do that, so they are measured again. Empty when there are many: then it is noise.</summary>
    public static int[] Odd(double[] y) { var l = Enumerable.Range(1, Math.Max(0, y.Length - 2)).Where(i => Math.Abs(y[i - 1] - y[i + 1]) < .25 && Math.Abs(y[i] - (y[i - 1] + y[i + 1]) / 2) > .25).ToArray(); return l.Length > Math.Max(3, y.Length / 20) ? [] : l; }
    /// <summary>Takes the second value of an odd point when it fits better between its neighbors; a point that really is different keeps its value. Returns how many points changed.</summary>
    public static int Mend(double[] y, int[] odd, double[] again) { int n = 0; for (int k = 0; k < Math.Min(odd.Length, again.Length); k++) { int i = odd[k]; double m = (y[i - 1] + y[i + 1]) / 2; if (Math.Abs(again[k] - m) < Math.Abs(y[i] - m) - .1) { y[i] = again[k]; n++; } } return n; }
    /// <summary>Behind a mixer: the receiver is so close to the oscillator, or to one of its first harmonics, that it reads this instead of the signal.</summary>
    public static bool OnOscillator(double receiver, double oscillator, double bandwidth) { if (!(oscillator > 0)) return false; double n = Math.Round(receiver / oscillator); return n is >= 1 and <= 10 && Math.Abs(receiver - n * oscillator) <= 3 * bandwidth + 2e-5 * receiver; }
    /// <summary>
    /// The largest difference in dB between two curves of the same connection (level against the generator) that were measured at two generator levels; 0 = they belong together. They do not when several points differ more
    /// than 2 dB: then something else was connected. Points with very little signal do not count, because there the noise makes the difference, and
    /// nothing below 10 MHz when the range goes far above it: the unit is not specified there, and it showed a cable up to 12 dB too low at 0 dBm. <paramref name="highest"/>: the end of the range, when these are only some of its points.
    /// </summary>
    public static double Differ(double[] x, double[] a, double levelA, double[] b, double levelB, bool one = false, double highest = double.NaN)
    {
        double from = DirectCheck.LowestJudged(double.IsNaN(highest) ? x.DefaultIfEmpty(0).Max() : highest);
        int all = 0, bad = 0; double most = 0; for (int i = 0; i < Math.Min(a.Length, b.Length); i++) { if (x[i] < from || double.IsNaN(a[i]) || double.IsNaN(b[i]) || !(Math.Max(a[i], b[i]) + Math.Min(levelA, levelB) > -75)) continue; all++; double d = b[i] - a[i]; if (Math.Abs(d) > 2) { bad++; if (Math.Abs(d) > Math.Abs(most)) most = d; } } return bad == 0 || bad < (one ? 1 : Math.Max(Math.Min(2, all), all / 20.0)) ? 0 : most;
    }
    public static FilterResult Filter(double[] x, double[] y)
    {
        int n = y.Length, m = SpectrumAnalysis.MaxIndex(y); if (m < 0 || n < 5) return new(FilterShape.Unknown, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
        double best = y[m], low = y.Where(v => !double.IsNaN(v)).Min(); (double Lo, double Hi) At(double db)
        {
            double lim = best - db; int a = m, b = m; while (a > 0 && !(y[a - 1] <= lim)) a--; while (b < n - 1 && !(y[b + 1] <= lim)) b++; double lo = a == 0 ? double.NaN : x[a - 1] + (lim - y[a - 1]) / (y[a] - y[a - 1]) * (x[a] - x[a - 1]), hi = b == n - 1 ? double.NaN : x[b] + (lim - y[b]) / (y[b + 1] - y[b]) * (x[b + 1] - x[b]); return (lo, hi);
        }
        var (l3, h3) = At(3); var (l6, h6) = At(6); var (l60, h60) = At(60); bool l = !double.IsNaN(l3), h = !double.IsNaN(h3); bool ends = y[0] > best - 6 && y[^1] > best - 6; var shape = best - low < 3 ? FilterShape.Flat : ends && best - low > 6 ? FilterShape.Notch : l && h ? FilterShape.BandPass : h ? FilterShape.LowPass : l ? FilterShape.HighPass : FilterShape.Unknown;
        if (shape == FilterShape.Notch) { int d = 0; for (int i = 1; i < n; i++) if (y[i] < y[d]) d = i; double lim = best - 3; int a = d, b = d; while (a > 0 && y[a] < lim) a--; while (b < n - 1 && y[b] < lim) b++; (l3, h3) = (x[a], x[b]); }
        double bw = h3 - l3, c = double.IsNaN(bw) ? double.NaN : Math.Sqrt(l3 * h3), lo8 = double.IsNaN(l3) ? x[0] : l3, hi8 = double.IsNaN(h3) ? x[^1] : h3, w = hi8 - lo8; if (l) lo8 += .1 * w; if (h) hi8 -= .1 * w; double rh = double.MinValue, rl = double.MaxValue; for (int i = 0; i < n; i++) if (x[i] >= lo8 && x[i] <= hi8 && !double.IsNaN(y[i])) { rh = Math.Max(rh, y[i]); rl = Math.Min(rl, y[i]); }
        return new(shape, best, x[m], l3, h3, bw, c, c / bw, rh - rl, l6, h6, h60 - l60, (h60 - l60) / bw, best - low, best - low) { Others = shape == FilterShape.Notch ? [] : [.. Beside(x, y, m, -1), .. Beside(x, y, m, 1)] };
    }
    /// <summary>The other pass bands at one side of the highest point m.</summary>
    private static IEnumerable<PassBand> Beside(double[] x, double[] y, int m, int side)
    {
        double pass = y[m] - 3, gone = y[m] - 6; bool Inside(int i) => i >= 0 && i < y.Length; bool apart = false; int dip = m; for (int i = m + side; Inside(i); i += side)
        {
            if (y[i] < y[dip]) dip = i; if (y[i] < gone) apart = true; if (!apart || !(y[i] > pass)) continue;
            int first = i, last = i, top = i, count = 0; for (; Inside(i) && !(y[i] < gone); i += side) if (y[i] > pass) { last = i; count++; if (y[i] > y[top]) top = i; }
            double Edge(int a, int b) => !Inside(b) ? double.NaN : double.IsNaN(y[b]) ? x[a] : x[a] + (pass - y[a]) / (y[b] - y[a]) * (x[b] - x[a]);
            double near = Edge(first, first - side), far = Edge(last, last + side); if (count > 1) yield return new(side < 0 ? far : near, side < 0 ? near : far, y[top], x[top], y[dip], x[dip]); if (!Inside(i)) yield break; if (count > 1) dip = i; if (y[i] < y[dip]) dip = i;
        }
    }
    public static CompressionResult Compression(double[] pin, double[] gain)
    {
        int n = Math.Min(pin.Length, gain.Length); if (n < 4) return new(double.NaN, double.NaN, double.NaN, double.NaN); int k = Math.Max(2, n / 4); var s = gain.Take(k).Where(v => !double.IsNaN(v)).OrderBy(v => v).ToArray(); double g = s.Length > 0 ? s[s.Length / 2] : double.NaN, ip = double.NaN; for (int i = 1; i < n; i++) if (gain[i] <= g - 1 && gain[i - 1] > g - 1) { ip = pin[i - 1] + (g - 1 - gain[i - 1]) / (gain[i] - gain[i - 1]) * (pin[i] - pin[i - 1]); break; } double max = double.MinValue; for (int i = 0; i < n; i++) if (!double.IsNaN(gain[i])) max = Math.Max(max, pin[i] + gain[i]); return new(g, ip, ip + g - 1, max);
    }
    /// <summary>Output intercept point of third order from a tone and the product beside it (dBm).</summary>
    public static double Oip3(double tone, double product) => tone + (tone - product) / 2;
    public static double Oip2(double tone, double product) => tone + (tone - product);

    // ------------------------------------------------------------------ reflection
    public static double Vswr(double returnLoss) { double g = Math.Min(.99999, Math.Pow(10, -Math.Max(0, returnLoss) / 20)); return (1 + g) / (1 - g); }
    public static double MismatchLoss(double returnLoss) { double g = Math.Pow(10, -Math.Max(0, returnLoss) / 10); return g >= .999999 ? 60 : -10 * Math.Log10(1 - g); }
    /// <summary>The best match in a curve of the return loss and the band around it, as far as the bridge can tell. Where a return loss is not at least 6 dB below the directivity, the error of the bridge can cancel the reflection of the device:
    /// only the lowest possible value is certain there, so that value counts. <paramref name="directivity"/> is NaN where it is not known.</summary>
    public static MatchResult? Match(double[] loss, double[] directivity, double limit)
    {
        int n = loss.Length, b = -1; double most = double.NegativeInfinity; bool least = false; for (int i = 0; i < n; i++) { if (double.IsNaN(loss[i])) continue; bool sure = !(loss[i] > directivity[i] - 6); double v = sure ? loss[i] : -20 * Math.Log10(Math.Pow(10, -loss[i] / 20) + Math.Pow(10, -directivity[i] / 20)); if (v > most) (most, b, least) = (v, i, !sure); } if (b < 0) return null;
        int lo = b, hi = b; while (lo > 0 && loss[lo - 1] >= limit) lo--; while (hi < n - 1 && loss[hi + 1] >= limit) hi++; bool Poor(int i) => i >= 0 && i < n && directivity[i] < limit + 6;
        int from = -1, to = -1; for (int i = 0; i < n; i++) { if (!(directivity[i] >= 20)) continue; int j = i; while (j < n - 1 && directivity[j + 1] >= 20) j++; if (from < 0 || j - i > to - from) (from, to) = (i, j); i = j; }
        return new(b, most, least, most >= limit, lo, hi, Poor(lo - 1), Poor(hi + 1), from, to);
    }
    /// <summary>Lowest and highest size of the impedance in Ω that can give this return loss. The level alone does not tell which one it is: that needs the phase. With the directivity of the bridge its largest error counts too.</summary>
    public static (double Low, double High) ImpedanceLimits(double returnLoss, double directivity = double.NaN, double z0 = 50) { double g = Math.Min(.99999, Math.Pow(10, -Math.Max(0, returnLoss) / 20) + (double.IsNaN(directivity) ? 0 : Math.Pow(10, -Math.Max(0, directivity) / 20))), s = (1 + g) / (1 - g); return (z0 / s, z0 * s); }
    /// <summary>Largest error of a return loss measurement in dB when the bridge has this directivity.</summary>
    public static double DirectivityError(double returnLoss, double directivity) => 20 * Math.Log10(1 + Math.Pow(10, (returnLoss - directivity) / 20));

    // ------------------------------------------------------------------ impedance from the transmission of a fixture
    /// <summary>Size of the impedance in Ω from the loss that a component causes between two 50 Ω connections.</summary>
    public static double Impedance(double db, FixtureKind k, bool reactive, double z0 = 50) { double r = Math.Pow(10, -Math.Min(0, db) / 20); if (k == FixtureKind.Series) return reactive ? 2 * z0 * Math.Sqrt(Math.Max(0, r * r - 1)) : 2 * z0 * (r - 1); double d = reactive ? Math.Sqrt(Math.Max(1e-12, r * r - 1)) : Math.Max(1e-6, r - 1); return z0 / 2 / d; }
    public static double Transmission(Cx z, FixtureKind k, double z0 = 50) { var s = k == FixtureKind.Series ? new Cx(2 * z0, 0) / (new Cx(2 * z0, 0) + z) : 2 * z / (2 * z + z0); return 20 * Math.Log10(Math.Max(1e-9, s.Abs)); }

    // ------------------------------------------------------------------ noise figure (Y factor)
    /// <summary>
    /// Gain and noise figure from four spectra of noise power (dBm in the same bandwidth): the source alone switched on and off (calibration), and the source with the device under test. The noise of the
    /// analyzer (second stage) is taken out.
    /// </summary>
    public static NoiseFigurePoint NoiseFigure(double f, double calOn, double calOff, double dutOn, double dutOff, double enrDb, double kelvin = 296)
    {
        double L(double d) => Math.Pow(10, d / 10); double tOn = 290 * L(enrDb) + kelvin, n2on = L(calOn), n2off = L(calOff), n12on = L(dutOn), n12off = L(dutOff), y2 = n2on / n2off, y12 = n12on / n12off; if (y2 <= 1.0001 || y12 <= 1.0001) return new(f, double.NaN, double.NaN, double.NaN); double t2 = (tOn - y2 * kelvin) / (y2 - 1), t12 = (tOn - y12 * kelvin) / (y12 - 1), g = (n12on - n12off) / (n2on - n2off), t1 = t12 - t2 / g; return new(f, 10 * Math.Log10(g), t1 > -290 ? 10 * Math.Log10(1 + t1 / 290) : double.NaN, t1);
    }
    /// <summary>Gain from two spectra of the same noise source, without the noise of the analyzer itself.</summary>
    public static double NoiseGain(double source, double through, double floor) { double L(double d) => Math.Pow(10, d / 10); double a = L(source) - L(floor), b = L(through) - L(floor); return a > 0 && b > 0 ? 10 * Math.Log10(b / a) : double.NaN; }
}

/// <summary>An electrical model of a component with its parameters; found from a response with <see cref="Fit"/>.</summary>
public sealed class CircuitModel(string name, string drawing, string[] names, string[] units, Func<double[], double, Cx> z, Func<double[], double[], IEnumerable<double[]>> start)
{
    public string Name => name; public string Drawing => drawing; public string[] Names => names; public string[] Units => units; public Cx Z(double[] p, double f) => z(p, f);
    private const double W = 2 * Math.PI;
    public static readonly CircuitModel[] All =
    [
        new("Resistor", "R", ["R", "Lp"], ["Ω", "H"], (p, f) => new Cx(p[0], W * f * p[1]), (f, m) => from r in Grid(.5, 2e4, 6) select new[] { r, 1e-9 }),
        new("Inductor", "L", ["L", "Rs at 1 MHz", "Cp"], ["H", "Ω", "F"], (p, f) => 1 / (1 / new Cx(p[1] * Math.Sqrt(f / 1e6), W * f * p[0]) + new Cx(0, W * f * p[2])), (f, m) => from l in Grid(1e-9, 1e-3, 13) from c in Grid(1e-13, 1e-11, 3) select new[] { l, .1, c }),
        new("Capacitor", "C", ["C", "ESR", "ESL"], ["F", "Ω", "H"], (p, f) => new Cx(p[1], W * f * p[2] - 1 / (W * f * p[0])), (f, m) => from c in Grid(1e-13, 1e-6, 15) from l in Grid(3e-10, 1e-8, 3) select new[] { c, .2, l }),
        new("Series resonance", "RLC", ["R", "L", "C"], ["Ω", "H", "F"], (p, f) => new Cx(p[0], W * f * p[1] - 1 / (W * f * p[2])), (f, m) => Resonances(f, m)),
        new("Parallel resonance", "RLCp", ["R", "L", "C"], ["Ω", "H", "F"], (p, f) => 1 / (new Cx(1 / p[0], W * f * p[2] - 1 / (W * f * p[1]))), (f, m) => Resonances(f, m)),
        new("Quartz crystal", "Xtal", ["Rm", "Lm", "Cm", "C0"], ["Ω", "H", "F", "F"], (p, f) => 1 / (1 / new Cx(p[0], W * f * p[1] - 1 / (W * f * p[2])) + new Cx(0, W * f * p[3])), (f, m) => { int k = SpectrumAnalysis.MaxIndex(m); return from q in Grid(3e2, 3e5, 7) from r in Grid(3, 200, 4) let l = r * q / (W * f[k]) select new[] { r, l, 1 / (W * f[k] * W * f[k] * l), 5e-12 }; }),
    ];
    private static double[] Grid(double a, double b, int n) => [.. Enumerable.Range(0, n).Select(i => a * Math.Pow(b / a, (double)i / (n - 1)))];
    private static IEnumerable<double[]> Resonances(double[] f, double[] m) { int hi = SpectrumAnalysis.MaxIndex(m), lo = 0; for (int i = 1; i < m.Length; i++) if (m[i] < m[lo]) lo = i; foreach (int k in new[] { hi, lo }) foreach (double x in Grid(1, 1e5, 7)) foreach (double r in Grid(.1, 1e5, 5)) yield return [r, x / (W * f[k]), 1 / (W * f[k] * x)]; }

    public sealed record Result(CircuitModel Model, double[] P, double[] Error, double Rms)
    {
        public Cx Z(double f) => Model.Z(P, f); /// <summary>Connections that were opened and closed again never have exactly the same loss (measured with a cable: up to 0.02 dB).</summary>
        public const double Connections = .02;
        /// <summary>The uncertainty with that of the connections: without it a piece of wire would be "87 mΩ ± 5 %".</summary>
        public Result Honest(double[] f, double[] db, FixtureKind k)
        {
            Result?[] l = [.. new[] { -Connections, Connections }.AsParallel().AsOrdered().Select(d => Model.Fit(f, [.. db.Select(v => v + d)], k))]; return this with { Error = [.. Error.Select((e, i) => { double w = l.Max(r => r == null ? 0 : Math.Abs(r.P[i] - P[i])); return double.IsNaN(e) ? e : Math.Sqrt(e * e + w * w); })] };
        }
    }
    /// <summary>Finds the parameters that give the measured loss (dB) with the smallest squared error; a parameter keeps its sign (it is fitted as a logarithm).</summary>
    public Result? Fit(double[] f, double[] db, FixtureKind k)
    {
        var ok = Enumerable.Range(0, f.Length).Where(i => !double.IsNaN(db[i]) && db[i] > -95).ToArray(); if (ok.Length < names.Length + 3) return null; if (ok.Length > 250) { int s = ok.Length / 250 + 1; ok = [.. ok.Where((_, i) => i % s == 0)]; } double[] x = [.. ok.Select(i => f[i])], y = [.. ok.Select(i => Math.Min(0, db[i]))]; int n = x.Length, m = names.Length;
        double Cost(double[] q, double[]? r = null) { var p = q.Select(v => Math.Exp(v)).ToArray(); double s = 0; for (int i = 0; i < n; i++) { double d = ResponseAnalysis.Transmission(z(p, x[i]), k) - y[i]; if (double.IsNaN(d)) d = 100; if (r != null) r[i] = d; s += d * d; } return s; }
        var best = start(x, y).Select(p => p.Select(v => Math.Log(v)).ToArray()).Select(q => (Q: q, C: Cost(q))).OrderBy(q => q.C).Take(6).ToArray(); (double[] Q, double C)? win = null; double[][] a0 = []; foreach (var b in best) { var (q, c, a) = Levenberg(b.Q, b.C, Cost, n); if (win == null || c < win.Value.C) { win = (q, c); a0 = a; } } if (win is not { } w) return null;
        double s2 = w.C / Math.Max(1, n - m); var inv = Invert(a0); return new(this, [.. w.Q.Select(v => Math.Exp(v))], [.. Enumerable.Range(0, m).Select(i => inv == null ? double.NaN : Math.Exp(w.Q[i]) * Math.Sqrt(Math.Abs(inv[i][i]) * s2))], Math.Sqrt(w.C / n));
    }
    private static (double[] Q, double C, double[][] A) Levenberg(double[] q, double c, Func<double[], double[]?, double> cost, int n)
    {
        int m = q.Length; double lam = 1e-2; double[] r = new double[n], r2 = new double[n]; double[][] a = []; for (int it = 0; it < 80; it++)
        {
            cost(q, r); var j = new double[m][]; for (int p = 0; p < m; p++) { var t = (double[])q.Clone(); t[p] += 1e-5; j[p] = new double[n]; cost(t, r2); for (int i = 0; i < n; i++) j[p][i] = (r2[i] - r[i]) / 1e-5; } a = new double[m][]; var g = new double[m]; for (int p = 0; p < m; p++) { a[p] = new double[m]; for (int s = 0; s < m; s++) for (int i = 0; i < n; i++) a[p][s] += j[p][i] * j[s][i]; for (int i = 0; i < n; i++) g[p] -= j[p][i] * r[i]; }
            bool better = false; for (int k = 0; k < 8; k++) { var b = a.Select((v, p) => v.Select((w, s) => p == s ? w * (1 + lam) + 1e-9 : w).ToArray()).ToArray(); var inv = Invert(b); if (inv == null) { lam *= 10; continue; } var t = q.Select((v, p) => v + Math.Clamp(Enumerable.Range(0, m).Sum(s => inv[p][s] * g[s]), -2, 2)).ToArray(); double d = cost(t, null); if (d < c) { better = c - d > 1e-9 * c; (q, c) = (t, d); lam = Math.Max(1e-9, lam / 5); break; } lam *= 6; } if (!better) break;
        }
        return (q, c, a);
    }
    private static double[][]? Invert(double[][] a) { int n = a.Length; if (n == 0) return null; var m = a.Select((v, i) => v.Concat(Enumerable.Range(0, n).Select(j => i == j ? 1.0 : 0)).ToArray()).ToArray(); for (int i = 0; i < n; i++) { int p = i; for (int k = i + 1; k < n; k++) if (Math.Abs(m[k][i]) > Math.Abs(m[p][i])) p = k; if (Math.Abs(m[p][i]) < 1e-300) return null; (m[i], m[p]) = (m[p], m[i]); double d = m[i][i]; for (int j = 0; j < 2 * n; j++) m[i][j] /= d; for (int k = 0; k < n; k++) if (k != i) { double q = m[k][i]; if (q != 0) for (int j = 0; j < 2 * n; j++) m[k][j] -= q * m[i][j]; } } return [.. m.Select(v => v[n..])]; }
}
/// <summary>The best match in a curve.</summary>
/// <param name="Best">Index of the best point.</param><param name="Value">Its return loss in dB.</param><param name="AtLeast">The match is as good as the bridge can show: the real value is this one or better.</param><param name="Reaches">The best point reaches the limit.</param>
/// <param name="Low">First point of the band around it.</param><param name="High">Last point of the band.</param><param name="PoorBelow">The bridge, not the device, can be the reason that the band ends at its lower side.</param><param name="PoorAbove">The same for the upper side.</param>
/// <param name="From">First point of the widest range where the directivity is at least 20 dB; −1 = nowhere, or not known.</param><param name="To">Last point of that range.</param>
public sealed record MatchResult(int Best, double Value, bool AtLeast, bool Reaches, int Low, int High, bool PoorBelow, bool PoorAbove, int From, int To);
