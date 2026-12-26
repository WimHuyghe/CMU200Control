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
    private readonly MainWindow W; private readonly ResultTable _list = new(9, 200, 100, 56) { EmptyText = "Connect the unit: its tests are read then", MarkTip = "This test is done with the button Run the tests" }, _lines = new(12, 160, 90, 130) { EmptyText = "" }; private readonly TextBlock _note = UiKit.Colored("", "TextSecondary", 12.5), _title = UiKit.Colored("", "TextPrimary", 13.5, true), _what = UiKit.Colored("", "TextSecondary", 12.5), _why = UiKit.Colored("", "WarningBrush", 12.5); private readonly Button _go;
    /// <summary>The results stay as long as the program runs, for one unit.</summary>
    private static readonly Dictionary<string, UnitTestResult> Done = []; private static readonly HashSet<string> Off = [.. UnitTest.All.Concat(UnitTest.Audio).Where(t => t.Cables || t.Name == "System Selftest").Select(t => t.Name)]; private static string _for = ""; private UnitTest[] _all = []; private string _read = ""; private bool _reading, _remote = true;
    public IReadOnlyList<UnitTest> All => _all; public static IReadOnlyDictionary<string, UnitTestResult> Results => Done; public ResultTable List => _list; public ResultTable Lines => _lines;
    public SelfTests(MainWindow w)
    {
        W = w; Focusable = false; _go = UiBuild.Button("Run the tests", "\uE768", () => _ = Run(), "Does all tests with a check mark, one after another. The measurement stops during the tests; after them the unit gets its settings again.").Help("self-tests"); _go.VerticalAlignment = VerticalAlignment.Top; _go.Margin = new Thickness(0, 0, 12, 0); _note.VerticalAlignment = VerticalAlignment.Center;
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(_go, Dock.Left); top.Children.Add(_go); top.Children.Add(_note); var head = UiBuild.Stack(_title, _what.Top(2), _why.Top(2)); head.Margin = new Thickness(4, 0, 0, 6); var right = new DockPanel(); DockPanel.SetDock(head, Dock.Top); right.Children.Add(head); right.Children.Add(_lines);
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
        if (at >= 0 && at < _all.Length) _list.Select(at); var on = _all.Where(t => !Off.Contains(t.Name)).ToArray(); _go.IsEnabled = W.Connected && W.Busy == null && on.Length > 0; _note.Text = !W.Connected ? "" : (!_remote ? "The firmware of this unit has no remote control for its self-tests: they are in its menu Maintenance. " : "") + (on.Length == 0 ? "Mark the tests that must be done." : $"{on.Length} {(on.Length == 1 ? "test" : "tests")}, about {Eng.Duration(on.Sum(t => t.Seconds))}. The tests with loops give weak signals at the RF connectors: take antennas off first."); Detail();
    }
    private void Detail()
    {
        var t = _list.Selected >= 0 && _list.Selected < _all.Length ? _all[_list.Selected] : null; var r = t == null ? null : Done.GetValueOrDefault(t.Name); _title.Text = t?.Title ?? (_all.Length > 0 ? "Select a test to see what it looks at and what it measured" : ""); _what.Text = t == null ? "" : t.What + (t.What.EndsWith('.') ? "" : ".") + (r != null && r.State is not (UnitTestState.Running or UnitTestState.Waiting) ? $" Done at {r.Time:HH:mm:ss}." : "");
        _why.Text = r?.State switch { UnitTestState.Failed => $"{(r.Remark.Length > 0 ? r.Remark.TrimEnd('.') + ". " : "")}Look at: {t!.Suspect}.", UnitTestState.Missing => r.Remark, UnitTestState.Running when t!.Number > 0 => "The unit gives the values at the end of the test.", _ => "" }; _why.SetResourceReference(TextBlock.ForegroundProperty, r?.State == UnitTestState.Failed ? "WarningBrush" : "TextSecondary"); foreach (var x in new[] { _what, _why }) x.Visibility = x.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; _lines.Visibility = r is { Lines.Count: > 0 } ? Visibility.Visible : Visibility.Collapsed; if (r != null) _lines.Set(["Measured", "Value", "Allowed", ""], [.. r.Lines.Select(l => new[] { l.Name, l.Value.Replace('-', '−'), l.Allowed.Replace('-', '−'), l.Good switch { true => "good", false => "BAD", _ => "" } })], [.. r.Lines.Select(l => l.Good == false ? "ErrorBrush" : "TextPrimary")]);
    }
    /// <summary>The marked tests, one after another.</summary>
    public async Task Run()
    {
        var l = _all.Where(t => !Off.Contains(t.Name)).ToArray(); if (l.Length == 0 || !W.Connected || W.Busy != null) return; foreach (var t in l) Done.Remove(t.Name); foreach (var t in l) Done[t.Name] = new(t) { State = UnitTestState.Waiting }; using var stop = new CancellationTokenSource(); var token = stop.Token; double all = l.Sum(t => t.Seconds), before = 0; var a = W.Begin("Self-test", stop.Cancel); Show(); try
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
