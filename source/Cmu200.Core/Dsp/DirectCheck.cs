// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Dsp;

/// <summary>What a direct connection looks like: two good cables give a small loss that grows smoothly with the frequency. Below 10 MHz the unit is not specified, so nothing is judged there when the range goes far above it.</summary>
public static class DirectCheck
{
    /// <param name="Least">The smallest loss in dB, and where.</param><param name="Most">The largest loss.</param>
    /// <param name="Bump">The largest distance from a smooth curve in dB (negative = more loss there); NaN = too few points to tell.</param>
    /// <param name="Change">The largest difference from the earlier calibration in dB (negative = more loss now); NaN = there is none for this range.</param>
    /// <param name="Rise">How much less loss there is at the highest than at the lowest frequency, in dB: a cable has more loss there, so a large value means a contact that does not touch. NaN = too few points.</param>
    public sealed record Result(double Least, double LeastAt, double Most, double MostAt, double Mean, double Bump, double BumpAt, double Change, double ChangeAt, double Rise);
    /// <summary>The first frequency that is judged, for a range that ends at <paramref name="highest"/>. A range that is completely low is judged as a whole: its levels are corrected.</summary>
    public static double LowestJudged(double highest) => highest <= Instrument.LowRange.Top ? 0 : 10.5e6;
    /// <param name="y">Level at the input minus the level of the generator, in dB.</param><param name="before">The earlier calibration at a frequency; NaN = not measured there.</param>
    public static Result? Judge(double[] x, double[] y, Func<double, double>? before = null)
    {
        double from = LowestJudged(x.DefaultIfEmpty(0).Max()); int[] use = [.. Enumerable.Range(0, Math.Min(x.Length, y.Length)).Where(i => double.IsFinite(y[i]) && x[i] >= from)]; if (use.Length == 0) use = [.. Enumerable.Range(0, Math.Min(x.Length, y.Length)).Where(i => double.IsFinite(y[i]))]; if (use.Length == 0) return null;
        int hi = use.MaxBy(i => y[i]), lo = use.MinBy(i => y[i]); double bump = double.NaN, bumpAt = double.NaN, change = double.NaN, changeAt = double.NaN, rise = double.NaN;
        if (use.Length >= 10) { double[] fx = [.. use.Select(i => x[i])], fy = [.. use.Select(i => y[i])], s = Smooth(fx, fy); int k = Enumerable.Range(0, s.Length).MaxBy(i => Math.Abs(fy[i] - s[i])); (bump, bumpAt) = (fy[k] - s[k], fx[k]); rise = s[^1] - s[0]; }
        if (before != null) foreach (int i in use) { double d = y[i] - before(x[i]); if (double.IsFinite(d) && !(Math.Abs(d) <= Math.Abs(change))) (change, changeAt) = (d, x[i]); }
        return new(-y[hi], x[hi], -y[lo], x[lo], -use.Average(i => y[i]), bump, bumpAt, change, changeAt, rise);
    }
    /// <summary>The smooth curve through the points: a third-order polynomial of the square root of the frequency, as the loss of a cable. Points that are far away from it count less and less, so a notch or a jump does not bend it.</summary>
    public static double[] Smooth(double[] x, double[] y)
    {
        const int m = 4; int n = x.Length; double a = Math.Sqrt(x[0]), b = Math.Sqrt(x[^1]); double[] t = [.. x.Select(f => b > a ? 2 * (Math.Sqrt(f) - a) / (b - a) - 1 : 0)], w = [.. Enumerable.Repeat(1.0, n)], fit = new double[n];
        for (int round = 0; round < 12; round++)
        {
            var g = new double[m, m + 1]; for (int i = 0; i < n; i++) { double[] p = [1, t[i], t[i] * t[i], t[i] * t[i] * t[i]]; for (int r = 0; r < m; r++) { for (int c = 0; c < m; c++) g[r, c] += w[i] * p[r] * p[c]; g[r, m] += w[i] * p[r] * y[i]; } } for (int r = 0; r < m; r++) g[r, r] += 1e-9 * n;
            for (int c = 0; c < m; c++) { int best = c; for (int r = c + 1; r < m; r++) if (Math.Abs(g[r, c]) > Math.Abs(g[best, c])) best = r; for (int k = 0; k <= m; k++) (g[c, k], g[best, k]) = (g[best, k], g[c, k]); for (int r = 0; r < m; r++) { if (r == c) continue; double q = g[r, c] / g[c, c]; for (int k = c; k <= m; k++) g[r, k] -= q * g[c, k]; } }
            double[] z = [.. Enumerable.Range(0, m).Select(r => g[r, m] / g[r, r])]; for (int i = 0; i < n; i++) fit[i] = z[0] + t[i] * (z[1] + t[i] * (z[2] + t[i] * z[3])); double[] d = [.. y.Select((v, i) => Math.Abs(v - fit[i])).Order()]; double typical = Math.Max(.05, 1.5 * d[n / 2]); for (int i = 0; i < n; i++) { double e = (y[i] - fit[i]) / (3 * typical); w[i] = 1 / (1 + e * e); }
        }
        return fit;
    }
}
