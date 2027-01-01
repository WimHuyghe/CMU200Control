// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>The self-tests of the unit (its menu Maintenance) and a test of the audio part with a cable: a list with check marks, and the values of the selected test.</summary>
public sealed class SelfTests : ContentControl
{
    private readonly MainWindow W; private readonly ResultTable _list = new(9, 200, 100, 56) { EmptyText = "Connect the unit: its tests are read then", MarkTip = "This test is done with the button Run the tests" }, _lines = new(12, 160, 90, 130) { EmptyText = "" }; private readonly TextBlock _note = UiKit.Colored("", "TextSecondary", 12.5), _title = UiKit.Colored("", "TextPrimary", 13.5, true), _what = UiKit.Colored("", "TextSecondary", 12.5), _why = UiKit.Colored("", "WarningBrush", 12.5); private readonly Button _go, _every, _none, _pdf; public Button RunTests => _go; public Button Every => _every; public Button None => _none; public Button Pdf => _pdf;
    /// <summary>The results stay as long as the program runs, for one unit.</summary>
    private static readonly Dictionary<string, UnitTestResult> Done = []; private static readonly HashSet<string> Off = [.. UnitTest.All.Concat(UnitTest.Audio).Where(t => t.Cables || t.Name == "System Selftest").Select(t => t.Name)]; private static string _for = ""; private UnitTest[] _all = []; private string _read = ""; private bool _reading, _remote = true;
    public IReadOnlyList<UnitTest> All => _all; public static IReadOnlyDictionary<string, UnitTestResult> Results => Done; public ResultTable List => _list; public ResultTable Lines => _lines;
    public SelfTests(MainWindow w)
    {
        W = w; Focusable = false; _go = UiBuild.Button("Run the tests", "\uE768", () => _ = Run(), "Does all tests with a check mark, one after another. The measurement stops during the tests; after them the unit gets its settings again.").Help("self-tests"); _go.VerticalAlignment = VerticalAlignment.Top; _go.Margin = new Thickness(0, 0, 12, 0); _note.VerticalAlignment = VerticalAlignment.Center;
        _every = UiKit.IconButton("\uE8B3", "Puts a check mark at all tests", () => MarkAll(true), "Select all").Help("self-tests"); _none = UiKit.IconButton("\uE8E6", "Takes all check marks away", () => MarkAll(false), "Deselect all").Help("self-tests"); _pdf = UiKit.IconButton("\uEA90", "PDF report of the self-tests: an overview, and the measured values of every test. The tests that failed and those that passed can be chosen.", () => ReportWindow.Show(Report(Window.GetWindow(this) ?? W))).Help("pdf report");
        var tools = UiKit.Box(_every, _none, _pdf, PlotTools.Export("Self-tests", Csv, null)); tools.VerticalAlignment = VerticalAlignment.Top; tools.Margin = new Thickness(12, 0, 0, 0); var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(tools, Dock.Right); top.Children.Add(tools); DockPanel.SetDock(_go, Dock.Left); top.Children.Add(_go); top.Children.Add(_note); var head = UiBuild.Stack(_title, _what.Top(2), _why.Top(2)); head.Margin = new Thickness(4, 0, 0, 6); var right = new DockPanel(); DockPanel.SetDock(head, Dock.Top); right.Children.Add(head); right.Children.Add(_lines);
        var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(18) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(1.08, GridUnitType.Star) }); Grid.SetColumn(right, 2); _list.Margin = new Thickness(0, 0, 0, 0); g.Children.Add(_list); g.Children.Add(right); var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(g); Content = d; this.Help("self-tests");
        _list.Checked += (i, on) => { if (i < _all.Length) { if (on) Off.Remove(_all[i].Name); else Off.Add(_all[i].Name); } Show(); }; _list.Picked += _ => Detail(); Show();
    }
    private string Serial => W.Connected ? W.Info?.Serial ?? "" : "";
    /// <summary>Which tests this unit has is asked when the list is opened the first time.</summary>
    public async void Refresh()
    {
        string s = Serial; if (s.Length > 0 && s != _for) { Done.Clear(); _for = s; } string key = s.Length > 0 ? $"{s} {W.HasIq}" : ""; if (key != _read && !_reading)
        {
            if (s.Length == 0) { _all = []; _read = key; }
            else { _reading = true; try { var l = await W.Engine.Run(m => m.Unit.Tests()); _remote = l.Length > 0; _all = [.. l.Where(t => t.Name != "IQIF Selftest" || W.HasIq), .. W.Info?.AudioReady == true ? UnitTest.Audio : []]; _read = key; } catch (CmuException e) { MainWindow.Say(e.Message, true); } finally { _reading = false; } }
        }
        Show();
    }
    private static string State(UnitTestResult? r) => r?.State switch { null => "", UnitTestState.Waiting => "waiting", UnitTestState.Running => "running…", UnitTestState.Passed => "passed", UnitTestState.Failed => "FAILED", UnitTestState.Missing => "not in this unit", _ => "stopped" };
    private void Show()
    {
        int at = _list.Selected; UnitTestResult? R(UnitTest t) => Done.GetValueOrDefault(t.Name); _list.Set(["Test", "Result", "Time"], [.. _all.Select(t => new[] { t.Title, State(R(t)), R(t) is { Seconds: > 0 } r ? $"{r.Seconds:0.0} s" : "" })], [.. _all.Select(t => R(t)?.State switch { UnitTestState.Failed => "ErrorBrush", UnitTestState.Passed => "OnBrush", UnitTestState.Missing => "TextDimmed", UnitTestState.Running => "AccentBrush", _ => "TextPrimary" })], [.. _all.Select(t => new RowMark(!Off.Contains(t.Name), "", t.Title))]);
        if (at >= 0 && at < _all.Length) _list.Select(at); var on = _all.Where(t => !Off.Contains(t.Name)).ToArray(); _go.IsEnabled = W.Connected && W.Busy == null && on.Length > 0; _every.IsEnabled = _all.Length > on.Length && W.Busy == null; _none.IsEnabled = on.Length > 0 && W.Busy == null; _pdf.IsEnabled = Done.Values.Any(Ended); _note.Text = !W.Connected ? "" : (!_remote ? "The firmware of this unit has no remote control for its self-tests: they are in its menu Maintenance. " : "") + (on.Length == 0 ? "Mark the tests that must be done." : $"{on.Length} {(on.Length == 1 ? "test" : "tests")}, about {Eng.Duration(on.Sum(t => t.Seconds))}. The tests with loops give weak signals at the RF connectors: take antennas off first." + (on.Any(t => t.Cables) ? " Cables needed: " + string.Join("; ", on.Where(t => t.Cables).Select(Wires)) + "." : "")); Detail();
    }
    private void Detail()
    {
        var t = _list.Selected >= 0 && _list.Selected < _all.Length ? _all[_list.Selected] : null; var r = t == null ? null : Done.GetValueOrDefault(t.Name); _title.Text = t?.Title ?? (_all.Length > 0 ? "Select a test to see what it looks at and what it measured" : ""); _what.Text = t == null ? "" : t.What + (t.What.EndsWith('.') ? "" : ".") + (r != null && r.State is not (UnitTestState.Running or UnitTestState.Waiting) ? $" Done at {r.Time:HH:mm:ss}." : "");
        _why.Text = r?.State switch { UnitTestState.Failed => $"{(r.Remark.Length > 0 ? r.Remark.TrimEnd('.') + ". " : "")}Look at: {t!.Suspect}.", UnitTestState.Missing => r.Remark, UnitTestState.Running when t!.Number > 0 => "The unit gives the values at the end of the test.", null when t is { Cables: true } => $"Connect before the start: {Wires(t)}.", _ => "" }; _why.SetResourceReference(TextBlock.ForegroundProperty, r?.State is UnitTestState.Failed or null ? "WarningBrush" : "TextSecondary"); foreach (var x in new[] { _what, _why }) x.Visibility = x.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; _lines.Visibility = r is { Lines.Count: > 0 } ? Visibility.Visible : Visibility.Collapsed; if (r != null) _lines.Set(["Measured", "Value", "Allowed", ""], [.. r.Lines.Select(l => new[] { l.Name, l.Value.Replace('-', '−'), l.Allowed.Replace('-', '−'), l.Good switch { true => "good", false => "BAD", _ => "" } })], [.. r.Lines.Select(l => l.Good == false ? "ErrorBrush" : "TextPrimary")]);
    }
    private static bool Ended(UnitTestResult r) => r.State is UnitTestState.Passed or UnitTestState.Failed or UnitTestState.Missing; private static string Wires(UnitTest t) => string.Join(" and ", t.Wires.Select(q => $"{q.From} to {q.To}"));
    private void MarkAll(bool on) { foreach (var t in _all) if (on) Off.Remove(t.Name); else Off.Add(t.Name); Show(); }
    /// <summary>The question before tests that need cables: exactly which connectors.</summary>
    private static string CableText(UnitTest[] l) => "Connect these cables before the start:\n" + string.Concat(l.Select(t => $"\n{t.Title}:\n" + string.Concat(t.Wires.Select(q => $"      {q.From}   →   {q.To}\n")))) + (l.Any(t => t.Number > 0) ? "\nUse two good N cables without attenuators. Nothing else may be connected to these four connectors.\n" : "") + "\nWithout the cables the result is \"failed\": cancel then, and take the check mark of the test away.\n\nAre the cables connected?";
    // ------------------------------------------------------------------ the report
    /// <summary>The dialog for the PDF report. The user chooses the tests that failed, those that passed, and whether the good values are in it too.</summary>
    public ReportWindow Report(Window owner) => new(W, owner, [
        new("Overview", () => "", () => this, () => [], () => []) { Items = Overview, On = true, Tip = "One table with the result of every test" },
        new("Tests that failed", () => "", () => this, () => [], () => []) { Items = () => Items(UnitTestState.Failed), On = true, Tip = "What was measured in every test that failed, and where to look" },
        new("Tests that passed", () => "", () => this, () => [], () => []) { Items = () => Items(UnitTestState.Passed), On = true, Tip = "What was measured in every test that passed" }],
        "Self-tests of the CMU 200", ("Values within the limits", () => W.Ui.Report.GoodValues, v => { W.Ui.Report.GoodValues = v; W.SaveSoon(); }, "Checked: all measured values. Not checked: only the values outside the limits."));
    private UnitTestResult[] InOrder => [.. _all.Select(t => Done.GetValueOrDefault(t.Name)).OfType<UnitTestResult>().Where(Ended)];
    private IEnumerable<ReportItem> Overview()
    {
        var l = InOrder; int N(UnitTestState s) => l.Count(r => r.State == s); yield return new ReportValues([("Passed", $"{N(UnitTestState.Passed)}", "", l.Length > 0 ? $"{l.Min(r => r.Time):yyyy-MM-dd HH:mm} to {l.Max(r => r.Time):HH:mm}" : "", ReportWindow.ColorOf("OnBrush")), ("Failed", $"{N(UnitTestState.Failed)}", "", $"{l.Sum(r => r.Bad.Count())} {(l.Sum(r => r.Bad.Count()) == 1 ? "value" : "values")} outside the limits", N(UnitTestState.Failed) > 0 ? ReportWindow.ColorOf("ErrorBrush") : ""), ("Not in this unit", $"{N(UnitTestState.Missing)}", "", "boards that this unit does not have", "")]);
        yield return new ReportTable("Results", ["Test", "Result", "Done at", "Time", "Values", "Outside the limits"], [.. l.Select(r => new[] { r.Test.Title, State(r).ToLowerInvariant(), $"{r.Time:HH:mm:ss}", $"{r.Seconds:0.0} s", $"{r.Lines.Count(q => q.Good != null)}", $"{r.Bad.Count()}" })], [.. l.Select(r => ReportWindow.ColorOf(r.State == UnitTestState.Failed ? "ErrorBrush" : r.State == UnitTestState.Missing ? "TextDimmed" : ""))]);
        var not = _all.Where(t => !Done.TryGetValue(t.Name, out var r) || !Ended(r)).Select(t => t.Title).ToArray(); if (not.Length > 0) yield return new ReportText($"Not done: {string.Join(", ", not)}.", "#5F6670");
    }
    private IEnumerable<ReportItem> Items(UnitTestState s)
    {
        var l = InOrder.Where(r => r.State == s).ToArray(); if (l.Length == 0) { yield return new ReportText(s == UnitTestState.Failed ? "No test failed." : "No test passed."); yield break; } bool good = W.Ui.Report.GoodValues; foreach (var r in l)
        {
            var t = r.Test; int bad = r.Bad.Count(), of = r.Lines.Count(q => q.Good != null); yield return new ReportTitle($"{t.Title}: {State(r).ToLowerInvariant()}", $"{t.What.TrimEnd('.')}. Done at {r.Time:yyyy-MM-dd HH:mm:ss} in {r.Seconds:0.0} s. Name in the unit: {t.Name}."); if (s == UnitTestState.Failed) yield return new ReportText($"{(r.Remark.Length > 0 ? r.Remark.TrimEnd('.') + ". " : "")}Look at: {t.Suspect}.", ReportWindow.ColorOf("WarningBrush"));
            var rows = r.Lines.Where(q => good || q.Good != true).ToArray(); if (rows.Length > 0) yield return new ReportTable(good ? $"All values: {of}, {bad} outside the limits" : $"Values outside the limits: {bad} of {of}", ["Measured", "Value", "Allowed", "Judgment"], [.. rows.Select(q => new[] { q.Name, q.Value.Replace('-', '−'), q.Allowed.Replace('-', '−'), q.Good switch { true => "good", false => "BAD", _ => "" } })], [.. rows.Select(q => q.Good == false ? ReportWindow.ColorOf("ErrorBrush") : "")], null, int.MaxValue); else yield return new ReportText(of > 0 ? $"All {of} values are within the limits." : "This test gives no measured values.");
        }
    }
    /// <summary>The marked tests, one after another.</summary>
    public async Task Run()
    {
        var l = _all.Where(t => !Off.Contains(t.Name)).ToArray(); if (l.Length == 0 || !W.Connected || W.Busy != null) return; if (l.Where(t => t.Cables).ToArray() is { Length: > 0 } wired && !MainWindow.Ask(this, CableText(wired))) return; if (!W.Connected || W.Busy != null) return; foreach (var t in l) Done.Remove(t.Name); foreach (var t in l) Done[t.Name] = new(t) { State = UnitTestState.Waiting }; using var stop = new CancellationTokenSource(); var token = stop.Token; double all = l.Sum(t => t.Seconds), before = 0; var a = W.Begin("Self-test", stop.Cancel); Show(); try
        {
            var quiet = W.Ui.Setup(); quiet.Generator.On = quiet.Generator.AuxOn = quiet.Generator.ListOn = false; foreach (var c in quiet.Audio.Ch) c.Out.On = false; await W.Engine.Run(m => { m.Generate(quiet); m.AudioOutputs(quiet); }); foreach (var t in l)
            {
                if (token.IsCancellationRequested) break; int i = Array.IndexOf(_all, t); a.What = $"Self-test: {t.Title}"; double from = before; Done[t.Name] = new(t) { State = UnitTestState.Running }; _list.Select(i); Show(); void Part(UnitTestResult q, double p) { a.Report((from + p * t.Seconds) / all); var c = q.Copy(); Dispatcher.BeginInvoke(() => { if (Done.GetValueOrDefault(t.Name)?.State != UnitTestState.Running) return; bool more = Done[t.Name].Lines.Count != c.Lines.Count; Done[t.Name] = c; if (more) Detail(); }); }
                Done[t.Name] = await W.Engine.Run(m => t.Number > 0 ? m.Unit.RunTest(t, token, Part) : m.AudioTest(t, token, Part)); before += t.Seconds; a.Report(before / all); Show();
            }
        }
        catch (OperationCanceledException) { } catch (CmuException e) { MainWindow.Say("Self-test: " + e.Message, true); }
        finally { foreach (var t in l) if (Done[t.Name].State is UnitTestState.Waiting or UnitTestState.Running) Done.Remove(t.Name); a.Dispose(); W.ApplyGenerator(); W.ApplyAudio(); Show(); W.TouchResults(); }
        var bad = l.Where(t => Done.GetValueOrDefault(t.Name)?.State == UnitTestState.Failed).ToArray(); int good = l.Count(t => Done.GetValueOrDefault(t.Name)?.State == UnitTestState.Passed); if (bad.Length > 0) { _list.Select(Array.IndexOf(_all, bad[0])); Detail(); } MainWindow.Say(token.IsCancellationRequested ? "The self-tests were stopped" : bad.Length > 0 ? $"Self-test: {bad.Length} failed ({string.Join(", ", bad.Select(t => t.Title))})" : $"Self-test: {good} passed", bad.Length > 0);
    }
    /// <summary>For the self test of the program: which tests are marked.</summary>
    public void Mark(params string[] names) { foreach (var t in _all) if (names.Contains(t.Name)) Off.Remove(t.Name); else Off.Add(t.Name); Show(); }
    public TileData? Tile() { var l = Done.Values.Where(r => r.State is UnitTestState.Passed or UnitTestState.Failed).ToArray(); if (l.Length == 0) return null; int bad = l.Count(r => r.State == UnitTestState.Failed); return new("Self-tests", bad == 0 ? "Passed" : $"{bad} failed", "", $"{l.Length} done, last at {l.Max(r => r.Time):HH:mm}", bad == 0 ? "OnBrush" : "ErrorBrush", "self-tests"); }
    public string Csv() { static string Q(string s) => s.Contains(',') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; var l = new List<string> { "Test,Result,Time,Measured,Value,Allowed,Judgment" }; foreach (var t in _all) if (Done.GetValueOrDefault(t.Name) is { } r) { string head = $"{Q(t.Title)},{State(r)},{r.Time:yyyy-MM-dd HH:mm:ss}"; if (r.Lines.Count == 0) l.Add($"{head},{Q(r.Remark)},,,"); foreach (var x in r.Lines) l.Add($"{head},{Q(x.Name)},{Q(x.Value)},{Q(x.Allowed)},{x.Good switch { true => "good", false => "bad", _ => "" }}"); } return l.Count == 1 ? "" : string.Join("\r\n", l) + "\r\n"; }
}
