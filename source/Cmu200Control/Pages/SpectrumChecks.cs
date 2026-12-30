// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Pages;

/// <summary>Is this line real? The spectrum is measured with more attenuation, and the lines that change with it are made by the receiver.</summary>
public sealed partial class SpectrumPage
{
    private LineCheck? _check; private string _checkedAt = ""; private CancellationTokenSource? _checkStop; private ToggleButton? _checkGo; private Button? _checkClear; private readonly TextBlock _checkText = UiKit.Colored("", "TextSecondary", 12.5);
    /// <summary>Lines of the receiver have this color in the plot.</summary>
    public const string NotReal = "#94A3B8"; public ToggleButton? CheckButton => _checkGo; public LineCheck? Checked => _check; public string CheckText => _checkText.Text; public ResultTable PeakTable => _tPeak;
    private FrameworkElement CheckRow()
    {
        _checkGo = UiKit.Toggle("\uE9D5", "Is this line real? Measures the present span three times: as it is, with about 10 dB more attenuation at the input, and once more as it is. A real signal keeps its level. A line that the receiver makes itself (harmonics and intermodulation of strong signals) changes: it gets a gray mark in the plot, and the remark in the table tells it.\nAn image frequency keeps its level too, so this check does not find it.\nA click while it measures: stops it.", false, on => { _ = CheckLines(); }, "Check the lines", "ModeToggle").Help("check lines");
        _checkGo.Margin = new Thickness(0, 0, 4, 0); _checkClear = UiKit.IconButton("\uE74D", "Clear: removes the result of the check", () => { _check = null; LookCheck(); Show(); }).Help("check lines"); LookCheck(); var row = UiBuild.Wrap(_checkGo, _checkClear); row.Margin = new Thickness(0, 8, 0, 0); return UiBuild.Stack(row, _checkText.Top(4));
    }
    private void LookCheck()
    {
        if (_checkGo is not { } b) return; bool busy = _checkStop != null; b.IsChecked = busy; b.Tag = busy ? "\uE71A" : "\uE9D5"; b.Content = busy ? "Checking" : "Check the lines"; _checkClear!.Visibility = _check != null && !busy ? Visibility.Visible : Visibility.Collapsed; if (busy) return; if (_check is not { } c) { (_checkText.Text, _checkText.Visibility) = ("", Visibility.Collapsed); return; }
        int own = c.Count(LineVerdict.Receiver), moves = c.Count(LineVerdict.Moves), weak = c.Count(LineVerdict.Unsure); _checkText.Text = c.Lines.Count == 0 ? $"{c.Time:HH:mm:ss}: no peaks to check" : $"{c.Time:HH:mm:ss}: {c.Count(LineVerdict.Real)} real, {own} made by the receiver{(moves > 0 ? $", {moves} not steady" : "")}{(weak > 0 ? $"; {weak} too close to the noise" : "")}"; _checkText.Visibility = Visibility.Visible;
    }
    /// <summary>What the check told about a peak of the present spectrum. When the input or the level changed since then it does not count any more.</summary>
    private JudgedLine? Judged(SpectrumPeak p) => _check is { } c && _checkedAt == CheckKey && c.At(p.X, 2 * Math.Max(c.Rbw, D.Spectrum?.Rbw ?? 0)) is { } l && (Math.Abs(l.Level - p.Y) < 6 || l.Verdict == LineVerdict.Moves) ? l : null;
    private string CheckKey => $"{Ui.Input.Connector} {Ui.Input.Attenuation} {Ui.Input.Loss} {Ui.Input.RxPath}";
    private bool IsOwn(SpectrumPeak p) => Judged(p)?.Verdict == LineVerdict.Receiver;
    // ================================================================== limits of a range table
    private void AfterLimits() { Show(); W.TouchResults(); W.SaveSoon(); }
    /// <summary>Adds the limits of a table as limit lines. Limits against the carrier are placed around the strongest signal of the spectrum, and go along with it.</summary>
    /// <param name="known">The carrier when it is not in the present spectrum, for example as the wizard measured it.</param>
    public bool AddLimits(RangeTable t, (double F, double Level)? known = null)
    {
        if (t.Fault() is { Length: > 0 } fault) { MainWindow.Say(fault, true); return false; } if (t.Missing() is { Length: > 0 } missing) { MainWindow.Say(missing, true); return false; } var (f, level) = CarrierOf(t); if (known is { } k) (f, level) = (double.IsNaN(f) ? k.F : f, double.IsNaN(level) ? k.Level : level); if (NoCarrier(t, f, level) is { Length: > 0 } none) { MainWindow.Say(none, true); return false; }
        var l = t.Lines(f, level); if (l.Count == 0) { MainWindow.Say("This table has no limits in the range of the unit", true); return false; } var old = Ui.Limits.Where(q => q.Table == t.Name).ToList(); int at = old.Count > 0 ? Ui.Limits.IndexOf(old[0]) : Ui.Limits.Count; foreach (var (q, o) in l.Zip(old)) { (q.Enabled, q.Beep) = (o.Enabled, o.Beep); if (q.Carrier != null && o.Carrier != null) q.Carrier.Follow = o.Carrier.Follow; } Ui.Limits.RemoveAll(q => q.Table == t.Name); Ui.Limits.InsertRange(at, l); Ui.ShowLimits = true; AfterLimits(); _view.Refresh(); if (old.Count > 0) return true;
        bool seen = Seen(l); string doubt = t.Doubt(); MainWindow.Say($"{(l.Count == 1 ? "The limit line is" : $"{l.Count} limit lines are")} added{(l.Any(q => q.Carrier != null) ? "; they go along with the carrier" : "")}. {(doubt.Length > 0 ? doubt : t.Guess ? "They are too high, because the antenna factor is not known." : Differs(t))}".TrimEnd(), !seen || doubt.Length > 0 || t.Guess); return true;
    }
    private bool Seen(IEnumerable<LimitLine> l) => l.Any(q => q.F[0] < Ui.Sweep.Stop && q.F[^1] > Ui.Sweep.Start);
    public void RemoveLimits(RangeTable t) { if (Ui.Limits.RemoveAll(l => l.Table == t.Name) > 0) AfterLimits(); }
    /// <summary>The carrier that the limits of a table belong to: as typed, or else as it is in the present spectrum. NaN = not known.</summary>
    public (double F, double Level) CarrierOf(RangeTable t)
    {
        if (!t.NeedsCarrier) return (double.NaN, double.NaN); var c = D.Spectrum is { } s && Base is { Length: > 0 } y ? SpectrumAnalysis.Carrier(D.X, y, s.Rbw, t.Carrier, t.CarrierBand) : null; return (t.Carrier > 0 ? t.Carrier : c?.F ?? double.NaN, double.IsFinite(t.CarrierLevel) ? t.CarrierLevel : c?.Level ?? double.NaN);
    }
    /// <summary>What to do when the carrier of the limits is not known; empty = it is known, or not needed.</summary>
    public string NoCarrier(RangeTable t, double f, double level) => !(t.Mask && double.IsNaN(f) || t.Unit == RangeUnit.Dbc && double.IsNaN(level)) ? "" : $"The limits of this table belong to a carrier: measure a spectrum with {(t.Carrier > 0 ? $"the carrier at {Hz(t.Carrier)}" : "the carrier in the middle")} first{(t.Unit == RangeUnit.Dbc ? $", or fill in its {(t.Mask && !(t.Carrier > 0) ? "frequency and " : "")}level" : ", or fill in its frequency")}";
    /// <summary>In what the present spectrum differs from what the limits belong to; empty = nothing.</summary>
    public string Differs(RangeTable t)
    {
        var (f, level) = CarrierOf(t); var use = t.Ranges.Where(r => r.Enabled && r.HasLimit).ToList(); var parts = t.Parts(double.IsNaN(f) ? t.Mask ? Ui.Sweep.Center : -1e12 : f).Where(p => t.Ranges[p.Range].HasLimit && p.Start < Ui.Sweep.Stop && p.Stop > Ui.Sweep.Start).ToList(); if (parts.Count == 0) return "They are outside the present span.";
        double[] rbw = [.. parts.Select(p => p.Rbw).Distinct().Order()]; string has = Eng.Neat(Ui.Sweep.UsedRbw, "Hz", 3); bool peak = parts.Any(p => t.Ranges[p.Range].Detector == Detector.Peak), rms = parts.Any(p => t.Ranges[p.Range].Detector == Detector.Rms); if (rbw.Length > 1) return $"The ranges in this span belong to a resolution of {string.Join(" and ", rbw.Select(r => Eng.Neat(r, "Hz", 3)))}, the spectrum has {has}: the wizard measures every range with its own."; if (Math.Abs(rbw[0] / Ui.Sweep.UsedRbw - 1) > .01) return $"These limits belong to a resolution of {Eng.Neat(rbw[0], "Hz", 3)}, the spectrum has {has}."; return peak && !rms && Ui.Sweep.UsedDetector != Detector.Peak ? "These limits belong to the detector Peak, the spectrum has RMS." : rms && !peak && Ui.Sweep.UsedDetector != Detector.Rms ? "These limits belong to the detector RMS, the spectrum has Peak." : "";
    }
    /// <summary>The span, the resolution and the detector of a table. With several resolutions or detectors those with the most ranges; when the spectrum has these already, the next ones.</summary>
    public void FitTo(RangeTable t)
    {
        var (f, _) = CarrierOf(t); if (t.Mask && double.IsNaN(f)) { MainWindow.Say(NoCarrier(t, f, double.NaN), true); return; } var parts = t.Parts(double.IsNaN(f) ? -1e12 : f); if (parts.Count == 0) { MainWindow.Say("This table has no ranges that the unit can measure", true); return; }
        var with = parts.Where(p => t.Ranges[p.Range].HasLimit).GroupBy(p => (p.Rbw, t.Ranges[p.Range].Detector)).OrderByDescending(g => g.Select(p => p.Range).Distinct().Count()).ThenBy(g => g.Min(p => p.Start)).ToList() is { Count: > 0 } all ? all[(all.FindIndex(g => g.Key == (Ui.Sweep.UsedRbw, Ui.Sweep.UsedDetector) && Math.Abs(g.Min(p => p.Start) - Ui.Sweep.Start) < 10 && Math.Abs(g.Max(p => p.Stop) - Ui.Sweep.Stop) < 10) + 1) % all.Count] : null; int groups = parts.Where(p => t.Ranges[p.Range].HasLimit).Select(p => (p.Rbw, t.Ranges[p.Range].Detector)).Distinct().Count(); var use = t.Mask || with == null ? parts : [.. with];
        double a = use.Min(p => p.Start), b = use.Max(p => p.Stop); if (t.Mask) { double half = Math.Max(f - a, b - f) * 1.05; (a, b) = (Math.Max(LowRange.Lowest, f - half), Math.Min(LowRange.Highest, f + half)); } Move(a, b); if (with != null) { (Ui.Sweep.AutoRbw, Ui.Sweep.Rbw) = (false, Math.Max(with.Key.Rbw, Cmu.SmallestRbw(b - a))); (Ui.Sweep.AutoDetector, Ui.Sweep.Detector) = (false, with.Key.Detector); } if (groups > 1 && !t.Mask) MainWindow.Say($"The spectrum fits the ranges from {Hz(a, 4)} to {Hz(b, 4)}. The other ranges need another resolution or detector: click once more for them, or let the wizard measure them all."); Again(); W.Changed();
    }
    private SpectrumData? _followed;
    /// <summary>Limits against a carrier go along with it, after every complete spectrum. Without a carrier they stay where they are.</summary>
    private void FollowLimits(double[] x, double[] y)
    {
        if (D.Spectrum is not { } s || ReferenceEquals(s, _followed) || !double.IsNaN(D.PlannedStop) || !Ui.Limits.Any(l => l.Carrier != null)) return; _followed = s; foreach (var g in Ui.Limits.Where(l => l.Carrier is { Follow: true } && !ReferenceEquals(l, LimitsWindow.Editing)).GroupBy(l => (F: l.Carrier!.Fixed ? l.Carrier.F : 0, l.Carrier.Band))) if (SpectrumAnalysis.Carrier(x, y, s.Rbw, g.Key.F, g.Key.Band) is { } c) foreach (var l in g) l.Follow(Math.Abs(c.F - l.Carrier!.F) < s.Rbw / 10 ? l.Carrier.F : Math.Round(c.F), c.Level);
    }
    // ================================================================== is this line real?
    public async Task CheckLines()
    {
        if (_checkStop is { } busy) { busy.Cancel(); LookCheck(); return; } if (!W.Connected) { MainWindow.Say("Connect the unit first", true); LookCheck(); return; } if (W.Busy is { } other) { MainWindow.Say($"Wait until this is ready, or stop it: {other.What}", true); LookCheck(); return; }
        bool ran = W.Running; var stop = _checkStop = new(); LookCheck(); var s = Ui.Setup(); string key = CheckKey; double above = Ui.Excursion, least = Ui.Threshold; bool ok = false; try
        {
            using var a = W.Begin("Is this line real?", stop.Cancel); var c = await W.Engine.Run(m => m.CheckLines(s, above, least, 200, (p, t) => { a.What = $"Is this line real? {t}"; a.Report(p); }, stop.Token)); (_check, _checkedAt) = (c, key); ok = true; LookCheck(); int own = c.Count(LineVerdict.Receiver), n = own + c.Count(LineVerdict.Real); MainWindow.Say(n == 0 ? "There are no peaks far enough above the noise to check" : own > 0 ? $"{own} of {n} {(n == 1 ? "line" : "lines")} {(own == 1 ? "is" : "are")} made by the receiver itself" : n == 1 ? "The line is real: it keeps its level" : $"The {n} lines are real: they keep their level");
        }
        catch (CmuException e) { MainWindow.Say(e.Message, true); } catch (OperationCanceledException) { MainWindow.Say("The check was stopped"); } finally { _checkStop = null; LookCheck(); } Show(); if (ran && ok) W.Run(true);
    }
}
