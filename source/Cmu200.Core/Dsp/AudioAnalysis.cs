// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Measure;

namespace Cmu200.Core.Dsp;

/// <summary>A number that follows from an audio sweep.</summary>
public sealed record AudioFact(string Name, double Value, string Unit, string Remark);

/// <summary>Results of a sweep with the audio generator and analyzer.</summary>
public static class AudioAnalysis
{
    public static double Db(double ratio) => ratio > 0 ? 20 * Math.Log10(ratio) : double.NaN;
    /// <summary>Where a curve goes through a level, seen from point <paramref name="from"/> in the direction <paramref name="step"/> (+1 or −1), interpolated between the points; NaN = nowhere.</summary>
    public static double Cross(double[] x, double[] y, double level, int from, int step, bool log)
    {
        for (int i = from; i + step >= 0 && i + step < y.Length; i += step)
        {
            double a = y[i], b = y[i + step]; if (double.IsNaN(a) || double.IsNaN(b) || a == b || (a - level) * (b - level) > 0) continue; double t = (level - a) / (b - a); return log && x[i] > 0 && x[i + step] > 0 ? x[i] * Math.Pow(x[i + step] / x[i], t) : x[i] + t * (x[i + step] - x[i]);
        }
        return double.NaN;
    }
    /// <summary>The level of every point in volts: behind the narrow filter or in the whole band.</summary>
    public static double[] Level(AudioSweepData d, int n) => [.. d.V[n].Select(v => v == null ? double.NaN : d.With.Sweep.Narrow ? v.RmsBand : v.Rms)];
    public static double[] Gain(AudioSweepData d, int n) => [.. Level(d, n).Select((v, i) => Db(v / d.Out[n][i]))];
    public static double[] Of(AudioSweepData d, int n, Func<AudioValues, double> what) => [.. d.V[n].Select(v => v == null ? double.NaN : what(v))];
    /// <summary>Does the tone arrive? None only when it does so in almost no point: a filter also has points without a signal.</summary>
    public static ToneState State(AudioSweepData d, int n) { var l = d.V[n].Select((v, i) => (V: v, Out: i < d.Out[n].Length ? d.Out[n][i] : double.NaN)).Where(q => q.V != null && !double.IsNaN(q.Out)).Select(q => AudioSignal.Judge(q.V!, q.Out)).ToArray(); return l.Length == 0 ? ToneState.Good : l.Count(s => s == ToneState.None) >= .9 * l.Length ? ToneState.None : l.Count(s => s == ToneState.Poor) > .5 * l.Length ? ToneState.Poor : ToneState.Good; }
    public static List<AudioFact> Sweep(AudioSweepData d, int n)
    {
        var l = new List<AudioFact>(); if (d.V[n].Count(v => v != null) < 2 || State(d, n) == ToneState.None) return l; var w = d.With.Sweep; double[] x = d.X, thd = Of(d, n, v => v.ThdN), sinad = Of(d, n, v => v.Sinad); int Best(double[] y, bool max) { int k = -1; for (int i = 0; i < y.Length; i++) if (!double.IsNaN(y[i]) && (k < 0 || (max ? y[i] > y[k] : y[i] < y[k]))) k = i; return k; }
        if (w.Kind == AudioSweepKind.RfLevel)
        {
            int last = Array.FindLastIndex(sinad, v => !double.IsNaN(v)); foreach (double s in new[] { 12.0, 20 }) l.Add(new($"{s:0} dB SINAD at", Cross(x, sinad, s, last, -1, false), "dBm", s == 12 ? "the usual sensitivity of an FM receiver" : "")); int top = Best(sinad, true); if (top >= 0) l.Add(new("Highest SINAD", sinad[top], "dB", $"at {x[top]:0.0} dBm")); double[] v = Level(d, n); int strong = Best(v, true); if (strong >= 0) l.Add(new("Highest level", v[strong], "V", $"at {x[strong]:0.0} dBm")); return l;
        }
        double[] g = Gain(d, n); int hi = Best(g, true), lo = Best(g, false), least = Best(thd, false), most = Best(thd, true); if (hi < 0) return l; bool freq = w.Kind == AudioSweepKind.Frequency; string At(int i) => freq ? $"at {x[i]:0} Hz" : $"with {x[i]:0.####} V";
        if (freq)
        {
            // the middle of the band is the usual reference, not the highest point of a peak
            int mid = Enumerable.Range(0, x.Length).Where(i => !double.IsNaN(g[i])).OrderBy(i => Math.Abs(Math.Log(x[i] / 1000))).First(); l.Add(new($"Gain at {(Math.Abs(x[mid] - 1000) < 100 ? "1 kHz" : $"{x[mid]:0} Hz")}", g[mid], "dB", "the reference for the limits of the band")); l.Add(new("−3 dB below", Cross(x, g, g[mid] - 3, mid, -1, true), "Hz", "lower limit of the band")); l.Add(new("−3 dB above", Cross(x, g, g[mid] - 3, mid, 1, true), "Hz", "upper limit of the band")); l.Add(new("Highest gain", g[hi], "dB", At(hi))); l.Add(new("Lowest gain", g[lo], "dB", At(lo)));
        }
        else
        {
            int first = Array.FindIndex(g, v => !double.IsNaN(v)); double small = g[first]; l.Add(new("Gain", small, "dB", At(first))); int peak = first; for (int i = first; i < g.Length; i++) if (g[i] > g[peak]) peak = i; l.Add(new("1 dB compression at", Cross(x, g, g[peak] - 1, peak, 1, w.Log), "V", "level of the output where the gain is 1 dB lower")); if (least >= 0) l.Add(new("1 % distortion at", Cross(x, thd, 1, least, 1, w.Log), "V", "level of the output where THD+N becomes more than 1 %")); double[] v = Level(d, n); int m = Best(v, true); l.Add(new("Highest level", v[m], "V", At(m)));
        }
        if (least >= 0) { l.Add(new("Lowest distortion", thd[least], "%", $"THD+N {At(least)}")); l.Add(new("Highest distortion", thd[most], "%", $"THD+N {At(most)}")); } return l;
    }
    /// <summary>How a tone is with respect to its limits: 0 = inside, 1 = too high, −1 = too low, null = no limit or no result.</summary>
    public static int? Judge(AudioTone t, double db) => !t.On || double.IsNaN(db) || double.IsNaN(t.Lower) && double.IsNaN(t.Upper) ? null : db > t.Upper ? 1 : db < t.Lower ? -1 : 0;
}
