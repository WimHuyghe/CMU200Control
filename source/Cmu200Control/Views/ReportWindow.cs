// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>Reads what is on a page or in a window, for a report: the plots, the tables, the results and the settings as the user sees them.</summary>
public static class ReportReader
{
    /// <summary>Everything that has something to show, in the order of the screen.</summary>
    public static List<ReportItem> Of(DependencyObject root) { var l = new List<ReportItem>(); Walk(root, "Results", l); return l; }
    private static void Walk(object? o, string title, List<ReportItem> l)
    {
        if (o is not DependencyObject d || d is UIElement { Visibility: not Visibility.Visible }) return; if (d is Border b && UiBuild.TitleOf(b).Title is { Length: > 0 } t) title = t; switch (d)
        {
            case PlotBox p: { int n = l.Count; Walk(p.Body, p.Title, l); if (p.Sub.Length > 0 && !p.Sub.Contains("click") /* what the mouse does */ && l.Count > n && l[n] is ReportPlot q) l[n] = q with { Sub = p.Sub }; break; }
            case MultiPlot m: if (m.Curves.Any(c => !c.Hidden && c.X.Length > 0)) l.Add(new ReportPlot(title, "", m.DrawTo, !m.IsLight, m.PaneCount > 1 ? Math.Min(1.1, .3 + .26 * m.PaneCount) : .56)); break;
            case MapPlot m: if (m.HasData) l.Add(new ReportPlot(title, "", m.DrawTo, true, .5)); break;
            case PointPlot p: if (p.Shown is { } s) l.Add(new ReportPlot(title, "", p.DrawTo, true, s.Square ? 1 : .56, s.Square ? .62 : 1)); break;
            case ResultTable r: if (r.Report(title) is { } table) l.Add(table); break;
            case LowerBox low: Walk(low.Shown, low.Names.FirstOrDefault(n => n.IsChecked == true)?.Content as string ?? title, l); break;
            case Tile or ButtonBase or ComboBox or TextBox or TextBlock: break;
            default: foreach (var c in LogicalTreeHelper.GetChildren(d)) Walk(c, title, l); break;
        }
    }

    // ------------------------------------------------------------------ settings
    /// <summary>The names and values in the cards of a panel, as they are on the screen.</summary>
    public static List<(string Group, IReadOnlyList<(string, string)> Lines)> Settings(IEnumerable<DependencyObject> cards)
    {
        var l = new List<(string, IReadOnlyList<(string, string)>)>(); foreach (var c in cards) { if (c is UIElement { Visibility: not Visibility.Visible }) continue; var lines = new List<(string, string)>(); Lines(c, "", lines); string t = UiBuild.TitleOf(c).Title; if (t.Length == 0) t = Titles(c).FirstOrDefault() ?? "Settings"; if (lines.Count > 0) l.Add((t, lines)); } return l;
    }
    private static IEnumerable<string> Titles(object o) { if (o is Border b && UiBuild.TitleOf(b).Title is { Length: > 0 } t) yield return t; if (o is DependencyObject d) foreach (var c in LogicalTreeHelper.GetChildren(d)) foreach (string s in Titles(c)) yield return s; }
    private static void Lines(object? o, string name, List<(string, string)> l)
    {
        if (o is not DependencyObject d || d is UIElement { Visibility: not Visibility.Visible }) return; void Add(string value) { value = value.Trim(); if (name.Length > 0 && value.Length > 0 && !l.Any(q => q.Item1 == name && q.Item2 == value)) l.Add((name, value)); } switch (d)
        {
            case ValueBox v: Add(v.Text.Length > 0 ? v.Text : v.Unknown); break;
            case ComboBox c: Add(c.SelectedItem is Fields.Line f ? f.Text + (f.Text.StartsWith("Automatic") && f.More.Length > 0 ? $" ({f.More})" : "") : c.SelectedItem?.ToString() ?? c.Text); break;
            case TextBox t: Add(t.Text); break; case CheckBox c: { string s = c.Content as string ?? (c.Content as TextBlock)?.Text ?? ""; if (s.Length > 0) name = s; Add(c.IsChecked == true ? "yes" : "no"); break; }
            case PlotBox or MultiPlot or ResultTable or ButtonBase or Tile or TextBlock: break;
            case Grid g: foreach (UIElement e in g.Children) { string n = Grid.GetColumn(e) > 0 && g.Children.OfType<TextBlock>().FirstOrDefault(x => Grid.GetColumn(x) == 0 && Grid.GetRow(x) == Grid.GetRow(e)) is { Visibility: Visibility.Visible } cap ? cap.Text : name; if (Grid.GetColumn(e) > 0 && e is TextBlock { Visibility: Visibility.Visible } t && n.Length > 0) { (string old, name) = (name, n); Add(t.Text); name = old; } else Lines(e, n, l); } break;
            default: foreach (var c in LogicalTreeHelper.GetChildren(d)) Lines(c, name, l); break;
        }
    }
}

/// <summary>A window or a page that can be in a report.</summary>
/// <param name="Update">Draws it again, with the colors of now.</param>
public sealed record ReportSource(string Title, Func<string> Sub, Func<DependencyObject> Root, Func<TileData[]> Values, Func<IEnumerable<DependencyObject>> Cards, Action? Update = null)
{
    /// <summary>What comes in the report, when that is not what is on the screen.</summary>
    public Func<IEnumerable<ReportItem>>? Items { get; init; } /// <summary>Chosen when the dialog opens; the first one always is.</summary>
    public bool On { get; init; } public string Tip { get; init; } = "The results, plots and tables of this page, as they are now";
}

/// <summary>The dialog for a PDF report: title, notes, and what comes in it.</summary>
public sealed class ReportWindow
{
    private readonly MainWindow _w; public Window Window { get; } public List<(ReportSource Source, CheckBox Box)> Parts { get; } = []; private readonly UiState _u; private readonly TextBlock _say = UiKit.Colored("", "TextSecondary", 12.5); private readonly Button _go;
    /// <summary>The sources of the main window: the open page first, then the other pages that have something to show.</summary>
    private static List<ReportSource> Pages(MainWindow w)
    {
        var l = new List<ReportSource>(); foreach (int i in Enumerable.Range(0, MainWindow.TabNames.Length).OrderBy(i => i == w.Tab ? -1 : i)) { if (w.ViewOf(i) is not { } v || i != w.Tab && i > MainWindow.AudioTab) continue; int k = i; var s = new ReportSource(MainWindow.TabNames[i], () => When(w, k), () => v, () => v.Results(), () => k == w.Tab ? w.PanelCards : [.. v.Cards, w.InputCard.Root, w.GeneratorCard.Root], () => { v.Refresh(); v.Show(); }); if (i == w.Tab) { l.Add(s); continue; } s.Update!(); if (ReportReader.Of(v).Any(q => q is ReportPlot)) l.Add(s); } return l;
    }
    private static string When(MainWindow w, int tab)
    {
        var d = w.Data; string T(DateTime t) => t == default ? "" : $"Measured {t:yyyy-MM-dd HH:mm:ss}"; return tab switch { 0 => T(d.Spectrum?.Time ?? default), 1 when d.History.Count > 0 => $"{(d.Recorded.Length > 0 ? $"Recording {d.Recorded}: " : "")}{d.History.Count} spectra, {d.History[0].Time:yyyy-MM-dd HH:mm:ss} to {d.History[^1].Time:HH:mm:ss}", 4 => T(d.Response?.Time ?? default), _ => "" };
    }
    public ReportWindow(MainWindow w, Window owner, IReadOnlyList<ReportSource>? only = null, string title = "", params (string Text, Func<bool> Get, Action<bool> Set, string Tip)[] also)
    {
        _w = w; _u = w.Ui; var o = _u.Report; const string help = "pdf report"; var f = new Fields(w.SaveSoon); string name = title.Length > 0 ? title : o.Title; var head = f.Text(() => name, v => { name = v; if (title.Length == 0) o.Title = v; }, () => Standard, "The title at the top of the first page. Empty: the title in gray.", help);
        var notes = new TextBox { Style = UiKit.Style("PlainTextBox"), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 110, VerticalContentAlignment = VerticalAlignment.Top, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 13.5, Text = o.Notes, ToolTip = "Text under the title: the device that was measured, the setup, the conclusion.\nIt stays here for the next report." }.Help(help); notes.TextChanged += (_, _) => { o.Notes = notes.Text; w.SaveSoon(); };
        var pages = new StackPanel(); foreach (var s in only ?? Pages(w)) { var c = new CheckBox { Content = s.Title, IsChecked = Parts.Count == 0 || s.On, ToolTip = s.Tip, Margin = new Thickness(0, 2, 0, 2) }.Help(help); c.Click += (_, _) => Look(); Parts.Add((s, c)); pages.Children.Add(c); } var more = UiBuild.Stack(f.Check("Settings", () => o.Settings, v => o.Settings = v, "The settings of these pages, as in the panel at the left", help), f.Check("Data of the unit", () => o.Unit, v => o.Unit = v, "Model, serial number, firmware, options and the reference oscillator", help));
        foreach (var (text, get, set, tip) in also) more.Children.Insert(0, f.Check(text, get, set, tip, help)); _go = UiBuild.Button("Save as PDF", "\uE74E", Save, "Asks for the name of the file and writes the report").Help(help); _go.Margin = new Thickness(0); var both = new Grid(); both.ColumnDefinitions.Add(new()); both.ColumnDefinitions.Add(new() { Width = new GridLength(16) }); both.ColumnDefinitions.Add(new()); var a = UiBuild.Stack(Dialogs.Caption(only == null ? "Pages of the program" : "Results"), pages); var b = UiBuild.Stack(Dialogs.Caption("Also in the report"), more); Grid.SetColumn(b, 2); both.Children.Add(a); both.Children.Add(b);
        var body = UiBuild.Stack(UiBuild.Rows(("Title", head)), Dialogs.Caption("Notes"), notes, both, Dialogs.Caption("File"), UiBuild.Rows(("Paper", f.Combo([(false, "A4"), (true, "Letter")], () => o.Letter, v => o.Letter = v, "The size of the pages", help))), f.Check("Open the report when it is ready", () => o.Open, v => o.Open = v, "In the program that shows PDF files on this computer", help), _say.Top(8)); Window = Dialogs.Make(owner, "PDF report", body, 520); body.Children.Add(Dialogs.Footer(Window, _go)); body.Help(help); Look();
        string Standard_() => title.Length > 0 ? title : "Measurement with the CMU 200"; _title = () => name.Trim().Length > 0 ? name.Trim() : Standard_();
    }
    private const string Standard = "Measurement with the CMU 200"; private readonly Func<string> _title; private void Look() { bool any = Parts.Any(p => p.Box.IsChecked == true); _go.IsEnabled = any; _say.Text = any ? "The plots are on white paper with the axes and the curves that are visible now." : "Choose at least one of the results"; }
    /// <summary>Called instead of the dialog in the self test.</summary>
    public static Action<ReportWindow>? Instead { get; set; }
    public static void Open(MainWindow w) => Show(new ReportWindow(w, w)); public static void Show(ReportWindow r) { if (Instead != null) Instead(r); else r.Window.ShowDialog(); }
    /// <summary>The report of a wizard or another window.</summary>
    public static void Open(MainWindow w, Window owner, string title, Func<DependencyObject> root, Func<IEnumerable<DependencyObject>> cards, Func<string>? sub = null) => Show(new ReportWindow(w, owner, [new(title, sub ?? (() => ""), root, () => [], cards)], title));

    private void Save()
    {
        var d = new SaveFileDialog { Filter = "PDF file (*.pdf)|*.pdf", InitialDirectory = AppPaths.DataDir, FileName = $"{PlotTools.FileName(_title())}_{DateTime.Now:yyyy-MM-dd_HHmmss}.pdf" }; if (FileDialogs.Show(d, Window) != true) return; try { int n = Write(d.FileName); MainWindow.Say($"Saved: {d.FileName}, {n} {(n == 1 ? "page" : "pages")}"); Window.Close(); if (_u.Report.Open) Process.Start(new ProcessStartInfo(d.FileName) { UseShellExecute = true }); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or System.ComponentModel.Win32Exception) { MainWindow.Warn(Window, e is IOException ? $"{e.Message}\n\nWhen this report is open in another program, close it there first." : e.Message); }
    }
    /// <summary>Writes the report and returns the number of pages. The file is only touched when the whole report was made.</summary>
    public int Write(string file) { using var m = new MemoryStream(); int n = Make(m); File.WriteAllBytes(file, m.ToArray()); return n; }
    private int Make(Stream to)
    {
        var parts = Parts.Where(p => p.Box.IsChecked == true).Select(p => p.Source).ToList(); int n = 0; ThemeManager.OnPaper(() =>
        {
            var l = new List<ReportItem>(); bool sim = _w.Engine.IsSimulator; var i = _w.Connected ? _w.Info : null; l.Add(new ReportText($"{DateTime.Now:yyyy-MM-dd HH:mm}{(i != null && !sim ? $"    {i.Model}, serial number {i.Serial}, firmware {i.Firmware}" : "")}", "#5F6670")); if (sim) l.Add(new ReportText("Made with the simulator of the program: these are no real measurements. Connected: " + _w.SimulatedNow().Text.Replace("\n", "; "), "#B45309")); if (_u.Report.Notes.Trim().Length > 0) l.Add(new ReportText(_u.Report.Notes.Trim()));
            var groups = new List<(string, IReadOnlyList<(string, string)>)>(); foreach (var s in parts)
            {
                s.Update?.Invoke(); string sub = s.Sub(), color = sub.StartsWith("PASS") ? ColorOf("OnBrush") : sub.StartsWith("FAIL") ? ColorOf("ErrorBrush") : ""; if (parts.Count > 1 || s.Title != _title()) l.Add(new ReportTitle(s.Title, sub, color)); else if (sub.Length > 0) l.Add(new ReportText(sub, color)); var v = s.Values().Where(t => t.Value.Length > 0 && t.Value != "–").ToList(); if (v.Count > 0) l.Add(new ReportValues([.. v.Select(t => (t.Caption, t.Value, t.Unit, t.Sub, ColorOf(t.Brush)))])); var items = s.Items?.Invoke().ToList() ?? ReportReader.Of(s.Root()); if (items.Count == 0 && v.Count == 0) l.Add(new ReportText("There are no results yet.")); l.AddRange(items);
                if (_u.Report.Settings) foreach (var q0 in ReportReader.Settings(s.Cards())) { var g = q0.Group == _w.Generator1 || q0.Group == "Generator 2" ? (q0.Group, Lines: (IReadOnlyList<(string, string)>)[("State", (q0.Group == "Generator 2" ? _u.Generator.AuxOn : _u.Generator.On) && _w.Connected ? "on" : "off"), .. q0.Lines]) : q0; if (!groups.Any(q => q.Item1 == g.Group && q.Item2.SequenceEqual(g.Lines))) groups.Add(g); }
            }
            if (groups.Count > 0) { l.Add(new ReportTitle("Settings")); l.Add(new Infrastructure.ReportSettings(groups)); }
            if (_u.Report.Unit && i != null) { l.Add(new ReportTitle("Unit")); l.Add(new Infrastructure.ReportSettings([("Unit", [("Model", sim ? "Simulator" : i.Model), ("Serial number", i.Serial), ("Firmware", i.Firmware), ("Connection", i.Interface)]), ("Reference oscillator", [("Oscillator", i.OvenText), ("Reference", i.ReferenceExternal ? "external" : "internal"), ("Locked", i.ReferenceLocked ? "yes" : "no")])])); var o = i.Options.Where(q => q.Installed && q.Code[0] is 'B' or 'K' or 'U').ToList(); if (o.Count > 0) l.Add(new ReportTable("Options", ["Option", "Name"], [.. o.Select(q => new[] { q.Code, q.Name })])); }
            n = ReportPdf.Write(to, _title(), $"{AppInfo.Name} {AppInfo.VersionText}", _u.Report.Letter, l);
        }, parts.Select(s => s.Update)); _w.Touch(); _w.TouchResults(); return n;
    }
    /// <summary>The colors of the screen on paper.</summary>
    public static string ColorOf(string brush) => brush switch { "OnBrush" or "GoodBrush" => "#15803D", "WarningBrush" => "#B45309", "ErrorBrush" or "BadBrush" => "#C62828", "TextDimmed" => "#9AA1AB", "AccentBrush" => "#0A5CB8", _ => brush.StartsWith('#') ? PlotKit.ForTheme(brush) : "" };
}
