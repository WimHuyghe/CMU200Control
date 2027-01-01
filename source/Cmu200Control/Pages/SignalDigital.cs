// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Dsp;

namespace Cmu200.App.Pages;

/// <summary>The digital modulation of the present record. The demodulation runs beside the window: the last result stays visible until the next one is ready.</summary>
public sealed class DigitalNow(MainWindow w)
{
    public DigitalResult? Result { get; private set; } public string Problem { get; private set; } = "Press Run"; /// <summary>The record that the result belongs to.</summary>
    public SignalResult? Of { get; private set; } public bool Busy { get; private set; }
    /// <summary>Starts the demodulation of this record, unless it is done or another one is running (then the newest record comes after it).</summary>
    /// <param name="shown">False: only for the kind of the signal. Then three times per second is enough while records come in.</param>
    public void Look(SignalResult s, bool shown = true)
    {
        if (ReferenceEquals(Of, s)) return; if (s.DigitalDone) { Of = s; _last = Environment.TickCount64; (Result, Problem) = s.Digital; Changed?.Invoke(); return; } if (Busy || !shown && w.Running && Environment.TickCount64 - _last < 330) return; Busy = true; _last = Environment.TickCount64;
        Task.Run(() => s.Digital).ContinueWith(_ => w.Dispatcher.BeginInvoke(() => { Busy = false; if (w.Running || ReferenceEquals(w.Data.Signal, s)) { Of = s; (Result, Problem) = s.Digital; Changed?.Invoke(); } Name(s); w.Touch(); w.TouchResults(); }));
    }
    /// <summary>The records of the last 1.5 seconds that came while the symbols were still searched get the same name, as the plots do.</summary>
    private void Name(SignalResult s)
    {
        if (s.Digital.Result is not { Doubt: < .35 } d || !SignalAnalysis.MayBeDigital(s.Report)) return; string was = s.Report.Present ? SignalAnalysis.Name(s.Report) : "only noise", now = SignalAnalysis.Name(SignalAnalysis.With(s.Report, d)); var l = w.Data.Memory.All;
        for (int i = l.Count - 1; i >= 0 && (s.Whole.Time - l[i].Time).TotalSeconds < 1.5; i--) if (l[i].Kind == was && l[i].Center == s.Whole.Center && l[i].SampleRate == s.Whole.SampleRate && Math.Abs(l[i].Average - s.Average) < Near) l[i].Kind = now;
    }
    /// <summary>Two records with a larger difference in level (dB) are not the same signal.</summary>
    private const double Near = 6;
    private long _last; private (SignalResult S, DigitalResult D, SignalReport R)? _with;
    /// <summary>What this signal is. When its symbols are known, its kind is the digital modulation. While records come in, a result of up to 1.5 seconds ago with the same settings counts too: it takes some time to find the symbols.</summary>
    public SignalReport Report(SignalResult s)
    {
        var r = s.Report; if (!SignalAnalysis.MayBeDigital(r)) return r; var d = s.DigitalDone ? s.Digital.Result : w.Running && Of is { } o && Math.Abs((o.Whole.Time - s.Whole.Time).TotalSeconds) < 1.5 && o.Whole.Center == s.Whole.Center && o.Whole.SampleRate == s.Whole.SampleRate && o.Report.Present == r.Present && Math.Abs(o.Average - s.Average) < Near /* not the noise after a burst */ ? Result : null;
        if (d is not { Doubt: < .35 }) return r; if (_with is { } had && ReferenceEquals(had.S, s) && ReferenceEquals(had.D, d)) return had.R; var q = SignalAnalysis.With(r, d); _with = (s, d, q); return q;
    }
    public void Clear() { Of = null; Result = null; Problem = "Press Run"; } public event Action? Changed;
}

/// <summary>The views of a digital signal: constellation, eye diagram, bits and results.</summary>
public static class DigitalViews
{
    public static readonly SignalView[] All = [SignalView.Symbols, SignalView.Eye, SignalView.Digital, SignalView.Bits]; public static bool Is(SignalView v) => v is SignalView.Symbols or SignalView.Eye or SignalView.EyeQ or SignalView.Bits or SignalView.Digital;
    private const string Blue = SpectrumPage.LiveColor, Orange = "#F2A33A", Mark = "#EF4444";
    private static string Hz(double f, int digits = 6) => Eng.Neat(f, "Hz", digits); private static string Bd(double f, int digits = 7) => Hz(f, digits).Replace("Hz", "Bd");
    /// <summary>The card with the settings.</summary>
    public static Border Card(MainWindow w, Action views, Func<DigitalResult?> now)
    {
        var u = w.Ui; var f = new Fields(() => { w.Data.AgainSignal(); w.Touch(); w.SaveSoon(); }); const string help = "digital modulation"; ValueBox Rate() { var b = f.Value("Bd", () => u.Digital.Rate, v => u.Digital.Rate = v, 0, 4e6, "Symbols per second. Empty or 0 = the program finds it in the signal. Type it when the rate is known: then short records and weak signals work too.", help, 8); b.Unknown = "automatic"; b.Refresh(true); return b; }
        var kind = f.List(() => [.. Digital.Names.Select(n => (n.K, n.Name, n.K == 0 && u.Digital.Kind == 0 && now() is { } r ? Digital.Name(r.Kind) : ""))], () => u.Digital.Kind, v => { u.Digital.Kind = v; u.Digital.Turn = 0; }, "The digital modulation. Automatic: the program tries them all and takes the simplest one that fits.\nThe bandwidth of the record must be 2 to 10 times the symbol rate, with some hundreds of symbols in the record.", help); var filter = f.List(() => [(SymbolFilter.Automatic, "Automatic", u.Digital.Filter == 0 && now() is { } r ? r.Filter : ""), (SymbolFilter.None, "None", "low-pass only"), (SymbolFilter.RootCosine, "Root raised cosine", "")], () => u.Digital.Filter, v => u.Digital.Filter = v, "The filter of the receiver. Most systems with PSK and QAM share a raised cosine filter between transmitter and receiver: with the right roll-off the points of the constellation are small.", help);
        var roll = f.Value("", () => u.Digital.RollOff, v => u.Digital.RollOff = v, .05, 1, "The roll-off of the filter: 0.2 to 0.5 is usual", help, 3); var row = UiBuild.Rows(("Roll-off", roll)); f.Also(() => row.Visibility = u.Digital.Filter == SymbolFilter.RootCosine ? Visibility.Visible : Visibility.Collapsed);
        var turn = f.List(() => [.. Enumerable.Range(0, Math.Max(1, Digital.Turns(now()?.Kind ?? u.Digital.Kind))).Select(i => (i, $"{i * 360 / Math.Max(1, Digital.Turns(now()?.Kind ?? u.Digital.Kind))}°", ""))], () => Math.Min(u.Digital.Turn, Math.Max(1, Digital.Turns(now()?.Kind ?? u.Digital.Kind)) - 1), v => u.Digital.Turn = v, "Nobody can see in a constellation which way up it is: turn it until the known bits (for example a sync word) are right. With differential coding this makes no difference.", help);
        // a constellation that looks the same only one way up cannot be turned, and only phases can be differential
        var turned = UiBuild.Rows(("Turned by", turn)); CheckBox change = null!; DigitalKind Kind_() => u.Digital.Kind == 0 ? now()?.Kind ?? 0 : u.Digital.Kind; f.Also(() => turned.Visibility = Digital.Turns(Kind_()) > 1 ? Visibility.Visible : Visibility.Collapsed); void Diff() => change.Visibility = Kind_() is DigitalKind.Automatic or DigitalKind.Bpsk or DigitalKind.Qpsk or DigitalKind.Psk8 ? Visibility.Visible : Visibility.Collapsed;
        var first = f.Value("", () => u.Digital.First, v => u.Digital.First = (int)Math.Round(v), 0, 4096, "So many bits are left out at the start of the table, to get the bytes at their right place", help, 5);
        var show = UiKit.IconButton("\uE9D2", "Digital views: the four plots show the constellation, the eye diagram, the results and the bits. Once more: back to what they showed before.", views).Help(help);
        var card = UiBuild.Card("Digital modulation", UiBuild.Stack(UiBuild.Rows(("Kind", kind), ("Symbol rate", Rate()), ("Filter", filter)), row, turned, UiBuild.Rows(("Bits from", first)), change = f.Check("Differential: the change counts", () => u.Digital.Differential, v => u.Digital.Differential = v, "The bits are in the change from one symbol to the next one (DBPSK, DQPSK, D8PSK). π/4-DQPSK is always differential.", help).Top(4), f.Check("Inverted bits", () => u.Digital.Invert, v => u.Digital.Invert = v, "0 becomes 1 and 1 becomes 0, for example when the higher frequency is a 0", help)), "\uE943", show).Help(help); f.Also(Diff); card.Tag = f; return card;
    }
    public static List<string[]> Rows(DigitalResult r, LevelUnit unit)
    {
        var l = new List<string[]>(); void R(string a, string b, string c = "") => l.Add([a, b, c]); string P(double v) => $"{Units.F(v, "0.0")} %"; R("Kind", Digital.Name(r.Kind), r.Chosen ? "as chosen" : "found from the record"); R("Certainty", r.Doubt < .2 ? "High" : r.Doubt < .35 ? "Medium" : "Low", r.Doubt < .2 ? "the symbols are close to their places" : r.Doubt < .35 ? "the symbols are spread: some bits can be wrong" : "the symbols are everywhere: another kind, rate or filter may fit better");
        R("Symbol rate", Bd(r.Rate), r.Clock ? "measured" : "as typed; no clock was found in the signal"); if (r.BitsPerSymbol > 1) R("Bit rate", Hz(r.Rate * r.BitsPerSymbol, 7).Replace("Hz", "bit/s"), $"{r.BitsPerSymbol} bits in every symbol"); R("Carrier", Hz(r.Frequency, 10), r.Kind is DigitalKind.Fsk2 or DigitalKind.Fsk4 ? "the middle of the frequencies" : "");
        if (r.Linear) { R("EVM", P(r.Error), "error vector, rms, against the average amplitude"); R("EVM peak", P(r.WorstError), "the worst symbol"); R("Magnitude error", P(r.MagnitudeError), "rms"); R("Phase error", $"{Units.F(r.PhaseError, "0.0")}°", "rms"); R("MER", $"{Units.F(r.Mer, "0.0")} dB", "modulation error ratio"); R("Origin offset", $"{Units.F(r.Origin, "0")} dB", "rest of the carrier, against the average amplitude"); }
        else if (r.Kind == DigitalKind.Ook) { R("Level while on", Levels.Text(r.OnLevel, unit)); R("On to off", $"{Units.F(r.OnLevel - r.OffLevel, "0.0")} dB", "the off level is not below the noise of the record"); R("Error", P(r.Error), "of the level at the symbols, rms, against the level while on"); R("Longest pause", Longest(r) is var p ? $"{p} symbols" : "", $"{Eng.Neat(p / r.Rate, "s", 4)}"); }
        else { R("Deviation", Hz(r.Deviation, 5), "of the outermost symbols"); R("Modulation index", Units.Digits(2 * r.Deviation / r.Rate / (r.Kind == DigitalKind.Fsk4 ? 3 : 1), 3), "distance of the frequencies against the symbol rate; 0.5 = MSK"); R("FSK error", P(r.Error), "of the frequency at the symbols, rms, against the deviation"); R("Error peak", P(r.WorstError), "the worst symbol"); }
        if (!double.IsNaN(r.BandwidthTime)) R("Gaussian filter", $"BT ≈ {Units.F(r.BandwidthTime, "0.0#")}", "of the transmitter; its effect is taken out of the error and the deviation"); R("Filter", r.Filter, "of this receiver"); R("Symbols", $"{r.Symbols.Length}", $"{r.Bits.Length} bits, {Eng.Neat(r.Symbols.Length / r.Rate, "s", 4)}"); return l;
    }
    /// <summary>The large results at the top as long as a digital view is open.</summary>
    public static TileData[] Tiles(DigitalResult r, SignalResult s, LevelUnit unit)
    {
        const string help = "digital modulation"; var (f, fu) = SpectrumPage.Split(Math.Round(r.Frequency, 1), 11); var (p, pu) = Levels.Split(s.Average, unit); string rate = Bd(r.Rate, 6), dev = Hz(r.Deviation, 4); int i = rate.LastIndexOf(' '), k = dev.LastIndexOf(' '); double off = r.Frequency - s.Whole.Center; bool fsk = r.Kind is DigitalKind.Fsk2 or DigitalKind.Fsk4; string kind = Short(r.Kind);
        return [new("Modulation", kind, "", $"{(r.Chosen ? "chosen" : "found")}, certainty {(r.Doubt < .2 ? "high" : r.Doubt < .35 ? "medium" : "low")}", r.Doubt < .2 ? "TextPrimary" : "WarningBrush", help), new("Frequency", f, fu, $"{(off < 0 ? "−" : "+")}{Hz(Math.Round(Math.Abs(off), 1), 5)} from the center", Help: "tile:carrier"), new("Power", p, pu, $"average in {Hz(s.Whole.Bandwidth, 3)}", Help: "tile:signal power"), new("Symbol rate", rate[..i], rate[(i + 1)..], r.BitsPerSymbol > 1 ? $"{Hz(r.Rate * r.BitsPerSymbol, 6).Replace("Hz", "bit/s")}, {r.BitsPerSymbol} bits per symbol" : "1 bit per symbol", Help: help), r.Linear ? new("EVM", Units.F(r.Error, "0.0"), "%", $"peak {Units.F(r.WorstError, "0.0")} %, MER {Units.F(r.Mer, "0.0")} dB", Help: help) : new(fsk ? "FSK error" : "Error", Units.F(r.Error, "0.0"), "%", $"peak {Units.F(r.WorstError, "0.0")} %", Help: help), fsk ? new("Deviation", dev[..k], dev[(k + 1)..], "of the outermost symbols", Help: help) : r.Linear ? new("Phase error", Units.F(r.PhaseError, "0.0"), "°", $"magnitude error {Units.F(r.MagnitudeError, "0.0")} %", Help: help) : new("On to off", Units.F(r.OnLevel - r.OffLevel, "0.0"), "dB", $"on: {Levels.Text(r.OnLevel, unit)}", Help: help)];
    }
    public static string Short(DigitalKind k) => k switch { DigitalKind.Fsk2 => "2-FSK", DigitalKind.Ook => "OOK", _ => Digital.Name(k) };
    private static int Longest(DigitalResult r) { int most = 0, n = 0; foreach (int s in r.Symbols) { n = s == 0 ? n + 1 : 0; most = Math.Max(most, n); } return most; }
    public static string?[] Brushes(DigitalResult r) => [null, r.Doubt < .2 ? "OnBrush" : "WarningBrush"];
    public static readonly string[] BitHeads = ["From bit", "Bits", "Hex", "Text"];
    /// <summary>Four bytes in every row, also as hexadecimal numbers and as characters.</summary>
    public static List<string[]> BitRows(DigitalResult r, int first)
    {
        var l = new List<string[]>(); string b = first < r.Bits.Length ? r.Bits[first..] : ""; for (int i = 0; i < b.Length && l.Count < 1500; i += 32) { string part = b.Substring(i, Math.Min(32, b.Length - i)); string[] bytes = [.. part.Chunk(8).Select(c => new string(c))]; l.Add([$"{first + i}", string.Join(' ', bytes), string.Join(' ', bytes.Where(q => q.Length == 8).Select(q => Convert.ToByte(q, 2).ToString("X2"))), string.Concat(bytes.Where(q => q.Length == 8).Select(q => (char)Convert.ToByte(q, 2) is >= ' ' and <= '~' and var c ? c : '·'))]); } return l;
    }
    /// <summary>The symbols: for PSK and QAM in the plane of I and Q, for FSK and on-off keying one after the other.</summary>
    public static PointPlot.Data Symbols(DigitalResult r)
    {
        if (r.Linear) { double m = Math.Max(r.Ideal.Max(p => Math.Max(Math.Abs(p.I), Math.Abs(p.Q))) * 1.25, Math.Min(2.5, r.I.Concat(r.Q).Concat(r.PathI).Concat(r.PathQ).Where(double.IsFinite).Select(Math.Abs).DefaultIfEmpty(1).Max() * 1.06)); return new([new("Path", r.PathI, r.PathQ, "#94A3B8", true, .22, 1), new("Symbols", r.I, r.Q, Blue, Alpha: .75, Size: 4.5f), new("Ideal", [.. r.Ideal.Select(p => p.I)], [.. r.Ideal.Select(p => p.Q)], Mark, Size: 13, Rings: true)], "I", "", "Q", "", (-m, m, -m, m), true); }
        int n = r.I.Length; bool ook = r.Kind == DigitalKind.Ook; double lo = Math.Min(r.I.Min(), r.Ideal.Min(p => p.I)), hi = Math.Max(r.I.Max(), r.Ideal.Max(p => p.I)), more = .12 * (hi - lo); var ideal = r.Ideal.SelectMany(p => new[] { (0.0, p.I), (n, p.I), (double.NaN, double.NaN) }).ToArray();
        return new([new("Ideal", [.. ideal.Select(p => p.Item1)], [.. ideal.Select(p => p.Item2)], Mark, true, .8, 1.4f), new("Symbols", [.. Enumerable.Range(0, n).Select(i => i + .5)], r.I, Blue, Alpha: .85, Size: 4.5f)], "Symbol", "", ook ? "Level, on = 1" : "From the middle", ook ? "" : "Hz", (0, n, lo - more, hi + more));
    }
    /// <summary>The eye diagram: two symbols of the signal, all on top of each other. The symbol is at 0.</summary>
    public static PointPlot.Data? Eye(DigitalResult r, bool q)
    {
        if (q && !r.Linear) return null; const int per = DigitalResult.PerSymbol; (double[], double[]) Lay(double[] p) { int n = Math.Min(400, (p.Length - 1) / per - 1); var x = new List<double>(); var y = new List<double>(); for (int s = 1; s <= n; s++) { for (int i = -per; i <= per; i++) { x.Add((double)i / per); y.Add(p[s * per + i]); } x.Add(double.NaN); y.Add(double.NaN); } return ([.. x], [.. y]); }
        var (x, a) = Lay(q ? r.PathQ : r.PathI); var l = new List<PointPlot.Layer> { new(q ? "Q" : r.Linear ? "I" : "Eye", x, a, q ? Orange : Blue, true, .3, 1.3f, Layers: 40) }; double lo = a.Where(double.IsFinite).DefaultIfEmpty(0).Min(), hi = a.Where(double.IsFinite).DefaultIfEmpty(1).Max();
        double more = .06 * (hi - lo); l.Add(new("Symbol", [0, 0], [lo - more, hi + more], "#94A3B8", true, .9, 1.2f)); return new(l, "Symbols", "", r.Linear ? q ? "Q" : "I" : r.Kind == DigitalKind.Ook ? "Level, on = 1" : "From the middle", r.Linear || r.Kind == DigitalKind.Ook ? "" : "Hz", (-1, 1, lo - more, hi + more));
    }
}
