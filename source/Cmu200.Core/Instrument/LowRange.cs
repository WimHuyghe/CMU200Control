// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;

namespace Cmu200.Core.Instrument;

/// <summary>
/// The range below 10 MHz. The unit refuses a sweep there, but its receiver works down to about 90 kHz and the I/Q recorder accepts these frequencies. So the program makes this part of a spectrum itself: it takes records beside
/// each other and calculates the spectrum of each of them. All numbers here are measured with a real unit (2026-12-28).
/// </summary>
public static class LowRange
{
    /// <summary>The lowest frequency of a spectrum, the frequency where the sweeps of the unit begin, and the highest frequency of a spectrum that comes completely from records.</summary>
    public const double Lowest = 100e3, Edge = 10e6, Top = 30e6;
    /// <summary>The highest frequency and the widest span of a spectrum.</summary>
    public const double Highest = 2.7e9, Widest = Highest - Lowest;
    /// <summary>The filter for conducted emissions from 150 kHz to 30 MHz. Its width is the one between the points 6 dB below the top, as the rules (CISPR 16) define it; all other filters have their width at 3 dB.</summary>
    public const double Emi = 9e3;
    /// <summary>The narrowest resolution bandwidth: the memory of the I/Q recorder has 32768 samples.</summary>
    public const double Narrowest = 20;
    private const int MostSamples = 32768; /// <summary>This part of the bandwidth of a filter is used: its edges are up to 3 dB lower, and that is corrected.</summary>
    private const double Usable = .85;

    // ------------------------------------------------------------------ level
    /// <summary>With the lowest 9 dB of its level settings the unit reads up to 8 dB too low below 10 MHz (measured with the noise of the receiver at all three inputs), so they are not used there.</summary>
    public const double NotBelow = 9;
    // Measured on 2026-12-28 with a separate signal generator (sine, −10, −30 and −50 dBm, compared with 20 MHz): the loss that belongs to the frequency of the signal, and what is added below 500 kHz for the frequency to which the receiver
    // is tuned. Means of several level settings; between those the loss differs by 0.3 dB at 100 kHz and by 0.1 dB above 500 kHz.
    private sealed record Curve(double[] F, double[] Db, double[] Tuned, double[] More);
    private static readonly double[] Near = [.1e6, .115e6, .13e6, .15e6, .17e6, .2e6, .25e6, .3e6, .4e6, .5e6];
    private static readonly Curve Rf2 = new([.1e6, .115e6, .13e6, .15e6, .16e6, .2e6, .25e6, .3e6, .4e6, .5e6, .6e6, .8e6, 1e6, 1.2e6, 1.5e6, 2e6, 2.5e6, 3e6, 4e6, 6e6, 8e6], [5.46, 4.48, 3.92, 3.28, 3.13, 3.03, 2.75, 2.59, 2.42, 2.33, 2.21, 1.94, 1.68, 1.38, 1.12, .89, .68, .57, .44, .4, .45], Near, [.95, 1, 1, .88, .68, .45, .36, .27, .12, 0]);
    private static readonly double[] F4 = [.1e6, .115e6, .13e6, .15e6, .17e6, .2e6, .25e6, .3e6, .4e6, .6e6, 1e6, 1.6e6, 2.5e6, 4e6, 5e6, 8e6];
    private static readonly Curve Rf4 = new(F4, [5.22, 4.33, 3.69, 3.04, 2.85, 2.78, 2.56, 2.39, 2.25, 2.07, 1.47, .84, .43, .15, .12, .19], Near, [1, .97, .96, .97, .8, .59, .44, .32, .14, 0]);
    /// <summary>RF 4 IN with a high level setting: the unit uses another path then, with less loss.</summary>
    private static readonly Curve Rf4High = new(F4, [4.81, 3.98, 3.35, 2.67, 2.42, 2.25, 1.86, 1.56, 1.17, .75, .34, -.05, -.3, -.5, -.6, -.55], Near, [.32, .35, .38, .44, .32, .17, .13, .1, .07, 0]);
    // the unit chooses the path by its level setting and the frequency. This is right for all settings in steps of 5 dB, as the automatic level makes them; at −3 and −2 dBm the other path is possible too
    private static Curve Path(string connector, double tuned, double level) => connector != "RF4" ? Rf2 : level > -8.5 && !(level > -1.5 && tuned > 7.5e6) ? Rf4High : Rf4;
    private static double Between(double[] f, double[] db, double at) { if (at <= f[0]) return db[0]; if (at >= f[^1]) return db[^1]; int i = 1; while (f[i] < at) i++; double t = Math.Log(at / f[i - 1]) / Math.Log(f[i] / f[i - 1]); return db[i - 1] + t * (db[i] - db[i - 1]); }
    /// <summary>
    /// So many dB the receiver reads too low at <paramref name="f"/> when it is tuned to <paramref name="tuned"/>. Down to 10 MHz the unit corrects its level itself. Below 500 kHz a part of the loss belongs to the frequency to which the
    /// receiver is tuned, and not to the one of the signal. The numbers of RF 2 are used for RF 1 too.
    /// </summary>
    /// <param name="level">The level setting ("Max. level") at the connector, so without the external loss.</param>
    public static double Loss(string connector, double f, double tuned, double level) { if (tuned >= Edge) return 0; return BuiltIn(connector, f, tuned, level) + (Own.TryGetValue(connector, out var own) ? Between(own.F, own.Db, f) : 0); }
    /// <summary>The same with only the numbers of the program, without the calibration of the user.</summary>
    public static double BuiltIn(string connector, double f, double tuned, double level) { if (tuned >= Edge) return 0; var c = Path(connector, tuned, level); return Between(c.F, c.Db, f) + Between(c.Tuned, c.More, tuned); }
    /// <summary>What the calibration of the user's own unit adds for every input. The numbers above were measured with one unit; another one can differ a little.</summary>
    public sealed record OwnCurve(double[] F, double[] Db) { public double At(double f) => Between(F, Db, f); }
    public static IReadOnlyDictionary<string, OwnCurve> Own { get; set; } = new Dictionary<string, OwnCurve>();
    /// <summary>The frequencies of that calibration.</summary>
    public static readonly double[] CalPoints = [.1e6, .115e6, .13e6, .15e6, .17e6, .2e6, .25e6, .3e6, .4e6, .5e6, .7e6, 1e6, 1.5e6, 2e6, 3e6, 4e6, 5e6, 6e6, 8e6, 9.8e6];
    // Measured on 2026-12-30: with the generator at the same connector as the receiver its signal comes in without a cable, 80 to 90 dB above the noise. This is what the corrected receiver reads then, compared with 20 MHz
    private static readonly double[] LoopF = [.1e6, .13e6, .2e6, .3e6, .5e6, 1e6, 2e6, 3e6, 5e6, 8e6], Loop1 = [.2, .1, -.5, -.6, -.3, -.1, -.1, -.1, 0, 0], Loop2 = [.8, .6, .7, .3, .3, .1, -.1, -.1, .1, .1];
    /// <summary>The way inside the unit from the generator to the receiver at the same connector, compared with 20 MHz.</summary>
    public static double Inside(string connector, double f) => f >= Edge ? 0 : Between(LoopF, connector == "RF1" ? Loop1 : Loop2, f);

    private static readonly double[] WeakF = [.1e6, .15e6, .2e6, .3e6], WeakDb = [2.4, 1.1, .45, 0];
    /// <summary>So many dB the generator gives less than its setting; nothing from 300 kHz on. Measured on 2026-12-28 at RF 3 OUT with the corrected receiver, within 0.3 dB. The other outputs use the same numbers.</summary>
    public static double Weak(double f) => Between(WeakF, WeakDb, f);
    /// <summary>The bandwidth of the receiver for a level at one frequency: below 10 MHz at most a quarter of the frequency, otherwise the filter reaches what the receiver makes itself at 0 Hz.</summary>
    public static double Bandwidth(double f, double wanted) => f >= Edge ? wanted : Math.Min(wanted, Cmu.Rbws.Last(b => b <= Math.Max(1e3, f / 4)));

    /// <summary>The level at the output of the filters of the I/Q recorder, in steps of 5 % of the bandwidth from −60 % to +60 %: the same for all of them within 0.1 dB, measured with a sine.</summary>
    private static readonly double[] Edges = [-13.8, -9.22, -6, -3.65, -1.97, -.82, -.2, .03, .03, .02, .01, .01, 0, 0, 0, 0, 0, -.03, -.24, -.9, -2.03, -3.72, -6.08, -9.3, -13.8];
    /// <summary>What a filter does with a signal beside its middle, in dB. Above 10 MHz the receiver has a small slope as well.</summary>
    public static double Shape(IqFilter f, double offset, double tuned) { double u = offset / f.Bandwidth / .05 + 12, slope = tuned >= Edge ? -.3e-6 * offset : 0; if (u <= 0 || u >= 24) return -14 - 100 * (Math.Abs(offset) / f.Bandwidth - .6); int i = (int)u; return Edges[i] + (u - i) * (Edges[i + 1] - Edges[i]) + slope; }

    // ------------------------------------------------------------------ plan
    /// <summary>How a range is measured: the filter, the number of records beside each other, the samples of each record and of the window that makes the resolution bandwidth, and the time in seconds.</summary>
    public sealed record Plan(IqFilter Filter, int Records, int Samples, int Window, double Seconds);
    /// <summary>The length of the window (Blackman-Harris) that gives a resolution bandwidth.</summary>
    private static int Window(double rbw, double rate) => Math.Max(4, (int)Math.Round((rbw == Emi ? 2.72 : 1.9) * rate / rbw));
    /// <summary>So many samples at both ends of a record are only used to switch the correction on and off smoothly. A long window is nearly zero there by itself.</summary>
    private const int Ends = 64; private static int Lost(int window) => window < 1024 ? Ends : 0;
    /// <summary>
    /// Corrects a record for the filter and for the receiver. This is done before the transforms with the resolution bandwidth: with a wide filter a line would get the correction of its neighborhood, and that changes quickly below 300 kHz.
    /// Everything below 80 kHz goes away: a line of the receiver itself at 68 kHz, and the mirror image of the spectrum below zero. Gives the first and the last sample that can be used.
    /// </summary>
    public static (int From, int To) Correct(double[] i, double[] q, IqFilter f, double tuned, string connector, double level, int window)
    {
        int n = i.Length, m = Fft.NextPower(n), lost = Lost(window); double[] re = new double[m], im = new double[m]; for (int k = 0; k < n; k++) { double g = Math.Min(k, n - 1 - k) is var d && d < Ends ? .5 - .5 * Math.Cos(Math.PI * (d + .5) / Ends) : 1; re[k] = i[k] * g; im[k] = q[k] * g; } Fft.Run(re, im); for (int k = 0; k < m; k++)
        {
            double off = (k < m / 2 ? k : k - m) * f.SampleRate / m, at = tuned + off, edge = Math.Abs(off) / f.Bandwidth, g = at < 70e3 || edge > .6 ? 0 : Math.Pow(10, (Loss(connector, at, tuned, level) - Shape(f, off, tuned)) / 20) * (at < 90e3 ? (at - 70e3) / 20e3 : 1) * (edge > .55 ? (.6 - edge) / .05 : 1); re[k] *= g; im[k] *= g;
        }
        Fft.Run(re, im, true); Array.Copy(re, i, n); Array.Copy(im, q, n); return (lost, n - lost);
    }
    /// <summary>A resolution bandwidth whose filter reaches beyond the edges of a record: the records are put beside each other before the filter.</summary>
    public static bool Broad(double rbw) => rbw >= 3e5;
    /// <summary>The range that the records must have for a range: with a wide filter a little more, because it also shows what is beside the range.</summary>
    public static (double From, double To) Around(double from, double to, double rbw) { double more = Broad(rbw) ? Math.Max(0, 1.3 * rbw - 3.5e5) : 0; return (more > 0 ? Math.Max(Math.Min(from, Lowest), from - more) : from, to + more); }
    /// <summary>The fastest way to measure a range. Another frequency takes 34 ms, every sample 27 µs on the bus.</summary>
    public static Plan For(double from, double to, double rbw)
    {
        (from, to) = Around(from, to, rbw); Plan? best = null; foreach (var f in Cmu.Filters.Where(q => q.Kind == "NYQ" && q.Bandwidth < 2.5e6))
        {
            int w = Window(rbw, f.SampleRate); if (w > MostSamples || f.Bandwidth < 2e6 && rbw > .2 * f.Bandwidth) continue; int records = Math.Max(1, (int)Math.Ceiling((to - from) / (Usable * f.Bandwidth) - 1e-9)), n = Math.Min(MostSamples, Math.Max(w, Math.Clamp(2 * w, Broad(rbw) ? 512 : 256, 4096)) + 2 * Lost(w)); double t = records * (.034 + 27e-6 * n + n / f.SampleRate); if (best == null || t < best.Seconds) best = new(f, records, n, w, t);
        }
        return best!;
    }
    /// <summary>The resolution bandwidth that belongs to a span: about 1/180 as for the sweeps of the unit, but down to 1/600 as long as that hardly takes more time. So the stations on the medium wave are separate lines.</summary>
    public static double AutoRbw(double span) { double usual = Cmu.Rbws.Where(r => r >= Narrowest && r >= span / 180 * .999).DefaultIfEmpty(1e6).First(), most = 1.3 * For(0, span, usual).Seconds; return Cmu.Rbws.First(r => r == usual || r >= Narrowest && r >= span / 600 && For(0, span, r).Seconds <= most); }
}
