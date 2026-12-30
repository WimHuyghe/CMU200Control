// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Cmu200.Core.Dsp;

/// <summary>
/// Sums over a whole record that the analysis of a signal needs again and again. They give the same values as the plain loops; the sines and cosines come from a small table that is turned from block to block, and several values are
/// calculated at the same time.
/// </summary>
public static class Fast
{
    private const int Block = 256, First = 16; private static readonly int Wide = Vector<double>.Count;
    /// <summary>cos(w·k) and sin(w·k) for k = 0 to 255.</summary>
    private static void Table(Span<double> c, Span<double> s, double w)
    {
        for (int k = 0; k < First; k++) (s[k], c[k]) = Math.SinCos(w * k); for (int g = First; g < Block; g += First) { var (y, x) = Math.SinCos(w * g); for (int k = 0; k < First; k++) (c[g + k], s[g + k]) = (x * c[k] - y * s[k], x * s[k] + y * c[k]); }
    }
    /// <summary>The sum of v[i]·cos(w·i) and of v[i]·sin(w·i).</summary>
    public static (double C, double S) Tone(ReadOnlySpan<double> v, double w)
    {
        Span<double> c = stackalloc double[Block], s = stackalloc double[Block]; Table(c, s, w); double a = 0, b = 0; for (int i = 0; i < v.Length; i += Block)
        {
            var part = v.Slice(i, Math.Min(Block, v.Length - i)); var (x, y) = Dots(part, c, s); var (q, p) = Math.SinCos(w * i); a += x * p - y * q; b += x * q + y * p;
        }
        return (a, b);
    }
    private static (double, double) Dots(ReadOnlySpan<double> v, ReadOnlySpan<double> c, ReadOnlySpan<double> s)
    {
        ref double a = ref MemoryMarshal.GetReference(v), x = ref MemoryMarshal.GetReference(c), y = ref MemoryMarshal.GetReference(s); int n = v.Length, i = 0, w = Wide; Vector<double> c0 = default, c1 = default, s0 = default, s1 = default;
        for (; i <= n - 2 * w; i += 2 * w) { var p = Vector.LoadUnsafe(ref a, (nuint)i); var q = Vector.LoadUnsafe(ref a, (nuint)(i + w)); c0 += p * Vector.LoadUnsafe(ref x, (nuint)i); c1 += q * Vector.LoadUnsafe(ref x, (nuint)(i + w)); s0 += p * Vector.LoadUnsafe(ref y, (nuint)i); s1 += q * Vector.LoadUnsafe(ref y, (nuint)(i + w)); }
        double d = Vector.Sum(c0 + c1), e = Vector.Sum(s0 + s1); for (; i < n; i++) { d += v[i] * c[i]; e += v[i] * s[i]; } return (d, e);
    }
    /// <summary>Turns every value of a record by the angle start + w·k: moves its frequency.</summary>
    public static (double[] I, double[] Q) Turn(double[] i, double[] q, double w, double start = 0)
    {
        int n = i.Length, v = Wide; double[] a = new double[n], b = new double[n]; Span<double> c = stackalloc double[Block], s = stackalloc double[Block]; Table(c, s, w); for (int at = 0; at < n; at += Block)
        {
            var (sb, cb) = Math.SinCos(start + w * at); int most = Math.Min(Block, n - at), k = 0; var vs = new Vector<double>(sb); var vc = new Vector<double>(cb);
            for (; k <= most - v; k += v) { var x = new Vector<double>(c[k..]); var y = new Vector<double>(s[k..]); var co = vc * x - vs * y; var si = vs * x + vc * y; var re = new Vector<double>(i, at + k); var im = new Vector<double>(q, at + k); (re * co - im * si).CopyTo(a, at + k); (re * si + im * co).CopyTo(b, at + k); }
            for (; k < most; k++) { double co = cb * c[k] - sb * s[k], si = sb * c[k] + cb * s[k]; a[at + k] = i[at + k] * co - q[at + k] * si; b[at + k] = i[at + k] * si + q[at + k] * co; }
        }
        return (a, b);
    }
    /// <summary>How many values are lower than this one?</summary>
    public static int Below(ReadOnlySpan<double> v, double limit)
    {
        ref double a = ref MemoryMarshal.GetReference(v); int i = 0, n = v.Length, w = Wide; var lim = new Vector<double>(limit); var sum = Vector<long>.Zero; for (; i <= n - w; i += w) sum -= Vector.LessThan(Vector.LoadUnsafe(ref a, (nuint)i), lim); int c = (int)Vector.Sum(sum); for (; i < n; i++) if (v[i] < limit) c++; return c;
    }
    /// <summary>The value that has number <paramref name="k"/> when all are in order. Much faster than to sort them all; the values change their places.</summary>
    public static T Nth<T>(Span<T> v, int k) where T : struct, IComparisonOperators<T, T, bool>
    {
        int lo = 0, hi = v.Length - 1; while (hi - lo > 12)
        {
            // the middle one of three, so that values that are already in order are no problem
            int m = (lo + hi) >>> 1; if (v[m] < v[lo]) (v[m], v[lo]) = (v[lo], v[m]); if (v[hi] < v[lo]) (v[hi], v[lo]) = (v[lo], v[hi]); if (v[hi] < v[m]) (v[hi], v[m]) = (v[m], v[hi]); T p = v[m]; int i = lo, j = hi; while (i <= j) { while (v[i] < p) i++; while (p < v[j]) j--; if (i <= j) { (v[i], v[j]) = (v[j], v[i]); i++; j--; } }
            if (k <= j) hi = j; else if (k >= i) lo = i; else return v[k];
        }
        for (int i = lo + 1; i <= hi; i++) { T x = v[i]; int j = i - 1; while (j >= lo && x < v[j]) { v[j + 1] = v[j]; j--; } v[j + 1] = x; } return v[k];
    }
    /// <summary>The values with these two numbers when all are in order.</summary>
    public static (double, double) Two(ReadOnlySpan<double> v, int a, int b) { using Room r = new(v.Length, false); v.CopyTo(r.Span); return (Nth(r.Span, a), Nth(r.Span, b)); }
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, double[]> Hanns = new();
    /// <summary>The window 1 − cos(2π(i + ½)/n), kept for the next record of the same length.</summary>
    public static double[] Hann(int n) { if (Hanns.Count > 24) Hanns.Clear(); return Hanns.GetOrAdd(n, k => { var w = new double[k]; for (int i = 0; i < k; i++) w[i] = 1 - Math.Cos(2 * Math.PI * (i + .5) / k); return w; }); }
    /// <summary>A sorted copy.</summary>
    public static double[] Sorted(ReadOnlySpan<double> v) { var o = v.ToArray(); Array.Sort(o); return o; }

    /// <summary>Memory that is used again for the next calculation: large new arrays cost more time than the calculation in them.</summary>
    public readonly struct Room : IDisposable
    {
        private readonly double[] _a; private readonly int _n; public Room(int n, bool clear = true) { _a = ArrayPool<double>.Shared.Rent(n); _n = n; if (clear) Array.Clear(_a, 0, n); }
        public Span<double> Span => _a.AsSpan(0, _n); public void Dispose() => ArrayPool<double>.Shared.Return(_a);
    }
}
