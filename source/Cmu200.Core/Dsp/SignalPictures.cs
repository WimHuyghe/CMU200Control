// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>A picture of a signal: the rows go from the highest to the lowest y, the columns along x. X0 to Y1 are the middles of the outer columns and rows. NaN = nothing was there.</summary>
/// <param name="Top">The highest value.</param><param name="Bottom">The value where the picture may fade into the background.</param>
public sealed record SignalPicture(double[,] Z, double X0, double X1, double Y0, double Y1, double Top, double Bottom);

/// <summary>
/// The spectrogram and the vector diagram as smooth pictures. Both are made of far more points than the screen has, and what is only accidental in noise is averaged away, while lines and edges of the signal stay as sharp as they are.
/// </summary>
public static class SignalPictures
{
    /// <summary>The level in dBm against time and frequency. The parts of the record overlap a lot, so the picture has no blocks.</summary>
    /// <returns>Null when the record is too short for this number of FFT points.</returns>
    public static SignalPicture? Spectrogram(IqRecord r, int size, WindowKind w, int wide = 600, int high = 480)
    {
        int n = Fft.NextPower(Math.Max(32, Math.Min(size, r.Length))); if (n > r.Length) n = Math.Max(32, n / 2); if (r.Length < n * 5 / 4) return null; var (win, enbw, gain) = Windows.Get(w, n);
        // more FFT points than samples: the values between the bins
        int full = Math.Max(n, 512), k = Math.Clamp((int)(Math.Min(.5, .6 * r.Bandwidth / r.SampleRate) * full), 4, full / 2 - 1), m = 2 * k + 1; double span = r.Length - n, step = Math.Max(Math.Max(1, span / (wide - 1)), Math.Min(n / 16.0, span / 60)); int cols = (int)Math.Round(span / step) + 1; step = span / (cols - 1); int parts = Math.Max(1, (int)Math.Ceiling(step / (n / 4.0)));
        var p = new float[cols * m]; double s = 1 / (gain * n); s *= s * 1e3 / 50;
        Parallel.For(0, cols, () => (new double[full], new double[full]), (c, _, t) =>
        {
            var (re, im) = t; int at = c * m; for (int j = 0; j < parts; j++)
            {
                int a = Math.Clamp((int)Math.Round((c + (j + .5) / parts - .5) * step), 0, r.Length - n); Array.Clear(re, n, full - n); Array.Clear(im, n, full - n); for (int i = 0; i < n; i++) (re[i], im[i]) = (r.I[a + i] * win[i], r.Q[a + i] * win[i]); Fft.Run(re, im); for (int i = 0; i < m; i++) { int b = (i - k + full) % full; p[at + i] += (float)((re[b] * re[b] + im[b] * im[b]) * s / parts); }
            }
            return t;
        }, _ => { });
        double inTime = n / enbw / step, inBins = enbw * full / n; p = Quiet(p, cols, m, inTime, inBins);
        // a strong line may not get lost where one row holds several bins
        int rs = (m + high - 1) / high, rows = (m + rs - 1) / rs; var z = new double[rows, cols]; double top = -300; for (int c = 0; c < cols; c++) for (int q = 0; q < rows; q++) { float v = 0; for (int i = q * rs; i < Math.Min(m, (q + 1) * rs); i++) v = Math.Max(v, p[c * m + i]); double db = 10 * Math.Log10(Math.Max(v, 1e-20)); z[rows - 1 - q, c] = db; if (db > top) top = db; }
        double df = r.SampleRate / full, f0 = r.Center + ((rs - 1) / 2.0 - k) * df, t0 = n / 2.0 / r.SampleRate; var all = new double[rows]; for (int q = 0; q < rows; q++) { double a = 0; for (int c = 0; c < cols; c++) a += SpectrumAnalysis.Lin(z[q, c]); all[q] = SpectrumAnalysis.Log(a / cols); } double floor = SpectrumAnalysis.Floor(all) - 5; return new(z, t0, t0 + (cols - 1) * step / r.SampleRate, f0, f0 + (rows - 1) * rs * df, Math.Max(top, floor + 40), floor);
    }
    /// <summary>Averages the power of neighbors that have about the same level. For noise these are all of them; beside a line or an edge only those that belong to it.</summary>
    /// <param name="inTime">So many columns are needed before a new, independent value comes.</param><param name="inBins">The same for the bins.</param>
    private static float[] Quiet(float[] p, int cols, int m, double inTime, double inBins)
    {
        // first a rough level of every place, to know which neighbors belong together
        var rough = Along(Along(p, cols, m, Gauss(.5 * inTime), true, null), cols, m, Gauss(.5 * inBins), false, null); var db = new float[p.Length]; Parallel.For(0, cols, c => { for (int i = c * m; i < (c + 1) * m; i++) db[i] = Db(rough[i]); });
        var quiet = Along(p, cols, m, Gauss(1.5 * inTime), true, db); var o = Along(quiet, cols, m, Gauss(2.5 * inBins), false, db);
        // a line that is as narrow as the filter would get too low by an average along the frequency: it is much higher than both sides, and keeps its own level
        int near = Math.Max(1, (int)Math.Round(inBins)), far = Math.Max(near, (int)Math.Round(1.5 * inBins)); Parallel.For(0, cols, c =>
        {
            for (int i = 0; i < m; i++) { int at = c * m + i; float left = 0, right = 0; for (int j = near; j <= far; j++) { if (i >= j) left = Math.Max(left, quiet[at - j]); if (i + j < m) right = Math.Max(right, quiet[at + j]); } float above = Math.Clamp((Db(quiet[at]) - Db(Math.Max(left, right)) - 5) / 5, 0, 1); if (above > 0) o[at] += above * (quiet[at] - o[at]); }
        });
        return o;
    }
    private static float Db(float p) => 10 * MathF.Log10(MathF.Max(p, 1e-20f));
    private static float[] Gauss(double sigma) { int k = (int)Math.Ceiling(2.2 * Math.Max(.3, sigma)); return [.. Enumerable.Range(0, k + 1).Select(i => (float)Math.Exp(-.5 * i * i / (sigma * sigma)))]; }
    private const float Alike = 5;
    private static readonly float[] Same = [.. Enumerable.Range(0, 101).Select(i => (float)Math.Exp(-.5 * Math.Pow(i / 8.0 / Alike, 2)))];
    /// <summary>A weighted average along the columns or along the bins; with <paramref name="db"/> only of neighbors with about the same level.</summary>
    private static float[] Along(float[] p, int cols, int m, float[] g, bool time, float[]? db)
    {
        var to = new float[p.Length]; int reach = g.Length - 1; Parallel.For(0, cols, c =>
        {
            for (int i = 0; i < m; i++)
            {
                int at = c * m + i, a = time ? Math.Max(-reach, -c) : Math.Max(-reach, -i), b = time ? Math.Min(reach, cols - 1 - c) : Math.Min(reach, m - 1 - i), hop = time ? m : 1; float sum = 0, all = 0; for (int j = a; j <= b; j++) { int o = at + j * hop; float u = g[Math.Abs(j)]; if (db != null) { int d = (int)(Math.Abs(db[o] - db[at]) * 8); if (d > 100) continue; u *= Same[d]; } sum += u * p[o]; all += u; } to[at] = sum / all;
            }
        });
        return to;
    }

    /// <summary>
    /// How often the signal is at each place in the plane of I and Q, in dB from the place where it is most of the time. The path between the samples is drawn too: the samples alone are only a few points of it.
    /// </summary>
    /// <param name="half">The plane goes from −half to +half volts in both directions.</param>
    public static SignalPicture? Vector(double[] i, double[] q, double half, int size = 440)
    {
        int n = i.Length; if (n < 2 || !(half > 0)) return null; int up = n > 16384 ? 6 : 8; var (x, y) = (Between(i, up), Between(q, up)); int len = x.Length; double scale = (size - 1) / (2 * half), mid = (size - 1) / 2.0; for (int k = 0; k < len; k++) (x[k], y[k]) = (x[k] * scale + mid, mid - y[k] * scale);
        // the time at every place, and the length of the path there
        float[] time = new float[size * size], path = new float[size * size]; var fast = new float[len - 1]; for (int k = 1; k < len; k++)
        {
            double dx = x[k] - x[k - 1], dy = y[k] - y[k - 1], d = Math.Sqrt(dx * dx + dy * dy); fast[k - 1] = (float)(d * up); int parts = Math.Clamp((int)Math.Ceiling(d), 1, 2 * size); float w = 1f / (up * parts), v = (float)(d / parts); for (int j = 0; j < parts; j++)
            {
                double t = (j + .5) / parts, px = x[k - 1] + t * dx, py = y[k - 1] + t * dy; int c = (int)Math.Floor(px), r = (int)Math.Floor(py); if (c < 0 || r < 0 || c >= size - 1 || r >= size - 1) continue; float a = (float)(px - c), b = (float)(py - r); int at = r * size + c; float e = (1 - a) * (1 - b), f = a * (1 - b), g = (1 - a) * b, h = a * b; time[at] += w * e; time[at + 1] += w * f; time[at + size] += w * g; time[at + size + 1] += w * h; path[at] += v * e; path[at + 1] += v * f; path[at + size] += v * g; path[at + size + 1] += v * h;
            }
        }
        // where the path crosses often, its light stays where it is; where it comes only now and then, as with noise, the light is spread over a larger neighborhood
        double[] sigma = [1.5, 2, 2.7, 3.6]; const double need = 24; int levels = sigma.Length; var crossed = sigma.Select(s => Blur(path, size, s)).ToArray(); var share = sigma.Select(_ => new float[size * size]).ToArray(); Parallel.For(0, size, r =>
        {
            for (int at = r * size; at < (r + 1) * size; at++) { if (time[at] == 0) continue; int l = 0; double had = 0, now = 3.5 * sigma[0] * crossed[0][at]; while (now < need && l < levels - 1) { l++; had = now; now = 3.5 * sigma[l] * crossed[l][at]; } if (l == 0 || now < need) { share[l][at] = time[at]; continue; } float part = (float)Math.Clamp((need - had) / Math.Max(1e-9, now - had), 0, 1); share[l][at] = part * time[at]; share[l - 1][at] = (1 - part) * time[at]; }
        });
        var z = new float[size * size]; for (int l = 0; l < levels; l++) { var part = Blur(share[l], size, sigma[l]); for (int at = 0; at < z.Length; at++) z[at] += part[at]; }
        // the scale goes down to a part of the path that was used one time at a high speed
        Array.Sort(fast); double speed = Math.Max(.5, fast[(int)(.9 * (fast.Length - 1))]), high = z.Max(); if (!(high > 0)) return null; double once = 1 / (speed * 2.5 * sigma[^1]), decades = Math.Clamp(Math.Log10(high / once) / .85, 1.5, 5), low = -10 * decades; var o = new double[size, size]; for (int r = 0; r < size; r++) for (int c = 0; c < size; c++) { double v = z[r * size + c] / high; v = v > 0 ? 10 * Math.Log10(v) : low - 1; o[r, c] = v < low ? double.NaN : v; }
        return new(o, -half, half, -half, half, 0, low);
    }
    /// <summary>The values between the samples: a filter that lets the whole bandwidth of the record through. The ends, where it has no neighbors, are left out.</summary>
    private static double[] Between(double[] v, int up)
    {
        const int side = 8; if (v.Length < 4 * side) { var l = new double[(v.Length - 1) * up + 1]; for (int k = 0; k < l.Length; k++) { int a = k / up; double t = (double)(k % up) / up; l[k] = t == 0 ? v[a] : v[a] + t * (v[a + 1] - v[a]); } return l; }
        var h = new double[up][]; for (int p = 0; p < up; p++) { h[p] = new double[2 * side]; double sum = 0; for (int j = 0; j < 2 * side; j++) { double t = j - side + 1 - (double)p / up, u = t / side; h[p][j] = Math.Abs(u) >= 1 ? 0 : (t == 0 ? 1 : Math.Sin(Math.PI * t) / (Math.PI * t)) * Math.Pow(Math.Cos(Math.PI * u / 2), 2); sum += h[p][j]; } for (int j = 0; j < 2 * side; j++) h[p][j] /= sum; }
        int first = side - 1, last = v.Length - side; var o = new double[(last - first) * up]; Parallel.For(first, last, k => { for (int p = 0; p < up; p++) { double s = 0; var f = h[p]; for (int j = 0; j < 2 * side; j++) s += f[j] * v[k + j - side + 1]; o[(k - first) * up + p] = s; } }); return o;
    }
    private static float[] Blur(float[] v, int size, double sigma)
    {
        int k = (int)Math.Ceiling(3 * sigma); var g = Enumerable.Range(-k, 2 * k + 1).Select(j => (float)Math.Exp(-.5 * j * j / (sigma * sigma))).ToArray(); float all = g.Sum(); for (int j = 0; j < g.Length; j++) g[j] /= all; var a = new float[v.Length]; var b = new float[v.Length];
        Parallel.For(0, size, r => { var from = v.AsSpan(r * size, size); var to = a.AsSpan(r * size, size); for (int c = 0; c < size; c++) { if (from[c] == 0) continue; float x = from[c]; int c0 = Math.Max(0, c - k), c1 = Math.Min(size - 1, c + k); for (int j = c0; j <= c1; j++) to[j] += x * g[j - c + k]; } });
        Parallel.For(0, size, r => { var to = b.AsSpan(r * size, size); for (int j = Math.Max(0, r - k); j <= Math.Min(size - 1, r + k); j++) { float x = g[j - r + k]; var from = a.AsSpan(j * size, size); for (int c = 0; c < size; c++) to[c] += x * from[c]; } }); return b;
    }
}
