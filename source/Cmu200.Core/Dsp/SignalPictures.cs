// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Numerics;
using Vec = System.Numerics.Vector;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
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
        var p = Rent(cols * m); Array.Clear(p, 0, cols * m); double s = 1 / (gain * n); s *= s * 1e3 / 50;
        Parallel.For(0, cols, () => (new double[full], new double[full]), (c, _, t) =>
        {
            var (re, im) = t; int at = c * m; for (int j = 0; j < parts; j++)
            {
                int a = Math.Clamp((int)Math.Round((c + (j + .5) / parts - .5) * step), 0, r.Length - n); Array.Clear(re, n, full - n); Array.Clear(im, n, full - n); for (int i = 0; i < n; i++) (re[i], im[i]) = (r.I[a + i] * win[i], r.Q[a + i] * win[i]); Fft.Run(re, im); for (int i = 0; i < m; i++) { int b = (i - k + full) % full; p[at + i] += (float)((re[b] * re[b] + im[b] * im[b]) * s / parts); }
            }
            return t;
        }, _ => { });
        double inTime = n / enbw / step, inBins = enbw * full / n; var raw = p; p = Quiet(p, cols, m, inTime, inBins); Back(raw);
        // a strong line may not get lost where one row holds several bins
        int rs = (m + high - 1) / high, rows = (m + rs - 1) / rs; var z = new double[rows, cols]; double[] all = new double[rows], tops = new double[rows]; Parallel.For(0, rows, q => { double sum = 0, most = 0; for (int c = 0; c < cols; c++) { float v = 0; for (int i = q * rs; i < Math.Min(m, (q + 1) * rs); i++) v = Math.Max(v, p[c * m + i]); double x = Math.Max(v, 1e-20); sum += x; if (x > most) most = x; z[rows - 1 - q, c] = 10 * Math.Log10(x); } all[rows - 1 - q] = SpectrumAnalysis.Log(sum / cols); tops[q] = 10 * Math.Log10(most); }); double top = Math.Max(-300, tops.Max()); Back(p);
        double df = r.SampleRate / full, f0 = r.Center + ((rs - 1) / 2.0 - k) * df, t0 = n / 2.0 / r.SampleRate; double floor = SpectrumAnalysis.Floor(all) - 5; return new(z, t0, t0 + (cols - 1) * step / r.SampleRate, f0, f0 + (rows - 1) * rs * df, Math.Max(top, floor + 40), floor);
    }
    /// <summary>Averages the power of neighbors that have about the same level. For noise these are all of them; beside a line or an edge only those that belong to it.</summary>
    /// <param name="inTime">So many columns are needed before a new, independent value comes.</param><param name="inBins">The same for the bins.</param>
    private static float[] Quiet(float[] p, int cols, int m, double inTime, double inBins)
    {
        // first a rough level of every place, to know which neighbors belong together
        var one = Along(p, cols, m, Gauss(.5 * inTime), true, null); var rough = Along(one, cols, m, Gauss(.5 * inBins), false, null); var db = Rent(cols * m); Parallel.For(0, cols, c => { int i = c * m, end = i + m, w = Vector<float>.Count; var least = new Vector<float>(1e-20f); for (; i <= end - w; i += w) (Vec.Log(Vec.Max(new Vector<float>(rough, i), least)) * 4.3429448f).CopyTo(db, i); for (; i < end; i++) db[i] = Db(rough[i]); });
        var quiet = Along(p, cols, m, Gauss(1.5 * inTime), true, db); var o = Along(quiet, cols, m, Gauss(2.5 * inBins), false, db);
        // a line that is as narrow as the filter would get too low by an average along the frequency: it is much higher than both sides, and keeps its own level
        int near = Math.Max(1, (int)Math.Round(inBins)), far = Math.Max(near, (int)Math.Round(1.5 * inBins)); Parallel.For(0, cols, c =>
        {
            for (int i = 0; i < m; i++) { int at = c * m + i; float left = 0, right = 0; for (int j = near; j <= far; j++) { if (i >= j) left = Math.Max(left, quiet[at - j]); if (i + j < m) right = Math.Max(right, quiet[at + j]); } float side = Math.Max(left, right); if (quiet[at] < 3.16f * side) continue; /* less than 5 dB higher */ float above = Math.Clamp((Db(quiet[at]) - Db(side) - 5) / 5, 0, 1); if (above > 0) o[at] += above * (quiet[at] - o[at]); }
        });
        Back(one, rough, db, quiet); return o;
    }
    private static float Db(float p) => 10 * MathF.Log10(MathF.Max(p, 1e-20f));
    private static float[] Gauss(double sigma) { int k = (int)Math.Ceiling(2.2 * Math.Max(.3, sigma)); return [.. Enumerable.Range(0, k + 1).Select(i => (float)Math.Exp(-.5 * i * i / (sigma * sigma)))]; }
    private const float Alike = 5;
    /// <summary>exp(x) for x from −3.2 to 0, exact to 0.005 %: the series of exp(x/8), three times squared.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] private static Vector<float> Decay(Vector<float> x) { x *= 1 / 8f; var one = Vector<float>.One; var y = one + x * (one + x * (new Vector<float>(1 / 2f) + x * (new Vector<float>(1 / 6f) + x * (new Vector<float>(1 / 24f) + x * (1 / 120f))))); y *= y; y *= y; return y * y; }
    private static float[] Rent(int n) => System.Buffers.ArrayPool<float>.Shared.Rent(n); private static void Back(params float[]?[] l) { foreach (var a in l) if (a != null) System.Buffers.ArrayPool<float>.Shared.Return(a); }
    private static float Single(float[] p, float[]? db, float[] g, int at, int before, int after, int hop)
    {
        float sum = 0, all = 0; for (int j = -before; j <= after; j++) { int o = at + j * hop; float u = g[Math.Abs(j)]; if (db != null) { float d = Math.Abs(db[o] - db[at]) * 8; if (d >= 101) continue; d = MathF.Floor(d); u *= MathF.Exp(d * d * -.5f / (64 * Alike * Alike)); } sum += u * p[o]; all += u; } return sum / all;
    }
    /// <summary>A weighted average along the columns or along the bins; with <paramref name="db"/> only of neighbors with about the same level.</summary>
    private static float[] Along(float[] p, int cols, int m, float[] g, bool time, float[]? db)
    {
        // several bins at the same time, each with all its neighbors
        var to = Rent(cols * m); int reach = g.Length - 1, w = Vector<float>.Count, hop = time ? m : 1; int edge = time ? 0 : reach + w; Parallel.For(0, cols, () => time || db == null ? ([], []) : (new float[m + 2 * edge], new float[m + 2 * edge]), (c, _, own) =>
        {
            // along the bins the column gets a border whose level is no number: it is never like that of a bin, so it does not count
            bool border = !time && db != null; if (border) { Array.Fill(own.Item2, float.NaN); p.AsSpan(c * m, m).CopyTo(own.Item1.AsSpan(edge)); db.AsSpan(c * m, m).CopyTo(own.Item2.AsSpan(edge)); }
            ref float src = ref MemoryMarshal.GetArrayDataReference(border ? own.Item1 : p), lev = ref MemoryMarshal.GetArrayDataReference(border ? own.Item2 : db ?? p), o = ref MemoryMarshal.GetArrayDataReference(to); int shift = border ? edge - c * m : 0; var eight = new Vector<float>(8); var most = new Vector<float>(101); var half = new Vector<float>(-.5f / (64 * Alike * Alike)); int before = time ? Math.Min(reach, c) : reach, after = time ? Math.Min(reach, cols - 1 - c) : reach;
            for (int i = 0; i < m; i += w)
            {
                // the last group goes back so far that it is a whole one
                if (i + w > m && m >= w) i = m - w; int at = c * m + i; if (m < w || db == null && !time && (i < reach || i + w + reach > m)) { for (int one = i; one < Math.Min(m, i + w); one++) Unsafe.Add(ref o, c * m + one) = Single(p, db, g, c * m + one, time ? before : Math.Min(reach, one), time ? after : Math.Min(reach, m - 1 - one), hop); continue; }
                var sum = Vector<float>.Zero; if (db == null) { float all = 0; for (int j = -before; j <= after; j++) { float x = g[Math.Abs(j)]; all += x; sum += new Vector<float>(x) * Vec.LoadUnsafe(ref Unsafe.Add(ref src, at + j * hop)); } (sum * (1 / all)).StoreUnsafe(ref Unsafe.Add(ref o, at)); continue; }
                // the difference in level in steps of 1/8 dB; more than 12.5 dB does not count
                var level = Vec.LoadUnsafe(ref Unsafe.Add(ref lev, at + shift)); var weight = Vector<float>.Zero; for (int j = -before; j <= after; j++) { nint from = at + shift + j * hop; var d = Vec.Abs(Vec.LoadUnsafe(ref Unsafe.Add(ref lev, from)) - level) * eight; var near = Vec.LessThan(d, most); d = Vec.Floor(d); var u = Vec.BitwiseAnd(new Vector<float>(g[Math.Abs(j)]) * Decay(d * d * half), Vec.AsVectorSingle(near)); weight += u; sum += u * Vec.LoadUnsafe(ref Unsafe.Add(ref src, from)); }
                (sum / weight).StoreUnsafe(ref Unsafe.Add(ref o, at));
            }
            return own;
        }, _ => { });
        return to;
    }

    /// <summary>
    /// How often the signal is at each place in the plane of I and Q, in dB from the place where it is most of the time. The path between the samples is drawn too: the samples alone are only a few points of it.
    /// </summary>
    /// <param name="half">The plane goes from −half to +half volts in both directions.</param>
    public static SignalPicture? Vector(double[] i, double[] q, double half, int size = 440)
    {
        int n = i.Length; if (n < 2 || !(half > 0)) return null; int up = n > 16384 ? 6 : 8; float scale = (float)((size - 1) / (2 * half)), mid = (size - 1) / 2f; var (x, y) = (Between(i, up, scale, mid), Between(q, up, -scale, mid)); int len = x.Length;
        // the time at every place, and the length of the path there
        int area = size * size; float[] time = Rent(area), path = Rent(area); var fast = Rent(len - 1); int crews = Math.Clamp(Math.Min(Environment.ProcessorCount / 2, len / 8000), 1, 8); var own = new float[crews][]; Parallel.For(0, crews, crew =>
        {
            // each part of the record has its own picture, with the time and the path beside each other: a place and its neighbor are one group of four numbers
            var both = own[crew] = Rent(2 * area); Array.Clear(both, 0, 2 * area); ref float first = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(both); int until = 1 + (int)((long)(len - 1) * (crew + 1) / crews); uint inside = (uint)(size - 1); for (int k = 1 + (int)((long)(len - 1) * crew / crews); k < until; k++)
            {
                float x0 = x[k - 1], y0 = y[k - 1], dx = x[k] - x0, dy = y[k] - y0, d = MathF.Sqrt(dx * dx + dy * dy); fast[k - 1] = d * up; int parts = Math.Clamp((int)MathF.Ceiling(d), 1, 2 * size); float more = 1f / parts, w = more / up, v = d * more; var weight = Vector128.Create(w, v, w, v); for (int j = 0; j < parts; j++)
                {
                    float t = (j + .5f) * more, px = x0 + t * dx, py = y0 + t * dy; if (!(px >= 0 && py >= 0)) continue; int c = (int)px, r = (int)py; if ((uint)c >= inside || (uint)r >= inside) continue; float a = px - c, b = py - r; var here = weight * Vector128.Create(1 - a, 1 - a, a, a); var low = here * b; ref double at = ref Unsafe.As<float, double>(ref Unsafe.Add(ref first, 2 * (r * size + c))); Two(ref at, here - low); Two(ref Unsafe.Add(ref at, 1), Vector128.Shuffle(here - low, Vector128.Create(2, 3, 2, 3))); ref double next = ref Unsafe.Add(ref at, size); Two(ref next, low); Two(ref Unsafe.Add(ref next, 1), Vector128.Shuffle(low, Vector128.Create(2, 3, 2, 3)));
                }
            }
        });
        Parallel.For(0, size, r => { var sum = own[0].AsSpan(2 * r * size, 2 * size); for (int crew = 1; crew < crews; crew++) Add(own[crew].AsSpan(2 * r * size, 2 * size), sum); for (int c = 0, at = r * size; c < size; c++, at++) { time[at] = sum[2 * c]; path[at] = sum[2 * c + 1]; } }); Back(own);
        // where the path crosses often, its light stays where it is; where it comes only now and then, as with noise, the light is spread over a larger neighborhood
        double[] sigma = [1.5, 2, 2.7, 3.6]; const double need = 24; int levels = sigma.Length; var crossed = new float[levels][]; Parallel.For(0, levels, l => crossed[l] = Blur(path, size, sigma[l])); var share = sigma.Select(_ => Rent(area)).ToArray(); foreach (var a in share) Array.Clear(a, 0, area); Parallel.For(0, size, r =>
        {
            for (int at = r * size; at < (r + 1) * size; at++) { if (time[at] == 0) continue; int l = 0; double had = 0, now = 3.5 * sigma[0] * crossed[0][at]; while (now < need && l < levels - 1) { l++; had = now; now = 3.5 * sigma[l] * crossed[l][at]; } if (l == 0 || now < need) { share[l][at] = time[at]; continue; } float part = (float)Math.Clamp((need - had) / Math.Max(1e-9, now - had), 0, 1); share[l][at] = part * time[at]; share[l - 1][at] = (1 - part) * time[at]; }
        });
        var blurred = new float[levels][]; Parallel.For(0, levels, l => blurred[l] = Blur(share[l], size, sigma[l])); var z = blurred[0]; var tops = new float[size]; Parallel.For(0, size, r => { float most = 0; for (int at = r * size; at < (r + 1) * size; at++) { for (int l = 1; l < levels; l++) z[at] += blurred[l][at]; if (z[at] > most) most = z[at]; } tops[r] = most; });
        // the scale goes down to a part of the path that was used one time at a high speed
        double speed = Math.Max(.5, Fast.Nth(fast.AsSpan(0, len - 1), (int)(.9 * (len - 2)))), high = tops.Max(); Back([time, path, fast, .. crossed, .. share, .. blurred[1..]]); if (!(high > 0)) { Back(z); return null; } double once = 1 / (speed * 2.5 * sigma[^1]), decades = Math.Clamp(Math.Log10(high / once) / .85, 1.5, 5), low = -10 * decades; var picture = new double[size, size]; double least = high * Math.Pow(10, low / 10); float bottom = (float)least, part1 = (float)(1 / high); Parallel.For(0, size, r => { int w = Vector<float>.Count, c = 0; ref double to = ref picture[r, 0]; var nan = new Vector<float>(float.NaN); for (; c <= size - w; c += w) { var v = new Vector<float>(z, r * size + c); Vec.Widen(Vec.ConditionalSelect(Vec.LessThan(v, new Vector<float>(bottom)), nan, Vec.Log(v * part1) * 4.3429448f), out var a, out var b); a.StoreUnsafe(ref to, (nuint)c); b.StoreUnsafe(ref to, (nuint)(c + w / 2)); } for (; c < size; c++) { double v = z[r * size + c]; Unsafe.Add(ref to, c) = v < least ? double.NaN : 10 * Math.Log10(v / high); } });
        Back(z); return new(picture, -half, half, -half, half, 0, low);
    }
    /// <summary>Adds the two lower numbers to one place. The four places around a point one by one, because the next point uses most of them again.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)] private static void Two(ref double place, Vector128<float> v) => place = (Vector128.CreateScalarUnsafe(place).AsSingle() + v).AsDouble().ToScalar();
    /// <summary>The values between the samples: a filter that lets the whole bandwidth of the record through. The ends, where it has no neighbors, are left out.</summary>
    private static float[] Between(double[] v, int up, float scale, float shift)
    {
        const int side = 8; if (v.Length < 4 * side) { var l = new float[(v.Length - 1) * up + 1]; for (int k = 0; k < l.Length; k++) { int a = k / up; double t = (double)(k % up) / up; l[k] = (float)(t == 0 ? v[a] : v[a] + t * (v[a + 1] - v[a])) * scale + shift; } return l; }
        var h = new double[up][]; for (int p = 0; p < up; p++) { h[p] = new double[2 * side]; double sum = 0; for (int j = 0; j < 2 * side; j++) { double t = j - side + 1 - (double)p / up, u = t / side; h[p][j] = Math.Abs(u) >= 1 ? 0 : (t == 0 ? 1 : Math.Sin(Math.PI * t) / (Math.PI * t)) * Math.Pow(Math.Cos(Math.PI * u / 2), 2); sum += h[p][j]; } for (int j = 0; j < 2 * side; j++) h[p][j] /= sum; }
        int first = side - 1, last = v.Length - side; var o = new float[(last - first) * up]; const int block = 512; Parallel.For(0, (last - first + block - 1) / block, part => { int w = Vector<double>.Count; for (int k = first + part * block; k < Math.Min(last, first + (part + 1) * block); k++) for (int p = 0; p < up; p++) { double s = 0; var f = h[p]; int from = k - side + 1; if (2 * side % w == 0) { var sum = Vector<double>.Zero; for (int j = 0; j < 2 * side; j += w) sum += new Vector<double>(f, j) * new Vector<double>(v, from + j); s = Vec.Sum(sum); } else for (int j = 0; j < 2 * side; j++) s += f[j] * v[from + j]; o[(k - first) * up + p] = (float)s * scale + shift; } }); return o;
    }
    private static float[] Blur(float[] v, int size, double sigma)
    {
        int k = (int)Math.Ceiling(3 * sigma), area = size * size; var g = Enumerable.Range(-k, 2 * k + 1).Select(j => (float)Math.Exp(-.5 * j * j / (sigma * sigma))).ToArray(); float all = g.Sum(); for (int j = 0; j < g.Length; j++) g[j] /= all; float[] a = Rent(area), b = Rent(area);
        // first along the rows, with zeros beside both ends; then along the columns
        Parallel.For(0, size, () => new float[size + 2 * k], (r, _, wide) => { v.AsSpan(r * size, size).CopyTo(wide.AsSpan(k)); Mix(wide, 1, g, a.AsSpan(r * size, size)); return wide; }, _ => { });
        Parallel.For(0, size, r => { int from = Math.Max(0, r - k), to = Math.Min(size - 1, r + k); Mix(a.AsSpan(from * size, (to - from + 1) * size), size, g.AsSpan(from - r + k, to - from + 1), b.AsSpan(r * size, size)); }); Back(a); return b;
    }
    private static void Add(ReadOnlySpan<float> from, Span<float> to) { int w = Vector<float>.Count, i = 0; for (; i <= to.Length - w; i += w) (new Vector<float>(from[i..]) + new Vector<float>(to[i..])).CopyTo(to[i..]); for (; i < to.Length; i++) to[i] += from[i]; }
    /// <summary>Every value becomes the sum of its neighbors with these weights; the neighbors are <paramref name="hop"/> values away from each other.</summary>
    private static void Mix(ReadOnlySpan<float> from, int hop, ReadOnlySpan<float> g, Span<float> to)
    {
        ref float a = ref MemoryMarshal.GetReference(from), b = ref MemoryMarshal.GetReference(to), x = ref MemoryMarshal.GetReference(g); int n = to.Length, i = 0, w = Vector<float>.Count, taps = g.Length; for (; i <= n - 4 * w; i += 4 * w)
        {
            Vector<float> p = default, q = default, r = default, s = default; for (int j = 0; j < taps; j++) { ref float at = ref Unsafe.Add(ref a, i + j * hop); var u = new Vector<float>(Unsafe.Add(ref x, j)); p += u * Vec.LoadUnsafe(ref at); q += u * Vec.LoadUnsafe(ref at, (nuint)w); r += u * Vec.LoadUnsafe(ref at, (nuint)(2 * w)); s += u * Vec.LoadUnsafe(ref at, (nuint)(3 * w)); }
            p.StoreUnsafe(ref b, (nuint)i); q.StoreUnsafe(ref b, (nuint)(i + w)); r.StoreUnsafe(ref b, (nuint)(i + 2 * w)); s.StoreUnsafe(ref b, (nuint)(i + 3 * w));
        }
        for (; i < n; i++) { float sum = 0; for (int j = 0; j < taps; j++) sum += g[j] * from[i + j * hop]; to[i] = sum; }
    }
}
