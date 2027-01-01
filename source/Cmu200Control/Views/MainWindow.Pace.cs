// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>The right side of the status bar: how many results per second come and, on the page Signal, where the time goes.</summary>
public sealed partial class MainWindow
{
    private readonly Pace _speed = new(); private double _cameAt, _paceAt; private bool _new; private SignalView[] _views4 = [];
    private double Now => _clock.Elapsed.TotalMilliseconds;
    /// <summary>The result that is taken from the queue counts for the rate, at the time when it came from the unit.</summary>
    private void Came() { _speed.Came(_cameAt); _new = true; }
    private void Took(SignalResult r) { if (!_views4.SequenceEqual(Ui.Views)) _views4 = [.. Ui.Views]; _speed.Took("calculation", r.Spent, _cameAt); foreach (var v in _views4.Distinct()) _speed.Took("of " + v, r.TimeOf(v), _cameAt); }
    /// <summary>The times of a spectrum: of the unit and of the statistics.</summary>
    private void Took(double unit) { _speed.Took("unit", unit, _cameAt); _speed.Took("of statistics", Data.StatisticsTime, _cameAt); }
    // the pictures are made after Draw, so their time is known at the next one
    private void DrawnBefore()
    {
        if (!_new || _job is not (Job.Signal or Job.Spectrum) || !double.IsFinite(_cost) || _strip.SelectedIndex < 0 || _views[_strip.SelectedIndex] is not { } v || _speed.Drawn(Now) is double.NaN) return; double all = _cost + v.Pictures;
        if (v is SignalPage p) foreach (var b in p.Boxes) _speed.Took("draw " + b.View, b.Drawing, Now);
        else if (v is SpectrumPage) { bool map = Ui.Persistence && Data.Persistence.Traces > 0; if (map) _speed.Took("of persistence", Data.PersistenceTime + Data.Persistence.MapTime, Now); _speed.Took("of peaks", v.Calculated, Now); all = Math.Max(0, all - v.Calculated - (map ? Data.Persistence.MapTime : 0)); }
        _speed.Took("drawing", all, Now);
    }
    private void DrawnNow() { if (_new) _speed.Shown(Now); _new = false; }
    /// <summary>The calculations of the open page with their times.</summary>
    private (string Name, string Key)[] Parts() => _work.Job switch { Job.Signal => [.. _views4.Distinct().Select(v => (SignalBox.NameOf(v), "of " + v))], Job.Spectrum => [.. new[] { ("Statistics", "of statistics"), ("Persistence", "of persistence"), ("Peaks", "of peaks") }.Where(q => !double.IsNaN(_speed.Time(q.Item2)))], _ => [] };
    private void ShowPace()
    {
        // a spectrum of several parts tells its progress all the time: the text must stay then, otherwise it flickers
        double now = Now; if (!Running || !double.IsNaN(Progress) && _work.Job is not (Job.Spectrum or Job.Signal) || _work.Job == Job.Response) { if (_rate.Text.Length > 0) { RateCleared++; _rate.Text = ""; _rate.ToolTip = null; } _paceAt = 0; return; }
        double r = _speed.Rate(now); if (double.IsNaN(r) || now - _paceAt < 1000) return; _paceAt = now; bool signal = _work.Job == Job.Signal; string wait = signal && Ui.OnlySignals && Data.Skipped > 0 ? $"Waiting for a signal: {Data.Skipped} records without one" : ""; double room = ((_rate.Parent as FrameworkElement)?.ActualWidth ?? 0) * .66; var parts = Parts();
        foreach (string s in PaceText.Versions(_speed, now, parts, wait)) { _rate.Text = s; _rate.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); if (_rate.DesiredSize.Width <= room) break; }
        _rate.ToolTip = signal ? PaceText.Tip(_speed, now, _views4) : parts.Length > 0 ? PaceText.Tip(_speed, now, _work.Setup.Sweep) : null;
    }
    /// <summary>The text of the rate, for the self test.</summary>
    public string RateText => _rate.Text; public int RateCleared { get; private set; } public string RateTip => _rate.ToolTip as string ?? ""; public Pace Speed => _speed;
}

/// <summary>The words for the rate and the times.</summary>
public static class PaceText
{
    private const string Dot = "   •   ";
    public static string Rate(double r) => double.IsNaN(r) ? "–" : r.ToString(r >= 99.95 ? "0" : r >= .995 ? "0.0" : "0.00", System.Globalization.CultureInfo.InvariantCulture);
    public static string Ms(double v) => double.IsNaN(v) ? "–" : v.ToString(v >= 9.95 ? "0" : "0.0", System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>The text for the status bar, the longest one first: the first one that fits is used.</summary>
    public static IEnumerable<string> Versions(Pace p, double now, (string Name, string Key)[] parts, string wait)
    {
        double r = p.Rate(now), d = p.Drawn(now); string rate = $"{Rate(r)} per second{(d < .85 * r && wait.Length == 0 ? $" ({Rate(d)} drawn)" : "")}"; if (wait.Length > 0) rate = wait + Dot + rate; double unit = p.Time("unit"); if (parts.Length == 0 || double.IsNaN(unit)) { yield return rate; yield break; }
        string draw = wait.Length > 0 || double.IsNaN(p.Time("drawing")) ? "" : $"{Dot}drawing {Ms(p.Time("drawing"))} ms", start = $"{rate}{Dot}unit {Ms(unit)} ms{Dot}";
        yield return $"{start}{string.Join(", ", parts.Select(q => $"{q.Name} {Ms(p.Time(q.Key))}"))} ms{draw}"; yield return $"{start}calculations {Ms(double.IsNaN(p.Time("calculation")) ? parts.Sum(q => p.Time(q.Key)) : p.Time("calculation"))} ms{draw}"; yield return $"{rate}{Dot}unit {Ms(unit)} ms"; yield return rate;
    }
    /// <summary>All times of a spectrum, and what sets the speed.</summary>
    public static string Tip(Pace p, double now, SweepSettings w)
    {
        double unit = p.Time("unit"), draw = p.Time("drawing"), stat = p.Time("of statistics"), map = p.Time("of persistence"), peaks = p.Time("of peaks"), own = new[] { draw, stat, map, peaks }.Where(v => !double.IsNaN(v)).Sum(); string F(double v) => $"{Ms(v)} ms"; var l = new List<string> { $"{Rate(p.Rate(now))} spectra per second from the unit, {Rate(p.Drawn(now))} per second drawn. All times are averages of the last 3 s.", "", w.Parts > 1 || w.Trigger.On || w.Low ? $"Unit: {F(unit)} to measure one spectrum and to send it." : $"Unit: {F(unit)} from one spectrum to the next. The unit sweeps on while it sends the last one.", "" };
        l.Add($"Statistics: {F(stat)} for the minimum, maximum, average and envelope."); if (!double.IsNaN(map)) l.Add($"Persistence: {F(map)}"); if (!double.IsNaN(peaks)) l.Add($"Peaks: {F(peaks)}, with the occupied bandwidth and the channel power."); if (!double.IsNaN(draw)) l.Add($"Drawing: {F(draw)} for the whole page."); l.Add("");
        l.Add(unit < own ? "The program sets the speed." : w.Low ? "The unit sets the speed. Below 10 MHz a spectrum is made of I/Q records: every part of 1.5 MHz takes 0.04 s, and more with a narrow RBW." : unit < 76 ? "The unit sets the speed. This is the shortest time of a sweep." : "The unit sets the speed: a larger RBW or a smaller span is faster."); return string.Join("\n", l);
    }
    /// <summary>All times, and what sets the speed.</summary>
    public static string Tip(Pace p, double now, SignalView[] views)
    {
        double unit = p.Time("unit"), calc = p.Time("calculation"), draw = p.Time("drawing"); string F(double v) => $"{Ms(v)} ms"; var l = new List<string> { $"{Rate(p.Rate(now))} records per second from the unit, {Rate(p.Drawn(now))} per second drawn. All times are averages of the last 3 s.", "", $"Unit: {F(unit)} to measure one record and to send it. More samples take longer.", $"Calculations: {F(calc)} for all plots and values. They run at the same time, beside the next measurement.", $"Drawing: {F(draw)} for the whole page.", "" };
        foreach (var v in views.Distinct()) l.Add($"{SignalBox.NameOf(v)}: calculation {F(p.Time("of " + v))}, drawing {F(p.Time("draw " + v))}"); double most = new[] { unit, calc, draw }.Where(v => !double.IsNaN(v)).DefaultIfEmpty().Max(); l.Add(""); l.Add(most == unit ? "The unit sets the speed: fewer samples give more records per second." : most == calc ? "The calculations set the speed." : "The drawing sets the speed."); return string.Join("\n", l);
    }
}
