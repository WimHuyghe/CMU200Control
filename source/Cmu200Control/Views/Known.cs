// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Controls;
using Cmu200.Core.Dsp;

namespace Cmu200.App.Views;

/// <summary>What the user knows about a device or a signal, and the table with what the analysis found: used by the pages and by the wizards.</summary>
public static class Known
{
    public static readonly double[] Edges = [.5, 1, 3, 6, 10, 20, 40, 60];
    private static string Hz(double f, int digits = 6) => double.IsNaN(f) ? "–" : Eng.Neat(f, "Hz", digits); private static string Db(double v, string f = "0.00") => double.IsNaN(v) ? "–" : Units.F(v, f) + " dB";
    /// <summary>A number that may be left open: 0 is shown as "not known".</summary>
    private static ValueBox Open(Fields f, Func<double> get, Action<double> set, double max, string tip, string help, int digits = 9) { var b = f.Value("Hz", get, set, 0, max, tip + "\nEmpty or 0 = not known.", help, digits); b.Unknown = "not known"; b.Refresh(true); return b; }

    // ================================================================== match
    /// <summary>The rows for a return loss curve: the page Response and the wizard show the same.</summary>
    public static List<string[]> Match(MatchResult m, double[] x, double[] directivity, string band, double limit)
    {
        var l = new List<string[]>(); void R(string a, string b, string c) => l.Add([a, b, c]); double v = m.Value, d = directivity[m.Best], f = x[m.Best]; string most = m.AtLeast ? "at most " : "";
        R("Best match", $"{(m.AtLeast ? "at least " : "")}{Db(v)} at {Hz(f)}", $"VSWR {most}{ResponseAnalysis.Vswr(v):0.00}, {most}{Units.F(100 * Math.Pow(10, -v / 10), "0.0#")} % of the power comes back");
        double a = x[m.Low], b = x[m.High], part = 200 * (b - a) / (a + b); string poor = m.PoorBelow && m.PoorAbove ? $"below {Hz(a)} and above {Hz(b)}" : m.PoorBelow ? $"below {Hz(a)}" : m.PoorAbove ? $"above {Hz(b)}" : "";
        R(band, m.Reaches ? $"{Hz(a)} to {Hz(b)}" : "–", !m.Reaches ? $"the return loss does not reach {Units.F(limit, "0.#")} dB" : $"width {Hz(b - a)}{(part < 100 ? $", {part:0.0} % of the frequency" : "")}{(poor.Length > 0 ? $"; {poor} the bridge is not good enough to tell" : "")}"); R("Loss by mismatch", $"{most}{Db(ResponseAnalysis.MismatchLoss(v), "0.000")}", "at the best frequency"); var (low, high) = ResponseAnalysis.ImpedanceLimits(v, m.AtLeast ? double.NaN : d); R("Impedance |Z|", $"{Eng.Neat(low, "Ω", 3)} to {Eng.Neat(high, "Ω", 3)}", "at the best frequency; only these limits are known, because the unit measures no phase"); if (double.IsNaN(d)) return l;
        R("Directivity of the bridge", Db(d, "0.0"), m.AtLeast ? "the match is as good as the bridge can show; the real value can be better" : $"possible error of the best value: ±{Units.F(ResponseAnalysis.DirectivityError(v, d), "0.0")} dB");
        R("Directivity of 20 dB or more", m.From < 0 ? "–" : m.From == 0 && m.To == x.Length - 1 ? "in the whole sweep" : $"{Hz(x[m.From])} to {Hz(x[m.To])}", m.From == 0 && m.To == x.Length - 1 ? "" : "elsewhere the values are only an indication"); return l;
    }

    // ================================================================== device
    public static FrameworkElement Device(Fields f, Func<DeviceKnown> k, Action? sweep, string help, Func<string>? found = null)
    {
        var center = Open(f, () => k().Frequency, v => k().Frequency = v, 2.7e9, "Band-pass and notch: the center. Low-pass and high-pass: the edge. Cable, attenuator, amplifier: the frequency where it is used.\nThe analysis looks there, also when the curve has a higher point somewhere else.", help); FrameworkElement place = center;
        if (sweep != null) { var go = UiKit.IconButton("\uE9A6", "Sweep around the expected frequency: sets start and stop so that this device fits in", sweep).Help(help); f.Also(() => go.IsEnabled = k().Frequency > 0); place = Dialogs.Beside(center, go); }
        return UiBuild.Rows(("Device", f.List(() => [.. Enum.GetValues<DeviceKind>().Select(q => (q, DeviceAnalysis.Name(q), q == default && k().Kind == default ? found?.Invoke() ?? "" : ""))], () => k().Kind, v => k().Kind = v, "What is measured. Automatic: the program looks at the shape of the curve.", help)), ("Known frequency", place), ("Known bandwidth", Open(f, () => k().Bandwidth, v => k().Bandwidth = v, 2.7e9, "The expected bandwidth: the analysis tells how well the measured one agrees", help, 6)), ("Edges at", f.Combo(Edges.Select(e => (e, $"−{e:0.#} dB")), () => k().Edge, v => k().Edge = v, "The level against the highest gain where the bandwidth is measured: usually −3 dB, for some filters −1 or −6 dB", help)));
    }
    /// <summary>The reason stands beside the certainty: nobody has to look for it at the end of the table.</summary>
    private static string Why(IEnumerable<Check> checks) { var l = checks.Where(c => !c.Ok).Select(c => c.Text).ToList(); return l.Count == 0 ? "all checks are good" : l.Count == 1 ? l[0] : $"{l[0]} (and {l.Count - 1} more, see below)"; }
    public static List<string[]> Rows(DeviceResult r, DeviceKnown k, Func<double, double?>? hidden = null)
    {
        var l = new List<string[]>(); void R(string a, string b, string c = "") => l.Add([a, b, c]); string e = $"at −{r.Edge:0.#} dB"; R("Kind", r.KindText, r.Chosen ? "as chosen" : r.Others.Count > 0 ? "found from the shape; with more than one pass band" : "found from the shape of the curve"); R("Certainty", r.Certainty.ToString(), Why(r.Checks)); bool gain = r.Reference > .3;
        if (r.Kind == DeviceKind.Flat) { R(r.Mean > 0 ? "Average gain" : "Average loss", Db(Math.Abs(r.Mean))); R("Highest and lowest point", $"{Db(r.Attenuation)} apart", $"slope {Units.F(r.Slope, "0.00")} dB per GHz"); } else R(gain ? "Highest gain" : "Smallest loss", Db(Math.Abs(r.Reference)), r.Kind == DeviceKind.Notch ? "beside the notch" : $"at {Hz(r.ReferenceAt)}");
        if (!double.IsNaN(r.AtKnown)) R($"{(r.AtKnown > 0 ? "Gain" : "Loss")} at {Hz(k.Frequency)}", Db(Math.Abs(r.AtKnown)), "the expected frequency");
        if (r.Kind is DeviceKind.LowPass or DeviceKind.HighPass) { if (r.Kind == DeviceKind.LowPass) R("Upper edge", Hz(r.High), e); else R("Lower edge", Hz(r.Low), e); R("Slope beyond the edge", Steep(r), double.IsNaN(r.Steepness) ? r.SteepWhy : $"{Units.F(r.PerDecade, "0")} dB/decade, from −{r.SteepFrom:0.#} to −{r.SteepTo:0.#} dB; {(r.SteepLeast ? "too few points: use a narrower sweep" : $"like a filter of order {r.Order}")}"); } else if (r.Kind != DeviceKind.Flat) { R("Bandwidth", Hz(r.Bandwidth), double.IsNaN(r.Q) ? e : $"{e}, Q {Units.F(r.Q, "0.#")}"); R("Center", Hz(r.Center)); string Too((double From, double To)? z) => z is { } v ? $"{e}; behind a dip it is above it again, {Hz(v.From, 4)} to {Hz(v.To, 4)}" : e; R("Lower edge", Hz(r.Low), Too(r.AgainBelow)); R("Upper edge", Hz(r.High), Too(r.AgainAbove)); if (!double.IsNaN(r.Bandwidth60)) R("Bandwidth at −60 dB", Hz(r.Bandwidth60), $"shape factor {Units.F(r.Bandwidth60 / r.Bandwidth, "0.0")}"); }
        if (r.Kind == DeviceKind.Flat) R("Ripple", Db(r.Ripple), "largest difference from a smooth loss"); else if (r.Kind == DeviceKind.Notch) R("Depth", Db(r.Attenuation, "0.0"), $"at {Hz(r.Center)}"); else { R("Ripple in the pass band", Db(r.Ripple), "the middle 80 % of the pass band"); R("Largest attenuation", Db(r.Attenuation, "0.0"), "against the highest point of the pass band"); }
        l.AddRange(r.Others.Select(o => new[] { "Also passes", double.IsNaN(o.Low) ? $"below {Hz(o.High)}" : double.IsNaN(o.High) ? $"above {Hz(o.Low)}" : $"{Hz(o.Low)} to {Hz(o.High)}", $"{(o.Best > .3 ? "gain" : "loss")} {Db(Math.Abs(o.Best))} at {Hz(o.BestAt)}; in between {(hidden?.Invoke(o.DipAt) is { } lim ? $"below {Db(lim, "0.0")}" : $"down to {Db(o.Dip)}")} at {Hz(o.DipAt)}" })); l.AddRange(Checks(r.Checks)); return l;
    }
    public const string Good = "Agrees", Bad = "Look at this";
    /// <summary>The slope of a low-pass or high-pass filter.</summary>
    public static string Steep(DeviceResult r) => double.IsNaN(r.Steepness) ? "–" : $"{(r.SteepLeast ? "more than " : "")}{Units.F(r.Steepness, r.Steepness < 100 ? "0.0" : "0")} dB/octave";
    private static IEnumerable<string[]> Checks(IEnumerable<Check> l) => l.Select(c => new[] { "Check", c.Ok ? Good : Bad, c.Text });
    /// <summary>The colors of the rows: checks that failed stand out.</summary>
    public static string?[] Brushes(IEnumerable<string[]> rows) => [.. rows.Select(r => r[0] == "Check" ? r[1] == Good ? "TextSecondary" : "WarningBrush" : r[0] == "Certainty" ? r[1] == "High" ? "OnBrush" : "WarningBrush" : null)];
    public static void Set(ResultTable t, List<string[]> rows) => t.Set(["Result", "Value", "Remark"], rows, Brushes(rows));

    // ================================================================== signal
    public static readonly string[] Heads = ["Result", "Value", "Remark"];
    public static FrameworkElement Signal(Fields f, Func<SignalKnown> k, Action<double> center, string help, Func<string>? found = null) => UiBuild.Rows(
        ("Analyze as", f.List(() => [.. Enum.GetValues<SignalKind>().Select(q => (q, SignalAnalysis.Name(q), q == default && k().Kind == default ? found?.Invoke() ?? "" : ""))], () => k().Kind, v => k().Kind = v, "The kind of signal. Automatic: the program finds out what it is.\nWith a chosen kind the values of that kind are measured, and the checks tell whether the signal looks like it.\nThe two plots in the middle change to the views that belong to the chosen kind.", help)),
        ("Known frequency", Open(f, () => k().Frequency, v => { k().Frequency = Math.Round(v); if (v > 0) center(Math.Round(v)); }, 2.7e9, "The frequency where the signal should be: the center of the record goes there, only a signal near it is analyzed, and its error is shown", help, 10)),
        ("Known bandwidth", Open(f, () => k().Bandwidth, v => k().Bandwidth = v, 5e6, "The expected bandwidth of the signal: everything beside it is filtered away", help, 6)),
        ("Known rate", Open(f, () => k().Rate, v => k().Rate = v, 5e6, "The expected modulation frequency, symbol rate or repetition rate, to compare with the measured one", help, 6)));
    public static string Text(Finding f)
    {
        double v = f.Value; if (double.IsNaN(v)) return "–"; string s(string u) => Eng.Neat(v, u, f.Digits); return f.Unit switch { "Hz" or "s" => s(f.Unit), "Bd" => s("Hz").Replace("Hz", "Bd"), "dB" or "dBm" or "dBm/Hz" => $"{Units.F(v, "0.0#")} {f.Unit}", "%" => $"{Units.Digits(v, f.Digits)} %", "" => Units.Digits(v, f.Digits), _ => $"{Units.Digits(v, f.Digits)} {f.Unit}" };
    }
    public static List<string[]> Rows(SignalReport r, SignalKnown k, LevelUnit unit)
    {
        var l = new List<string[]>(); if (!r.Present && r.Findings.Count == 0) { l.AddRange(Checks(r.Checks)); return l; } l.Add(["Kind", SignalAnalysis.Name(r), r.Chosen ? "as chosen" : r.Digital != null ? "digital modulation, found from the record" : "found from the record"]); l.Add(["Certainty", r.Certainty.ToString(), Why(r.Checks)]); l.Add(["Frequency", Hz(r.Frequency, 10), k.Frequency > 0 ? $"{(r.Frequency < k.Frequency ? "−" : "+")}{Hz(Math.Abs(r.Frequency - k.Frequency), 4)} from the expected frequency" : ""]); l.Add(["Power", Levels.Text(r.Power, unit), "average, only this signal"]); l.AddRange(r.Findings.Select(f => new[] { f.Name, Text(f), f.Remark })); l.AddRange(Checks(r.Checks)); return l;
    }
    /// <summary>The three most important values of every kind.</summary>
    public static string[] Chief(SignalReport r) => r.Digital is not { } d ? Chief(r.Kind) : d.Linear ? ["Symbol rate", "EVM", "Occupied bandwidth"] : d.Kind == DigitalKind.Ook ? ["Symbol rate", "On to off", "Occupied bandwidth"] : ["Deviation", "Symbol rate", "Modulation index"];
    public static string[] Chief(SignalKind k) => k switch { SignalKind.Carrier => ["Residual FM", "Residual AM", "Signal to noise"], SignalKind.Am => ["Modulation depth", "Modulation frequency", "SINAD"], SignalKind.Fm => ["Deviation", "Modulation frequency", "SINAD"], SignalKind.Pm => ["Phase deviation", "Modulation frequency", "SINAD"], SignalKind.Fsk => ["Deviation", "Symbol rate", "Modulation index"], SignalKind.Pulses => ["Pulse width", "Repetition rate", "Duty cycle"], SignalKind.TwoTones => ["Distance", "Difference in level", "Third order products"], _ => ["Occupied bandwidth", "Power density", "Peak to average"] };
    /// <summary>The two views of the page Signal that show most about this kind.</summary>
    public static (SignalView, SignalView) Views(SignalKind k) => k switch { SignalKind.Am => (SignalView.Am, SignalView.Audio), SignalKind.Fm => (SignalView.Fm, SignalView.Audio), SignalKind.Pm => (SignalView.Pm, SignalView.Audio), SignalKind.Fsk => (SignalView.Frequency, SignalView.Constellation), SignalKind.Pulses => (SignalView.Level, SignalView.Pulses), SignalKind.TwoTones => (SignalView.Level, SignalView.Ccdf), SignalKind.Wideband => (SignalView.Spectrogram, SignalView.Ccdf), SignalKind.Carrier => (SignalView.Frequency, SignalView.Phase), _ => (SignalView.Level, SignalView.Frequency) };
}
