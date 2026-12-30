// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

public enum DigitalKind { Automatic, Ook, Fsk2, Fsk4, Bpsk, Qpsk, Pi4Dqpsk, Psk8, Qam16, Qam64 }
public enum SymbolFilter { Automatic, None, RootCosine }
/// <summary>What the user knows about a digital signal; 0 = not known.</summary>
public sealed class DigitalKnown
{
    public DigitalKind Kind { get; set; } public double Rate { get; set; } public SymbolFilter Filter { get; set; } /// <summary>The roll-off of the root raised cosine filter.</summary>
    public double RollOff { get; set; } = .35; /// <summary>The bits are in the change from one symbol to the next one.</summary>
    public bool Differential { get; set; } /// <summary>Nobody can see which way up a constellation is: it can be turned in steps.</summary>
    public int Turn { get; set; } /// <summary>The other way round: 0 for 1.</summary>
    public bool Invert { get; set; } public DigitalKnown Copy() => (DigitalKnown)MemberwiseClone();
}

/// <summary>A digital signal after the demodulation: the symbols, how well they are at their places, and the bits.</summary>
public sealed record DigitalResult
{
    public required DigitalKind Kind { get; init; } public bool Chosen { get; init; } public double Rate { get; init; } public string Filter { get; init; } = ""; /// <summary>The symbols: I and Q for PSK and QAM (average power 1); for FSK the frequency in Hz, for on-off keying the level (on = 1) in <see cref="I"/>.</summary>
    public required double[] I { get; init; } public double[] Q { get; init; } = []; /// <summary>Where the symbols should be.</summary>
    public required (double I, double Q)[] Ideal { get; init; } public required int[] Symbols { get; init; } public int BitsPerSymbol { get; init; } = 1; public required string Bits { get; init; }
    /// <summary>The error of the symbols in percent, rms and the largest one: of the average amplitude (PSK and QAM), of the outer deviation (FSK) or of the level while on.</summary>
    public double Error { get; init; } public double WorstError { get; init; } public double MagnitudeError { get; init; } public double PhaseError { get; init; } /// <summary>Modulation error ratio in dB.</summary>
    public double Mer => Error > 0 ? -20 * Math.Log10(Error / 100) : double.NaN; /// <summary>The carrier, in Hz.</summary>
    public double Frequency { get; init; } public double Origin { get; init; } = double.NaN; /// <summary>FSK: the outer deviation in Hz.</summary>
    public double Deviation { get; init; } /// <summary>FSK with a Gaussian filter: its bandwidth × the time of a symbol, 0.3 for GSM and 0.5 for Bluetooth. NaN = no filter was seen.</summary>
    public double BandwidthTime { get; init; } = double.NaN; public double OnLevel { get; init; } = double.NaN; public double OffLevel { get; init; } = double.NaN; /// <summary>The error against half of the distance between two places: below 0.5 nearly every symbol is right, about 0.8 is what noise alone gives.</summary>
    public double Doubt { get; init; } public bool Sure => Doubt < .3; /// <summary>The clock was found in the signal itself.</summary>
    public bool Clock { get; init; } /// <summary>The signal between the symbols, <see cref="PerSymbol"/> values for each of them; the first value is at the first symbol. PathQ is empty for FSK and on-off keying.</summary>
    public double[] PathI { get => Between.Value.I; init => Between = new(() => (value, [])); } public double[] PathQ => Between.Value.Q; /// <summary>Calculated when it is needed the first time: most results are only compared with each other.</summary>
    internal Lazy<(double[] I, double[] Q)> Between { get; init; } = new(() => ([], [])); public const int PerSymbol = 16; /// <summary>Time of the first symbol in the record.</summary>
    public double First { get; init; } public bool Linear => Kind >= DigitalKind.Bpsk;
    /// <summary>The bits as hexadecimal numbers.</summary>
    public string Hex { get { var b = new System.Text.StringBuilder(); for (int i = 0; i + 3 < Bits.Length; i += 4) b.Append("0123456789ABCDEF"[(Bits[i] - '0') * 8 + (Bits[i + 1] - '0') * 4 + (Bits[i + 2] - '0') * 2 + Bits[i + 3] - '0']); return b.ToString(); } }
}

/// <summary>Demodulates on-off keying, FSK, PSK and QAM: finds the clock and the carrier in the record itself, and tells how far the symbols are from their places.</summary>
public static partial class Digital
{
    public static readonly (DigitalKind K, string Name)[] Names = [(DigitalKind.Automatic, "Automatic"), (DigitalKind.Ook, "On-off keying (OOK)"), (DigitalKind.Fsk2, "2-FSK, GFSK, MSK"), (DigitalKind.Fsk4, "4-FSK"), (DigitalKind.Bpsk, "BPSK"), (DigitalKind.Qpsk, "QPSK"), (DigitalKind.Pi4Dqpsk, "π/4-DQPSK"), (DigitalKind.Psk8, "8-PSK"), (DigitalKind.Qam16, "16-QAM"), (DigitalKind.Qam64, "64-QAM")];
    public static string Name(DigitalKind k) => k == DigitalKind.Ook ? "On-off keying" : Names[(int)k].Name; public static int BitsOf(DigitalKind k) => k switch { DigitalKind.Fsk4 or DigitalKind.Qpsk or DigitalKind.Pi4Dqpsk => 2, DigitalKind.Psk8 => 3, DigitalKind.Qam16 => 4, DigitalKind.Qam64 => 6, _ => 1 };
    /// <summary>In so many steps the constellation can be turned without a visible change.</summary>
    public static int Turns(DigitalKind k) => k switch { DigitalKind.Bpsk => 2, DigitalKind.Psk8 => 8, DigitalKind.Qpsk or DigitalKind.Qam16 or DigitalKind.Qam64 => 4, _ => 1 };
    private const int Least = 16; /// <summary>Points that lie anywhere have an error of 0.82 of half the distance in a plane, and of 0.58 on a line: this makes the two equal.</summary>
    private const double Chance = 1.414;

    /// <returns>The result, or null with the reason.</returns>
    public static (DigitalResult? Result, string Problem) Analyze(IqRecord r, DigitalKnown k)
    {
        if (r.Length < 128) return (null, "The record is too short."); if (Place(r) is not { } at) return (null, "There is no signal in this record.");
        double limit = Math.Min(r.Bandwidth, r.SampleRate); if (k.Rate > 0 && k.Rate > 1.2 * limit) return (null, "The symbol rate is higher than the bandwidth of the record."); double half = Math.Clamp(.8 * at.Width + 2 * at.Step, 6 * at.Step, limit / 2); if (k.Rate > 0) half = Math.Clamp(Math.Max(half, 1.2 * k.Rate), 0, limit / 2); bool narrow = half < .42 * limit; var z = SignalAnalysis.Isolate(r, at.Middle, narrow ? half : 2 * r.SampleRate); if (at.Width * 2.6 > z.SampleRate) z = Twice(z);
        DigitalResult? Ook_(bool weak = false) => Ook(z, k, at.Width, weak); FskReady? ready = null; DigitalResult? Fsk_(int m) => FskOf(ready ??= Prepare(z, k, at.Width), z, k, m); if (k.Kind == DigitalKind.Ook) return Told(Ook_()); if (k.Kind is DigitalKind.Fsk2 or DigitalKind.Fsk4) return Told(Fsk_(k.Kind == DigitalKind.Fsk2 ? 2 : 4)); if (k.Kind != DigitalKind.Automatic) return Told(Linear(z, k, at, [k.Kind]));
        // ------------------------------------------------------------ which kind is it?
        double s2 = 0, s4 = 0; for (int i = 0; i < z.Length; i++) { double e = z.I[i] * z.I[i] + z.Q[i] * z.Q[i]; s2 += e; s4 += e * e; } (s2, s4) = (s2 / z.Length, s4 / z.Length); /* 1 = a constant level; the noise in it is taken away */ double noise = Math.Min(.5 * s2, at.Density * Math.Min(limit, narrow ? 2 * half : limit)), clean = s2 - noise, even = (s4 - 4 * clean * noise - 2 * noise * noise) / (clean * clean); var tried = new List<DigitalResult>(); bool tone = false; void Try(DigitalResult? q) { if (q == null) return; if (Repeats(q.Symbols)) tone |= q.Sure; else if (q.Kind == DigitalKind.Bpsk && q.Origin > -4) return; /* pulses: there is no other phase, only on and off */ else if (q.Kind is not (DigitalKind.Fsk2 or DigitalKind.Fsk4) || 2 * q.Deviation > LeastShift * q.Rate) tried.Add(q); }
        if (Keyed(z, at.Width) is var keyed && keyed > 0) { var q = Ook_(keyed == 1); if (keyed > 1 || q?.Doubt < .15) Try(q); if (tone) return (null, OnlyTone); if (tried is [{ Sure: true }]) return (tried[0], ""); } if (even < 1.12) { Try(Fsk_(2)); if (tried.LastOrDefault() is { Kind: DigitalKind.Fsk2, Sure: true } a) return (a, ""); Try(Fsk_(4)); if (tried.LastOrDefault() is { Kind: DigitalKind.Fsk4, Sure: true } b) return (b, ""); }
        if (tone) return (null, OnlyTone); Try(Linear(z, k, at, [DigitalKind.Bpsk, DigitalKind.Qpsk, DigitalKind.Pi4Dqpsk, DigitalKind.Psk8, DigitalKind.Qam16, DigitalKind.Qam64])); var best = tried.MinBy(q => q.Doubt); return tone ? (null, OnlyTone) : best != null && best.Doubt < (best.Linear ? .42 : .5) ? (best, "") : (null, "No digital modulation was recognized. Choose the kind and type the symbol rate, take a longer record, or a bandwidth of 2 to 4 times the symbol rate.");
        static (DigitalResult?, string) Told(DigitalResult? q) => q == null ? (null, "The symbol rate was not found: type it, or take a longer record.") : (q, "");
    }

    private const string OnlyTone = "The symbols only repeat a short pattern, as a carrier or a tone in AM or FM does: this is no data. For a test pattern such as 1010, choose the kind.";
    /// <summary>The shift of FSK (from the lowest to the highest frequency) is at least this part of the symbol rate: Bluetooth has 0.28, DMR 0.8, MSK 0.5. Less is only the unrest of a carrier.</summary>
    private const double LeastShift = .1;
    /// <summary>The same short pattern from the start to the end: a tone gives 1010…, a carrier 1111… Data is never like that for long.</summary>
    private static bool Repeats(int[] d, int most = 16) { for (int p = 1; p <= most && d.Length >= 2 * p + 8; p++) { int same = 0; for (int i = p; i < d.Length; i++) if (d[i] == d[i - p]) same++; if (same > .95 * (d.Length - p)) return true; } return false; }

    // ================================================================== where is the signal
    /// <summary>Two clearly different levels, with little in between. 2 = the lower one is nearly off, 1 = it is only weaker, 0 = no.</summary>
    private static int Keyed(IqRecord z, double width)
    {
        var a = Level(z); double fs = z.SampleRate, wide = fs / 8, less = Math.Max(width / 2, 60 * fs / a.Length); int k = Of(wide); if (k == 0 && less < .7 * wide) k = Of(less); if (k == 0) k = Of(Math.Max(width / 5, 60 * fs / a.Length)); return k;
        int Of(double cut) { var e = LowPass(a, fs, cut); var (lo, hi) = Fast.Two(e, (int)(.05 * (e.Length - 1)), (int)(.95 * (e.Length - 1))); if (hi <= 0 || lo > .8 * hi) return 0; double a1 = lo + .3 * (hi - lo), b1 = lo + .7 * (hi - lo); int low = 0, between = 0; foreach (double v in e) if (v <= a1) low++; else if (v < b1) between++; return between < (lo < .25 * hi && low > .3 * e.Length ? .22 : .16) * e.Length && low > .05 * e.Length ? lo > .35 * hi ? 1 : 2 : 0; }
    }
    private static double[] Level(IqRecord z) { var a = new double[z.Length]; for (int i = 0; i < a.Length; i++) a[i] = Math.Sqrt(z.I[i] * z.I[i] + z.Q[i] * z.Q[i]); return a; }

    // ================================================================== the clock
    /// <summary>A line in the spectrum of <paramref name="e"/>: its frequency, its phase at the start, and how far it stands above what is beside it.</summary>
    private readonly record struct Tone(double F, double Phase, double Strength);
    private static Tone Clock(double[] e, double fs, double lo, double hi, bool lowest)
    {
        int n = e.Length, m = Fft.NextPower(2 * n); double mean = 0; foreach (double v in e) mean += v; mean /= n; var win = Fast.Hann(n); var u = new double[n]; for (int i = 0; i < n; i++) u[i] = (e[i] - mean) * win[i]; using Fast.Room ra = new(m), rb = new(m); Span<double> re = ra.Span, im = rb.Span; for (int i = 0; i < n; i++) re[i] = .5 * u[i]; Fft.Run(re, im); int a = Math.Max(6, (int)(lo / fs * m)), b = Math.Min(m / 2 - 2, (int)Math.Ceiling(hi / fs * m)); if (b <= a) return new(double.NaN, 0, 0); var p = new double[m / 2]; for (int i = 0; i < p.Length; i++) p[i] = re[i] * re[i] + im[i] * im[i];
        // what is beside a line: the middle one of the values up to w lines away, without the 8 nearest at both sides
        (int A, int B, int C, int D) Around(int k) { int w = 40 + Math.Min(200, k / 8), l = Math.Max(1, k - w), r = Math.Min(p.Length, k + w); return (l, Math.Max(l, k - 8), Math.Min(r, k + 9), r); }
        double Beside(int k) { var (l, x, y, r) = Around(k); int c = x - l + r - y; if (c == 0) return 1e-300; Span<double> v = stackalloc double[480]; p.AsSpan(l..x).CopyTo(v); p.AsSpan(y..r).CopyTo(v[(x - l)..]); return Math.Max(1e-300, Fast.Nth(v[..c], c / 2)); }
        // is it lower than this value? To count the lower ones is much faster than to find the middle one
        bool Lower(int k, double limit) { var (l, x, y, r) = Around(k); int c = x - l + r - y; return c == 0 || Fast.Below(p.AsSpan(l..x), limit) + Fast.Below(p.AsSpan(y..r), limit) > c / 2; }
        int s = -1; double best = 0; for (int i = a; i <= b; i++) if (p[i] >= p[i - 1] && p[i] >= p[i + 1] && p[i] > 0) { if (s >= 0 && (p[i] < best * .05 || !Lower(i, p[i] / best * (p[i] / best) * (1 + 1e-12)))) continue; double q = p[i] / Math.Sqrt(Beside(i)); if (s < 0 || q > best) (best, s) = (q, i); } if (s < 0) return new(double.NaN, 0, 0);
        // at the clock and at its multiples all steps add up; a code with a fixed pattern gives more lines, but they are weaker. The clock is the lowest one of the strong lines
        if (lowest) { bool Top(int i) => p[i] >= p[i - 1] && p[i] >= p[i + 1]; for (int i = s + 1; i <= b; i++) if (Top(i) && p[i] > 1.7 * p[s]) s = i; for (int i = a; i < s; i++) if (Top(i) && p[i] > .6 * p[s] && p[i] / Beside(i) > 40) { s = i; break; } }
        double strength = p[s] / Beside(s), at = (double)s / m; double Power(double f, out double ph) { var (c, q) = Fast.Tone(u, 2 * Math.PI * f); ph = Math.Atan2(-q, c); return c * c + q * q; }
        double l = at - 1.0 / m, h = at + 1.0 / m; for (int i = 0; i < 18; i++) { double x = l + (h - l) * .382, y = l + (h - l) * .618; if (Power(x, out _) > Power(y, out _)) h = y; else l = x; } at = (l + h) / 2; Power(at, out double phase); return new(at * fs, phase, strength);
    }
    /// <summary>The clock near a rate that the user typed, or in the whole range. When it cannot be found the typed rate is used.</summary>
    private static (Tone T, bool Found) Rate(double[] e, double fs, double typed, double lo, double hi, bool lowest)
    {
        if (!(typed > 0)) { var t = Clock(e, fs, lo, Math.Min(hi, .49 * fs), lowest); return (t, t.Strength > 30); } double one = fs / e.Length; var near = Clock(e, fs, typed - Math.Max(1.5 * one, .004 * typed), typed + Math.Max(1.5 * one, .004 * typed), false); if (near.Strength > 14) return (near, true);
        double mean = e.Average(); var (c, q) = Fast.Tone([.. e.Select(v => v - mean)], 2 * Math.PI * typed / fs); return (new(typed, Math.Atan2(-q, c), 0), false);
    }
    /// <summary>How fast a signal changes: high at every step from one symbol to another.</summary>
    private static double[] Steps(double[] y, int lag) { var e = new double[y.Length]; for (int i = lag; i < y.Length - lag; i++) { double d = y[i + lag] - y[i - lag]; e[i] = d * d; } double most = 3 * Fast.Two(e, (int)(.98 * (e.Length - 1)), 0).Item1; for (int i = 0; i < e.Length; i++) e[i] = Math.Min(e[i], most); return e; }

    /// <summary>The clocks that the steps of a level or a frequency can have, the most likely one first. Noise makes many small steps: then a narrower filter can help. With a typed rate there is one.</summary>
    private static IEnumerable<(double[] Calm, Tone T, bool Found)> Clocks(double[] y, double fs, double typed, double width, double filter, double most, Func<double>? other = null)
    {
        for (int i = 0; i < 4; i++)
        {
            double cut = Math.Min(.49 * fs, filter / (1 << i)); var calm = LowPass(y, fs, cut); var (t, found) = Rate(Steps(calm, 1), fs, typed, Math.Max(width / 60, 8 * fs / y.Length), i == 0 ? most : Math.Min(most, 2 * cut), true); if (found || typed > 0) yield return (calm, t, found); if (typed > 0) yield break;
            if (i == 0 && !found && other?.Invoke() is { } rate && rate > 0) yield return (calm, Rate(Steps(calm, 1), fs, rate, 0, 0, false).T, false);
        }
    }

    /// <summary>With a wrong clock the values can be good at the symbols, but not in between: the best clock is the one whose symbols tell the most of the whole signal.</summary>
    private sealed class Choice { public DigitalResult? Result { get; private set; } private double _told; /// <returns>True when the others need not be tried.</returns>
        public bool Add((DigitalResult R, double Told)? q) { if (q is { } v && (Result == null || v.Told > _told + .03)) (Result, _told) = v; return Result is { Doubt: < .08 } && _told > .5; } }
    /// <summary>How much of a signal its symbols explain; 1 = all.</summary>
    private static double Told(double[] y, OneValue q, int levels, double T)
    {
        double all = 0, rest = 0, sum = 0, square = 0; int n = 0; for (int i = 0; i < q.D.Length; i++) { double v = q.Middle + q.Outer * q.D[i] / (levels - 1), t = q.T0 + i * T; int a = Math.Max(0, (int)Math.Round(t - T / 2)), b = Math.Min(y.Length, (int)Math.Round(t + T / 2)); for (int k = a; k < b; k++) { double e = y[k] - v; rest += e * e; sum += y[k]; square += y[k] * y[k]; n++; } } all = square - sum * sum / Math.Max(1, n); double told = all > 0 ? 1 - rest / all : 0; return told;
    }

    // ================================================================== on-off keying
    private static DigitalResult? Ook(IqRecord z, DigitalKnown k, double width, bool weak)
    {
        double fs = z.SampleRate; var a = Level(z); var best = new Choice(); foreach (var (calm, t, found) in Clocks(a, fs, k.Rate, width, Math.Max(width, 4 * fs / a.Length * 16), 1.3 * width)) if (best.Add(OokAt(z, k, a, calm, t, found, weak))) break; return best.Result;
    }
    private static (DigitalResult, double)? OokAt(IqRecord z, DigitalKnown k, double[] a, double[] calm, Tone t, bool found, bool weak)
    {
        double fs = z.SampleRate;if (Real(calm, z, k, t, found, 2, 0) is not { } q || weak && Stays(a, q.T0, fs / t.F) < .7) return null; double told = Told(a, q, 2, fs / t.F); if (k.Kind == 0 && told < .15) return null; /* one regular pulse in every symbol */ double on = q.Middle + q.Outer, off = q.Middle - q.Outer; if (!(on > 0)) return null; double Dbm(double v) => v > 0 ? IqAnalysis.Dbm(v, 0) : -200; double error = q.Rms * 2 * q.Outer / on, worst = q.Worst * 2 * q.Outer / on; int first = Array.IndexOf(q.D, 1), last = Array.LastIndexOf(q.D, 1), from = Math.Max(0, first - 4), to = Math.Min(q.D.Length, last + 5);
        double carrier = 0, cq = 0; for (int i = 1; i < z.Length; i++) if (a[i] > (on + off) / 2 && a[i - 1] > (on + off) / 2) { carrier += z.I[i] * z.I[i - 1] + z.Q[i] * z.Q[i - 1]; cq += z.Q[i] * z.I[i - 1] - z.I[i] * z.Q[i - 1]; }
        int[] d = [.. q.D[from..to].Select(v => v > 0 ? 1 : 0)]; return (new() { Kind = DigitalKind.Ook, Chosen = k.Kind != 0, Rate = t.F, Clock = found, Filter = q.Filter, I = [.. q.V[from..to].Select(v => v / on)], Ideal = [(1, 0), (Math.Max(0, off / on), 0)], Symbols = d, Bits = Text(d, 1, k), Error = 100 * error, WorstError = 100 * worst, Frequency = z.Center + Math.Atan2(cq, carrier) / (2 * Math.PI) * fs, OnLevel = Dbm(on), OffLevel = Dbm(off), Doubt = q.Rms * Chance, First = (q.T0 + from * fs / t.F) / fs, PathI = [.. q.Path(from, Math.Min(to - from, 1500)).Select(v => v / on)] }, told);
    }
    // ================================================================== FSK
    /// <summary>The frequency at every moment, and the clocks that were found up to now.</summary>
    private sealed class FskReady(double[] f, IEnumerator<(double[], Tone, bool)> more) { public double[] F => f; private readonly List<(Tone, bool)> _had = []; public (Tone T, bool Found)? Clock(int i) { while (_had.Count <= i) { if (!more.MoveNext()) return null; _had.Add((more.Current.Item2, more.Current.Item3)); } return _had[i]; } }
    private static FskReady Prepare(IqRecord z, DigitalKnown k, double width)
    {
        double fs = z.SampleRate; var ph = IqAnalysis.Phase(z); int n = ph.Length; var f = new double[n]; for (int i = 1; i < n - 1; i++) f[i] = (ph[i + 1] - ph[i - 1]) / (4 * Math.PI) * fs; (f[0], f[^1]) = (f[1], f[^2]); var (a, b) = Fast.Two(f, (int)(.005 * n), (int)(.995 * n)); double room = .5 * (b - a) + 1; for (int i = 0; i < n; i++) f[i] = Math.Clamp(f[i], a - room, b + room);
        return new(f, Clocks(f, fs, k.Rate, width, Math.Max(width, 60 * fs / n), 1.7 * width, () => Fsk.Of(IqAnalysis.Demodulate(z, IqAnalysis.Kind.Fm, width), fs) is { } old ? old.Rate : 0).GetEnumerator());
    }
    private static DigitalResult? FskOf(FskReady ready, IqRecord z, DigitalKnown k, int levels)
    {
        var best = new Choice(); for (int i = 0; ready.Clock(i) is { } c; i++) if (best.Add(FskAt(ready.F, c.T, c.Found, z, k, levels))) break; return best.Result;
    }
    private static (DigitalResult, double)? FskAt(double[] f, Tone t, bool found, IqRecord z, DigitalKnown k, int levels)
    {
        double fs = z.SampleRate;if (Real(f, z, k, t, found, levels, .2) is not { } q) return null; if (k.Kind == 0 && Stays(f, q.T0, fs / t.F) < .7) return null; double middle = q.Middle, outer = q.Outer, rms = q.Rms, worst = q.Worst, bt = double.NaN;
        if (levels == 2 && Neighbors(q.V, q.D, q.Middle) is { } g && g.Rms < rms * .8) { (middle, outer, rms, worst) = (g.Middle, g.Outer, g.Rms, g.Worst); bt = BandwidthTime(g.Part, q.Filter[0] == 'a' ? .144 : 0); } int bits = levels == 2 ? 1 : 2; int[] d = [.. q.D.Select(v => levels == 2 ? v > 0 ? 1 : 0 : v switch { 3 => 1, 1 => 0, -1 => 2, _ => 3 })];
        return (new() { Kind = levels == 2 ? DigitalKind.Fsk2 : DigitalKind.Fsk4, Chosen = k.Kind != 0, Rate = t.F, Clock = found, Filter = q.Filter, BitsPerSymbol = bits, I = [.. q.V.Select(v => v - middle)], Ideal = [.. (levels == 2 ? new[] { -1.0, 1 } : [-1, -1.0 / 3, 1.0 / 3, 1]).Select(v => (v * outer, 0.0))], Symbols = d, Bits = Text(d, bits, k), Error = 100 * rms, WorstError = 100 * worst, Frequency = z.Center + middle, Deviation = outer, BandwidthTime = bt, Doubt = rms * (levels == 2 ? 1 : 3) * Chance, First = q.T0 / fs, PathI = [.. q.Path(0, Math.Min(d.Length, 1500)).Select(v => v - middle)] }, Told(f, q, levels, fs / t.F));
    }
    /// <summary>The symbols of a signal with one value (level or frequency).</summary>
    /// <param name="Outer">Half of the distance between the two outermost values.</param><param name="Rms">The error against <paramref name="Outer"/>.</param>
    private sealed record OneValue(double[] V, int[] D, double Middle, double Outer, double Rms, double Worst, string Filter, double T0, Func<int, int, double[]> Path);
    private static OneValue? Real(double[] y, IqRecord z, DigitalKnown k, Tone t, bool found, int levels, double usual)
    {
        double fs = z.SampleRate, T = fs / t.F; OneValue? best = null; if (T < 1.8 || y.Length / T < Least) return null; double start = (-t.Phase / (2 * Math.PI) + .5) * T; var ways = new List<(double[] Y, string Name)>(); if (k.Filter != SymbolFilter.RootCosine) { ways.Add((LowPass(y, fs, Math.Min(.49 * fs, .8 * t.F)), "low-pass filter")); if (T > 6) ways.Add((Mean(y, T * .5), "average of half a symbol")); }
        if (k.Filter == SymbolFilter.RootCosine) ways.Add((Matched(y, null, fs, t.F, k.RollOff).A, $"root raised cosine {k.RollOff:0.##}")); else if (k.Filter == SymbolFilter.Automatic && usual > 0) ways.Add((Matched(y, null, fs, t.F, usual).A, $"root raised cosine {usual:0.##}"));
        var tries = new List<(double[] V, string Name, double At)>(); foreach (var (v, name) in ways) for (double d = found ? -.3 : -.5; d <= (found ? .301 : .49); d += found ? .06 : .05) tries.Add((v, name, d)); var got = new (double[] S, (int[] D, double Middle, double Outer, double Rms, double Worst)? Q, double T0)[tries.Count];
        // all moments at the same time, then the choice in their order
        Parallel.For(0, got.Length, c => { double t0 = start + tries[c].At * T; while (t0 < T) t0 += T; int n = (int)((y.Length - T - t0) / T); if (n < Least) return; var s = new double[n]; for (int i = 0; i < n; i++) s[i] = Between(tries[c].V, t0 + i * T); got[c] = (s, Levels(s, levels), t0); });
        for (int c = 0; c < got.Length; c++)
        {
            if (got[c].Q is not { } q || best != null && q.Rms >= best.Rms * .985) continue; var s = got[c].S; string name = tries[c].Name; double at = got[c].T0, t0 = at; var from = tries[c].V; best = new(s, q.D, q.Middle, q.Outer, q.Rms, q.Worst, name, t0, (a, count) => { var p = new double[Math.Max(0, (count - 1) * DigitalResult.PerSymbol + 1)]; for (int i = 0; i < p.Length; i++) p[i] = Between(from, at + (a + (double)i / DigitalResult.PerSymbol) * T); return p; });
        }
        return best;
    }
    /// <summary>Two or four values at equal distances that fit best.</summary>
    private static (int[] D, double Middle, double Outer, double Rms, double Worst)? Levels(double[] s, int levels)
    {
        var o = Fast.Sorted(s); int n = s.Length; double lo, hi; if (levels == 2) { double left = 0, all = o.Sum(), top = -1; int cut = 1; for (int i = 1; i < n; i++) { left += o[i - 1]; double a = left / i, b = (all - left) / (n - i), v = (double)i * (n - i) * (a - b) * (a - b); if (v > top) (top, cut) = (v, i); } (lo, hi) = (o[(cut - 1) / 2], o[cut + (n - 1 - cut) / 2]); } else (lo, hi) = (o[(int)(.08 * (n - 1))], o[(int)(.92 * (n - 1))]);
        double m = (lo + hi) / 2, h = (hi - lo) / 2; if (!(h > 0)) return null; var d = new int[n]; int most = levels - 1; for (int round = 0; round < 12; round++)
        {
            bool same = round > 0; double sd = 0, sv = 0, sdd = 0, sdv = 0; for (int i = 0; i < n; i++) { double u = (s[i] - m) / h * most; int q = 2 * (int)Math.Round((u + most) / 2) - most; q = Math.Clamp(q, -most, most); if (d[i] != q) (d[i], same) = (q, false); sd += q; sv += s[i]; sdd += q * q; sdv += q * s[i]; } if (same) break; /* the next rounds would change nothing */ double e = n * sdd - sd * sd; if (!(e > 0)) return null; double slope = (n * sdv - sd * sv) / e; (m, h) = ((sv - slope * sd) / n, slope * most); if (!(h > 0)) return null;
        }
        double sum = 0, worst = 0; for (int i = 0; i < n; i++) { double e = Math.Abs(s[i] - m - h * d[i] / most) / h; sum += e * e; worst = Math.Max(worst, e); } return (d, m, h, Math.Sqrt(sum / n), worst);
    }

    // ================================================================== PSK and QAM
    private static DigitalResult? Linear(IqRecord z, DigitalKnown k, Spot at, DigitalKind[] kinds)
    {
        double fs = z.SampleRate, width = at.Width; int n = z.Length; double[] e = new double[n]; for (int i = 0; i < n; i++) e[i] = z.I[i] * z.I[i] + z.Q[i] * z.Q[i]; if (k.Rate > 0) { var (typed, clock) = Rate(e, fs, k.Rate, 0, 0, false); return First(z, k, typed.F, clock, kinds) is { } one ? Finish(z, k, one, clock) : null; }
        // three ways to find the clock: the edges of the spectrum, the power, and the steps of a signal without a filter
        List<Tone> edges = []; (Tone T, bool Found) power = default, steps = default; Parallel.Invoke(() => edges = Edges(z, width, at.Density), () => power = Rate(e, fs, 0, .4 * width, 1.15 * width, false), () => { var g = new double[n]; for (int i = 1; i < n - 1; i++) { double a = z.I[i + 1] - z.I[i - 1], b = z.Q[i + 1] - z.Q[i - 1]; g[i] = a * a + b * b; } steps = Rate(g, fs, 0, width / 30, 1.15 * width, true); });
        var rates = new List<double>(); void Add(double f) { if (f > 0 && n * f / fs >= Least && fs / f >= 1.6 && !rates.Any(v => Math.Abs(f / v - 1) * n * f / fs < .5)) rates.Add(f); } foreach (var t in edges.Take(1)) Add(t.F); if (steps.Found) Add(steps.T.F); if (power.Found) Add(power.T.F); foreach (var t in edges.Skip(1)) Add(t.F);
        DigitalResult? best = null; for (int i = 0; i < rates.Count && i < 6; i++) { if (First(z, k, rates[i], true, kinds) is not { } q) continue; if (Held(q) is var m && m > 1 && rates[i] / m * n / fs >= Least && First(z, k, rates[i] / m, true, kinds) is { } slow && slow.Doubt < Math.Max(.3, 2 * q.Doubt)) q = slow; if (best == null || q.Doubt < best.Doubt) best = q; if (best.Doubt < .2) break; } return best == null ? null : Finish(z, k, best, true);
    }
    private const int Some = 700; /// <summary>The kind and the filter are found with a part of the symbols, the values come from all of them.</summary>
    private static DigitalResult? First(IqRecord z, DigitalKnown k, double rate, bool found, DigitalKind[] kinds) => !(rate > 0) || z.Length * rate / z.SampleRate < Least || z.SampleRate / rate < 1.6 ? null : Best(z, k, rate, found, Ways(k), kinds, [0], Some);
    private static List<(double Alpha, string Name)> Ways(DigitalKnown k)
    {
        var ways = new List<(double Alpha, string Name)>(); if (k.Filter == SymbolFilter.RootCosine) ways.Add((k.RollOff, $"root raised cosine {k.RollOff:0.##}")); else { ways.Add((-1, "none")); if (k.Filter == SymbolFilter.Automatic) foreach (double a in new[] { .2, .35, .5 }) ways.Add((a, $"root raised cosine {a:0.##}")); } return ways;
    }
    private static DigitalResult? Best(IqRecord w, DigitalKnown k, double R, bool found, IEnumerable<(double, string)> l, DigitalKind[] of, double[] shifts, int most)
    {
            double fs = w.SampleRate, T = fs / R; int n = w.Length;
            // every filter, moment and kind at the same time; the choice after that is made in the order of the lists
            var list = l.ToArray(); var all = new (Fitted? V, Func<DigitalResult>? Make)[list.Length * shifts.Length * of.Length]; Parallel.For(0, list.Length, one =>
            {
                var (alpha, name) = list[one];
                var (a, b) = alpha < 0 ? (LowPass(w.I, fs, Math.Min(.49 * fs, 1.1 * R)), LowPass(w.Q, fs, Math.Min(.49 * fs, 1.1 * R))) : Matched(w.I, w.Q, fs, R, alpha); double mean = 0; var p = new double[n]; for (int i = 0; i < n; i++) mean += p[i] = a[i] * a[i] + b[i] * b[i]; mean /= n; for (int i = 0; i < n; i++) p[i] -= mean; var (c, q) = Fast.Tone(p, 2 * Math.PI * R / fs); double tau = -Math.Atan2(-q, c) / (2 * Math.PI) * T;
                Parallel.For(0, shifts.Length, sh => { double t0 = tau + shifts[sh] * T; while (t0 < 2 * T) t0 += T; int m = Math.Min(most, (int)((n - 2 * T - t0) / T)); if (m < Least) return; double[] si = new double[m], sq = new double[m]; for (int i = 0; i < m; i++) (si[i], sq[i]) = (Between(a, t0 + i * T), Between(b, t0 + i * T)); Parallel.For(0, of.Length, o => { var kind = of[o]; if (Fit(si, sq, kind) is { } v) all[(one * shifts.Length + sh) * of.Length + o] = (v, () => Make(w, k, kind, v, si, sq, a, b, t0, T, name, found)); }); });
            });
            var got = new Dictionary<DigitalKind, (double Rms, Func<DigitalResult> Make)>(); for (int i = 0; i < all.Length; i++) if (all[i] is { V: { } v, Make: { } make } && of[i % of.Length] is var kind && (!got.TryGetValue(kind, out var had) || v.Rms < had.Rms * .985)) got[kind] = (v.Rms, make);
            // the simplest kind that is good enough: every point of QPSK is also one of 8-PSK
            foreach (var kind in of) if (got.TryGetValue(kind, out var r) && r.Rms / HalfDistance(kind) < .45)
                {
                    // π/4-DQPSK looks like QPSK with a carrier that is an eighth of the symbol rate higher: the one with its carrier in the middle of the spectrum is right
                    var one = r.Make(); if (kind == DigitalKind.Qpsk && got.TryGetValue(DigitalKind.Pi4Dqpsk, out var p) && p.Rms < 1.5 * r.Rms && p.Make() is var other && Math.Abs(other.Frequency - w.Center) < Math.Abs(one.Frequency - w.Center)) return other; return one;
                }
            return got.Count == 0 ? null : got.MinBy(q => q.Value.Rms / HalfDistance(q.Key)).Value.Make();
    }
    /// <summary>All symbols, once more with the carrier exactly in the middle of the filter. The carrier may also be one step further: then the constellation looks the same, but the filter fits less.</summary>
    private static DigitalResult Finish(IqRecord z, DigitalKnown k, DigitalResult first, bool found)
    {
        if (first.Doubt > .8) return first; double R = first.Rate, step = R / Power(first.Kind), at = first.Frequency, least = first.Error; var way = Ways(k).Where(w => w.Name == first.Filter).ToArray(); double[] steps = [0, -step, step]; var three = new DigitalResult?[3]; Parallel.For(0, 3, i => { double f = first.Frequency + steps[i]; if (Math.Abs(f - z.Center) <= .5 * R) three[i] = Best(Shift(z, f), k, R, found, way, [first.Kind], [0], Some); }); for (int i = 0; i < 3; i++) if (three[i] is { } q && (i == 0 || q.Error < least * .8)) (least, at) = (q.Error, q.Frequency);
        return Best(Shift(z, at), k, R, found, way, [first.Kind], [0, -.04, .04, -.08, .08], int.MaxValue) ?? first;
    }
    private static int Power(DigitalKind k) => k switch { DigitalKind.Bpsk => 2, DigitalKind.Psk8 => 8, _ => 4 };
    private static IqRecord Shift(IqRecord z, double f) { var (a, b) = Fast.Turn(z.I, z.Q, -2 * Math.PI * (f - z.Center) / z.SampleRate); return z with { Center = f, I = a, Q = b }; }
    private sealed record Fitted(double Phase, double Turn, double Gain, double Oi, double Oq, int[] D, double Rms, double Worst, double Magnitude, double Angle);
    /// <summary>The places of the symbols, with an average power of 1.</summary>
    public static (double I, double Q)[] Places(DigitalKind k) => k switch { DigitalKind.Bpsk => [(-1, 0), (1, 0)], DigitalKind.Psk8 => [.. Enumerable.Range(0, 8).Select(i => (Math.Cos(i * Math.PI / 4), Math.Sin(i * Math.PI / 4)))], DigitalKind.Qam16 => Square(4), DigitalKind.Qam64 => Square(8), _ => Square(2) };
    private static (double, double)[] Square(int n) { double s = Math.Sqrt(3.0 / (2 * (n * n - 1))); return [.. Enumerable.Range(0, n * n).Select(i => ((2 * (i / n) - n + 1) * s, (2 * (i % n) - n + 1) * s))]; }
    private static double HalfDistance(DigitalKind k) => k switch { DigitalKind.Bpsk => 1, DigitalKind.Psk8 => Math.Sin(Math.PI / 8), DigitalKind.Qam16 => Math.Sqrt(.1), DigitalKind.Qam64 => Math.Sqrt(1.0 / 42), _ => Math.Sqrt(.5) };
    private static int Nearest(DigitalKind k, double a, double b) { switch (k) { case DigitalKind.Bpsk: return a > 0 ? 1 : 0; case DigitalKind.Psk8: return ((int)Math.Round(Math.Atan2(b, a) / (Math.PI / 4)) + 8) % 8; default: { int n = k == DigitalKind.Qam16 ? 4 : k == DigitalKind.Qam64 ? 8 : 2; double s = Math.Sqrt(3.0 / (2 * (n * n - 1))); int P(double v) => Math.Clamp((int)Math.Round((v / s + n - 1) / 2), 0, n - 1); return P(a) * n + P(b); } } }
    private static Fitted? Fit(double[] si, double[] sq, DigitalKind kind)
    {
        int n = si.Length, m = Power(kind); bool turning = kind == DigitalKind.Pi4Dqpsk, qam = kind is DigitalKind.Qam16 or DigitalKind.Qam64; double[] a = new double[n], b = new double[n]; double power = 0; for (int i = 0; i < n; i++) { var (s, c) = turning ? Math.SinCos(-Math.PI / 4 * (i % 8)) : (0, 1); a[i] = si[i] * c - sq[i] * s; b[i] = si[i] * s + sq[i] * c; power += a[i] * a[i] + b[i] * b[i]; } power /= n; if (!(power > 0)) return null;
        // the m-th power takes the modulation away: what is left is a line at m times the error of the carrier
        int size = Fft.NextPower(4 * n); double[] re = new double[size], im = new double[size]; for (int i = 0; i < n; i++) { double h = Math.Sqrt((a[i] * a[i] + b[i] * b[i]) / power), p = m * Math.Atan2(b[i], a[i]), w = qam ? Math.Min(h * h * h * h, 6) : Math.Min(h, 1.5); re[i] = w * Math.Cos(p); im[i] = w * Math.Sin(p); } double[] zr = re[..n], zi = im[..n]; Fft.Run(re, im); int k = 0; double top = -1; for (int i = 0; i < size; i++) { double v = re[i] * re[i] + im[i] * im[i]; if (v > top) (top, k) = (v, i); }
        double at = (double)(k > size / 2 ? k - size : k) / size; (double P, double Ph) Line(double f) { var (rc, rs) = Fast.Tone(zr, -2 * Math.PI * f); var (ic, si2) = Fast.Tone(zi, -2 * Math.PI * f); double c = rc - si2, s = rs + ic; return (c * c + s * s, Math.Atan2(s, c)); } double lo = at - 1.0 / size, hi = at + 1.0 / size; for (int i = 0; i < 14; i++) { double u = lo + (hi - lo) * .382, v = lo + (hi - lo) * .618; if (Line(u).P > Line(v).P) hi = v; else lo = u; } at = (lo + hi) / 2;
        double turn = 2 * Math.PI * at / m, phase = (Line(at).Ph - (kind is DigitalKind.Bpsk or DigitalKind.Psk8 ? 0 : Math.PI)) / m, gain = Math.Sqrt(power), oi = 0, oq = 0; var place = Places(kind); var d = new int[n]; double rms = 0, worst = 0, mag = 0, ang = 0; for (int round = 0; round < 14; round++)
        {
            // the angle goes on by the same step from symbol to symbol; every 32 symbols it is calculated anew
            bool last = round == 13; var (ts, tc) = Math.SinCos(-turn); double s = 0, c = 0; double sw = 0, swx = 0, swy = 0, swxx = 0, swxy = 0, dot = 0, all = 0, ei = 0, eq = 0; for (int i = 0; i < n; i++)
            {
                if ((i & 31) == 0) (s, c) = Math.SinCos(-(phase + turn * i)); else (s, c) = (s * tc + c * ts, c * tc - s * ts); double u = (a[i] * c - b[i] * s) / gain - oi, v = (a[i] * s + b[i] * c) / gain - oq; int q = d[i] = Nearest(kind, u, v); var (x, y) = place[q]; double w = x * x + y * y, cross = (v * x - u * y) / w; sw += w; swx += w * i; swxx += w * i * i; swy += w * cross; swxy += w * cross * i; dot += u * x + v * y; all += w; ei += u - x; eq += v - y; if (!last) continue; double e = (u - x) * (u - x) + (v - y) * (v - y); rms += e; worst = Math.Max(worst, e); double r = Math.Sqrt(u * u + v * v) - Math.Sqrt(w); mag += r * r; double z = Math.Atan2(v * x - u * y, u * x + v * y); ang += w * z * z;
            }
            if (last) { rms = Math.Sqrt(rms / n); worst = Math.Sqrt(worst); mag = Math.Sqrt(mag / n); ang = Math.Sqrt(ang / all) * 180 / Math.PI; break; } double det = sw * swxx - swx * swx, slope = det > 0 ? (sw * swxy - swx * swy) / det : 0; phase += (swy - slope * swx) / sw; turn += slope; gain *= Math.Clamp(dot / all, .5, 2); if (round > 2) { oi += ei / n; oq += eq / n; }
        }
        return new(phase, turn, gain, oi, oq, d, rms, worst, mag, ang);
    }
    private static DigitalResult Make(IqRecord z, DigitalKnown k, DigitalKind kind, Fitted f, double[] si, double[] sq, double[] a, double[] b, double t0, double T, string filter, bool found)
    {
        int n = si.Length, per = DigitalResult.PerSymbol; bool turning = kind == DigitalKind.Pi4Dqpsk; double more = turning ? 0 : k.Turn * 2 * Math.PI / Turns(kind); (double, double) Set(double x, double y, double at) { double steps = turning ? Math.PI / 4 * at : 0; /* the four places of every second symbol are between those of the others */ var (s, c) = Math.SinCos(more - f.Phase - f.Turn * at - (turning ? steps : 0)); double u = (x * c - y * s) / f.Gain - f.Oi, v = (x * s + y * c) / f.Gain - f.Oq; if (!turning) return (u, v); var (s2, c2) = Math.SinCos(steps); return (u * c2 - v * s2, u * s2 + v * c2); }
        double[] I = new double[n], Q = new double[n]; for (int i = 0; i < n; i++) (I[i], Q[i]) = Set(si[i], sq[i], i); (double[], double[]) Path() { int len = (Math.Min(n, 1500) - 1) * per + 1; double[] pi = new double[len], pq = new double[len]; Parallel.For(0, (len + 1023) / 1024, part => { for (int i = part * 1024; i < Math.Min(len, (part + 1) * 1024); i++) { double at = (double)i / per; (pi[i], pq[i]) = Set(Between(a, t0 + at * T), Between(b, t0 + at * T), at); } }); return (pi, pq); }
        var place = Places(kind); int[] d = f.D; if (k.Turn != 0 && !turning) d = [.. d.Select(q => { var (x, y) = place[q]; var (s, c) = Math.SinCos(more); return Nearest(kind, x * c - y * s, x * s + y * c); })]; int bits = BitsOf(kind); bool change = k.Differential && kind is DigitalKind.Bpsk or DigitalKind.Qpsk or DigitalKind.Psk8 && k.Differential || turning; int[] sym = change ? Changes(kind, d) : [.. d.Select(q => Gray(kind, q))]; double cycles = f.Turn / (2 * Math.PI);
        return new() { Kind = kind, Chosen = k.Kind != 0, Rate = z.SampleRate / T, Clock = found, Filter = filter, BitsPerSymbol = bits, I = I, Q = Q, Ideal = turning ? [.. Enumerable.Range(0, 8).Select(i => (Math.Cos(i * Math.PI / 4), Math.Sin(i * Math.PI / 4)))] : place, Symbols = sym, Bits = Text(sym, bits, k), Error = 100 * f.Rms, WorstError = 100 * f.Worst, MagnitudeError = 100 * f.Magnitude, PhaseError = f.Angle, Origin = 20 * Math.Log10(Math.Max(1e-6, Math.Sqrt(f.Oi * f.Oi + f.Oq * f.Oq))), Frequency = z.Center + cycles * z.SampleRate / T, Doubt = f.Rms / HalfDistance(kind), First = t0 / z.SampleRate, Between = new(Path) };
    }
    // ================================================================== bits
    /// <summary>The number of a place: places beside each other differ in one bit.</summary>
    public static int Gray(DigitalKind k, int place) { static int G(int i) => i ^ (i >> 1); return k switch { DigitalKind.Bpsk => place, DigitalKind.Psk8 => G(place), DigitalKind.Qam16 => G(place / 4) << 2 | G(place % 4), DigitalKind.Qam64 => G(place / 8) << 3 | G(place % 8), _ => place }; }
    /// <summary>The bits that are in the change of the phase. For π/4-DQPSK: +45° = 00, +135° = 01, −135° = 11, −45° = 10.</summary>
    private static int[] Changes(DigitalKind k, int[] d)
    {
        var o = new int[Math.Max(0, d.Length - 1)]; if (k is DigitalKind.Bpsk or DigitalKind.Psk8) { int n = k == DigitalKind.Bpsk ? 2 : 8; for (int i = 0; i < o.Length; i++) { int c = (d[i + 1] - d[i] + n) % n; o[i] = n == 2 ? c : Gray(k, c); } return o; }
        // the four places in the order of their angle: ++ −+ −− +−
        static int Corner(int q) => q switch { 3 => 0, 1 => 1, 0 => 2, _ => 3 }; for (int i = 0; i < o.Length; i++) { int c = (Corner(d[i + 1]) - Corner(d[i]) + 4) % 4; o[i] = c switch { 0 => 0, 1 => 1, 2 => 3, _ => 2 }; } return o;
    }
    private static string Text(int[] d, int bits, DigitalKnown k) { var b = new System.Text.StringBuilder(d.Length * bits); foreach (int s in d) for (int i = bits - 1; i >= 0; i--) b.Append((s >> i & 1) == (k.Invert ? 0 : 1) ? '1' : '0'); return b.ToString(); }

    // ================================================================== filters
    private static double[] LowPass(double[] y, double fs, double limit) => limit >= .49 * fs ? y : IqAnalysis.LowPass(y, fs, limit);
    private static double[] Mean(double[] y, double length) { int w = Math.Max(1, (int)Math.Round(length)) | 1, h = w / 2, n = y.Length; var o = new double[n]; double s = 0; int c = 0; for (int i = 0; i < Math.Min(n, h); i++) { s += y[i]; c++; } for (int i = 0; i < n; i++) { if (i + h < n) { s += y[i + h]; c++; } if (i - h - 1 >= 0) { s -= y[i - h - 1]; c--; } o[i] = s / c; } return o; }
    /// <summary>The root raised cosine filter: together with the same filter in the transmitter the symbols do not disturb each other.</summary>
    private static (double[] A, double[] B) Matched(double[] a, double[]? b, double fs, double rate, double alpha)
    {
        int n = a.Length, m = Fft.NextPower(n + (int)(16 * fs / rate)); double[] re = new double[m], im = new double[m]; double mean = b == null ? a.Average() : 0; for (int i = 0; i < n; i++) (re[i], im[i]) = (a[i] - mean, b?[i] ?? 0); Fft.Run(re, im); double f1 = (1 - alpha) * rate / 2, f2 = (1 + alpha) * rate / 2; for (int i = 0; i < m; i++) { double f = (double)Math.Min(i, m - i) / m * fs, g = f <= f1 ? 1 : f >= f2 ? 0 : Math.Cos(Math.PI / 2 * (f - f1) / (f2 - f1)); re[i] *= g; im[i] *= g; } Fft.Run(re, im, true); return b == null ? ([.. re.AsSpan(0, n).ToArray().Select(v => v + mean)], []) : (re[..n], im[..n]);
    }
    /// <summary>Twice as many samples, with the same content.</summary>
    private static IqRecord Twice(IqRecord r) { int n = r.Length, m = Fft.NextPower(n + 64); double[] re = new double[m], im = new double[m]; r.I.CopyTo(re, 0); r.Q.CopyTo(im, 0); Fft.Run(re, im); double[] a = new double[2 * m], b = new double[2 * m]; for (int i = 0; i < m / 2; i++) { (a[i], b[i]) = (2 * re[i], 2 * im[i]); (a[2 * m - 1 - i], b[2 * m - 1 - i]) = (2 * re[m - 1 - i], 2 * im[m - 1 - i]); } Fft.Run(a, b, true); return r with { SampleRate = 2 * r.SampleRate, I = a[..(2 * n)], Q = b[..(2 * n)] }; }
    /// <summary>The value between two samples.</summary>
    private static double Between(double[] v, double t)
    {
        int k = (int)Math.Floor(t); double q = t - k; if (k < 0 || k >= v.Length - 1) return v[Math.Clamp(k, 0, v.Length - 1)]; if (q < 1e-9) return v[k]; const int side = 8; if (k < side || k >= v.Length - side - 1) return v[k] + q * (v[k + 1] - v[k]); // the sine is ±sin(πq) for all of them, and the square of the cosine is ½ + ½·cos(π(q − j)/8): only one sine and cosine are needed
        var (sq, cq) = Math.SinCos(Math.PI * q / side); double s = 0, w = 0; ref double from = ref v[k + 1 - side]; int wide = System.Numerics.Vector<double>.Count; if (2 * side % wide == 0)
        {
            var vs = System.Numerics.Vector<double>.Zero; var vw = vs; var qv = new System.Numerics.Vector<double>(q); var sv = new System.Numerics.Vector<double>(sq); var cv = new System.Numerics.Vector<double>(cq); for (int j = 0; j < 2 * side; j += wide) { var h = (new System.Numerics.Vector<double>(Signs, j) + cv * new System.Numerics.Vector<double>(Cosines, j) + sv * new System.Numerics.Vector<double>(Sines, j)) / (qv - new System.Numerics.Vector<double>(Taps, j)); vs += h * System.Numerics.Vector.LoadUnsafe(ref from, (nuint)j); vw += h; }
            return System.Numerics.Vector.Sum(vs) / System.Numerics.Vector.Sum(vw);
        }
        for (int j = 0; j < 2 * side; j++) { double h = (Signs[j] + cq * Cosines[j] + sq * Sines[j]) / (q - Taps[j]); s += h * v[k + 1 - side + j]; w += h; } return s / w;
    }
    // for the 16 neighbors j = −7 to 8: j, the sign, and the sign times the cosine and the sine of πj/8
    private static readonly double[] Taps = [.. Enumerable.Range(-7, 16).Select(j => (double)j)], Signs = [.. Taps.Select(j => (int)j % 2 == 0 ? 1.0 : -1)], Cosines = [.. Taps.Select((j, i) => Signs[i] * Math.Cos(Math.PI * j / 8))], Sines = [.. Taps.Select((j, i) => Signs[i] * Math.Sin(Math.PI * j / 8))];
}
