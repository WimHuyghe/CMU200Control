// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Microsoft.Win32;

namespace Cmu200.App.Views;

/// <summary>The virtual cables of the simulator: one line for each cable, with its two ends, what it goes through and its loss.</summary>
public sealed class CablesCard
{
    private const string Topic = "simulator"; private readonly MainWindow W; private UiState Ui => W.Ui; private readonly Action _changed; private readonly Fields _f; private Fields _rows = new(); private readonly StackPanel _list = new(); private readonly List<Line> _lines = []; private readonly FrameworkElement _table, _edit; private readonly PointsBox _points = new("dB", 128); private readonly TextBlock _title = UiKit.Colored("", "TextPrimary", 13.5, true), _range = UiKit.Colored("", "TextSecondary", 12.5), _device = UiKit.Colored("", "TextSecondary", 13); private readonly Button _add, _from; private VirtualCable? _sel;
    /// <summary>One line with its controls (also for the self test).</summary>
    public sealed record Line(VirtualCable Of, Border Box, CheckBox On, ComboBox From, ComboBox Through, ComboBox Kind, ValueBox Loss, TextBlock Say, ComboBox To);
    public IReadOnlyList<Line> Lines => _lines; public VirtualCable? Selected => _sel; public FrameworkElement Root { get; } public bool TableOpen => _edit.Visibility == Visibility.Visible; public PointsBox Points => _points;

    public CablesCard(MainWindow w, Action changed)
    {
        W = w; _changed = changed; _f = new(Used); _add = UiKit.IconButton("\uE710", "Add a virtual cable", Add).Help(Topic); var load = UiKit.IconButton("\uE8E5", "Open: a CSV or S2P file with the gain or the loss of a device. So the simulator has your own device.", Load).Help(Topic); _from = UiKit.IconButton("\uE71B", "From the program: an external loss of the calibration, a reference, or a stored curve of the page Response", () => { }).Help(Topic); _from.Click += (_, _) => FromMenu(_from).IsOpen = true;
        var what = _f.Combo([(SimDut.Cable, "The cables of this list"), (SimDut.Radio, "FM radio 433.5 MHz"), (SimDut.Tuner, "Stereo receiver 98 MHz")], () => Ui.VirtualDevice, v => Ui.VirtualDevice = v, "What is connected to the simulated unit.\nThe cables of this list: every cable has its own ends, part and loss.\nThe two receivers have several connections (radio frequency and audio), so they take the place of the list.", Topic, 250); what.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetName(what, "What is connected");
        _points.Help(Topic); _points.Changed += (x, y) => { if (_sel is not { } c) return; (c.F, c.Db) = (x, y); Used(); }; var head = new DockPanel { Margin = new Thickness(0, -2, 0, 4) }; var icons = new StackPanel { Orientation = Orientation.Horizontal, Children = { load, _from } }; DockPanel.SetDock(icons, Dock.Right); head.Children.Add(icons); head.Children.Add(_title); _title.TextWrapping = TextWrapping.NoWrap; _title.TextTrimming = TextTrimming.CharacterEllipsis; _range.Margin = new Thickness(0, 2, 0, 0);
        var frame = new Border { BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 10, 8), Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed, Child = UiBuild.Stack(head, _points, _range) }; frame.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); _edit = frame;
        var names = Columns(); foreach (var (t, k) in new[] { ("From", 1), ("Through", 2), ("Loss", 3), ("To", 5) }) { var q = UiKit.Colored(t, "TextSecondary", 12.5); q.Margin = new Thickness(k == 1 ? 6 : 8, 0, 0, 2); Grid.SetColumn(q, k); names.Children.Add(q); } names.Margin = new Thickness(5, 6, 5, 0);
        _table = UiBuild.Stack(names, _list, _edit); _device.Margin = new Thickness(0, 8, 0, 0); var card = UiBuild.Card("Virtual cables", UiBuild.Stack(what, _device, _table), "\uE8CE", _add).Help(Topic); card.Margin = new Thickness(0, 0, 0, 8); Root = card; Refresh();
    }
    private static Grid Columns() { var g = new Grid(); foreach (var (v, star, least) in new[] { (30.0, false, 0.0), (1.3, true, 110), (1.35, true, 110), (.8, true, 96), (104, false, 0), (.85, true, 96), (34, false, 0) }) g.ColumnDefinitions.Add(new() { Width = new GridLength(v, star ? GridUnitType.Star : GridUnitType.Pixel), MinWidth = least }); return g; }

    // ------------------------------------------------------------------ changes
    private void Used() { W.SimDutChanged(); W.SaveSoon(); Refresh(); _changed(); W.Touch(); }
    /// <summary>After a change of a line: what does not fit any more follows, and a connector keeps one cable.</summary>
    private void Changed(VirtualCable c)
    {
        string to = c.To; c.Fit(); var off = VirtualCable.Plug(Ui.VirtualCables, c); if (off.Length > 0) MainWindow.Say($"A connector has one cable. Not connected any more: {string.Join("; ", off.Select(q => q.Way))}"); else if (!c.On) MainWindow.Say($"Not connected: {c.Way}"); Used();
    }
    public void Add() { var c = VirtualCable.Next(Ui.VirtualCables); Ui.VirtualCables.Add(c); _sel = c; Used(); MainWindow.Say(c.On ? $"A new cable: {c.Way}" : "A new cable, not connected yet: all connectors have one. Check it to connect it in place of another one."); }
    /// <summary>Removes a cable; the next one is selected then when the keyboard was there, so Delete can be pressed again.</summary>
    public void Drop(VirtualCable c)
    {
        int i = Ui.VirtualCables.IndexOf(c); if (i < 0) return; bool keys = _lines.Find(l => l.Of == c)?.Box.IsFocused == true; Ui.VirtualCables.RemoveAt(i); if (_sel == c) _sel = keys && Ui.VirtualCables.Count > 0 ? Ui.VirtualCables[Math.Min(i, Ui.VirtualCables.Count - 1)] : null; Used(); if (keys && _sel != null) _lines.Find(l => l.Of == _sel)?.Box.Focus(); MainWindow.Say($"The virtual cable {c.Way} is removed");
    }
    public void Select(VirtualCable? c) { _sel = c; foreach (var l in _lines) Paint(l); Table(); }

    // ------------------------------------------------------------------ the lines
    public void Refresh()
    {
        // the same cables: the lines stay, so the box where someone types keeps the cursor
        if (!_lines.Select(l => l.Of).SequenceEqual(Ui.VirtualCables)) { _rows = new(); _lines.Clear(); _list.Children.Clear(); foreach (var c in Ui.VirtualCables) _lines.Add(Make(c)); if (_lines.Count == 0) _list.Children.Add(UiKit.Colored("Nothing is connected to the simulated unit. The plus adds a cable.", "TextSecondary", 13)); if (_sel != null && !Ui.VirtualCables.Contains(_sel)) _sel = null; }
        _f.Refresh(); _rows.Refresh(); foreach (var l in _lines) Paint(l); bool list = Ui.VirtualDevice == SimDut.Cable; _table.Visibility = list ? Visibility.Visible : Visibility.Collapsed; _add.Visibility = _table.Visibility; _device.Visibility = list ? Visibility.Collapsed : Visibility.Visible; Table();
        _device.Text = Ui.VirtualDevice == SimDut.Radio ? "A handheld FM radio on 433.5 MHz, behind 30 dB. With a generator on it receives, and its loudspeaker is at AF IN. With both generators off it transmits, with the sound of AF OUT at its microphone. It is at the input and the output that are chosen." : "A stereo receiver, tuned to 98 MHz, at the output of the generator. Its left channel is at AF IN and its right channel at AUX 1.";
    }
    private string Remark(VirtualCable c, string end) => Ui.VirtualCables.Any(q => q != c && q.On && (q.To == end || q.From == end && !VirtualCable.IsSource(end))) ? "in use" : "";
    private Line Make(VirtualCable c)
    {
        bool audio() => W.HasAudioTab || VirtualCable.IsAudio(c.From); var g = Columns(); void Put(FrameworkElement e, int k, string name) { Grid.SetColumn(e, k); e.VerticalAlignment = VerticalAlignment.Center; e.Margin = new Thickness(k == 0 ? 2 : 6, 0, 0, 0); AutomationProperties.SetName(e, name); g.Children.Add(e); }
        var on = _rows.Check("", () => c.On, v => { c.On = v; Changed(c); }, "Connected. Without the mark the cable stays in the list, but it is not connected: so you can change between a device and a direct connection.\nA connector has one cable, so another cable at the same connector is taken off.", Topic); on.MinWidth = 0; Put(on, 0, "Connected");
        var from = _rows.List(() => [.. VirtualCable.RfOut.Concat(audio() ? VirtualCable.AfOut : []).Select(k => (k, VirtualCable.Label(k), Remark(c, k))), .. VirtualCable.Sources.Select(s => (s.Key, s.Name, ""))], () => c.From, v => { c.From = v; Changed(c); }, "Where the cable starts: an output of the unit, or a signal from outside: an antenna with radio stations, a transmitter on 433.92 MHz, a crystal oscillator that warms up, or a noise source", Topic); Put(from, 1, "From");
        var through = _rows.List(() => [.. VirtualCable.Parts(c.From).Select(p => (p, VirtualCable.PartName(p), ""))], () => c.Part, v => { c.Part = v; Changed(c); }, "What is in the cable. \"Only the cable\" has nothing but the loss beside it. Every part has the response of a real one; the crystal, the inductor and the capacitor are in series. The loss comes behind the part.", Topic); Put(through, 2, "Through");
        var kind = _rows.List(() => [.. VirtualCable.Losses(c.From).Select(k => (k, k switch { CableLoss.Fixed => "Value", CableLoss.Typical => "Usual cable", _ => "Table" }, ""))], () => c.Kind, v => { c.Kind = v; _sel = v == CableLoss.Table ? c : _sel; Changed(c); }, "The external loss of this cable, with everything that is in it.\nValue: the same at every frequency. 0 dB is an ideal cable, a negative number is a gain.\nUsual cable: 2 to 6 dB, more at high frequencies, with the small waves of its connectors.\nTable: loss against frequency, typed or from a file. So any device can be simulated.", Topic); Put(kind, 3, "Loss");
        var loss = _rows.Value("dB", () => c.Loss, v => { c.Loss = v; Changed(c); }, VirtualCable.Least, VirtualCable.Most, "Loss of the cable and of everything in it: for example 20 dB for an attenuator of 20 dB. A negative number is a gain.", Topic, 5); loss.MinWidth = 0; loss.Width = double.NaN; Put(loss, 4, "Loss in dB"); var say = UiKit.Colored("", "TextSecondary", 12.5); say.TextWrapping = TextWrapping.NoWrap; say.TextTrimming = TextTrimming.CharacterEllipsis; Put(say, 4, "Loss"); say.Margin = new Thickness(8, 0, 0, 0);
        var to = _rows.List(() => [.. VirtualCable.Inputs(c.From).Select(k => (k, VirtualCable.Label(k), Remark(c, k)))], () => c.To, v => { c.To = v; Changed(c); }, "The input of the unit where the cable ends. Between RF 1 and RF 2 a cable works in both directions, unless there is an amplifier, a mixer or a bridge in it.", Topic); Put(to, 5, "To");
        var x = UiKit.IconButton("\uE74D", "Remove this cable (Delete for the selected one)", () => Drop(c)).Help(Topic); Put(x, 6, "Remove"); x.Margin = new Thickness(2, 0, 0, 0); _rows.Also(() => { loss.Visibility = c.Kind == CableLoss.Fixed ? Visibility.Visible : Visibility.Collapsed; say.Visibility = c.Kind == CableLoss.Fixed ? Visibility.Collapsed : Visibility.Visible; say.Text = c.Kind == CableLoss.Typical ? "2 to 6 dB" : c.F.Length == 0 ? "no points yet" : $"{c.F.Length} point{(c.F.Length == 1 ? "" : "s")}"; });
        var box = new Border { BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(6), Padding = new Thickness(3, 2, 3, 2), Margin = new Thickness(0, 0, 0, 3), Child = g, Focusable = true, FocusVisualStyle = null, Background = System.Windows.Media.Brushes.Transparent, ToolTip = null }; KeyboardNavigation.SetIsTabStop(box, false); _list.Children.Add(box); var l = new Line(c, box, on, from, through, kind, loss, say, to);
        // a click selects the line, one more click beside the fields takes the selection away
        bool was = false; box.PreviewMouseDown += (_, _) => { was = _sel == c; if (!was) Select(c); }; box.MouseDown += (_, e) => { if (was) Select(null); else box.Focus(); was = false; e.Handled = true; }; box.KeyDown += (_, e) => { if (e.Key != Key.Delete || !box.IsFocused) return; e.Handled = true; Drop(c); }; box.MouseEnter += (_, _) => Paint(l); box.MouseLeave += (_, _) => Paint(l); return l;
    }
    private void Paint(Line l) { bool on = l.Of == _sel; l.Box.SetResourceReference(Border.BorderBrushProperty, on ? "AccentBrush" : l.Box.IsMouseOver ? "TextDimmed" : "CardBorder"); foreach (FrameworkElement e in ((Grid)l.Box.Child).Children) if (e is not (CheckBox or Button)) e.Opacity = l.Of.On ? 1 : .55; }

    // ------------------------------------------------------------------ the table of the selected cable
    private VirtualCable? _shown; private (double[], double[]) _has;
    private void Table()
    {
        var c = Ui.VirtualDevice == SimDut.Cable && _sel?.Kind == CableLoss.Table ? _sel : null; _edit.Visibility = c == null ? Visibility.Collapsed : Visibility.Visible; if (c == null) { _shown = null; return; } if (_shown != c || !ReferenceEquals(_has.Item1, c.F)) { bool typed = _points.IsKeyboardFocusWithin && _shown == c; if (!typed) _points.Set(c.F, c.Db); } (_shown, _has) = (c, (c.F, c.Db));
        _title.Text = $"{c.Way}: loss{(c.Table.Length > 0 ? $", {c.Table}" : "")}"; _title.ToolTip = _title.Text; _from.Visibility = VirtualCable.IsAudio(c.From) ? Visibility.Collapsed : Visibility.Visible; _range.Text = c.F.Length == 0 ? "Type the loss in dB, or open a file. A gain is a negative number." : c.F.Length == 1 ? "One point: the same loss at every frequency" : $"Below {Eng.Neat(c.F[0], "Hz", 4)} and above {Eng.Neat(c.F[^1], "Hz", 4)} the loss stays as at the ends";
    }
    /// <summary>A table from somewhere else for the selected cable. At most 2000 points.</summary>
    public void Take(string name, double[] f, double[] loss)
    {
        if (_sel is not { } c) return; int[] ok = [.. Enumerable.Range(0, f.Length).Where(i => double.IsFinite(f[i]) && double.IsFinite(loss[i]) && f[i] > 0).OrderBy(i => f[i]).DistinctBy(i => f[i])]; if (ok.Length == 0) throw new InvalidDataException("This curve has no points."); int step = Math.Max(1, (ok.Length + 1999) / 2000); ok = [.. ok.Where((_, k) => k % step == 0 || k == ok.Length - 1)]; (c.Kind, c.Table, c.F, c.Db) = (CableLoss.Table, name, [.. ok.Select(i => f[i])], [.. ok.Select(i => Math.Round(loss[i], 3))]); _shown = null; Used(); MainWindow.Say($"{c.Way}: {c.F.Length} points of {name}, {Controls.Units.F(c.Db.Min(), "0.#")} to {Controls.Units.F(c.Db.Max(), "0.#")} dB loss");
    }
    private void Load() { var d = new OpenFileDialog { Filter = "Tables (*.csv;*.txt;*.s1p;*.s2p)|*.csv;*.txt;*.s1p;*.s2p|All files|*.*", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, W) == true) Dialogs.Try(W, () => Open(d.FileName)); }
    public void Open(string file) { var l = Trace.Read(file); var t = l.Find(q => q.Name.EndsWith("S21", StringComparison.Ordinal)) ?? l[0]; Take(Path.GetFileName(file), t.X, CalibrationWindow.LossOf(t).Loss); }
    /// <summary>What the program already has: external losses, direct connections that were measured, and stored curves in dB.</summary>
    public ContextMenu FromMenu(Button at)
    {
        var m = new ContextMenu { PlacementTarget = at, Placement = PlacementMode.Bottom }; void Group(string title, IEnumerable<(string Name, Action Do)> l) { var q = l.ToList(); if (q.Count == 0) return; if (m.Items.Count > 0) m.Items.Add(new Separator()); m.Items.Add(new MenuItem { Header = title, IsEnabled = false }); foreach (var (n, a) in q) { var i = new MenuItem { Header = n.Replace("_", "__") }; i.Click += (_, _) => Dialogs.Try(W, a); m.Items.Add(i); } }
        Group("External losses of the calibration", Ui.Corrections.Where(c => c.F.Length > 0).Select(c => (c.Name, (Action)(() => Take(c.Name, c.F, c.Loss))))); Group("References of the page Response", Ui.ResponseCals.Where(r => CalibrationWindow.NoTable(r).Length == 0).Select(r => ($"{UnitPage.Label(r.Output)} → {UnitPage.Label(r.Input)}, {r.Time:yyyy-MM-dd HH:mm}", (Action)(() => Take($"reference of {r.Time:yyyy-MM-dd HH:mm}", r.X, [.. r.Y.Select(v => -v)])))));
        Group("Stored curves", W.Traces.Where(t => t.Kind == TraceKind.Response && t.YUnit == "dB").Select(t => (t.Name, (Action)(() => Take(t.Name, t.X, [.. t.Y.Select(v => -v)]))))); if (m.Items.Count == 0) m.Items.Add(new MenuItem { Header = "There is no external loss, reference or stored curve in dB yet", IsEnabled = false }); return m;
    }
}
