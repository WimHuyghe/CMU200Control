// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Dsp;

namespace Cmu200.App.Views;

/// <summary>The result of a direct calibration before it is used. The curve shows a bad contact or a bad cable at once, so the user accepts it or rejects it.</summary>
public static class CalibrationCheck
{
    /// <summary>For tests: gives the answer in place of the user.</summary>
    public static Func<Window, bool>? Answer; private const double HighLoss = 10, Bump = 2, Change = 1;
    /// <summary>What there is to say about the curve; the first line is always the loss. False = something to look at.</summary>
    /// <param name="was">The earlier reference with the external losses of now, at a frequency and a level.</param>
    public static List<(bool Good, string Text)> Judge(ResponseCal c, ResponseCal? before, Func<double, double, double>? was = null)
    {
        if (before != null) was ??= before.At;
        var l = new List<(bool, string)>(); string F(double v) => Units.F(Math.Abs(v), "0.0"); string Hz(double f) => Eng.Neat(f, "Hz", 4); double[] levels = c.AllLevels(); if (DirectCheck.Judge(c.X, c.Y, before == null ? null : f => was!(f, c.Level)) is not { } r) return [(false, "No signal was measured.")];
        if (r.Least > 40) { l.Add((false, $"Hardly any signal arrives: at least {F(r.Least)} dB loss. Is the cable connected to {UnitPage.Label(c.Output)} and {UnitPage.Label(c.Input)}?")); return l; }
        string range = c.X.Length == 1 || Math.Abs(r.Most - r.Least) < .05 ? $"The loss is {F(r.Mean)} dB" : $"The loss is {Loss(r.Least)} at {Hz(r.LeastAt)} to {Loss(r.Most)} at {Hz(r.MostAt)}"; l.Add(r.Most > HighLoss ? (false, range + ". That is much for cables only: is there an attenuator, or is a connector loose?") : (true, range + "."));
        if (r.Rise > Bump) l.Add((false, $"There is {F(r.Rise)} dB more loss at the low than at the high frequencies. For a cable it is the other way round: the center contact of a connector may not touch.")); if (!double.IsNaN(r.Bump)) l.Add(Math.Abs(r.Bump) > Bump ? (false, $"The curve is not smooth: {F(r.Bump)} dB {(r.Bump < 0 ? "more" : "less")} loss than expected at {Hz(r.BumpAt)}. A bad contact or a damaged cable looks like this.") : (true, $"The curve is smooth, within {F(Math.Max(.1, Math.Abs(r.Bump)))} dB."));
        if (!double.IsNaN(r.Change)) l.Add(Math.Abs(r.Change) > Change ? (false, $"It differs from the earlier calibration of {before!.Time:yyyy-MM-dd HH:mm}: {F(r.Change)} dB {(r.Change < 0 ? "more" : "less")} loss at {Hz(r.ChangeAt)}. That is right when you changed the cables.") : (true, $"The same as the earlier calibration of {before!.Time:yyyy-MM-dd HH:mm}, within {F(Math.Max(.1, Math.Abs(r.Change)))} dB."));
        if (levels.Length > 1) { double most = 0; for (int i = 0; i < c.X.Length; i++) { if (c.X[i] < DirectCheck.LowestJudged(c.X[^1])) continue; double[] v = [.. levels.Where(q => q + c.At(c.X[i], q) > -75).Select(q => c.At(c.X[i], q)).Where(double.IsFinite)]; if (v.Length > 1) most = Math.Max(most, v.Max() - v.Min()); } l.Add(most > 1.5 ? (false, $"The {levels.Length} levels differ by up to {F(most)} dB from each other.") : (true, $"The {levels.Length} levels agree within {F(Math.Max(.1, most))} dB.")); }
        return l;
    }
    private static string Loss(double v) => $"{Units.F(v, "0.0")} dB";
    /// <summary>Draws a reference: a curve for every level, and the earlier one in gray.</summary>
    /// <returns>A few frequencies at many levels: then the level is the axis, with one curve for every frequency.</returns>
    public static bool Draw(MultiPlot plot, MainWindow w, ResponseCal c, ResponseCal? before = null)
    {
        double[] levels = c.AllLevels(); bool byLevel = c.X.Length <= 3 && levels.Length > 1; (plot.XTitle, plot.XUnit, plot.LogX) = (byLevel ? "Level of the generator" : "Frequency", byLevel ? "dBm" : "Hz", !byLevel && w.Ui.Response.Log); var l = new List<Curve>(); const string axis = "Gain"; /* the level at the input against that of the generator, as on the page Response */
        void Add(string name, double[] x, double[] y, string color, float width, ScottPlot.LinePattern? p = null) => l.Add(new() { Name = name, Group = "dB", AxisTitle = axis, AxisShort = axis, Unit = "dB", Color = color, AxisColor = SpectrumPage.LiveColor, X = x, Y = y, Width = width, Pattern = p ?? ScottPlot.LinePattern.Solid });
        double[] Y(double level) => level == c.Level ? c.Y : c.Others.First(o => o.Level == level).Y; const string gray = "#94A3B8";
        if (byLevel) { for (int i = 0; i < c.X.Length; i++) { int k = i; string at = Eng.Neat(c.X[i], "Hz", 5); if (before != null) Add($"Earlier, {at}", levels, [.. levels.Select(q => w.Ui.At(before, c.X[k], q))], gray, 1.3f, ScottPlot.LinePattern.Dashed); Add(at, levels, [.. levels.Select(q => Y(q)[k])], PlotKit.Series(i), 2); } }
        else { if (before != null && c.X.Select(f => w.Ui.At(before, f, c.Level)).ToArray() is var old && old.Any(double.IsFinite)) Add($"Earlier: {before.Time:yyyy-MM-dd HH:mm}", c.X, old, gray, 1.4f, ScottPlot.LinePattern.Dashed); if (levels.Length == 1) Add(CalibrationWindow.KindName(c), c.X, c.Y, SpectrumPage.LiveColor, 2); else for (int i = 0; i < levels.Length; i++) Add($"{levels[i]:0.#} dBm", c.X, Y(levels[i]), PlotKit.Series(i), 1.6f, PlotKit.SeriesPattern(i)); }
        plot.SetCurves(l); return byLevel;
    }
    /// <summary>A reference while it is measured: a curve for every level (or frequency) up to now, and the earlier one of the last curve in gray.</summary>
    public static List<Curve> Live(MainWindow w, CalProgress q, string name, ResponseCal? before = null, string axis = "Gain", string group = "dB")
    {
        var l = new List<Curve>(); Curve C(string n, double[] x, double[] y, string color, float width, ScottPlot.LinePattern p) => new() { Name = n, Group = group, AxisTitle = axis, AxisShort = axis, Unit = "dB", Color = color, AxisColor = SpectrumPage.LiveColor, X = x, Y = y, Width = width, Pattern = p };
        if (before != null && q.Curves.Count > 0) { var c = q.Curves[^1]; double[] old = [.. c.X.Select(x => q.ByLevel ? w.Ui.At(before, c.At, x) : w.Ui.At(before, x, c.At))]; if (old.Any(double.IsFinite)) l.Add(C($"Earlier: {before.Time:yyyy-MM-dd HH:mm}", c.X, old, "#94A3B8", 1.4f, ScottPlot.LinePattern.Dashed)); }
        for (int i = 0; i < q.Curves.Count; i++) { var c = q.Curves[i]; l.Add(C(q.ByLevel ? Eng.Neat(c.At, "Hz", 5) : q.Parts > 1 ? $"{c.At:0.#} dBm" : name, c.X, c.Y, PlotKit.Series(i), i == q.Curves.Count - 1 ? 2 : 1.5f, PlotKit.SeriesPattern(i))); } return l;
    }
    /// <summary>What is already wrong with a direct connection while it is measured. It says nothing as long as there are too few points to tell.</summary>
    public static IEnumerable<string> Early(MainWindow w, CalProgress q, string output, string input, ResponseCal? before)
    {
        if (q.Curves.Count == 0) return []; var c = q.Curves[^1]; int[] ok = [.. Enumerable.Range(0, c.X.Length).Where(i => double.IsFinite(c.Y[i]))]; if (ok.Length < 3) return []; int last = ok[^1]; ResponseCal now = new() { Input = input, Output = output, Time = DateTime.Now, X = q.ByLevel ? [c.At] : [.. ok.Select(i => c.X[i])], Y = q.ByLevel ? [c.Y[last]] : [.. ok.Select(i => c.Y[i])], Level = q.ByLevel ? c.X[last] : c.At };
        bool weak = now.Level + now.Y.Min() < -75, compare = before != null && !weak && !q.ByLevel && ok.Length >= 10; var said = Judge(now, compare ? before : null, compare ? (f, level) => w.Ui.At(before!, f, level) : null); /* a very weak signal is not smooth because of the noise */ if (weak && said.Count > 1) return []; return said.Where(s => !s.Good).Select(s => s.Text).Take(2);
    }
    public static Window Make(MainWindow w, ResponseCal c, ResponseCal? before)
    {
        double[] levels = c.AllLevels(); var plot = new MultiPlot("Calibration") { ShowGrid = w.Ui.Grid, MinHeight = 220 }; double Was(double f, double level) => w.Ui.At(before!, f, level); bool byLevel = Draw(plot, w, c, before);
        var said = Judge(c, before, before == null ? null : Was); bool good = said.All(s => s.Good); var text = new StackPanel(); var head = UiKit.Colored(good ? "This looks like a good direct connection." : "Look at the curve before you accept it.", good ? "OnBrush" : "WarningBrush", 14.5, true); text.Children.Add(head);
        foreach (var (ok, t) in said) { var row = new DockPanel { Margin = new Thickness(0, 5, 0, 0) }; var mark = UiKit.Glyph(ok ? "\uE73E" : "\uE7BA", 13); mark.SetResourceReference(TextBlock.ForegroundProperty, ok ? "OnBrush" : "WarningBrush"); mark.Margin = new Thickness(0, 2, 8, 0); mark.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(mark, Dock.Left); row.Children.Add(mark); row.Children.Add(UiKit.Colored(t, "TextPrimary", 13.5)); text.Children.Add(row); }
        var box = new PlotBox("Direct connection", "calibration result", plot, PlotTools.ForCurves(plot, "Direct calibration")) { Sub = $"{UnitPage.Label(c.Output)} → {UnitPage.Label(c.Input)}   •   {(byLevel ? $"{levels.Length} levels" : $"{c.X.Length} points{(levels.Length > 1 ? $", {levels.Length} levels" : $" at {Units.F(c.Level, "0.#")} dBm")}")}" };
        var card = new Border { Style = UiKit.Style("Card"), Padding = new Thickness(12, 10, 12, 12), Margin = new Thickness(0, 8, 0, 0), Child = text }; var root = new DockPanel(); var d = Dialogs.Make(w, "Result of the calibration: Direct", root, 940, 680, true); d.MinWidth = 640; d.MinHeight = 480;
        Button B(string name, string glyph, string tip, bool answer) { var b = UiBuild.Button(name, glyph, () => Close(d, answer), tip); b.MinWidth = 110; b.Margin = new Thickness(8, 0, 0, 0); return b; } var yes = B("Accept", "\uE73E", "Uses this curve: the direct connection becomes 0 dB", true); var no = B("Reject", "\uE711", before != null ? "Does not store this curve; the earlier calibration stays in use (Esc)" : "Does not store this curve (Esc)", false); if (good) yes.IsDefault = true;
        var foot = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = true }; foreach (var b in new[] { no, yes }) { DockPanel.SetDock(b, Dock.Right); foot.Children.Add(b); } var note = UiKit.Colored(before != null ? "Reject: this curve is not stored, and the earlier calibration stays in use." : "Reject: this curve is not stored.", "TextSecondary", 12.5); note.VerticalAlignment = VerticalAlignment.Center; foot.Children.Add(note);
        DockPanel.SetDock(foot, Dock.Bottom); DockPanel.SetDock(card, Dock.Bottom); root.Children.Add(foot); root.Children.Add(card); root.Children.Add(box); root.Help("calibration result"); return d;
    }
    private static void Close(Window d, bool answer) { try { d.DialogResult = answer; } catch (InvalidOperationException) { d.Tag = answer; d.Close(); /* not opened as a dialog (tests) */ } }
    /// <summary>Shows the result; true = the user accepts it. Closing the window is the same as Reject.</summary>
    public static bool Ask(MainWindow w, ResponseCal c, ResponseCal? before) { if (Answer == null && App.Testing) return true; var d = Make(w, c, before); return Answer != null ? Answer(d) : d.ShowDialog() == true; }
}
