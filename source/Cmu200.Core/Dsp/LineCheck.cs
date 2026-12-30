// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Dsp;

public enum LineVerdict { Real, Receiver, Unsure, Moves }
/// <summary>One line of a spectrum, after the check. <paramref name="Change"/>: how much its level changed with more attenuation, in dB.</summary>
public sealed record JudgedLine(double F, double Level, double Change, LineVerdict Verdict, string Text, double Width);

/// <summary>
/// Which lines of a spectrum come from outside, and which ones the receiver makes itself? With more attenuation at the input a real signal keeps its level, because the unit takes the attenuation into account. Harmonics and
/// intermodulation of the receiver get weaker (10 dB of attenuation takes 10 or 20 dB from them), and lines that arise behind the attenuator get higher. An image frequency keeps its level like a real signal: this check does not find it.
/// </summary>
/// <param name="Rise">How much the noise got higher with the attenuation, in dB.</param>
public sealed record LineCheck(DateTime Time, double Start, double Stop, double Rbw, double Level, double LevelMore, double Rise, IReadOnlyList<JudgedLine> Lines)
{
    public int Count(LineVerdict v) => Lines.Count(l => l.Verdict == v);
    /// <summary>The line at this frequency; null = there was none at the check.</summary>
    public JudgedLine? At(double f, double near) => Lines.Where(l => Math.Abs(l.F - f) <= Math.Max(near, l.Width / 2)).MinBy(l => Math.Abs(l.F - f));

    /// <param name="first">The spectrum with the usual setting.</param><param name="more">With more attenuation.</param><param name="again">The usual setting once more: a signal that changes by itself is not judged.</param>
    /// <param name="step">The attenuation that was added, in dB (about).</param>
    public static LineCheck Of(double[] x, double[] first, double[] more, double[] again, double rbw, double excursion, double threshold, int most, double level, double levelMore, double step = 10)
    {
        var l = new List<JudgedLine>(); foreach (var p in SpectrumAnalysis.Peaks(x, first, excursion, threshold, most, rbw: rbw))
        {
            // the highest point near the line in every spectrum: the points of a sweep do not fall on the same place of a narrow line each time
            int k = p.Index, near = Math.Max(1, (int)Math.Ceiling(rbw / Math.Max(1e-9, x[1] - x[0]) / 2)); double Top(double[] y) { double v = double.NegativeInfinity; for (int i = Math.Max(0, k - near); i <= Math.Min(y.Length - 1, k + near); i++) if (y[i] > v) v = y[i]; return v; }
            double a = Top(first), b = Top(more), c = Top(again), na = Beside(first, k, near), nb = Beside(more, k, near), own = SpectrumAnalysis.Lin(a) - SpectrumAnalysis.Lin(na); var (verdict, text) = Judge(a, b, c, na, nb, own, step); l.Add(new(p.X, a, b - a, verdict, text, p.Width));
        }
        return new(DateTime.Now, x[0], x[^1], rbw, level, levelMore, Rough(more) - Rough(first), [.. l.OrderByDescending(q => q.Level)]);
    }
    private static (LineVerdict, string) Judge(double a, double b, double c, double na, double nb, double own, double step)
    {
        string S(double v) => (v >= 0 ? "+" : "−") + Math.Abs(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " dB";
        // what the second spectrum must show: the line as it is and the higher noise, or a line that lost as many dB as were added
        double real = SpectrumAnalysis.Log(Math.Max(own, 0) + SpectrumAnalysis.Lin(nb)), made = SpectrumAnalysis.Log(Math.Max(own, 0) * Math.Pow(10, -step / 10) + SpectrumAnalysis.Lin(nb));
        if (!(own > 0) || real - made < 3) return (LineVerdict.Unsure, "too close to the noise to tell"); if (Math.Abs(c - a) > 3 && !(b < Math.Min(a, c) - 6 && real - b > 6)) return (LineVerdict.Moves, $"changes by itself ({S(c - a)}): cannot tell");
        if (b < (real + made) / 2) return (LineVerdict.Receiver, $"made by the receiver: {S(b - a)} with more attenuation"); if (b > Math.Max(real, a) + .4 * step) return (LineVerdict.Receiver, $"made inside the receiver: {S(b - a)} with more attenuation"); return (LineVerdict.Real, $"real: keeps its level ({S(b - a)})");
    }
    /// <summary>The noise beside a line: the middle one of the points at both sides, the line itself left out.</summary>
    private static double Beside(double[] y, int k, int near) { var v = new List<double>(); int from = 3 * near + 2; for (int i = from; i < from + 40; i++) { if (k - i >= 0) v.Add(y[k - i]); if (k + i < y.Length) v.Add(y[k + i]); } if (v.Count == 0) return -300; v.Sort(); return v[v.Count * 2 / 5]; }
    private static double Rough(double[] y) => SpectrumAnalysis.Floor(y);
}
