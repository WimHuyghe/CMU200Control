// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>Gain and phase of an amplifier against its input level, from one record. The phase is 0 at low level.</summary>
/// <param name="In">Input level in dBm, upwards.</param><param name="Loop">The difference between the rising and the falling side of the modulation, rms: heat and slow supplies make it larger (dB and degrees).</param>
public sealed record AmPmResult(double Frequency, double[] In, double[] Gain, double[] Phase, (double Db, double Degrees) Loop)
{
    public double[] Out => [.. In.Select((v, i) => v + Gain[i])]; public double Highest => In.Length == 0 ? double.NaN : In[^1];
    /// <summary>The phase at an input level.</summary>
    public double PhaseAt(double dbm) => SpectrumAnalysis.Interpolate(In, Phase, dbm);
    /// <summary>The largest change of the phase in the whole range, with its sign.</summary>
    public double LargestPhase => Phase.Length == 0 ? double.NaN : Phase.MaxBy(Math.Abs);
    /// <summary>How fast the phase changes with the level near an input level, in degrees per dB.</summary>
    public double SlopeAt(double dbm) { double a = Math.Max(In[0], dbm - 1), b = Math.Min(In[^1], dbm + 1); return b - a < .5 ? double.NaN : (PhaseAt(b) - PhaseAt(a)) / (b - a); }
}

/// <summary>
/// AM/AM and AM/PM: the generator gives a carrier with 100 % amplitude modulation, so its level goes through the whole range in every period. The same signal without the amplifier is the reference: what the cables, the generator and
/// the receiver do is in both records.
/// </summary>
public static class AmPm
{
    /// <summary>The envelope goes this much above the carrier with 100 % AM.</summary>
    public static readonly double Above = 20 * Math.Log10(2);
    private const int Bins = 512;

    /// <param name="fm">Modulation frequency in Hz.</param><param name="carrier">Level of the carrier at the generator, in dBm.</param><param name="down">How far below the peak the curve goes, in dB.</param>
    public static AmPmResult Of(IqRecord without, IqRecord with, double fm, double carrier, double down = 35, double step = .5)
    {
        var a = Fold(without, fm); var b = Fold(with, fm); double[] ra = [.. a.Select(q => Math.Sqrt(q.I * q.I + q.Q * q.Q))], rb = [.. b.Select(q => Math.Sqrt(q.I * q.I + q.Q * q.Q))]; double mean = ra.Average(); if (!(mean > 0) || !(rb.Max() > 0)) throw new CmuException("There is no signal in the record.");
        // the amplifier delays the envelope a little: the two sides of the modulation then make a loop. The best shift is the one with the smallest loop
        double best = 0, least = double.MaxValue; for (double wide = 6, at = 0; wide > .02; wide /= 4) { double from = at; for (int i = -8; i <= 8; i++) { double t = from + wide * i / 8, e = Curve(a, b, ra, mean, t, carrier, down, step).Error; if (e < least) (least, best) = (e, t); } at = best; }
        var c = Curve(a, b, ra, mean, best, carrier, down, step); if (c.In.Length < 5) throw new CmuException("The signal is too weak for this measurement."); return new(with.Center, c.In, c.Gain, c.Phase, c.Loop);
    }
    /// <summary>All periods of the modulation on top of each other: the average of I and Q at every phase of the modulation. The phase of the carrier is taken out of every period, so slow changes of it do no harm. The envelope is lowest in the first bin.</summary>
    public static (double I, double Q)[] Fold(IqRecord r, double fm)
    {
        double per = r.SampleRate / fm; int n = r.Length, periods = (int)(n / per); if (periods < 2 || per < 32) throw new CmuException("The record is too short for the modulation frequency."); r = Calm(r, fm); double c = 0, s = 0; int whole = (int)(periods * per); for (int i = 0; i < whole; i++) { double e = Math.Sqrt(r.I[i] * r.I[i] + r.Q[i] * r.Q[i]), w = 2 * Math.PI * i / per; c += e * Math.Cos(w); s += e * Math.Sin(w); }
        double peak = Math.Atan2(s, c) / (2 * Math.PI) * per, zero = peak + per / 2; while (zero >= per) zero -= per; while (zero < 0) zero += per; var sum = new (double I, double Q)[Bins]; int used = 0; for (int p = 0; ; p++)
        {
            double from = zero + p * per; if (from + per + 2 > n) break; double ci = 0, cq = 0; for (int i = (int)Math.Ceiling(from); i < from + per; i++) { double m = Math.Sqrt(r.I[i] * r.I[i] + r.Q[i] * r.Q[i]); ci += m * r.I[i]; cq += m * r.Q[i]; } double h = Math.Sqrt(ci * ci + cq * cq); if (!(h > 0)) continue; (ci, cq) = (ci / h, -cq / h);
            for (int k = 0; k < Bins; k++) { double t = from + per * k / Bins; int i = (int)t; double q = t - i, x = r.I[i] + q * (r.I[i + 1] - r.I[i]), y = r.Q[i] + q * (r.Q[i + 1] - r.Q[i]); sum[k].I += x * ci - y * cq; sum[k].Q += x * cq + y * ci; } used++;
        }
        if (used == 0) throw new CmuException("The record is too short for the modulation frequency."); for (int k = 0; k < Bins; k++) sum[k] = (sum[k].I / used, sum[k].Q / used); return sum;
    }
    /// <summary>Without the noise that is faster than the points of the curve.</summary>
    private static IqRecord Calm(IqRecord r, double fm) { double limit = fm * 100; return limit >= .4 * r.SampleRate ? r : r with { I = IqAnalysis.LowPass(r.I, r.SampleRate, limit), Q = IqAnalysis.LowPass(r.Q, r.SampleRate, limit) }; }
    private static (double[] In, double[] Gain, double[] Phase, (double, double) Loop, double Error) Curve((double I, double Q)[] a, (double I, double Q)[] b, double[] ra, double mean, double shift, double carrier, double down, double step)
    {
        double top = 20 * Math.Log10(ra.Max() / mean); int n = (int)(down / step); var sums = new (double W, double I, double Q)[2, n + 1]; for (int k = 0; k < Bins; k++)
        {
            double t = k + shift; int j = (int)Math.Floor(t); double q = t - j, bi = At(b, j).I + q * (At(b, j + 1).I - At(b, j).I), bq = At(b, j).Q + q * (At(b, j + 1).Q - At(b, j).Q), below = top - 20 * Math.Log10(Math.Max(ra[k], 1e-12) / mean); int i = (int)Math.Round(below / step); if (i > n) continue;
            // output against input as a complex number; strong points count more, because the noise matters less there
            double w = ra[k] * ra[k]; int side = k < Bins / 2 ? 0 : 1; sums[side, i].W += w; sums[side, i].I += bi * a[k].I + bq * a[k].Q; sums[side, i].Q += bq * a[k].I - bi * a[k].Q;
        }
        var x = new List<double>(); var g = new List<double>(); var p = new List<double>(); double dg = 0, dp = 0, weight = 0; for (int i = n; i >= 0; i--)
        {
            var (u, v) = (sums[0, i], sums[1, i]); if (u.W + v.W <= 0) continue; double re = (u.I + v.I) / (u.W + v.W), im = (u.Q + v.Q) / (u.W + v.W); x.Add(carrier + top - i * step); g.Add(20 * Math.Log10(Math.Max(1e-12, Math.Sqrt(re * re + im * im)))); p.Add(Math.Atan2(im, re) * 180 / Math.PI);
            if (u.W > 0 && v.W > 0) { double z = Math.Pow(10, -i * step / 20), e = 20 * Math.Log10(Math.Sqrt((u.I * u.I + u.Q * u.Q) / (v.I * v.I + v.Q * v.Q)) * v.W / u.W), f = Turn((Math.Atan2(u.Q, u.I) - Math.Atan2(v.Q, v.I)) * 180 / Math.PI); dg += z * e * e; dp += z * f * f; weight += z; }
        }
        for (int i = 1; i < p.Count; i++) p[i] = p[i - 1] + Turn(p[i] - p[i - 1]);
        // the phase at low level is zero: the average of the lowest third, where the strongest of these points count most
        int low = Math.Max(1, p.Count / 3); double zero = 0, all = 0; for (int i = 0; i < low; i++) { double w = Math.Pow(10, x[i] / 10); zero += w * p[i]; all += w; } zero /= all; for (int i = 0; i < p.Count; i++) p[i] -= zero;
        if (weight > 0) (dg, dp) = (Math.Sqrt(dg / weight), Math.Sqrt(dp / weight)); return ([.. x], [.. g], [.. p], (dg, dp), dg * dg + dp * dp / 40);
        static (double I, double Q) At((double I, double Q)[] l, int i) => l[((i % Bins) + Bins) % Bins];
    }
    private static double Turn(double d) { while (d > 180) d -= 360; while (d < -180) d += 360; return d; }
}
