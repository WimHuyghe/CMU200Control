// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.Core.Data;

namespace Cmu200.App.Views;

/// <summary>The stored curves of the kind that the open page draws.</summary>
public sealed class TraceList : ContentControl
{
    private readonly MainWindow W; private readonly ListBox _list = new() { SelectionMode = SelectionMode.Extended, BorderThickness = new Thickness(0), Background = Brushes.Transparent, HorizontalContentAlignment = HorizontalAlignment.Stretch }; private readonly Button _maths; private readonly List<Button> _forCurves = []; private readonly TextBlock _none = UiKit.Colored("", "TextSecondary", 13);
    private TraceKind[] Kinds => W.Page?.Kinds ?? []; public IEnumerable<Trace> Shown => W.Traces.Where(t => Kinds.Contains(t.Kind));
    public TraceList(MainWindow w)
    {
        W = w; Focusable = false; Button B(string g, string tip, Action a, string key) { var b = UiKit.IconButton(g, tip, () => Dialogs.Try(W, a)).Help(key); _forCurves.Add(b); return b; }
        var files = UiKit.Box(B("\uE74E", "Save the selected curves (nothing selected: all visible ones)", Save, "save curves"));
        _maths = B("\uE8EF", "Calculate with curves: difference, sum, average… of the live curve and stored ones", () => MathsWindow.Open(W), "maths"); _forCurves.Remove(_maths); var tools = UiKit.Box(_maths, B("\uE946", "Properties of the selected curve: name, color, line, offset and data of the measurement", Properties, "properties")); var show = UiKit.Box(B("\uE7B3", "Show or hide all stored curves", ToggleAll, "visible"), B("\uE74D", "Remove the selected curves from the list (Delete)", Delete, "remove curves"));
        var bar = new WrapPanel { Margin = new Thickness(0, 0, -6, 4) }; foreach (var b in new[] { files, tools, show }) { b.Margin = new Thickness(0, 0, 6, 4); bar.Children.Add(b); }
        var it = new Style(typeof(ListBoxItem), Application.Current.TryFindResource(typeof(ListBoxItem)) as Style); it.Setters.Add(new Setter(PaddingProperty, new Thickness(4, 3, 6, 3))); it.Setters.Add(new Setter(MarginProperty, new Thickness(0, 1, 0, 1))); it.Setters.Add(new Setter(MinHeightProperty, 0.0)); it.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch)); it.Setters.Add(new Setter(TemplateProperty, ItemTemplate_())); _list.ItemContainerStyle = it; ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
        _list.Margin = new Thickness(0, 0, -12, 0); var sv = new FrameworkElementFactory(typeof(ScrollViewer)); sv.SetValue(StyleProperty, UiKit.Style("SideScrollViewer")); sv.SetValue(TagProperty, 12.0); sv.SetValue(FocusableProperty, false); sv.SetValue(ScrollViewer.CanContentScrollProperty, false); sv.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter))); _list.Template = new ControlTemplate(typeof(ListBox)) { VisualTree = sv };
        UiKit.ClickAgainClears(_list); _list.PreviewMouseDown += (_, _) => ResultTable.Forget(); _list.KeyDown += (_, e) => { if (e.Key == Key.Delete) { Delete(); e.Handled = true; } }; _list.MouseDoubleClick += (_, e) => { if (e.OriginalSource is not DependencyObject d || Up<ButtonBase>(d) != null || Up<ListBoxItem>(d) == null) return; Properties(); };
        _list.ContextMenuOpening += (_, e) => { e.Handled = true; if (e.OriginalSource is not DependencyObject d || Up<ListBoxItem>(d) == null && SelectedAll.Count == 0) return; var m = Menu(); if (m.Items.Count == 0) return; m.PlacementTarget = _list; m.Placement = PlacementMode.MousePoint; m.IsOpen = true; };
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 6) }; head.Children.Add(UiBuild.TitleIcon("\uE8FD")); head.Children.Add(new TextBlock { Text = "Stored curves", Style = UiKit.Style("CardTitle") }); _none.TextWrapping = TextWrapping.Wrap; _none.VerticalAlignment = VerticalAlignment.Top; _none.Margin = new Thickness(0, 6, 0, 0);
        var p = new DockPanel(); foreach (var e in new FrameworkElement[] { head, bar, _none }) { DockPanel.SetDock(e, Dock.Top); p.Children.Add(e); } p.Children.Add(_list); Content = new Border { Style = UiKit.Style("Card"), Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0), Child = p }.Help("curve list");
    }
    private static T? Up<T>(DependencyObject? d) where T : DependencyObject { while (d != null && d is not T) d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d); return d as T; }
    /// <summary>Selected rows: accent color with white text, also without the focus.</summary>
    private static ControlTemplate ItemTemplate_()
    {
        var b = new FrameworkElementFactory(typeof(Border), "Bd"); b.SetValue(Border.CornerRadiusProperty, new CornerRadius(5)); b.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty)); b.SetValue(Border.BackgroundProperty, Brushes.Transparent); b.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter))); var t = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = b };
        var o = new Trigger { Property = IsMouseOverProperty, Value = true }; o.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CardBorder"), "Bd")); var s = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true }; s.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentBrush"), "Bd")); t.Triggers.Add(o); t.Triggers.Add(s); return t;
    }
    public Trace? Selected => (_list.SelectedItem as ListBoxItem)?.Tag as Trace; public List<Trace> SelectedAll => [.. _list.SelectedItems.Cast<ListBoxItem>().Select(i => (Trace)i.Tag).OrderBy(W.Traces.IndexOf)];
    public void Select(params Trace[] l) { _list.SelectedItems.Clear(); foreach (ListBoxItem i in _list.Items) if (l.Contains(i.Tag)) { i.IsSelected = true; _list.ScrollIntoView(i); } }
    public static string InfoOf(Trace t) => $"{t.Time:dd MMM HH:mm:ss}{(t.Rbw > 0 ? "   RBW " + Eng.Neat(t.Rbw, "Hz", 3) : "")}   {t.X.Length} points";

    /// <summary>What there is to know about a curve, shown when the mouse is on it.</summary>
    public static List<(string Name, string Value)> Facts(Trace t)
    {
        string kind = t.Kind switch { TraceKind.Spectrum => "Spectrum", TraceKind.Response => "Frequency response", TraceKind.Time => "Level against time", TraceKind.Signal => "Signal against time", TraceKind.Distribution => "Distribution of the power", TraceKind.Offset => "Against the distance from the carrier", TraceKind.Level => "Level sweep", TraceKind.Audio => "Audio, frequency sweep", TraceKind.AudioTime => "Audio against time", TraceKind.AudioLevel => "Audio, level sweep", _ => "Audio against the RF level" }; string X(double v) => t.XUnit is "dBm" or "dB" ? $"{Units.F(v, "0.##")} {t.XUnit}" : Eng.Neat(v, t.XUnit, 6); string Y(double v) => t.YUnit is "dB" or "dBm" or "dBµV" or "dBV" or "" ? $"{Units.F(v, "0.00")} {t.YUnit}".Trim() : t.YUnit == "%" ? $"{Units.Digits(v, 4)} %" : Eng.Neat(v, t.YUnit, 4);
        var l = new List<(string, string)> { ("Kind", kind), ("Measured", t.Time.ToString("yyyy-MM-dd HH:mm:ss")) }; if (t.X.Length > 1) l.Add((t.XTitle, $"{X(t.X.Min())} to {X(t.X.Max())}, {t.X.Length} points")); if (t.Rbw > 0) l.Add(("Resolution bandwidth", Eng.Neat(t.Rbw, "Hz", 3))); int hi = -1, lo = -1; for (int i = 0; i < Math.Min(t.X.Length, t.Y.Length); i++) { if (!double.IsFinite(t.Y[i])) continue; if (hi < 0 || t.Y[i] > t.Y[hi]) hi = i; if (lo < 0 || t.Y[i] < t.Y[lo]) lo = i; } if (hi >= 0) { l.Add(("Highest value", $"{Y(t.Y[hi])} at {X(t.X[hi])}")); l.Add(("Lowest value", $"{Y(t.Y[lo])} at {X(t.X[lo])}")); } l.AddRange(t.Notes.Select(n => (n.Key, n.Value))); return l;
    }
    public static FrameworkElement Summary(Trace t)
    {
        var s = new StackPanel { MaxWidth = 460 }; s.Children.Add(new TextBlock { Text = t.Name, FontWeight = FontWeights.SemiBold, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) }); var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new()); foreach (var (n, v) in Facts(t)) { int r = g.RowDefinitions.Count; g.RowDefinitions.Add(new() { Height = GridLength.Auto }); var a = new TextBlock { Text = n, Margin = new Thickness(0, 1, 14, 1), Opacity = .75 }; var b = new TextBlock { Text = v, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1) }; Grid.SetRow(a, r); Grid.SetRow(b, r); Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b); } s.Children.Add(g); if (t.Note.Trim().Length > 0) s.Children.Add(new TextBlock { Text = t.Note.Trim(), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) }); return s;
    }

    /// <summary>There is something to show on this page: stored curves, or curves that were calculated. The page can have stored curves.</summary>
    public bool HasSome => HasKinds && (Shown.Any() || _maths.IsEnabled && W.Ui.Maths.Count > 0); public bool HasKinds => Kinds.Length > 0;
    public void Rebuild() { Fill(); W.Layout_(); }
    private void Fill()
    {
        var sel = SelectedAll.ToHashSet(); _list.Items.Clear(); _maths.IsEnabled = Kinds.Contains(TraceKind.Spectrum) || Kinds.Contains(TraceKind.Response); foreach (var e in Shown)
        {
            var it = new ListBoxItem { Tag = e, ToolTip = Summary(e) }; ToolTipService.SetShowDuration(it, 60000); Brush On() => it.IsSelected ? Brushes.White : UiKit.Brush("TextPrimary"); var name = new TextBlock { Text = e.Name, FontSize = 13.5, TextTrimming = TextTrimming.CharacterEllipsis }; var info = new TextBlock { Text = InfoOf(e), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
            var eye = UiKit.IconButton(e.Visible ? "\uE7B3" : "\uED1A", "Show or hide", () => { e.Visible = !e.Visible; Rebuild(); W.Touch(); W.SaveSoon(); }); eye.Padding = new Thickness(4, 2, 4, 2); eye.Opacity = e.Visible ? 1 : .55; void Colors() { name.Foreground = eye.Foreground = On(); info.Foreground = it.IsSelected ? Brushes.White : UiKit.Brush("TextSecondary"); } it.Selected += (_, _) => Colors(); it.Unselected += (_, _) => Colors();
            var chip = new Border { Width = 5, CornerRadius = new CornerRadius(2.5), Background = UiKit.HexBrush(e.Color), Margin = new Thickness(2, 2, 8, 2) }; var d = new DockPanel(); DockPanel.SetDock(eye, Dock.Left); DockPanel.SetDock(chip, Dock.Left); d.Children.Add(eye); d.Children.Add(chip); var tx = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; tx.Children.Add(name); tx.Children.Add(info); tx.Opacity = e.Visible ? 1 : .6; d.Children.Add(tx); it.Content = d; _list.Items.Add(it); if (sel.Contains(e)) it.IsSelected = true; Colors();
        }
        bool any = _list.Items.Count > 0; foreach (var b in _forCurves) b.IsEnabled = any; int others = W.Traces.Count - _list.Items.Count; string more = others == 0 ? "" : $"\n\n{(others == 1 ? "There is 1 stored curve" : $"There are {others} stored curves")} of another kind: the list shows only the curves that the open page can draw.";
        _none.Text = any ? "" : "There are no stored curves on this page yet.\n\nThe plus in the toolbar of a plot (F8) puts the present curves here. They stay in the plot, so a new measurement can be compared with them.\n\nThe folder in the same toolbar opens curves from files; files can also be dropped on the window." + more; _none.Visibility = _none.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    private List<Trace> Chosen() { var l = SelectedAll; return l.Count > 0 ? l : [.. Shown.Where(e => e.Visible)]; }
    public void Open() { var d = new OpenFileDialog { Filter = "Curves|*.csv;*.txt;*.s1p;*.s2p|All files|*.*", Multiselect = true, InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, W) == true) W.OpenFiles(d.FileNames); }
    private void Save()
    {
        var l = Chosen(); if (l.Count == 0) { MainWindow.Say("There is no curve to save", true); return; } var d = new SaveFileDialog { Filter = l.Count == 1 ? "CSV file (*.csv)|*.csv" : "CSV files, one for each curve (*.csv)|*.csv", InitialDirectory = AppPaths.DataDir, FileName = PlotTools.FileName(l.Count == 1 ? l[0].Name : $"Curves_{DateTime.Now:yyyy-MM-dd_HHmmss}") }; if (FileDialogs.Show(d, W) != true) return; string stem = Path.Combine(Path.GetDirectoryName(d.FileName)!, Path.GetFileNameWithoutExtension(d.FileName));
        foreach (var t in l) File.WriteAllText(l.Count == 1 ? d.FileName : $"{stem}_{PlotTools.FileName(t.Name)}.csv", t.ToCsv(), new System.Text.UTF8Encoding(true)); MainWindow.Say(l.Count == 1 ? $"{l[0].Name} saved: {d.FileName}" : $"{l.Count} curves saved in {Path.GetDirectoryName(d.FileName)}");
    }
    private void Delete() { var l = SelectedAll; if (l.Count == 0) { MainWindow.Say("Select stored curves first", true); return; } W.Traces.RemoveAll(l.Contains); W.CloseEmpty(); Rebuild(); W.Touch(); W.SaveSoon(); }
    private void ToggleAll() { bool on = Shown.Any(e => !e.Visible); foreach (var e in Shown.ToList()) e.Visible = on; Rebuild(); W.Touch(); W.SaveSoon(); }
    private void Properties() { if (Selected is { } e) PropertiesWindow.Open(W, e); else MainWindow.Say("Select a curve first", true); }
    /// <summary>All items that the menu can have, for the help.</summary>
    public static readonly string[] MenuTexts = ["Save as…", "Copy data to clipboard", "Make a limit line of it…", "Subtract it from the live curve", "Use as external loss…", "Color", "Hide", "Show", "Name, line and properties…", "Remove from the list"];
    /// <summary>Everything that can be done with the selected curves, under the right mouse button.</summary>
    public ContextMenu Menu()
    {
        var m = new ContextMenu(); var l = SelectedAll; if (l.Count == 0) return m; bool one = l.Count == 1; var e = l[0]; MenuItem Item(ItemsControl to, string text, Action a, string gesture = "", bool on = true) { var i = new MenuItem { Header = text, InputGestureText = gesture, IsEnabled = on }; i.Click += (_, _) => Dialogs.Try(W, a); to.Items.Add(i); return i; }
        Item(m, "Save as…", Save); Item(m, "Copy data to clipboard", () => { string s = Csv(l); if (s.Length == 0) return; PlotKit.CopyText(s); MainWindow.Say("The data are copied to the clipboard"); }); m.Items.Add(new Separator());
        if (e.Kind == TraceKind.Spectrum && one) { Item(m, "Make a limit line of it…", () => LimitsWindow.FromCurve(W, e)); }
        if (e.Kind is TraceKind.Spectrum or TraceKind.Response) { Item(m, "Subtract it from the live curve", () => { W.Ui.Maths.Add(new MathCurve { Name = $"Live − {e.Name}", A = "live", B = e.Name, Op = 0, Color = "#E879F9" }); W.Touch(); W.SaveSoon(); MainWindow.Say("The difference is drawn as an extra curve; it can be changed with the button Calculate"); }, "", one); Item(m, "Use as external loss…", () => CalibrationWindow.FromCurve(W, e), "", one && e.YUnit == "dB"); }
        var color = new MenuItem { Header = "Color" }; m.Items.Add(color); MainWindow.Colors(color, c => { foreach (var q in l) q.Color = c; Rebuild(); W.Touch(); W.SaveSoon(); });
        Item(m, l.All(q => q.Visible) ? "Hide" : "Show", () => { bool on = !l.All(q => q.Visible); foreach (var q in l) q.Visible = on; Rebuild(); W.Touch(); W.SaveSoon(); }); Item(m, "Name, line and properties…", Properties, "", one); m.Items.Add(new Separator()); Item(m, "Remove from the list", Delete, "Delete"); return m;
    }
    /// <summary>The curves as a table; the same x values are written once.</summary>
    public static string Csv(IEnumerable<Trace> l) { List<string> h = []; List<IReadOnlyList<double>> c = []; double[]? x = null; foreach (var t in l) { if (x == null || !x.AsSpan().SequenceEqual(t.X)) { x = t.X; h.Add($"{t.XTitle} ({t.XUnit})"); c.Add(x); } h.Add(t.YUnit.Length > 0 ? $"{t.Name} ({t.YUnit})" : t.Name); c.Add(t.Y); } return c.Count == 0 ? "" : PlotTools.Columns(h, c); }
}
