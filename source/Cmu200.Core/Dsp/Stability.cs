// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>One point of the measurement of an oscillator: time in seconds, difference to the wanted frequency in parts of it, and the time error in seconds that has grown since the start.</summary>
public readonly record struct ClockPoint(double Time, double Error, double Phase);

/// <summary>
/// The frequency of an oscillator against time. Every record gives the phase of the carrier and its frequency; the phase goes on between the records, because the receiver is not touched. So the frequency comes
/// from the phase over the whole time between two records, which is far more exact than the frequency of a single record.
/// </summary>
public sealed class ClockTrack(double nominal)
{
    public double Nominal => nominal; public List<ClockPoint> Points { get; } = []; private double _at = double.NaN, _cycles, _slope, _phase; /// <summary>How often the phase could not be followed; the curve goes on with the frequency of before.</summary>
    public int Jumps { get; private set; }
    /// <summary>A new record. <paramref name="tuned"/> is the frequency of the receiver, <paramref name="offset"/> what the record gives from there (Hz), <paramref name="phase"/> in turns at the middle of the record.</summary>
    public void Add(double time, double tuned, double offset, double phase, bool broken = false)
    {
        if (!double.IsNaN(_at) && time <= _at) return; double from = tuned - nominal; if (double.IsNaN(_at)) { (_at, _phase, _slope) = (time, phase, offset); Points.Add(new(time, (from + offset) / nominal, 0)); return; }
        double dt = time - _at, guess = _slope * dt, turns = phase - _phase; turns += Math.Round(guess - turns); double rate = turns / dt;
        // the frequency of the record itself tells whether whole turns were lost
        if (broken || Math.Abs(guess - turns) > .3 || Math.Abs(rate - offset) * dt > Math.Max(1, 6 * dt)) { if (!broken) Jumps++; turns = offset * dt; rate = offset; }
        _cycles += turns + from * dt; (_at, _phase, _slope) = (time, phase, rate); Points.Add(new(time, (from + rate) / nominal, _cycles / nominal));
    }
}

/// <summary>Phase and frequency of a carrier in one record, and the Allan deviation.</summary>
public static class Stability
{
    /// <summary>The frequency from the center (Hz) and the phase in turns at the middle of the record, by a straight line through the phase. <paramref name="start"/> is the frequency from which it starts.</summary>
    public static (double Offset, double Phase, double Noise) Carrier(IqRecord r, double start = double.NaN)
    {
        // first the frequency from sample to sample, then the rest of the phase from parts of the record
        double f = double.IsNaN(start) ? IqAnalysis.CarrierOffset(r) : start, w = -2 * Math.PI * f / r.SampleRate; int n = r.Length, parts = Math.Clamp(n / 16, 4, 64), len = n / parts; var ph = new double[parts]; double last = 0; for (int k = 0; k < parts; k++)
        {
            double a = 0, b = 0; for (int i = k * len; i < (k + 1) * len; i++) { var (s, c) = Math.SinCos(w * (i - (n - 1) / 2.0)); a += r.I[i] * c - r.Q[i] * s; b += r.I[i] * s + r.Q[i] * c; } double p = Math.Atan2(b, a) / (2 * Math.PI); if (k > 0) p += Math.Round(last - p); ph[k] = last = p;
        }
        var (A, B) = IqAnalysis.Line(ph); double mid = (parts - 1) / 2.0, center = ((parts * len - 1) / 2.0 - (n - 1) / 2.0) / len; double rms = Math.Sqrt(ph.Select((p, i) => Math.Pow(p - A - B * i, 2)).Average()); return (f + B * r.SampleRate / len, A + B * (mid - center), rms);
    }
    /// <summary>The time errors at equal distances, by straight lines between the points.</summary>
    public static (double[] X, double Tau) Even(IReadOnlyList<ClockPoint> l)
    {
        if (l.Count < 3) return ([], 0); double tau = (l[^1].Time - l[0].Time) / (l.Count - 1); int n = l.Count; var x = new double[n]; int k = 0; for (int i = 0; i < n; i++) { double t = l[0].Time + i * tau; while (k < n - 2 && l[k + 1].Time < t) k++; double u = (t - l[k].Time) / (l[k + 1].Time - l[k].Time); x[i] = l[k].Phase + u * (l[k + 1].Phase - l[k].Phase); } return (x, tau);
    }
    /// <summary>The overlapping Allan deviation of time errors at equal distances, for times in steps of 1, 2, 5. Each value comes from at least <paramref name="least"/> differences.</summary>
    public static (double[] Tau, double[] Dev) Allan(double[] x, double tau, int least = 4)
    {
        var t = new List<double>(); var d = new List<double>(); if (tau <= 0) return ([], []); double end = x.Length * tau / 3; for (int e = (int)Math.Floor(Math.Log10(tau)); e < 9; e++) foreach (int s in new[] { 1, 2, 5 })
            {
                double want = s * Math.Pow(10, e); if (want < tau * .9 || want > end) continue; int m = Math.Max(1, (int)Math.Round(want / tau)), n = x.Length - 2 * m; if (n < least || t.Count > 0 && Math.Abs(t[^1] - m * tau) < tau * .5) continue; double sum = 0; for (int i = 0; i < n; i++) { double q = x[i + 2 * m] - 2 * x[i + m] + x[i]; sum += q * q; } t.Add(m * tau); d.Add(Math.Sqrt(sum / (2.0 * n)) / (m * tau));
            } return ([.. t], [.. d]);
    }
    /// <summary>The frequency error over steps of about <paramref name="tau"/> seconds, from the phase: the curve becomes calmer with a longer step.</summary>
    public static (double[] T, double[] Error) Smooth(IReadOnlyList<ClockPoint> l, double tau) { var t = new List<double>(); var e = new List<double>(); int a = 0; for (int i = 1; i < l.Count; i++) { double d = l[i].Time - l[a].Time; if (d < tau) continue; t.Add((l[i].Time + l[a].Time) / 2); e.Add((l[i].Phase - l[a].Phase) / d); a = i; } return ([.. t], [.. e]); }
    /// <summary>The slow change of the frequency, in parts per day.</summary>
    public static double Drift(IReadOnlyList<ClockPoint> l) { if (l.Count < 8) return double.NaN; double mt = l.Average(p => p.Time), my = l.Average(p => p.Error), a = 0, b = 0; foreach (var p in l) { a += (p.Time - mt) * (p.Error - my); b += (p.Time - mt) * (p.Time - mt); } return b > 0 ? a / b * 86400 : double.NaN; }
}
