// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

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
    private static readonly Dictionary<int, (double[] C, double[] S)> Tables = []; private static readonly Lock Gate = new();
    private static (double[] C, double[] S) Table(int n) { lock (Gate) { if (Tables.TryGetValue(n, out var t)) return t; var c = new double[n / 2]; var s = new double[n / 2]; for (int i = 0; i < n / 2; i++) (s[i], c[i]) = Math.SinCos(2 * Math.PI * i / n); return Tables[n] = (c, s); } }
    /// <summary>In place; the inverse is divided by the length.</summary>
    public static void Run(double[] re, double[] im, bool inverse = false)
    {
        int n = re.Length; if (n < 2) return; if ((n & (n - 1)) != 0) throw new ArgumentException("The length must be a power of two"); for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); } }
        var (c, s) = Table(n); for (int len = 2; len <= n; len <<= 1) { int h = len / 2, st = n / len; for (int i = 0; i < n; i += len) for (int k = 0; k < h; k++) { double wr = c[k * st], wi = inverse ? s[k * st] : -s[k * st]; int a = i + k, b = a + h; double xr = re[b] * wr - im[b] * wi, xi = re[b] * wi + im[b] * wr; re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi; } }
        if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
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
