// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Wizards;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Microsoft.Win32;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace Cmu200.App.Views;

/// <summary>
/// All corrections in one place: external loss, the reference frequency, the noise of the analyzer, the direct voltage of the I/Q recorder, and the calibrations of the frequency response.
/// </summary>
public sealed class CalibrationWindow
{
    private readonly MainWindow W; private UiState Ui => W.Ui; public Window Window { get; } private readonly TabControl _tabs = new() { Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) }; private readonly Fields _f = new(); private readonly TextBlock _busy = UiKit.Colored("", "TextSecondary", 13); private readonly ProgressBar _bar = new() { Height = 6, Width = 180, Maximum = 1, Visibility = Visibility.Hidden, VerticalAlignment = VerticalAlignment.Center }; private CancellationTokenSource? _stop; private readonly Button _halt;
    public static CalibrationWindow? Now { get; private set; } public int Tab { get => _tabs.SelectedIndex; set => _tabs.SelectedIndex = value; } public bool Busy => _stop != null;
    public static void Open(MainWindow w) { if (Now != null) { Now.Window.Activate(); return; } Now = new(w); Now.Window.Show(); }
    /// <summary>A measured curve of a cable or attenuator becomes a correction.</summary>
    public static void FromCurve(MainWindow w, Trace t)
    {
        var ok = Enumerable.Range(0, t.X.Length).Where(i => !double.IsNaN(t.Y[i]) && t.X[i] > 0).ToArray(); if (ok.Length < 2 || t.YUnit != "dB") { MainWindow.Say("Only a curve in dB of the page Response can be an external loss", true); return; } int step = Math.Max(1, ok.Length / 200); ok = [.. ok.Where((_, k) => k % step == 0 || k == ok.Length - 1)]; var c = new Correction { Name = t.Name, ForInput = true, Connector = w.Ui.Input.Connector, F = [.. ok.Select(i => t.X[i])], Loss = [.. ok.Select(i => Math.Round(-t.Y[i], 3))], Time = t.Time }; w.Ui.Corrections.Add(c); w.SaveSoon(); w.Changed(); Open(w); Now!.Tab = 0; Now.Select(c); MainWindow.Say($"The curve is now an external loss of {Place(true, c.Connector)}");
    }

    public static string KindName(ResponseCal c) => c.Kind switch { "thru" => "Direct connection", "open" => "Bridge, open", "short" => "Bridge, short", _ => "Bridge, 50 Ω load" }; private static string Way(ResponseCal c) => $"{UnitPage.Label(c.Output)} → {UnitPage.Label(c.Input)}";
    /// <summary>Why this reference cannot be an external loss; empty = it can.</summary>
    public static string NoTable(ResponseCal c) => c.Kind != "thru" ? "Only a direct connection gives the loss of a cable, not a measurement with a bridge" : c.Fault().Length > 0 ? $"This reference is not used: {c.Fault()}" : c.Y.Count(double.IsFinite) < 2 ? "This reference has no curve" : "";
    /// <summary>A reference of the frequency response becomes an external loss: that of the whole direct connection. It is only used at once when nothing can count twice: the reference is what was left with the external losses of that moment.</summary>
    public static void FromReference(MainWindow w, ResponseCal r)
    {
        if (NoTable(r) is { Length: > 0 } no) { MainWindow.Say(no, true); return; } bool twice = r.X.Any(f => Math.Abs(w.Ui.Tables(r, f, true)) > .02), other = twice || w.Ui.OtherTables(r); int[] ok = [.. Enumerable.Range(0, r.X.Length).Where(i => double.IsFinite(r.Y[i]))]; int step = Math.Max(1, ok.Length / 200); ok = [.. ok.Where((_, k) => k % step == 0 || k == ok.Length - 1)];
        var c = new Correction { Name = $"{r.Output} to {r.Input}, {r.Time:yyyy-MM-dd HH:mm}", ForInput = true, Enabled = !other, Connector = r.Input, F = [.. ok.Select(i => r.X[i])], Loss = [.. ok.Select(i => Math.Round(-r.Y[i], 3))], Time = r.Time, Reference = r.Time }; w.Ui.Corrections.Add(c); w.SaveSoon(); w.Changed(); w.RefreshCards(); w.Touch(); Open(w); Now!.Tab = 0; Now.Select(c);
        Now.Say(twice ? "Added, but not in use: this reference is already in the list" : other ? "Added, but not in use: other losses are checked now than when it was measured. Check it when it comes on top of them." : $"The reference is now an external loss of {Place(true, r.Input)}, and it is in use", other);
    }

    public CalibrationWindow(MainWindow w)
    {
        W = w; var root = new DockPanel(); Window = Dialogs.Make(w, "Calibration", root.Help("calibration"), 1000, 720, true); Window.MinWidth = 800; Window.MinHeight = 600; _halt = UiBuild.Button("Stop", "\uE71A", () => _stop?.Cancel(), "Stops the measurement"); _halt.Visibility = Visibility.Collapsed; _halt.Margin = new Thickness(0, 0, 10, 0); _busy.VerticalAlignment = VerticalAlignment.Center; _busy.Margin = new Thickness(10, 0, 0, 0); var foot = Dialogs.Footer(Window); foot.Children.Insert(0, _halt); foot.Children.Add(_bar); foot.Children.Add(_busy); DockPanel.SetDock(_halt, Dock.Left); DockPanel.SetDock(_bar, Dock.Left); DockPanel.SetDock(_busy, Dock.Left); DockPanel.SetDock(foot, Dock.Bottom); root.Children.Add(foot);
        foreach (var (name, tip, page) in new (string, string, FrameworkElement)[] { ("External loss", "Loss of cables, attenuators and amplifiers between the connector and the measuring point", External()), ("Reference frequency", "Corrects the frequency of the crystal oscillator in the unit", Reference()), ("Noise", "The noise of the analyzer itself, which can be subtracted from a spectrum", Noise()), ("Below 10 MHz", "The level of the inputs from 100 kHz to 10 MHz, for your own unit", Low()), ("I/Q offset", "The small direct voltage of the I/Q recorder", Offset()), ("Frequency response", "The references of the page Response", Responses()), ("In the unit", "The calibrations that the unit does itself, from its menu Maintenance", InUnit()) }) _tabs.Items.Add(new TabItem { Header = name, ToolTip = tip, Content = page }); root.Children.Add(_tabs); Window.Closed += (_, _) => { _stop?.Cancel(); if (Now == this) Now = null; W.SaveSoon(); };
    }
    private static FrameworkElement Page(string about, FrameworkElement body) { var d = new DockPanel { Margin = new Thickness(0, 12, 0, 0) }; var t = UiKit.Colored(about, "TextSecondary", 13); t.Margin = new Thickness(2, 0, 0, 10); DockPanel.SetDock(t, Dock.Top); d.Children.Add(t); d.Children.Add(body); return d; }
    /// <summary>A measurement with progress and a Stop button.</summary>
    private async Task<bool> Measure(string what, Func<Meters, IProgress<double>, CancellationToken, bool> job, bool toEnd = false)
    {
        if (_stop != null) return false; if (!W.Connected) { Say("Connect the unit first", true); return false; } if (W.Busy is { } other) { Say($"Wait until this is ready, or stop it: {other.What}", true); return false; } var own = _stop = new(); using var a = W.Begin(what.TrimEnd('…', '.'), () => { if (toEnd) { Say("The unit cannot stop this calibration: wait until it is ready.", true); return; } try { own.Cancel(); } catch (ObjectDisposedException) { } }); _bar.Value = 0; _bar.Visibility = Visibility.Visible; _halt.Visibility = toEnd ? Visibility.Collapsed : Visibility.Visible; Say(what); IProgress<double> p = new Progress<double>(v => { _bar.Value = v; a.Report(v); }); bool ok = false; try { var t = _stop.Token; ok = await W.Engine.Run(m => job(m, p, t)); } catch (OperationCanceledException) { Say("Stopped"); } catch (CmuException e) { Say(e.Message, true); } finally { _stop.Dispose(); _stop = null; _bar.Visibility = Visibility.Hidden; _halt.Visibility = Visibility.Collapsed; W.ApplyGenerator(); } return ok;
    }
    private void Say(string t, bool warn = false) { _busy.Text = t; _busy.SetResourceReference(TextBlock.ForegroundProperty, warn ? "WarningBrush" : "TextSecondary"); MainWindow.Say(t, warn); }
    private MeasureSetup Quiet() { var s = Ui.Setup(); s.Generator.On = s.Generator.AuxOn = s.Generator.ListOn = false; s.Input.RxPath = IqPath.Bypass; return s; }

    // ================================================================== external loss
    /// <summary>One line of the list: the name can be changed there, and the place where the loss is.</summary>
    public sealed record Line(Correction Of, Border Box, TextBox Name, ComboBox Where, CheckBox Use);
    /// <summary>The movable border between the corrections and the plot.</summary>
    public GridSplitter LossGrip { get; private set; } = null!; public IReadOnlyList<Line> Lines => _lines; public MultiPlot LossPlot => _lossPlot;
    private readonly List<Line> _lines = []; private Fields _rows = new(); private Correction? _sel; private readonly StackPanel _list = new(); private readonly MultiPlot _lossPlot = new("Correction") { XTitle = "Frequency", XUnit = "Hz", EmptyText = "Add an external loss, or measure a cable with the wizard" };
    private readonly PointsBox _points = new("dB", 150); private readonly TextBlock _title = UiKit.Colored("", "TextPrimary", 14, true), _range = UiKit.Colored("", "TextSecondary", 12.5); private FrameworkElement _edit = null!;
    /// <summary>Input or generator, and the connector.</summary>
    public static string Place(bool input, string connector) => (input ? "Input: " : "Generator: ") + (connector.Length == 0 ? "all" : UnitPage.Label(connector));
    private static readonly (bool Input, string Connector)[] Places = [(true, "RF1"), (true, "RF2"), (true, "RF4"), (true, ""), (false, "RF1"), (false, "RF2"), (false, "RF3"), (false, "")];
    /// <param name="show">Scroll to its table: for a new one, not for a click in the list, because then the list would jump away.</param>
    public void Select(Correction? c, bool show = true)
    {
        _sel = c; List(); _edit.Visibility = c == null ? Visibility.Collapsed : Visibility.Visible; if (c != null) { _points.Set(c.F, c.Loss); if (show) _edit.Dispatcher.InvokeAsync(_edit.BringIntoView, System.Windows.Threading.DispatcherPriority.Loaded); } Plot();
    }
    private void Used() { W.SaveSoon(); W.Changed(); List(); Plot(); }
    private FrameworkElement External()
    {
        _points.Changed += (x, y) => { if (_sel == null) return; (_sel.F, _sel.Loss) = (x, y); Used(); }; _title.TextTrimming = TextTrimming.CharacterEllipsis; _title.TextWrapping = TextWrapping.NoWrap; _title.Margin = new Thickness(0, 0, 0, 2);
        // the table is in a frame with the color of the selected line: they belong together
        var frame = new Border { BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 8, 10, 10), Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed, Child = UiBuild.Stack(_title, Dialogs.Caption("Loss in dB (an amplifier: a negative number)"), _points, _range) }; frame.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); _edit = frame;
        var add = UiKit.IconButton("\uE710", "Add an external loss", () => Add()); var load = UiKit.IconButton("\uE8E5", "Open: a CSV or S2P file with the loss or the gain of a cable, an attenuator or an amplifier", Load); var refs = UiKit.IconButton("\uE71B", "From a reference: a direct connection that was measured for the frequency response becomes an external loss", () => { }); refs.Click += (_, _) => ReferenceMenu(refs).IsOpen = true; var wiz = UiKit.IconButton("\uE9D9", "Measure a cable or attenuator with the wizard; at the end press \"Save as external loss\"", () => Catalog.Start(W, "filter"));
        var left = UiBuild.Fill("External loss", UiKit.Side(UiBuild.Stack(_list, _edit), false, false, 12), "\uEC4A", add, load, refs, wiz); left.Margin = new Thickness(0); var box = new PlotBox("Loss", "calibration", _lossPlot, [.. PlotTools.ForCurves(_lossPlot, "External loss")]); var g = new Grid(); g.ColumnDefinitions.Add(new() { MinWidth = 440 }); g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.ColumnDefinitions.Add(new() { MinWidth = 260 }); Grid.SetColumn(box, 2); g.Children.Add(left); g.Children.Add(box); LossGrip = UiKit.Splitter(g, 1, false, () => Ui.LossColumns, v => { Ui.LossColumns = v; W.SaveSoon(); }, .5); List(); Plot();
        return Page("What is between the connector and the point where you want to know the level: cables, attenuators, amplifiers. The checked losses at the same connector are in series, so they are added. Outside its own frequencies a loss counts as 0 dB. The fixed External loss in the cards Input and Generator is added to it.", g);
    }
    /// <summary>A new line; the name can be typed at once.</summary>
    public void Add()
    {
        int n = 1; while (Ui.Corrections.Any(q => q.Name == $"Loss {n}")) n++; var c = new Correction { Name = $"Loss {n}", Connector = Ui.Input.Connector, F = [10e6, 2.7e9], Loss = [0, 0] }; Ui.Corrections.Add(c); Used(); Select(c); var name = _lines[^1].Name; name.Dispatcher.InvokeAsync(() => { name.Focus(); name.SelectAll(); }, System.Windows.Threading.DispatcherPriority.Input);
    }
    private void List()
    {
        // the same corrections: the lines stay, so the box where someone types keeps the cursor
        if (_lines.Count == 0 || !_lines.Select(l => l.Of).SequenceEqual(Ui.Corrections)) { _rows = new(Used); _lines.Clear(); _list.Children.Clear(); if (Ui.Corrections.Count == 0) _list.Children.Add(UiKit.Colored("No external loss: levels are those at the connectors", "TextSecondary", 13)); foreach (var c in Ui.Corrections) _lines.Add(Make(c)); }
        _rows.Refresh(); foreach (var l in _lines) Paint(l); if (_sel == null) return; _title.Text = $"{_sel.Name}   •   {Place(_sel.ForInput, _sel.Connector)}";
        _range.Text = _sel.F.Length == 1 ? "One point: the same loss at every frequency" : _sel.F.Length > 1 ? $"0 dB below {Eng.Neat(_sel.F[0], "Hz", 4)} and above {Eng.Neat(_sel.F[^1], "Hz", 4)}" : "";
    }
    /// <summary>Removes a loss; the next one is selected then and has the keyboard, so Delete can be pressed again.</summary>
    private void Drop(Correction c)
    {
        int i = Ui.Corrections.IndexOf(c); if (i < 0) return; bool own = _sel == c, keys = _lines.Find(l => l.Of == c)?.Box.IsFocused == true; Ui.Corrections.RemoveAt(i); if (own) Select(keys && Ui.Corrections.Count > 0 ? Ui.Corrections[Math.Min(i, Ui.Corrections.Count - 1)] : null, false); Used(); if (keys && _sel != null) _lines.Find(l => l.Of == _sel)?.Box.Focus(); MainWindow.Say($"The external loss {c.Name} is removed");
    }
    private Line Make(Correction c)
    {
        var use = _rows.Check("", () => c.Enabled, v => c.Enabled = v, "Use this loss. Without the mark it stays in the list, but it is not counted."); use.VerticalAlignment = VerticalAlignment.Center; use.MinWidth = 0; use.Margin = new Thickness(0);
        var name = UiBuild.TextBox(() => c.Name, v => { if (v == c.Name) return; c.Name = v; W.SaveSoon(); List(); Plot(); }); name.ToolTip = "The name: a click selects this loss and shows its table below the list, one more click changes the name. Delete removes the selected loss."; name.Background = System.Windows.Media.Brushes.Transparent; name.BorderBrush = System.Windows.Media.Brushes.Transparent; _rows.Also(() => { if (name.Text != c.Name) name.Text = c.Name; }); string had = c.Name; name.GotKeyboardFocus += (_, _) => had = c.Name;
        name.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; MainWindow.Free(); } else if (e.Key == System.Windows.Input.Key.Escape && name.Text != had) { e.Handled = true; name.Text = had; name.SelectAll(); } };
        var where = _rows.Combo(Places.Append((Input: c.ForInput, c.Connector)).Distinct().Select(p => (p, Place(p.Input, p.Connector))), () => (c.ForInput, c.Connector), v => (c.ForInput, c.Connector) = v, "Where this loss is.\nInput: it is added to what is measured at this connector.\nGenerator: the generator gives more, so that the wanted level arrives at the end of the cable.", width: 172); where.VerticalAlignment = VerticalAlignment.Center;
        var x = UiKit.IconButton("\uE74D", "Remove this external loss (Delete for the selected one)", () => Drop(c)); var row = new DockPanel(); DockPanel.SetDock(where, Dock.Right); row.Children.Add(where); row.Children.Add(name);
        var box = new Border { BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6), Padding = new Thickness(3, 2, 3, 2), Margin = new Thickness(4, 0, 4, 4), Child = row }; var d = new DockPanel(); DockPanel.SetDock(use, Dock.Left); DockPanel.SetDock(x, Dock.Right); d.Children.Add(use); d.Children.Add(x); d.Children.Add(box); _list.Children.Add(d);
        foreach (var (e, text) in new (DependencyObject, string)[] { (use, "In use"), (name, "Name"), (where, "Place") }) System.Windows.Automation.AutomationProperties.SetName(e, text); var l = new Line(c, box, name, where, use); void Pick() { if (_sel != c) Select(c, false); } (box.Focusable, box.FocusVisualStyle) = (true, null); System.Windows.Input.KeyboardNavigation.SetIsTabStop(box, false); /* the first click on a name only selects its line, so Delete is for the line then and not for the text */ box.PreviewMouseDown += (_, e) => { if (_sel == c || name.IsKeyboardFocusWithin) return; Pick(); if (name.IsMouseOver) { box.Focus(); e.Handled = true; } }; box.MouseDown += (_, _) => box.Focus(); box.KeyDown += (_, e) => { if (e.Key != System.Windows.Input.Key.Delete || !box.IsFocused) return; e.Handled = true; Drop(c); }; box.GotKeyboardFocus += (_, _) => Pick(); box.MouseEnter += (_, _) => Paint(l); box.MouseLeave += (_, _) => Paint(l); return l;
    }
    /// <summary>The selected line has the accent color.</summary>
    private void Paint(Line l)
    {
        bool on = l.Of == _sel; l.Box.SetResourceReference(Border.BackgroundProperty, on ? "AccentBrush" : "CardBackground"); l.Box.SetResourceReference(Border.BorderBrushProperty, on || l.Box.IsMouseOver ? "AccentBrush" : "CardBorder"); l.Name.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
        foreach (var p in new[] { Control.ForegroundProperty, System.Windows.Controls.Primitives.TextBoxBase.CaretBrushProperty, System.Windows.Controls.Primitives.TextBoxBase.SelectionBrushProperty }) if (on) l.Name.SetValue(p, System.Windows.Media.Brushes.White); else l.Name.SetResourceReference(p, p == System.Windows.Controls.Primitives.TextBoxBase.SelectionBrushProperty ? "AccentBrush" : l.Of.Enabled ? "TextPrimary" : "TextSecondary");
    }
    /// <summary>The references that can be an external loss.</summary>
    public ContextMenu ReferenceMenu(Button at)
    {
        var m = new ContextMenu { PlacementTarget = at, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom }; foreach (var r in Ui.ResponseCals.Where(r => ThisUnit.Made(r.Unit) && NoTable(r).Length == 0)) { var i = new MenuItem { Header = $"{Way(r)}, {Range(r)}, {r.Time:yyyy-MM-dd HH:mm}" }; i.Click += (_, _) => FromReference(W, r); m.Items.Add(i); }
        if (m.Items.Count == 0) m.Items.Add(new MenuItem { Header = "There is no direct connection yet: calibrate on the page Response", IsEnabled = false }); return m;
    }
    /// <summary>The connections that have more than one external loss in the list.</summary>
    private IEnumerable<(bool Input, string Connector)> Shared()
    {
        foreach (bool input in new[] { true, false }) { var l = Ui.Corrections.Where(c => c.ForInput == input).ToArray(); string[] at = [.. l.Select(c => c.Connector).Where(q => q.Length > 0).Distinct().Order()]; foreach (string a in at.Length > 0 ? at : [""]) if (l.Count(c => c.Connector.Length == 0 || c.Connector == a) > 1) yield return (input, a); }
    }
    /// <summary>Every loss, dotted when it is not in use, and the total of the checked ones where several are in series.</summary>
    private void Plot()
    {
        double[] f = [.. Ui.Corrections.Where(c => c.F.Length > 1).SelectMany(c => new[] { c.F[0], c.F[^1] })]; var (lo, hi) = f.Length > 0 ? (f.Min(), f.Max()) : (100e3, 2.7e9);
        Curve C(string name, double[] x, double[] y, string color, float width, ScottPlot.LinePattern p, bool dots) => new() { Name = name, Group = "loss", AxisTitle = "Loss", AxisShort = "Loss", Unit = "dB", Color = color, AxisColor = SpectrumPage.LiveColor, X = x, Y = y, Width = width, Pattern = p, Markers = dots };
        var l = Ui.Corrections.Select((c, i) => C(c.Name, c.F.Length == 1 ? [lo, hi] : c.F, c.F.Length == 1 ? [c.Loss[0], c.Loss[0]] : c.Loss, PlotKit.Series(i), c == _sel ? 2.6f : 1.4f, c.Enabled ? ScottPlot.LinePattern.Solid : ScottPlot.LinePattern.Dotted, c.F.Length is > 1 and < 30)).ToList(); int n = 0;
        foreach (var (input, at) in Shared()) { var (x, y) = Correction.Total([.. Ui.Corrections.Where(c => c.For(input, at))], lo, hi); if (x.Length > 0) l.Add(C($"Total, {(input ? "input" : "generator")} {(at.Length > 0 ? UnitPage.Label(at) : "(all)")}", x, y, "#FFFFFF", 3, n++ == 0 ? ScottPlot.LinePattern.Solid : ScottPlot.LinePattern.Dashed, false)); }
        _lossPlot.SetCurves(l);
    }
    /// <summary>The loss of a curve of a file. A curve with the title Gain (also S21 of an S2P file) is turned round; of another one the sign tells what it is, because a loss is mostly a positive number.</summary>
    public static (double[] Loss, bool Turned) LossOf(Trace t) { bool gain = t.YTitle.Contains("gain", StringComparison.OrdinalIgnoreCase) || t.Y.Where(double.IsFinite).DefaultIfEmpty(0).Average() < 0; return ([.. t.Y.Select(v => gain ? -v : v)], gain); }
    private void Load() { var d = new OpenFileDialog { Filter = "Tables (*.csv;*.txt;*.s1p;*.s2p)|*.csv;*.txt;*.s1p;*.s2p|All files|*.*", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, Window) != true) return; Dialogs.Try(Window, () => { var l = Trace.Read(d.FileName); var t = l.Find(q => q.Name.EndsWith("S21", StringComparison.Ordinal)) ?? l[0]; var (loss, gain) = LossOf(t); var c = new Correction { Name = t.Name, Connector = Ui.Input.Connector, F = t.X, Loss = loss }; Ui.Corrections.Add(c); Used(); Select(c); Say(gain ? "Opened; the file has a gain, so a negative number in the file is a loss" : "Opened"); }); }

    // ================================================================== reference frequency
    private double _true = 10e6, _seen = double.NaN;
    private FrameworkElement Reference()
    {
        _true = Ui.Wizards.TryGetValue("reference", out var q) && q.TryGetValue("true", out double v0) ? v0 : 100e6; var state = UiKit.Colored("", "TextPrimary", 14, true); var info = UiKit.Colored("", "TextSecondary", 13); void Show() { bool on = Ui.Ppm != 0; state.Text = on ? $"In use: {Units.F(Ui.Ppm, "0.0000")} ppm" : "No correction"; state.SetResourceReference(TextBlock.ForegroundProperty, on ? "OnBrush" : "TextSecondary"); info.Text = on ? $"Measured {Ui.PpmTime:yyyy-MM-dd HH:mm}. At 1 GHz this is {Eng.Neat(Ui.Ppm * 1e3, "Hz", 4)}. All frequencies of the analyzer and of the generator are corrected." : "Frequencies are those of the crystal oscillator in the unit (or of the signal at REF IN)."; } Show();
        var go = UiBuild.Button("Measure", "\uE768", async () => { double f = _true; if (await Measure("Measuring the frequency…", (m, p, stop) => { var s = Quiet(); s.Ppm = 0; m.Generate(s); s.Signal = new() { Center = f, Filter = "NYQ F50K", Samples = 32768 }; var l = new List<double>(); for (int i = 0; i < 5; i++) { stop.ThrowIfCancellationRequested(); var r = m.Signal(s).Record; if (IqAnalysis.Average(r) < -95) throw new CmuException($"There is no signal at {Eng.Neat(f, "Hz", 7)}: check the connection."); l.Add(IqAnalysis.CarrierOffset(r)); p.Report((i + 1) / 5.0); } l.Sort(); _seen = l[2]; return true; })) { double ppm = -_seen / f * 1e6; if (Math.Abs(ppm) > 50) { Say($"The signal is {Eng.Neat(_seen, "Hz", 5)} beside the true frequency: that is too much for an error of the oscillator. Is the frequency right?", true); return; } (Ui.Ppm, Ui.PpmTime) = (ppm, DateTime.Now); W.Changed(); W.ApplyGenerator(); W.SaveSoon(); Show(); Say($"The unit showed {Eng.Neat(f + _seen, "Hz", 11)}; the correction is now in use"); } }, "Measures the frequency of the signal and corrects all frequencies from now on");
        var by = _f.Value("ppm", () => Ui.Ppm, v => { (Ui.Ppm, Ui.PpmTime) = (v, DateTime.Now); W.Changed(); W.ApplyGenerator(); W.SaveSoon(); Show(); }, -100, 100, "Correction in parts per million, when you know it already. 0 = none.", "", 7); var none = UiBuild.Button("Remove", "\uE74D", () => { Ui.Ppm = 0; W.Changed(); W.ApplyGenerator(); W.SaveSoon(); _f.Refresh(); Show(); }, "No correction any more"); var set = _f.Value("Hz", () => _true, v => { _true = v; (Ui.Wizards.TryGetValue("reference", out var d) ? d : Ui.Wizards["reference"] = [])["true"] = v; W.SaveSoon(); }, 100e3, 2.7e9, "The exact frequency of the signal", "", 12);
        var c = UiBuild.Card("Correction of the reference oscillator", UiBuild.Stack(state, info.Top(4), Dialogs.Caption("Measure with a signal of known frequency"), UiBuild.Rows(("True frequency", set)).LeftSide(), UiBuild.Wrap(go, none).Top(10), Dialogs.Caption("Or type the correction"), UiBuild.Rows(("Correction", by)).LeftSide()), "\uE823"); c.Margin = new Thickness(0); c.VerticalAlignment = VerticalAlignment.Top;
        return Page("Connect a signal whose frequency is exactly known (a GPS or rubidium standard, or a harmonic of it) to the input: the higher the frequency, the more accurate. When a 10 MHz standard is always available, connect it to REF IN at the rear instead, and choose the external reference on the page Connections.", c);
    }

    // ================================================================== noise of the analyzer
    private readonly ResultTable _floors = new(12) { EmptyText = "Nothing measured yet" }; private double _many = 20;
    private void Floors() => _floors.Set(["Input", "Range", "Bandwidth", "Level setting", "Noise", "Measured"], [.. Ui.Floors.Select(f => new[] { f.Connector, $"{Eng.Neat(f.X[0], "Hz", 4)} to {Eng.Neat(f.X[^1], "Hz", 4)}", Eng.Neat(f.Rbw, "Hz", 3), $"{Units.F(f.Level, "0")} dBm, {(f.Detector == Detector.Rms ? "RMS" : "Peak")}", $"{Units.F(f.Y.Average(), "0.0")} dBm", $"{f.Time:yyyy-MM-dd HH:mm}" })]);
    /// <summary>Measures the noise of the receiver with the settings of the page Spectrum: at the present level setting, or one after the other at all that the automatic level can choose.</summary>
    public async Task Take(bool all)
    {
        List<NoiseFloor> got = []; int of = 1; void Add(NoiseFloor f) { Ui.Floors.RemoveAll(q => q.Unit == f.Unit && q.Connector == f.Connector && q.Attenuation == f.Attenuation && Math.Abs(q.Level - f.Level) < .1 && q.Rbw == f.Rbw && q.Detector == f.Detector && q.X.Length == f.X.Length && q.X[0] == f.X[0] && q.X[^1] == f.X[^1]); Ui.Floors.Add(f); while (Ui.Floors.Count > 100) Ui.Floors.RemoveAt(0); }
        bool whole = await Measure(all ? "Measuring the noise at all level settings…" : "Measuring the noise…", (m, p, stop) =>
        {
            var s = Quiet(); m.Generate(s); double[] levels = all ? m.SpectrumLevels(s) : [double.NaN]; of = levels.Length; s.Input.AutoLevel = !all && Ui.Input.AutoLevel; int n = (int)_many; for (int l = 0; l < of; l++)
            {
                if (all) s.Input.Level = levels[l]; double[] sum = []; SpectrumData d = null!; for (int i = 0; i < n; i++) { stop.ThrowIfCancellationRequested(); d = m.Spectrum(s, stop); if (sum.Length == 0) sum = new double[d.Y.Length]; for (int k = 0; k < sum.Length; k++) sum[k] += Math.Pow(10, d.Y[k] / 10) / n; p.Report((l + (i + 1.0) / n) / of); }
                got.Add(new() { Unit = ThisUnit.Serial, Connector = s.Input.Connector, Attenuation = s.Input.Attenuation, Level = d.Level - s.Input.Loss, Rbw = d.Rbw, Detector = d.Detector, Time = DateTime.Now, X = d.X, Y = [.. sum.Select(v => Math.Round(10 * Math.Log10(v), 3))] });
            }
            return true;
        });
        if (got.Count == 0) return; foreach (var f in got) Add(f); Floors(); W.SaveSoon(); W.Data.Again(); W.Touch(); var stands = got.SelectMany(f => SpectrumAnalysis.Stands(f.Y, 12).Select(i => f.X[i])).GroupBy(v => Math.Round(v / 1e5)).OrderByDescending(g => g.Count()).Select(g => g.First()).ToList(); string many = all ? $" at {got.Count} of {of} level settings" : "";
        if (stands.Count > 0) Say($"Measured{many}, but a signal stands above the noise at {Eng.Neat(stands[0], "Hz", 5)}{(stands.Count > 1 ? $" and {stands.Count - 1} other places" : "")}: is the input really without signal?", true); else Say($"{(whole ? "Measured" : "Stopped, measured")}{many}");
    }
    private FrameworkElement Noise()
    {
        var use = _f.Check("Subtract the noise from the spectrum", () => Ui.SubtractNoise, v => { Ui.SubtractNoise = v; W.Data.Again(); W.Touch(); W.SaveSoon(); W.RefreshCards(); }, "Only where a noise spectrum for exactly the present settings exists. Weak signals are then measured more accurately, down to about 10 dB below the noise when enough spectra are averaged."); var now = UiBuild.Button("Measure for the present settings", "\uE768", () => _ = Take(false), "Measures the average noise with the settings of the page Spectrum, at the level setting that it has now"); var all = UiBuild.Button("Measure at all level settings", "\uE768", () => _ = Take(true), "Measures the average noise once at every level setting that the automatic level can choose, in steps of 5 dB. The noise is then always subtracted, whatever level setting the signal needs.\nIt takes about as many times longer; what was measured before a stop is kept.");
        void Less() { Floors(); W.SaveSoon(); W.Data.Again(); W.Touch(); } _floors.Remove = i => { if (i >= Ui.Floors.Count) return false; Ui.Floors.RemoveAt(i); Less(); return true; }; var x = UiKit.IconButton("\uE74D", "Remove the selected line (Delete), or all lines when none is selected", () => { if (_floors.Delete() || Ui.Floors.Count == 0 || !MainWindow.Ask(Window, "Remove all noise spectra?")) return; Ui.Floors.Clear(); Less(); }); var top = UiBuild.Card("Measure", UiBuild.Stack(UiBuild.Rows(("Averages", _f.Value("", () => _many, v => _many = Math.Round(v), 1, 1000, "Number of spectra for the average", "", 4))).LeftSide(), UiBuild.Wrap(now, all).Top(6), use.Top(8)), "\uE9D9"); var list = UiBuild.Card("Noise spectra", _floors, "\uE8FD", x); list.Margin = new Thickness(0); top.Margin = new Thickness(0, 0, 0, 8); Floors(); var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(list); return Page("Take the signal off and put a 50 Ω load on the input. The noise belongs to one combination of input, range, bandwidth and level setting; with the automatic level a stronger signal uses another setting, so measure at all level settings then.", d);
    }

    // ================================================================== inputs below 10 MHz
    private readonly ResultTable _lows = new(12) { WidestLast = 150, EmptyText = "Not calibrated: the program uses its own numbers, which were measured with another unit" }; private string _from = "RF3", _to = "RF2"; public ResultTable LowTable => _lows;
    private void Lows() { double[] at = [1e5, 3e5, 1e6, 3e6, 9e6]; _lows.Set(["Input", "Measured with", .. at.Select(f => Eng.Neat(f, "Hz", 3)), "Date"], [.. Ui.LowCals.Select(c => (string[])[UnitPage.Label(c.Connector), c.How + (ThisUnit.Made(c.Unit) ? "" : $" (unit {c.Unit}, not used)"), .. at.Select(f => Units.F(new LowRange.OwnCurve(c.F, c.Db).At(f), "+0.0;−0.0;0.0") + " dB"), $"{c.Time:yyyy-MM-dd HH:mm}"])]); }
    private void UseLow() { Ui.UseLow(); W.Changed(); W.SaveSoon(); Lows(); }
    private void Store(string connector, string how, LowRange.OwnCurve c) { Ui.LowCals.RemoveAll(q => q.Connector == connector && q.Unit == ThisUnit.Serial); Ui.LowCals.Add(new() { Unit = ThisUnit.Serial, Connector = connector, How = how, Time = DateTime.Now, F = c.F, Db = c.Db }); }
    /// <summary>Calibrates RF 1 and RF 2 without a cable, and RF 4 with what these two have in common.</summary>
    public async Task WithoutCables(bool ask = true)
    {
        if (ask && !MainWindow.Ask(Window, "Is nothing connected to RF 1 and RF 2?\n\nThe generator gives −30 dBm at RF 1 and then −20 dBm at RF 2, and the receiver measures at the same connector. Something that is connected there changes the result.\n\nStart now?")) return; LowRange.OwnCurve? a = null, b = null;
        if (!await Measure("Calibrating below 10 MHz…", (m, p, stop) => { a = m.CalibrateLow("RF1", "RF1", v => p.Report(v / 2), stop); b = m.CalibrateLow("RF2", "RF2", v => p.Report(.5 + v / 2), stop); return true; })) return; Store("RF1", "Inside the unit", a!); Store("RF2", "Inside the unit", b!); if (!Ui.LowCals.Any(q => q.Connector == "RF4" && q.Unit == ThisUnit.Serial && q.How.StartsWith("Cable"))) Store("RF4", "Average of RF 1 and RF 2", new(a!.F, [.. a.Db.Zip(b!.Db, (x, y) => Math.Round((x + y) / 2, 2))])); UseLow(); Say("Calibrated, and in use");
    }
    /// <summary>Calibrates one input with a short cable from an output.</summary>
    public async Task WithCable(string output, string input, bool ask = true)
    {
        if (output == input) { Say("Choose two different connectors", true); return; } if (ask && !MainWindow.Ask(Window, $"Is a short cable connected from {UnitPage.Label(output)} to {UnitPage.Label(input)}, without an attenuator?\n\nThe generator gives {(input == "RF1" ? "−10" : "−20")} dBm.\n\nStart now?")) return; LowRange.OwnCurve? c = null;
        if (!await Measure($"Calibrating {UnitPage.Label(input)} below 10 MHz…", (m, p, stop) => { c = m.CalibrateLow(output, input, p.Report, stop); return true; })) return; Store(input, $"Cable from {UnitPage.Label(output)}", c!); UseLow(); Say("Calibrated, and in use");
    }
    private FrameworkElement Low()
    {
        void Gone() { UseLow(); } _lows.Remove = i => { if (i >= Ui.LowCals.Count) return false; Ui.LowCals.RemoveAt(i); Gone(); return true; }; var use = _f.Check("Use the calibration", () => Ui.UseLowCals, v => { Ui.UseLowCals = v; UseLow(); }, "Without it the program only uses its own numbers, which were measured with one unit"); var auto = UiBuild.Button("Measure without cables", "\uE768", () => _ = WithoutCables(), "RF 1 and RF 2 are output and input at the same time: the generator and the receiver work at the same connector, one after the other. RF 4 gets the average of the two: its receiver behind the connector is the same.\nTakes about 10 s.");
        var from = _f.List(() => [.. new[] { ("RF1", "RF 1", ""), ("RF2", "RF 2", ""), ("RF3", "RF 3 OUT", "") }.Where(q => q.Item1 != _to)], () => _from, v => _from = v, "Output of the generator. The connector of the input is not in the list."); var to = _f.List(() => [.. new[] { ("RF1", "RF 1", ""), ("RF2", "RF 2", ""), ("RF4", "RF 4 IN", "") }.Where(q => q.Item1 != _from)], () => _to, v => _to = v, "Input that is calibrated. The connector of the generator is not in the list."); from.Width = to.Width = 104; var go = UiBuild.Button("Measure with this cable", "\uE768", () => _ = WithCable(_from, _to), "The most exact way, for one input: a short cable without attenuator. Needed for RF 4 IN when it must be better than about 0.5 dB."); TextBlock T(string s) { var t = UiKit.Colored(s, "TextSecondary", 13); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 8, 0); return t; } var arrow = T("→"); arrow.Margin = new Thickness(8, 0, 8, 0); go.Margin = new Thickness(12, 0, 0, 0);
        var top = UiBuild.Card("Measure", UiBuild.Stack(auto.LeftSide(), UiBuild.Wrap(T("Or a cable from"), from, arrow, to, go).Top(10), use.Top(10)), "\uE9D9"); top.Margin = new Thickness(0, 0, 0, 8); var x = UiKit.IconButton("\uE74D", "Remove the selected line (Delete), or all lines when none is selected", () => { if (_lows.Delete() || Ui.LowCals.Count == 0 || !MainWindow.Ask(Window, "Remove all calibrations below 10 MHz?")) return; Ui.LowCals.Clear(); Gone(); }); var list = UiBuild.Card("Added to the numbers of the program", _lows, "\uE8FD", x); list.Margin = new Thickness(0); Lows(); var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(list);
        return Page("The unit is only specified from 10 MHz. Below it the program corrects the level of the receiver, up to 6.4 dB at 100 kHz, with numbers that were measured with one unit. Here you measure how much your own unit differs, with its own generator, compared with 20 MHz. Below 300 kHz the generator itself is only known within about 0.5 dB.", d);
    }

    // ================================================================== the calibrations of the unit itself
    private readonly ResultTable _inUnit = new(12, 200, 110, 120, 60, 200) { WidestLast = 290 }; private UnitCalibration[] _own = []; private string _ownOf = "?"; public ResultTable UnitTable => _inUnit; public IReadOnlyList<UnitCalibration> UnitCalibrations => _own;
    private FrameworkElement InUnit()
    {
        var go = UiBuild.Button("Start the selected calibration", "\uE768", () => { if (_inUnit.Selected >= 0 && _inUnit.Selected < _own.Length) _ = CalibrateUnit(_own[_inUnit.Selected]); }, "First comes a question: nothing may be connected, and the unit overwrites the data that it stored before").Help("unit calibrations"); var list = UiBuild.Card("Calibrations of the menu Maintenance", UiBuild.Stack(_inUnit, go.LeftSide().Top(10)), "\uE90F"); list.Margin = new Thickness(0); list.VerticalAlignment = VerticalAlignment.Top;
        void Now() { bool on = _inUnit.Selected >= 0 && _inUnit.Selected < _own.Length && _own[_inUnit.Selected].Fits(o => W.Info?.Has(o) == true); go.IsEnabled = on && W.Connected; } _inUnit.Picked += _ => Now(); InUnitRows(); Now(); list.IsVisibleChanged += async (_, _) => { if (!list.IsVisible) return; await ReadCals(); Now(); };
        return Page("The unit can calibrate some of its own boards. It stores the result in its own memory and uses it for all its measurements, also without this program.\nThis is not needed regularly: do it after new firmware when the unit asks for it, after a repair, or when a self-test or a comparison shows that it is needed. Nothing may be connected to the unit, and it must be warm.", list);
    }
    /// <summary>Which calibrations this unit has.</summary>
    public async Task ReadCals()
    {
        string s = W.Connected ? W.Info?.Serial ?? "" : ""; if (s == _ownOf) return; if (s.Length == 0) _own = []; else if (W.Busy != null) return; else try { _own = await W.Engine.Run(m => m.Unit.Calibrations()); } catch (CmuException e) { Say(e.Message, true); return; } _ownOf = s; InUnitRows();
    }
    private void InUnitRows()
    {
        _inUnit.EmptyText = W.Connected ? "The firmware of this unit has no remote control for its calibrations: they are in its menu Maintenance" : "Connect the unit: its calibrations are read then"; bool Fits(UnitCalibration c) => c.Fits(o => W.Info?.Has(o) == true); UnitCal? Last(UnitCalibration c) => Ui.UnitCals.LastOrDefault(q => q.Name == c.Name && q.Unit == ThisUnit.Serial);
        _inUnit.Set(["Calibration", "For this unit", "Last done here", "Result", "What it does"], [.. _own.Select(c => new[] { c.Title, Fits(c) ? "yes" : "option not built in", Last(c) is { } l ? $"{l.Time:yyyy-MM-dd HH:mm}" : "–", Last(c) is { } r ? r.Good ? "done" : "failed" : "", $"{c.What}.{(c.Extra.Length > 0 ? " " + c.Extra : "")}{(Last(c) is { Good: false, Remark.Length: > 0 } x ? $" The unit said: {x.Remark}." : "")}" })], [.. _own.Select(c => !Fits(c) ? "TextDimmed" : Last(c) is { Good: false } ? "ErrorBrush" : "TextPrimary")]);
    }
    /// <summary>The question before a calibration: what must be taken off, what is overwritten, and that it cannot be stopped.</summary>
    private static string Warning(UnitCalibration c) => $"{c.Title}: the unit calibrates itself.\n\n1.  Take EVERYTHING off the unit first: all cables at RF 1, RF 2, RF 3 and RF 4, AF, AUX and I/Q, and antennas. Only the mains cable and the cable to this computer stay.\n{(c.Extra.Contains("CMU-Z6") ? "     Exception: " + c.Extra + "\n" : "")}2.  The unit must be warm: on for at least 30 minutes.\n3.  The unit OVERWRITES the data of its last calibration of this kind. The old data cannot be brought back.\n4.  It cannot be stopped. Do not switch the unit off before it is ready; it can take some minutes.\n\nIs nothing connected to the unit, and must the calibration start now?";
    public async Task CalibrateUnit(UnitCalibration c)
    {
        if (_stop != null || !W.Connected) { if (!W.Connected) Say("Connect the unit first", true); return; } if (!c.Fits(o => W.Info?.Has(o) == true)) { Say("This unit does not have the option for this calibration", true); return; } if (!MainWindow.Ask(Window, Warning(c))) { Say("Not started: nothing was changed in the unit"); return; }
        UnitTestResult? r = null; var quiet = Quiet(); foreach (var o in quiet.Audio.Ch) o.Out.On = false; bool ok = await Measure($"Calibration in the unit: {c.Title}…", (m, p, _) => { m.Generate(quiet); m.AudioOutputs(quiet); r = m.Unit.Calibrate(c, (_, q) => p.Report(q)); return true; }, true); W.ApplyAudio(); if (!ok || r == null) return;
        bool good = r.State == UnitTestState.Passed; string said = r.Remark.TrimEnd('.'); if (said.Length == 0 && !good) said = string.Join(", ", r.Bad.Take(3).Select(l => $"{l.Name}: {l.Value}")); Ui.UnitCals.Add(new() { Unit = ThisUnit.Serial, Name = c.Name, Time = DateTime.Now, Good = good, Remark = said }); W.SaveSoon(); InUnitRows();
        Say(good ? $"{c.Title}: calibrated in {Eng.Duration(r.Seconds)}. The unit stored the result." : r.State == UnitTestState.Missing ? $"{c.Title}: this unit cannot do it{(said.Length > 0 ? ": " + said : "")}" : $"{c.Title}: failed{(said.Length > 0 ? ": " + said : "")}", !good);
    }

    // ================================================================== I/Q recorder
    private FrameworkElement Offset()
    {
        var state = UiKit.Colored("", "TextPrimary", 14, true); void Show() { bool on = Ui.IOffset != 0 || Ui.QOffset != 0; state.Text = on ? $"In use: I {Eng.Neat(Ui.IOffset, "V", 4)}, Q {Eng.Neat(Ui.QOffset, "V", 4)}, measured {Ui.IqTime:yyyy-MM-dd HH:mm}" : "No correction"; state.SetResourceReference(TextBlock.ForegroundProperty, on ? "OnBrush" : "TextSecondary"); } Show();
        var go = UiBuild.Button("Measure", "\uE768", async () => { double a = 0, b = 0, level = 0; if (await Measure("Measuring the direct voltage…", (m, p, stop) => { var s = Quiet(); s.IOffset = s.QOffset = 0; m.Generate(s); s.Signal.Samples = 32768; s.Signal.Trigger = new(); for (int i = 0; i < 5; i++) { stop.ThrowIfCancellationRequested(); var d = m.Signal(s); a += d.Record.I.Average() / 5; b += d.Record.Q.Average() / 5; level = IqAnalysis.Average(d.Record); p.Report((i + 1) / 5.0); } return true; })) { double dc = 10 * Math.Log10((a * a + b * b) / 50 * 1e3); if (dc > level - 3 && level > -60) { Say("There is a signal at the center frequency: take it off first.", true); return; } (Ui.IOffset, Ui.QOffset, Ui.IqTime) = (a, b, DateTime.Now); W.Changed(); W.SaveSoon(); Show(); Say("Measured, and in use"); } }, "Measures with the settings of the page Signal"); var none = UiBuild.Button("Remove", "\uE74D", () => { Ui.IOffset = Ui.QOffset = 0; W.Changed(); W.SaveSoon(); Show(); }, "No correction any more");
        var c = UiBuild.Card("Direct voltage of the I/Q recorder", UiBuild.Stack(state, UiBuild.Wrap(go, none).Top(10)), "\uE95B"); c.Margin = new Thickness(0); c.VerticalAlignment = VerticalAlignment.Top; return Page("The converters of the I/Q recorder have a small direct voltage. In the spectrum of the page Signal it looks like a weak signal exactly at the center frequency. Take the signal off (or choose a center without signal), then measure. The value belongs to the level setting of the input, so for this correction a fixed level is better.", c);
    }

    // ================================================================== frequency response
    private readonly ResultTable _cals = new(12) { EmptyText = "Nothing measured yet: the page Response and the wizards measure these references" };
    private readonly MultiPlot _calPlot = new("Reference") { XTitle = "Frequency", XUnit = "Hz", EmptyText = "Select a reference to see its curve" }; private PlotBox _calBox = null!; private Button _asTable = null!; private object? _calShown; /// <summary>The movable border between the references and their plot.</summary>
    public GridSplitter ReferenceGrip { get; private set; } = null!; public ResultTable References => _cals; public PlotBox ReferencePlot => _calBox;
    private static string Range(ResponseCal c) => $"{Eng.Neat(c.X[0], "Hz", 5)} to {Eng.Neat(c.X[^1], "Hz", 5)}";
    private ResponseCal? Picked => _cals.Selected >= 0 && _cals.Selected < Ui.ResponseCals.Count ? Ui.ResponseCals[_cals.Selected] : null;
    /// <summary>The curve of the selected reference.</summary>
    private void Curve()
    {
        var c = Picked; string no = c == null ? "" : NoTable(c); _asTable.IsEnabled = c != null && no.Length == 0; _asTable.ToolTip = "Use as external loss: this curve becomes a line on the first tab, with the loss of the whole direct connection (all cables together)" + (no.Length > 0 ? "\n" + no : ""); if (ReferenceEquals(c, _calShown) && c != null) return; _calShown = c; _calPlot.Warning = c?.Fault() is { Length: > 0 } f ? $"This reference is not used: {f}." : "";
        if (c == null) { _calPlot.SetCurves([]); (_calBox.Title, _calBox.Sub) = ("Reference", ""); return; } _calPlot.SetAuto(true, true); CalibrationCheck.Draw(_calPlot, W, c); (_calBox.Title, _calBox.Sub) = (KindName(c), $"{Way(c)}   •   {Units.F(c.Level, "0.#")} dBm{(c.Others.Count > 0 ? $" and {c.Others.Count} other level{(c.Others.Count > 1 ? "s" : "")}" : "")}   •   {c.Time:yyyy-MM-dd HH:mm}");
    }
    private void Cals() { _cals.Set(["Kind", "From", "To", "Range", "Points", "Level", "Measured"], [.. Ui.ResponseCals.Select(c => new[] { KindName(c), c.Output, c.Input, Range(c), $"{c.X.Length}", c.Others.Count > 0 ? $"{c.Others.Count + 1} levels, {Units.F(c.AllLevels()[0], "0.#")} to {Units.F(c.AllLevels()[^1], "0.#")} dBm" : $"{Units.F(c.Level, "0.#")} dBm", c.Fault().Length > 0 ? "Not used: " + c.Fault() : $"{c.Time:yyyy-MM-dd HH:mm}" })]); if (_cals.Selected >= Ui.ResponseCals.Count) _cals.Select(Ui.ResponseCals.Count - 1); Curve(); }
    private FrameworkElement Responses()
    {
        void Less() { Cals(); W.SaveSoon(); W.RefreshCards(); W.Touch(); } _cals.Remove = i => { if (i >= Ui.ResponseCals.Count) return false; Ui.ResponseCals.RemoveAt(i); Less(); return true; }; var x = UiKit.IconButton("\uE74D", "Remove the selected line (Delete), or all lines when none is selected", () => { if (_cals.Delete() || Ui.ResponseCals.Count == 0 || !MainWindow.Ask(Window, "Remove all references?")) return; Ui.ResponseCals.Clear(); Less(); }); var c = UiBuild.Fill("References", _cals, "\uE8FD", x); c.Margin = new Thickness(0); _asTable = UiKit.IconButton("\uEC4A", "Use as external loss", () => { if (Picked is { } r) FromReference(W, r); }, "Use as external loss"); _asTable.SetValue(ToolTipService.ShowOnDisabledProperty, true); _calBox = new PlotBox("Reference", "calibration", _calPlot, [_asTable, .. PlotTools.ForCurves(_calPlot, "Reference")]);
        var g = new Grid(); g.RowDefinitions.Add(new() { MinHeight = 120 }); g.RowDefinitions.Add(new() { Height = new GridLength(8) }); g.RowDefinitions.Add(new() { MinHeight = 230 }); Grid.SetRow(_calBox, 2); g.Children.Add(c); g.Children.Add(_calBox); ReferenceGrip = UiKit.Splitter(g, 1, true, () => Ui.ReferenceRows, v => { Ui.ReferenceRows = v; W.SaveSoon(); }, .36); _cals.Picked += _ => Curve(); if (Ui.ResponseCals.Count > 0) _cals.Select(Ui.ResponseCals.Count - 1); Cals(); _cals.Loaded += (_, _) => _cals.Dispatcher.InvokeAsync(_cals.Reveal, System.Windows.Threading.DispatcherPriority.Loaded); Window.Activated += (_, _) => { Cals(); Floors(); List(); }; return Page("One reference of every kind is kept for each combination of generator output and input. They are measured on the page Response (card \"Calibration of the response\") and by the wizards. The plot shows the selected one: a direct connection can also be used as an external loss.", g);
    }
}
