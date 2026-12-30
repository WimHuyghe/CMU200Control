// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Cmu200.Core.Dsp;

/// <summary>A complex number, small and fast.</summary>
public readonly record struct Cx(double Re, double Im)
{
    public double Abs => Math.Sqrt(Re * Re + Im * Im); public double Arg => Math.Atan2(Im, Re); public Cx Conj => new(Re, -Im);
    public static implicit operator Cx(double d) => new(d, 0); public static Cx operator +(Cx a, Cx b) => new(a.Re + b.Re, a.Im + b.Im); public static Cx operator -(Cx a, Cx b) => new(a.Re - b.Re, a.Im - b.Im); public static Cx operator *(Cx a, Cx b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static Cx operator /(Cx a, Cx b) { double d = b.Re * b.Re + b.Im * b.Im; return new((a.Re * b.Re + a.Im * b.Im) / d, (a.Im * b.Re - a.Re * b.Im) / d); }
}

/// <summary>Fast Fourier transform for lengths that are a power of two.</summary>
public static class Fft
{
    public static int NextPower(int n) { int m = 1; while (m < n) m <<= 1; return m; }
    /// <summary>What is the same for every transform of one length: the places that change with each other, and for every step the sines and cosines one after the other.</summary>
    private sealed class Plan
    {
        public readonly int[] From, To; public readonly double[][] C, S;
        public Plan(int n)
        {
            var a = new List<int>(); var b = new List<int>(); for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { a.Add(i); b.Add(j); } } (From, To) = ([.. a], [.. b]);
            int steps = BitOperations.Log2((uint)n); (C, S) = (new double[steps + 1][], new double[steps + 1][]); for (int k = 3; k <= steps; k++) { int h = 1 << (k - 1); double[] c = new double[h], s = new double[h]; for (int i = 0; i < h; i++) { (s[i], c[i]) = Math.SinCos(Math.PI * i / h); s[i] = -s[i]; } (C[k], S[k]) = (c, s); }
        }
    }
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, Plan> Plans = new();
    /// <summary>In place; the inverse is divided by the length.</summary>
    public static void Run(Span<double> re, Span<double> im, bool inverse = false)
    {
        int n = re.Length; if (n < 2) return; if ((n & (n - 1)) != 0 || im.Length != n) throw new ArgumentException("The length must be a power of two"); var p = Plans.GetOrAdd(n, k => new Plan(k));
        // the inverse is the same transform with the two parts exchanged
        ref double x = ref MemoryMarshal.GetReference(inverse ? im : re), y = ref MemoryMarshal.GetReference(inverse ? re : im); var from = p.From; var to = p.To; for (int k = 0; k < from.Length; k++) { nint i = from[k], j = to[k]; (Unsafe.Add(ref x, i), Unsafe.Add(ref x, j)) = (Unsafe.Add(ref x, j), Unsafe.Add(ref x, i)); (Unsafe.Add(ref y, i), Unsafe.Add(ref y, j)) = (Unsafe.Add(ref y, j), Unsafe.Add(ref y, i)); }
        if (n == 2) { double a = x, b = Unsafe.Add(ref x, 1), c = y, d = Unsafe.Add(ref y, 1); (x, Unsafe.Add(ref x, 1), y, Unsafe.Add(ref y, 1)) = (a + b, a - b, c + d, c - d); }
        else for (nint i = 0; i < n; i += 4)
            {
                // the first two steps together: their factors are only 1 and −i
                ref double r = ref Unsafe.Add(ref x, i); ref double q = ref Unsafe.Add(ref y, i); double r0 = r, r1 = Unsafe.Add(ref r, 1), r2 = Unsafe.Add(ref r, 2), r3 = Unsafe.Add(ref r, 3), q0 = q, q1 = Unsafe.Add(ref q, 1), q2 = Unsafe.Add(ref q, 2), q3 = Unsafe.Add(ref q, 3); double a = r0 + r1, b = r0 - r1, c = r2 + r3, d = r2 - r3, e = q0 + q1, f = q0 - q1, g = q2 + q3, h = q2 - q3;
                r = a + c; Unsafe.Add(ref r, 2) = a - c; q = e + g; Unsafe.Add(ref q, 2) = e - g; Unsafe.Add(ref r, 1) = b + h; Unsafe.Add(ref r, 3) = b - h; Unsafe.Add(ref q, 1) = f - d; Unsafe.Add(ref q, 3) = f + d;
            }
        int w = Vector<double>.Count; for (int k = 3, len = 8; len <= n; k++, len <<= 1)
        {
            int h = len / 2; ref double c = ref MemoryMarshal.GetArrayDataReference(p.C[k]), s = ref MemoryMarshal.GetArrayDataReference(p.S[k]); for (nint i = 0; i < n; i += len)
            {
                ref double xa = ref Unsafe.Add(ref x, i), xb = ref Unsafe.Add(ref x, i + h), ya = ref Unsafe.Add(ref y, i), yb = ref Unsafe.Add(ref y, i + h); if (h % w == 0) for (nuint j = 0; j < (nuint)h; j += (nuint)w)
                    {
                        var wr = Vector.LoadUnsafe(ref c, j); var wi = Vector.LoadUnsafe(ref s, j); var br = Vector.LoadUnsafe(ref xb, j); var bi = Vector.LoadUnsafe(ref yb, j); var ar = Vector.LoadUnsafe(ref xa, j); var ai = Vector.LoadUnsafe(ref ya, j); var tr = br * wr - bi * wi; var ti = br * wi + bi * wr;
                        (ar - tr).StoreUnsafe(ref xb, j); (ai - ti).StoreUnsafe(ref yb, j); (ar + tr).StoreUnsafe(ref xa, j); (ai + ti).StoreUnsafe(ref ya, j);
                    }
                else for (nint j = 0; j < h; j++) { double wr = Unsafe.Add(ref c, j), wi = Unsafe.Add(ref s, j), br = Unsafe.Add(ref xb, j), bi = Unsafe.Add(ref yb, j), ar = Unsafe.Add(ref xa, j), ai = Unsafe.Add(ref ya, j), tr = br * wr - bi * wi, ti = br * wi + bi * wr; Unsafe.Add(ref xb, j) = ar - tr; Unsafe.Add(ref yb, j) = ai - ti; Unsafe.Add(ref xa, j) = ar + tr; Unsafe.Add(ref ya, j) = ai + ti; }
            }
        }
        if (!inverse) return; double g1 = 1.0 / n; var gv = new Vector<double>(g1); if (n % w == 0) for (nuint j = 0; j < (nuint)n; j += (nuint)w) { (Vector.LoadUnsafe(ref x, j) * gv).StoreUnsafe(ref x, j); (Vector.LoadUnsafe(ref y, j) * gv).StoreUnsafe(ref y, j); } else for (int j = 0; j < n; j++) { re[j] *= g1; im[j] *= g1; }
    }
}
public enum WindowKind { Hann, BlackmanHarris, FlatTop, Kaiser, Rectangular }
/// <summary>Window functions with their noise bandwidth in bins.</summary>
public static class Windows
{
    public static readonly (WindowKind Kind, string Name, string Tip)[] All = [(WindowKind.Hann, "Hann", "for most signals"), (WindowKind.BlackmanHarris, "Blackman-Harris", "weak signals beside strong ones"), (WindowKind.FlatTop, "Flat top", "exact level of a line"), (WindowKind.Kaiser, "Kaiser", "like the filter of a spectrum analyzer"), (WindowKind.Rectangular, "None", "signals that are shorter than the record")];
    private static readonly Dictionary<(WindowKind, int), (double[] W, double Enbw, double Gain)> Cache = []; private static readonly Lock Gate = new();
    public static (double[] W, double Enbw, double Gain) Get(WindowKind k, int n)
    {
        lock (Gate)
        {
            if (Cache.TryGetValue((k, n), out var r)) return r; var w = new double[n]; double[] a = k switch { WindowKind.Hann => [.5, .5], WindowKind.BlackmanHarris => [.35875, .48829, .14128, .01168], WindowKind.FlatTop => [.21557895, .41663158, .277263158, .083578947, .006947368], _ => [1] }; double i0 = Bessel0(3 * Math.PI);
            for (int i = 0; i < n; i++) if (k == WindowKind.Kaiser) { double x = 2.0 * i / n - 1; w[i] = Bessel0(3 * Math.PI * Math.Sqrt(Math.Max(0, 1 - x * x))) / i0; } else { double v = 0; for (int j = 0; j < a.Length; j++) v += (j % 2 == 0 ? 1 : -1) * a[j] * Math.Cos(2 * Math.PI * j * i / n); w[i] = v; }
            double s = w.Sum(), q = w.Sum(v => v * v); return Cache[(k, n)] = (w, n * q / (s * s), s / n);
        }
    }
    private static double Bessel0(double x) { double s = 1, t = 1; for (int k = 1; k < 60; k++) { t *= x * x / 4 / (k * k); s += t; if (t < 1e-14 * s) break; } return s; }
}
