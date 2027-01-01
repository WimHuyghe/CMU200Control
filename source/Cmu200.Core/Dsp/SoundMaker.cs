// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>Makes sound for the loudspeaker of the PC from the AM or FM of a record.</summary>
public static class SoundMaker
{
    public const int Rate = 48000;
    /// <summary>The demodulated signal of a record, filtered to <paramref name="audio"/> Hz and with <see cref="Rate"/> samples per second. The amplitude is that of the modulation: hertz, percent or radians.</summary>
    public static double[] Audio(IqRecord r, IqAnalysis.Kind kind, double audio)
    {
        double[] y; if (kind == IqAnalysis.Kind.Fm) y = FmAnalysis.Frequency(r); else if (kind == IqAnalysis.Kind.Pm) { y = FmAnalysis.Frequency(r); double off = y.Average(), p = 0; for (int i = 0; i < y.Length; i++) y[i] = p += (y[i] - off) * 2 * Math.PI / r.SampleRate; } else { y = new double[r.Length]; double mean = 0; for (int i = 0; i < y.Length; i++) mean += y[i] = Math.Sqrt(r.I[i] * r.I[i] + r.Q[i] * r.Q[i]); mean /= Math.Max(1, y.Length); if (mean > 0) for (int i = 0; i < y.Length; i++) y[i] = 100 * (y[i] / mean - 1); }
        double top = Math.Min(Math.Min(audio, 20000), r.SampleRate / 2.2); return Resample(FmAnalysis.Filter(y, r.SampleRate, f => 1 / Math.Sqrt((1 + Math.Pow(40 / f, 4)) * (1 + Math.Pow(f / top, 16)))), r.SampleRate);
    }
    /// <summary>Another number of samples per second. The signal must already be filtered below half of the new rate.</summary>
    public static double[] Resample(double[] y, double fs)
    {
        int n = (int)(y.Length * Rate / fs); var z = new double[Math.Max(0, n)]; for (int i = 0; i < n; i++) { double t = i * fs / Rate; int k = (int)t; double u = t - k; double P(int j) => y[Math.Clamp(j, 0, y.Length - 1)]; double a = P(k - 1), b = P(k), c = P(k + 1), d = P(k + 2); z[i] = b + .5 * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))); } return z;
    }
    /// <summary>A part that can be repeated without a click: it ends where the signal looks most like its begin, and there one goes over into the other.</summary>
    public static double[] Loop(double[] y)
    {
        int n = y.Length, over = Math.Min(Rate / 100, n / 8); if (n < 64 || over < 8) return y; int best = n - over; double top = double.MinValue; double first = 0; for (int i = 0; i < over; i++) first += y[i] * y[i];
        for (int at = n - over; at >= n / 2; at--) { double c = 0, e = 0; for (int i = 0; i < over; i++) { c += y[i] * y[at + i]; e += y[at + i] * y[at + i]; } double q = c / Math.Sqrt(first * e + 1e-30) + .02 * at / n; if (q > top) (top, best) = (q, at); }
        var z = y[..best]; for (int i = 0; i < over; i++) { double u = (double)i / over; z[i] = y[i] * u + y[best + i] * (1 - u); } return z;
    }
    /// <summary>Sounds one after the other, each a little over the next, so there is no click between them.</summary>
    public static double[] Join(IReadOnlyList<double[]> l)
    {
        int over = Rate / 200; var z = new List<double>(); foreach (var y in l) { int o = Math.Min(over, Math.Min(z.Count, y.Length)); for (int i = 0; i < o; i++) { double u = (i + 1.0) / (o + 1); int k = z.Count - o + i; z[k] = z[k] * (1 - u) + y[i] * u; } z.AddRange(y.Skip(o)); } return [.. z];
    }
    /// <summary>16 bit samples. The loudest part becomes 80 % of the full scale; <paramref name="least"/> keeps the noise of a signal without modulation from becoming loud.</summary>
    public static short[] Samples(double[] y, double least) { double top = Math.Max(least, y.Length == 0 ? 0 : y.Max(Math.Abs)); double g = top > 0 ? .8 * short.MaxValue / top : 0; return [.. y.Select(v => (short)Math.Clamp(Math.Round(v * g), short.MinValue, short.MaxValue))]; }
    /// <summary>A WAV file with one channel.</summary>
    public static byte[] Wav(short[] s)
    {
        using var m = new MemoryStream(); using var w = new BinaryWriter(m); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + 2 * s.Length); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(2 * Rate); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(2 * s.Length); foreach (short v in s) w.Write(v); w.Flush(); return m.ToArray();
    }
}
