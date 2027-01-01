// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>The carrier of an oscillator in a record of the I/Q recorder, and the noise beside it, divided into phase noise and amplitude noise.</summary>
public static class CarrierNoise
{
    /// <summary>The strongest line of a record: its distance from the center in Hz, its level in dBm, and how far it is above the middle of all points of the spectrum in dB.
    /// Other signals in the record do not move the result; with the average frequency of the record (<see cref="IqAnalysis.CarrierOffset"/>) they do.</summary>
    public static (double Offset, double Dbm, double Clear) Strongest(IqRecord r)
    {
        var a = IqAnalysis.Spectrum(r, 4096, WindowKind.BlackmanHarris, false); int k = SpectrumAnalysis.MaxIndex(a.Dbm); if (k < 0) return (double.NaN, -200, 0); var (x, y) = SpectrumAnalysis.Vertex(a.F, a.Dbm, k); return (x - r.Center, y, y - a.Dbm.Order().ElementAt(a.Dbm.Length / 2));
    }
    /// <summary>Is there a carrier in the whole record? When its amplitude falls to nearly nothing somewhere, the phase cannot be followed: the signal is modulated, its frequency left the bandwidth, or it is too weak.</summary>
    public static bool Steady(IqRecord r)
    {
        int n = r.Length; double sum = 0; for (int i = 0; i < n; i++) sum += r.I[i] * r.I[i] + r.Q[i] * r.Q[i]; double least = .06 * sum / n; for (int i = 0; i < n; i++) if (r.I[i] * r.I[i] + r.Q[i] * r.Q[i] < least) return false; return n > 0;
    }
    // Noise of the receiver of a CMU 200 beside a carrier in dBc/Hz: measured on 2026-12-31 with a much cleaner source at 10 MHz, at levels from -40 to +20 dBm.
    // It comes from the oscillators of the receiver and does not depend on the frequency of the signal: at 355, 433.5, 900, 1000 and 2100 MHz it is the same within 1.5 dB from 40 kHz on (found from the two generators:
    // each of them alone, and one against the other in the same record). Closer to the carrier that method shows too little, because generators and receiver have a part of their noise in common.
    private static readonly double[] At = [20, 30, 60, 100, 200, 400, 1e3, 3e3, 8e3, 15e3, 3e4, 5e4, 1e5, 2e5, 3e5, 4e5, 6.5e5, 1e6], Typical = [-87, -88, -90.5, -93, -93.6, -93.7, -96, -102.8, -106.7, -106, -105, -104, -107.1, -115.3, -124.3, -128, -134, -136], Places = [.. At.Select(Math.Log10)];
    /// <summary>The phase noise that the receiver of a CMU 200 adds at a distance from the carrier, in dBc/Hz, as measured on one unit; another unit can be some dB better or worse.</summary>
    public static double Receiver(double offset) => SpectrumAnalysis.Interpolate(Places, Typical, Math.Clamp(Math.Log10(Math.Max(1, offset)), Places[0], Places[^1]));
    /// <summary>The sum of noise powers in dB.</summary>
    public static double Sum(params double[] db) => 10 * Math.Log10(db.Sum(v => Math.Pow(10, v / 10)));
    /// <summary>Power densities of the phase (rad²/Hz) and of the relative amplitude (1/Hz) of one record, both for positive distances from the carrier. The carrier is taken out: its phase by a straight line, its amplitude by the average.</summary>
    public static (double[] F, double[] Phase, double[] Amplitude) Density(IqRecord r)
    {
        // the phase is the real part and the amplitude the imaginary part of one transform; the symmetry of its result divides them again
        int n = Fft.NextPower(r.Length); if (n > r.Length) n /= 2; var q = r.Length == n ? r : r with { I = r.I[..n], Q = r.Q[..n] }; var p = IqAnalysis.Phase(q); var (a, b) = IqAnalysis.Line(p); double mean = 0; var im = new double[n]; for (int i = 0; i < n; i++) mean += im[i] = Math.Sqrt(q.I[i] * q.I[i] + q.Q[i] * q.Q[i]); mean = Math.Max(1e-30, mean / n);
        var (w, _, _) = Windows.Get(WindowKind.Hann, n); double u = w.Sum(v => v * v), k = 2 / (r.SampleRate * u); var re = new double[n]; for (int i = 0; i < n; i++) { re[i] = (p[i] - a - b * i) * w[i]; im[i] = (im[i] / mean - 1) * w[i]; } Fft.Run(re, im);
        int m = n / 2; double[] f = new double[m], ph = new double[m], am = new double[m]; for (int i = 0; i < m; i++) { int j = (n - i) % n; double pr = (re[i] + re[j]) / 2, pi = (im[i] - im[j]) / 2, ar = (im[i] + im[j]) / 2, ai = (re[j] - re[i]) / 2; f[i] = i * r.SampleRate / n; ph[i] = k * (pr * pr + pi * pi); am[i] = k * (ar * ar + ai * ai); } return (f, ph, am);
    }
}
