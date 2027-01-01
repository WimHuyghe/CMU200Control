// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cmu200.App.Infrastructure;
using Cmu200.App.Views;
using ScottPlot;
using ScottPlot.WPF;

namespace Cmu200.App.Controls;

/// <summary>One curve of a <see cref="MultiPlot"/>. Curves with the same <see cref="Group"/> share a y axis (or a pane).</summary>
public sealed class Curve
{
    public required string Name { get; init; }
    public required string Group { get; init; }
    public required string AxisTitle { get; init; }
    /// <summary>Symbol for panes that are too low for the whole title.</summary>
    public string AxisShort { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Color { get; init; } = "#4DA3FF";
    /// <summary>Color of the axis (the color of the quantity, also when a trace has its own color).</summary>
    public string AxisColor { get; init; } = "#4DA3FF";
    public required double[] X { get; init; }
    public required double[] Y { get; init; }
    /// <summary>Envelope: a band between two curves with the same x values.</summary>
    public double[]? Lo { get; init; }
    public double[]? Hi { get; init; }
    public LinePattern Pattern { get; init; } = LinePattern.Solid;
    public float Width { get; init; } = 2f;
    public bool Markers { get; init; }
    public float MarkerSize { get; init; } = 5;
    public bool InLegend { get; init; } = true;
    /// <summary>Shown in the ruler and cursor readout.</summary>
    public bool Readout { get; init; } = true;
    public bool ForScale { get; init; } = true;
    /// <summary>Counts for the automatic x scale. A limit line does not: it can be much wider than the data.</summary>
    public bool ForX { get; init; } = true;
    /// <summary>Not drawn: it only gives the axes, for a plot that shows nothing but the persistence.</summary>
    public bool Hidden { get; init; }
    /// <summary>A name that stands at the left side of the plot, with a line to this curve; empty = none.</summary>
    public string Label { get; init; } = "";
    /// <summary>One level over the whole width of the plot, however it is scrolled: the first value of <see cref="Y"/>.</summary>
    public bool Across { get; init; }
    /// <summary>The values that decide the automatic y scale instead of all values of the curve (trend: the readings with the output on).</summary>
    public (double Lo, double Hi)? Scale { get; init; }
    /// <summary>The curve is drawn this much higher than its values are (a stack of curves). The ruler, the cursors and the export give the values without it.</summary>
    public double Shift { get; init; }
}

public sealed record PlotMark(double X, string Text, string Color);
/// <summary>A small arrow at a point of a curve (a peak), with a short upright text; <paramref name="Dot"/>: a round dot for a measured value instead. The first ones in a list get the best place for their text.
/// <paramref name="Flag"/>: a marker with its text (one or more lines) in a small box that always finds a place; <paramref name="Strong"/>: the selected one.</summary>
public sealed record PlotPoint(double X, double Y, string Group, string Text, string Color, bool Dot = false, bool Flag = false, bool Strong = false, object? Tag = null);

/// <summary>
/// Plot area of the sweep and trend views: several quantities in one plot (each with its own y axis) or in panes below each other with a common x axis.
/// Automatic or manual scaling per axis, mouse navigation as in the author's other applications, view history, ruler, two vertical and two horizontal cursors with differences.
/// </summary>
public sealed class MultiPlot : UserControl, IScalable
{
    private sealed class AxisGroup { public required string Key; public IYAxis Axis = null!; public string Title = "", Short = "", Unit = "", Color = ""; public List<Curve> Curves = []; }
    private sealed class Pane
    {
        public required WpfPlot Control;
        public List<AxisGroup> Groups = [];
        public ScottPlot.Plottables.VerticalLine? Ruler, CursorA, CursorB;
        public ScottPlot.Plottables.HorizontalLine? LevelC, LevelD;
        public FlagLayer? Flags; public PeakLayer? Peaks; public LabelLayer? Labels;
    }
    public sealed record View(double Left, double Right, Dictionary<string, (double Lo, double Hi)> Y, bool AutoX, bool AutoY);

    private readonly string _name; /// <summary>The name under which the legend and the pictures of this plot are known.</summary>
    public string PlotName => _name;
    private readonly Grid _grid = new();
    private readonly PlotLegend _legend = new();
    private readonly Border _rulerBox, _cursorBox;
    private readonly TextBlock _rulerText = new() { FontSize = 12 }, _cursorText = new() { FontSize = 12 };
    private readonly List<Pane> _panes = [];
    private List<Curve> _curves = [];
    private List<PlotMark> _marks = [];
    private List<PlotPoint> _points = [];
    private readonly Dictionary<string, (double Lo, double Hi)> _limits = [];
    /// <summary>The y limits of a quantity as they are drawn now (tests).</summary>
    public (double Lo, double Hi) LimitsOf(string group) => _limits.TryGetValue(group + (LogY ? "|log" : ""), out var l) ? l : (double.NaN, double.NaN);
    private double _x1 = 0, _x2 = 1;
    private bool _linking, _built;
    private readonly List<View> _back = [];
    private View? _beforeDrag;
    private double _menuX = double.NaN;
    private (Pane Pane, Point At)? _menuAt;
    private Point? _down;
    private int _dragCursor;

    // ------------------------------------------------------------------ options (set them, then call Redraw)
    public bool Separate { get; set; }
    public bool LogX { get; set; }
    public bool LogY { get; set; }
    public bool DateX { get; init; }
    public bool ShowGrid { get; set; } = true;
    public string XTitle { get; set; } = "";
    public string XUnit { get; set; } = "";
    public string EmptyText { get; set; } = "No data";
    public bool AutoX { get; private set; } = true;
    public bool AutoY { get; private set; } = true;
    /// <summary>The y axes keep their range (x follows, so a trend keeps running).</summary>
    public bool Frozen { get => !AutoY; set { if (value == AutoY) SetAuto(AutoX, !value); } }
    public event Action? FrozenChanged { add => ViewChanged += value; remove => ViewChanged -= value; }
    public bool RulerOn { get; private set; }
    public bool CursorsOn { get; private set; }
    public double CursorA { get; private set; } = double.NaN;
    public double CursorB { get; private set; } = double.NaN;
    /// <summary>The horizontal cursors C and D, in the unit of the axis that they belong to.</summary>
    public bool LevelsOn { get; private set; }
    public double LevelC { get; private set; } = double.NaN;
    public double LevelD { get; private set; } = double.NaN;
    /// <summary>The quantity (group of curves) whose axis the horizontal cursors belong to; null = not placed yet.</summary>
    public string? LevelGroup { get; private set; }
    /// <summary>A remark inside the plot, that is also in its pictures and in a report; empty = none.</summary>
    public string Note { get; set; } = "";
    /// <summary>A line above the curves: why the plot does not show what was asked; empty = none.</summary>
    public string Warning { get => _warnText.Text; set { if (_warnText.Text == value) return; _warnText.Text = value; _warnBox.Visibility = value.Length > 0 ? Visibility.Visible : Visibility.Collapsed; } }
    private readonly TextBlock _warnText = new() { FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = System.Windows.VerticalAlignment.Center };
    private readonly Border _warnBox = new() { Padding = new Thickness(10, 5, 10, 6), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 2, 0, 4), Visibility = Visibility.Collapsed, HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
    /// <summary>The x range that the trend wants to show (follow live); null = all data.</summary>
    public (double Left, double Right)? Follow { get; set; }
    /// <summary>The part of X that the automatic scale shows; null = all data.</summary>
    public (double Lo, double Hi)? BestX { get; set; }
    public bool CanGoBack => _back.Count > 0;
    /// <summary>The visible x range (plot coordinates: OLE date on a time axis, log10 on a logarithmic axis).</summary>
    public (double Left, double Right) VisibleX => (_x1, _x2); /// <summary>The scale of the first y axis.</summary>
    public (double Low, double High) VisibleY { get { if (_panes.Count == 0) return (0, 1); var l = _panes[0].Control.Plot.Axes.GetLimits(); return (l.Bottom, l.Top); } }
    /// <summary>The visible part in units of x when the plot does not show everything; null = everything.</summary>
    public (double Lo, double Hi)? ZoomedX => AutoX && !_pins.ContainsKey("") || AllX ? null : (Ux(_x1), Ux(_x2));
    /// <summary>All data are between the ends of the x axis.</summary>
    private bool AllX { get { double lo = double.PositiveInfinity, hi = double.NegativeInfinity; foreach (var c in _curves.Where(c => c.ForScale && c.ForX && c.X.Length > 0)) foreach (double v in new[] { Tx(c.X[0]), Tx(c.X[^1]) }) if (double.IsFinite(v)) (lo, hi) = (Math.Min(lo, v), Math.Max(hi, v)); return hi >= lo && _x1 <= lo && _x2 >= hi; } }
    /// <summary>Another part of x is visible (also while the mouse is dragged).</summary>
    public event Action? RangeChanged;
    private (double, double, bool) _told; private void TellRange() { var now = (_x1, _x2, AutoX); if (now == _told) return; _told = now; RangeChanged?.Invoke(); }

    /// <summary>The user zoomed or scrolled, or an automatic scale was switched.</summary>
    public event Action? ViewChanged;
    public event Action? UserMoved;
    /// <summary>Everything must be shown (button or middle click); comes before <see cref="ViewChanged"/>.</summary>
    public event Action? Fitted; /// <summary>A click on the arrow or the flag of a marker.</summary>
    public event Action<PlotPoint>? FlagClicked; /// <summary>The markers with the places of their arrows and flags, as they were drawn the last time (tests).</summary>
    public IReadOnlyList<(PlotPoint Point, Rect Arrow, Rect Flag)> Flags => _panes.Find(p => p.Flags != null)?.Flags?.Drawn ?? [];
    /// <summary>The peaks with the places of their arrows and texts; an empty text = there was no room (tests).</summary>
    public IReadOnlyList<(PlotPoint Point, Rect Arrow, Rect Text)> PeakTexts => _panes.Find(p => p.Peaks != null)?.Peaks?.Drawn ?? [];
    /// <summary>A double click on a vertical line of <see cref="Marks"/>: the user wants it away.</summary>
    public event Action<PlotMark>? MarkRemoved; private PlotMark? _onMark;
    private PlotMark? MarkUnder(Pane pane, Point p) { if (MarkRemoved == null) return null; double s = Scale(pane.Control); return _marks.Find(m => double.IsFinite(Tx(m.X)) && Math.Abs(pane.Control.Plot.GetPixel(new Coordinates(Tx(m.X), 0)).X - p.X * s) < 8 * s); }
    /// <summary>For the tests: the place of a vertical line, and what a double click there does.</summary>
    public Point MarkPlace(PlotMark m) { var c = _panes[0].Control; var area = c.Plot.LastRender.DataRect; double s = Scale(c); return new(c.Plot.GetPixel(new Coordinates(Tx(m.X), 0)).X / s, area.VerticalCenter / s); }
    public bool DoubleClick(Point p) { if (MarkUnder(_panes[0], p) is not { } m) return false; MarkRemoved?.Invoke(m); return true; }
    /// <summary>The whole right-click menu below the pictures, with "-" for a divider: views, cursors, and what the page adds.</summary>
    /// <summary>The menu as the user sees it now, "-" for a divider (for the self test).</summary>
    public string[] ShownMenu() { var p = _panes[0].Control; PlotKit.BuildMenu(p, _name, FullMenu); return PlotKit.MenuNames(p); }
    public (string Text, Action Do)[] FullMenu => [("Previous view (undo zoom / scroll)", Back), .. ViewItems, PlotKit.Divider, .. CursorMenu(), PlotKit.Divider, .. MenuItems];
    /// <summary>Extra items that change the view, right below Previous view.</summary>
    public (string Text, Action Do)[] ViewItems { get; set; } = [];
    /// <summary>Extra items of the right-click menu, below the cursors.</summary>
    public (string Text, Action Do)[] MenuItems { get; set; } = [];
    /// <summary>A click with the left button without moving the mouse, in units of x.</summary>
    public event Action<double>? Clicked;
    /// <summary>Extra drawings below the curves.</summary>
    public Action<Plot>? Decorate { get; set; }
    /// <summary>Values of these drawings between two places on the x axis, for the automatic scale of the first y axis; null = nothing there.</summary>
    public Func<double, double, (double Lo, double Hi)?>? DecorationRange { get; set; }
    /// <summary>Where the menu was opened, in units of x.</summary>
    public double MenuX => Ux(_menuX);
    // limits that the user typed: they stay, also while the other side follows the data
    private readonly Dictionary<string, (double? Lo, double? Hi)> _pins = [];
    public (double? Lo, double? Hi) Pin(string key) => _pins.GetValueOrDefault(key);
    public Dictionary<string, (double? Lo, double? Hi)> Pins => _pins;
    /// <summary>Fixes the minimum or the maximum of an axis (key "" = x); null gives it back to the automatic scale.</summary>
    public void SetPin(string key, bool low, double? v)
    {
        var p = _pins.GetValueOrDefault(key); p = low ? (v, p.Hi) : (p.Lo, v); if (p.Lo >= p.Hi) p = low ? (p.Lo, null) : (null, p.Hi); if (p.Lo == null && p.Hi == null) _pins.Remove(key); else _pins[key] = p;
        if (key.Length == 0) AutoX = true; else AutoY = true; Redraw(); ViewChanged?.Invoke();
    }
    /// <summary>One of the axes that are drawn has a limit that the user fixed. Without curves every fixed limit counts.</summary>
    public bool HasFixedLimits { get { if (_pins.Count == 0) return false; var keys = _curves.Select(c => c.Group).ToHashSet(); return keys.Count == 0 || _pins.Keys.Any(k => k.Length == 0 || keys.Contains(k)); } }
    /// <summary>A limit was fixed or given free, also because other quantities are drawn.</summary>
    public event Action? FixedChanged; private bool _fixed;
    private void TellFixed() { bool on = HasFixedLimits; if (on == _fixed) return; _fixed = on; FixedChanged?.Invoke(); }
    private (double, double) Pinned(string key, (double Lo, double Hi) r, Func<double, double> t) { if (!_pins.TryGetValue(key, out var p)) return r; double a = p.Lo is { } l && double.IsFinite(t(l)) ? t(l) : r.Lo, b = p.Hi is { } h && double.IsFinite(t(h)) ? t(h) : r.Hi; if (b > a) return (a, b); double w = Math.Max(1e-9, Math.Abs(a) * .1); return p.Lo != null ? (a, a + w) : (b - w, b); }

    public MultiPlot(string name)
    {
        _name = name;
        LegendOptions.Used.Add(name);
        Border Box(TextBlock t, System.Windows.VerticalAlignment v)
        {
            t.FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("NumberFont");
            t.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
            var b = new Border { Child = t, Padding = new Thickness(8, 4, 8, 4), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), IsHitTestVisible = false, Visibility = Visibility.Collapsed, HorizontalAlignment = System.Windows.HorizontalAlignment.Left, VerticalAlignment = v, Margin = new Thickness(86, 12, 0, 60), Opacity = 0.94 };
            b.SetResourceReference(Border.BackgroundProperty, "CardBackground");
            b.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            return b;
        }
        _rulerBox = Box(_rulerText, System.Windows.VerticalAlignment.Top);
        _cursorBox = Box(_cursorText, System.Windows.VerticalAlignment.Bottom);
        var over = new Grid();
        over.Children.Add(_grid); over.Children.Add(_rulerBox); over.Children.Add(_cursorBox);
        var sign = new TextBlock { Text = "\uE7BA", FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("IconFont"), FontSize = 15, Margin = new Thickness(0, 1, 8, 0), VerticalAlignment = System.Windows.VerticalAlignment.Center }; foreach (var t in new[] { sign, _warnText }) t.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush");
        var warn = new DockPanel(); DockPanel.SetDock(sign, Dock.Left); warn.Children.Add(sign); warn.Children.Add(_warnText); _warnBox.Child = warn; { var copy = new MenuItem { Header = "Copy the message" }; copy.Click += (_, _) => PlotKit.CopyText(Warning); _warnBox.ContextMenu = new ContextMenu { Items = { copy } }; _warnBox.ToolTip = "Right mouse button: copy"; } _warnBox.SetResourceReference(Border.BorderBrushProperty, "WarningBrush"); _warnBox.SetResourceReference(Border.BackgroundProperty, "CardBackground");
        var dock = new DockPanel(); DockPanel.SetDock(_warnBox, Dock.Top); dock.Children.Add(_warnBox);
        dock.Children.Add(_legend); dock.Children.Add(over);
        Content = dock;
        // only while the plot is on the screen: the plots of closed windows must not stay in memory through these static events
        Loaded += (_, _) =>
        {
            if (_listening) return;
            _listening = true;
            ThemeManager.ThemeChanged += OnTheme; LegendOptions.For(_name).Changed += OnLegend;
            if (_dark != ThemeManager.IsDark) OnTheme(); else if (_built) Redraw();
        };
        Unloaded += (_, _) => { if (IsLoaded) return; /* moved to another window */ _listening = false; ThemeManager.ThemeChanged -= OnTheme; LegendOptions.For(_name).Changed -= OnLegend; };
    }

    private bool _listening, _dark = ThemeManager.IsDark;
    private void OnLegend() => Dispatcher.BeginInvoke(Redraw);

    private void OnTheme() { _dark = ThemeManager.IsDark; if (_built) { _built = false; Redraw(); } }

    // ============================================================================================== data
    /// <param name="wholeX">The x axis goes to all data, in the same picture as these curves.</param>
    public void SetCurves(IEnumerable<Curve> curves, IEnumerable<PlotMark>? marks = null, IEnumerable<PlotPoint>? points = null, bool wholeX = false)
    {
        if (wholeX) AutoX = true;
        _curves = [.. curves];
        _marks = marks == null ? [] : [.. marks];
        _points = points == null ? [] : [.. points];
        Redraw(); if (wholeX) ViewChanged?.Invoke();
    }
    public IReadOnlyList<PlotPoint> Points => _points;

    public IReadOnlyList<Curve> Curves => _curves; public IReadOnlyList<PlotMark> Marks => _marks;
    private double Tx(double x) => LogX ? (x > 0 ? Math.Log10(x) : double.NaN) : x;
    private double Ty(double y) => LogY ? (Math.Abs(y) > 0 ? Math.Log10(Math.Abs(y)) : double.NaN) : y;
    private double Ux(double x) => LogX ? Math.Pow(10, x) : x;
    private double Uy(double y) => LogY ? Math.Pow(10, y) : y;

    private void Build(List<string> keys)
    {
        _grid.Children.Clear(); _grid.RowDefinitions.Clear(); _panes.Clear();
        int n = Separate ? Math.Max(1, keys.Count) : 1;
        for (int k = 0; k < n; k++)
        {
            _grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(k == n - 1 && n > 1 ? 1.22 : 1, GridUnitType.Star) });
            var c = new WpfPlot();
            var pane = new Pane { Control = c };
            if (DateX)
            {
                var ax = c.Plot.Axes.DateTimeTicksBottom();
                if (ax.TickGenerator is ScottPlot.TickGenerators.DateTimeAutomatic d)
                    d.LabelFormatter = t => { double span = _x2 - _x1; return span > 2 ? t.ToString("dd-MM HH:mm") : span < 60.0 / 86400 ? t.ToString("HH:mm:ss.f") : t.ToString("HH:mm:ss"); };
            }
            Wire(pane);
            Grid.SetRow(c, k);
            _grid.Children.Add(c);
            _panes.Add(pane);
        }
        for (int k = 0; k < Math.Max(1, keys.Count); k++)
        {
            var pane = _panes[Separate ? k : 0];
            IYAxis axis = pane.Groups.Count == 0 ? pane.Control.Plot.Axes.Left : pane.Groups.Count == 1 ? pane.Control.Plot.Axes.Right : pane.Control.Plot.Axes.AddRightAxis();
            pane.Groups.Add(new AxisGroup { Key = k < keys.Count ? keys[k] : "", Axis = axis });
        }
        _built = true;
        _key = KeyOf(keys);
    }

    private string _key = "";
    private string KeyOf(List<string> keys) => $"{Separate}|{string.Join("|", keys)}";

    public void Redraw()
    {
        var keys = _curves.Select(c => c.Group).Distinct().ToList();
        if (!_built || _key != KeyOf(keys)) Build(keys);
        if (AutoX) (_x1, _x2) = Pinned("", AutoRangeX(), Tx);
        if (keys.Count > 0 && LevelGroup != null && !keys.Contains(LevelGroup)) LevelGroup = null; // another quantity: the horizontal cursors start again
        bool dark = ThemeManager.IsDark;
        var options = LegendOptions.For(_name);
        bool first = true;
        foreach (var pane in _panes)
        {
            var plot = pane.Control.Plot;
            plot.Clear();
            PlotKit.ApplyTheme(plot);
            plot.Grid.MajorLineWidth = ShowGrid ? 1 : 0;
            foreach (var g in pane.Groups)
            {
                g.Curves = [.. _curves.Where(c => c.Group == g.Key)];
                if (g.Curves.Count == 0) { g.Title = ""; g.Unit = ""; continue; }
                (g.Title, g.Short, g.Unit, g.Color) = (g.Curves[0].AxisTitle, g.Curves[0].AxisShort, g.Curves[0].Unit, PlotKit.ForTheme(g.Curves[0].AxisColor));
                if (pane == _panes[0] && g == pane.Groups[0]) Decorate?.Invoke(plot);
                foreach (var c in g.Curves) { AddCurve(plot, c, g.Axis); }
                SetupAxis(g, pane.Groups.Count > 1 || Separate);
                var (lo, hi) = AutoY || !_limits.ContainsKey(LimitKey(g)) ? Pinned(g.Key, AutoRangeY(g, pane.Groups.IndexOf(g)), Ty) : _limits[LimitKey(g)];
                _limits[LimitKey(g)] = (lo, hi);
                plot.Axes.SetLimitsY(lo, hi, g.Axis);
            }
            SetupX(plot, pane == _panes[^1]);
            plot.Axes.SetLimitsX(_x1, _x2);
            if (Note.Length > 0 && pane == _panes[0]) { var n = plot.Add.Annotation(Note, Alignment.LowerLeft); (n.LabelFontSize, n.LabelBorderWidth, n.LabelShadowColor) = (13, 1, ScottPlot.Colors.Transparent); n.LabelFontColor = ScottPlot.Color.FromHex(dark ? "#E6E6E6" : "#202020"); n.LabelBackgroundColor = ScottPlot.Color.FromHex(dark ? "#26262B" : "#FFFFFF").WithAlpha(.85); n.LabelBorderColor = ScottPlot.Color.FromHex(dark ? "#5A5A62" : "#B8B8C0"); }
            var taken = new List<(double A, double B)>(); double pxPerX = Math.Max(100, ActualWidth - 130) / Math.Max(1e-30, _x2 - _x1);
            foreach (var m in _marks)
            {
                double x = Tx(m.X);
                if (!double.IsFinite(x)) continue;
                var v = plot.Add.VerticalLine(x);
                v.Color = PlotKit.Hex(PlotKit.ForTheme(m.Color)); v.LineWidth = 1.4f; v.LinePattern = LinePattern.DenselyDashed; v.ExcludeFromLegend = true;
                if (pane == _panes[0]) { v.LabelText = m.Text; double half = (7.2 * m.Text.Length + 9) / 2, px = x * pxPerX; bool free = m.Text.Length > 0 && !taken.Any(q => px + half > q.A && px - half < q.B); if (free) taken.Add((px - half, px + half)); else v.LabelText = ""; /* the first ones in the list keep their label */ v.LabelOppositeAxis = true; v.LabelFontSize = 12; v.LabelFontColor = PlotKit.Hex(dark ? "#17181B" : "#FFFFFF"); v.LabelBackgroundColor = v.Color; }
            }
            ScottPlot.Plottables.VerticalLine Line(double x, string color, string? label)
            {
                var v = plot.Add.VerticalLine(x);
                v.Color = PlotKit.Hex(PlotKit.ForTheme(color)); v.LineWidth = 1.3f; v.LinePattern = LinePattern.Dashed; v.ExcludeFromLegend = true;
                if (label != null && pane == _panes[0]) { v.LabelText = label; v.LabelOppositeAxis = true; v.LabelFontSize = 12; v.LabelFontColor = PlotKit.Hex("#17181B"); v.LabelBackgroundColor = PlotKit.Hex("#E5E7EB"); }
                return v;
            }
            pane.Ruler = RulerOn ? Line(double.IsNaN(_rulerX) ? (_x1 + _x2) / 2 : _rulerX, "#FFD60A", null) : null;
            pane.CursorA = CursorsOn && double.IsFinite(Tx(CursorA)) ? Line(Tx(CursorA), "#D6D6DC", "A") : null;
            pane.CursorB = CursorsOn && double.IsFinite(Tx(CursorB)) ? Line(Tx(CursorB), "#D6D6DC", "B") : null;
            AddLevels(pane);
            AddPoints(pane); AddLabels(pane);
            plot.Axes.Right.MinimumSize = LevelsOn || DateX ? 26 : 0;
            plot.Axes.Top.MinimumSize = _marks.Count > 0 || CursorsOn ? 26 : 12;
            if (Separate) plot.Layout.Fixed(new PixelPadding(88, 36, pane == _panes[^1] ? 52 : 12, first && (_marks.Count > 0 || CursorsOn) ? 28 : 8)); else { plot.Axes.Left.MinimumSize = 82; plot.Layout.Default(); }
            if (_curves.Count == 0) PlotKit.Note(plot, EmptyText);
            options.Apply(plot, null);
            PlotKit.BuildMenu(pane.Control, _name, FullMenu);
            first = false;
        }
        var items = _curves.Where(c => c.InLegend).Select(c => new PlotLegendItem(c.Name, PlotKit.ForTheme(c.Color), c.Pattern.Equals(LinePattern.Dashed) || c.Pattern.Equals(LinePattern.DenselyDashed), c.Pattern.Equals(LinePattern.Dotted)));
        _legend.Set(options.Position is PlotLegendPosition.Top or PlotLegendPosition.Bottom or PlotLegendPosition.Right ? items : [], options.Position);
        foreach (var pane in _panes) pane.Control.Refresh();
        UpdateCursorBox(); TellRange(); TellFixed();
    }

    /// <summary>The horizontal cursors, in the pane with their quantity. New ones start at 35 and 75 % of the height of the first axis.</summary>
    private void AddLevels(Pane pane)
    {
        pane.LevelC = pane.LevelD = null; if (!LevelsOn) return;
        if (LevelGroup == null && pane.Groups[0] is { Curves.Count: > 0 } first) { var (lo, hi) = _limits[LimitKey(first)]; (LevelGroup, LevelC, LevelD) = (first.Key, Uy(lo + (hi - lo) * .35), Uy(lo + (hi - lo) * .75)); }
        if (LevelAxis(pane) is not { } g) return;
        ScottPlot.Plottables.HorizontalLine? Line(double y, string label)
        {
            if (!double.IsFinite(Ty(y))) return null; var h = pane.Control.Plot.Add.HorizontalLine(Ty(y)); h.Axes.YAxis = g.Axis;
            h.Color = PlotKit.Hex(PlotKit.ForTheme("#D6D6DC")); h.LineWidth = 1.3f; h.LinePattern = LinePattern.Dashed; h.ExcludeFromLegend = true; h.LabelText = label; h.LabelOppositeAxis = true; h.LabelRotation = 0; h.LabelFontSize = 12; h.LabelFontColor = PlotKit.Hex("#17181B"); h.LabelBackgroundColor = PlotKit.Hex("#E5E7EB"); return h;
        }
        (pane.LevelC, pane.LevelD) = (Line(LevelC, "C"), Line(LevelD, "D"));
    }
    private AxisGroup? LevelAxis(Pane pane) => pane.Groups.Find(g => g.Key == LevelGroup && g.Curves.Count > 0);

    /// <summary>Arrows at the peaks, in the color of their curve, with an upright text; and the flags of the markers.</summary>
    private void AddPoints(Pane pane)
    {
        (pane.Flags, pane.Peaks) = (null, null); foreach (var g in pane.Groups)
        {
            if (!_limits.TryGetValue(LimitKey(g), out var l) || !(l.Hi > l.Lo)) continue; List<(double, double, PlotPoint)> Of(Func<PlotPoint, bool> which) => [.. _points.Where(q => q.Group == g.Key && which(q)).Select(q => (Tx(q.X), Ty(q.Y), q)).Where(q => double.IsFinite(q.Item1) && double.IsFinite(q.Item2))];
            foreach (var (x, y, q) in Of(q => q.Dot)) { var d = pane.Control.Plot.Add.Marker(x, y, MarkerShape.FilledCircle, 9, PlotKit.Hex(PlotKit.ForTheme(q.Color))); d.Axes.YAxis = g.Axis; }
            var peaks = Of(q => !q.Dot && !q.Flag); if (peaks.Count > 0) { var layer = pane.Peaks = new PeakLayer(peaks); pane.Control.Plot.Add.Plottable(layer); layer.Axes.YAxis = g.Axis; }
            var flags = Of(q => q.Flag); if (flags.Count > 0) { var layer = pane.Flags = new FlagLayer(flags, pane.Peaks); pane.Control.Plot.Add.Plottable(layer); layer.Axes.YAxis = g.Axis; }
        }
    }

    /// <summary>The names of the curves at the left side; the automatic x scale keeps room for them.</summary>
    private void AddLabels(Pane pane)
    {
        pane.Labels = null; var l = pane.Groups.SelectMany(g => g.Curves.Where(c => c.Label.Length > 0 && !c.Hidden).Select(c => (c.Label, c.Color, LogX ? [.. c.X.Select(Tx)] : c.X, LogY ? [.. c.Y.Select(Ty)] : c.Y, g.Axis))).ToList(); if (l.Count == 0) return; pane.Labels = new LabelLayer(l); pane.Control.Plot.Add.Plottable(pane.Labels);
    }
    /// <summary>The labels of the curves as they were drawn the last time (tests).</summary>
    public IReadOnlyList<(string Text, Rect Box, Point Curve)> LabelPlaces => _panes.Count > 0 ? _panes[0].Labels?.Drawn ?? [] : [];
    private (double, double) WithLabels((double Lo, double Hi) r)
    {
        string[] t = [.. _curves.Where(c => c.Label.Length > 0 && !c.Hidden).Select(c => c.Label)]; if (t.Length == 0) return r; double wide = Math.Max(200, (Wide > 0 ? Wide : 900) - 110), part = Math.Min(.5, LabelLayer.Room(t) * LabelLayer.Columns(t.Length, (High > 0 ? High : 500) - 80) / wide); return (r.Hi - (r.Hi - r.Lo) / (1 - part), r.Hi);
    }

    private string LimitKey(AxisGroup g) => g.Key + (LogY ? "|log" : "");

    private static void AddSegments(double[] x, double[] y, Action<double[], double[], bool> add)
    {
        // a gap (NaN) splits the curve
        int a = -1; bool first = true;
        for (int i = 0; i <= x.Length; i++)
        {
            bool ok = i < x.Length && double.IsFinite(x[i]) && double.IsFinite(y[i]);
            if (ok && a < 0) a = i;
            if (!ok && a >= 0) { add(x[a..i], y[a..i], first); first = false; a = -1; }
        }
    }

    private void AddCurve(Plot plot, Curve c, IYAxis axis)
    {
        var color = PlotKit.Hex(PlotKit.ForTheme(c.Color)); if (c.Hidden) return;
        if (c.Across) { if (!double.IsFinite(Ty(c.Y[0]))) return; var h = plot.Add.HorizontalLine(Ty(c.Y[0])); (h.Color, h.LineWidth, h.LinePattern, h.Axes.YAxis, h.LegendText) = (color, c.Width, c.Pattern, axis, c.InLegend ? c.Name : ""); return; }
        double[] x = LogX ? [.. c.X.Select(Tx)] : c.X;
        double[] y = LogY ? [.. c.Y.Select(Ty)] : c.Y;
        if (c.Lo != null && c.Hi != null)
        {
            double[] lo = LogY ? [.. c.Lo.Select(Ty)] : c.Lo, hi = LogY ? [.. c.Hi.Select(Ty)] : c.Hi;
            var ok = Enumerable.Range(0, x.Length).Where(i => double.IsFinite(x[i]) && double.IsFinite(lo[i]) && double.IsFinite(hi[i])).OrderBy(i => x[i]).ToArray();
            if (ok.Length > 1)
            {
                double[] bx = [.. ok.Select(i => x[i])], bl = [.. ok.Select(i => lo[i])], bh = [.. ok.Select(i => hi[i])]; var f = plot.Add.FillY(bx, bl, bh);
                f.FillColor = color.WithAlpha(0.28); f.LineColor = color.WithAlpha(0.7); f.LineWidth = 1; f.MarkerSize = 0;
                f.Axes.YAxis = axis;
                f.LegendText = c.InLegend ? c.Name : ""; if (DenseCurve.Fits(bx)) { plot.Remove(f); plot.Add.Plottable(new DenseCurve(f, bx, bl, bh)); }
            }
            return;
        }
        AddSegments(x, y, (sx, sy, first) =>
        {
            var s = plot.Add.Scatter(sx, sy, color);
            s.LineWidth = c.Width; s.LinePattern = c.Pattern;
            s.MarkerSize = c.Markers && x.Length <= 400 ? c.MarkerSize : sx.Length == 1 ? 5 : 0;
            s.Axes.YAxis = axis;
            s.LegendText = first && c.InLegend ? c.Name : ""; if (s.MarkerSize == 0 && DenseCurve.Fits(sx)) { plot.Remove(s); plot.Add.Plottable(new DenseCurve(s, sx, sy)); }
        });
    }

    // ============================================================================================== axes
    private void SetupAxis(AxisGroup g, bool colored)
    {
        var axis = g.Axis;
        axis.IsVisible = true;
        axis.TickGenerator = LogY ? new LogTicks(g.Unit) : EngTicks(() => (axis.Range.Min, axis.Range.Max), () => g.Unit);
        var fg = PlotKit.Hex(ThemeManager.IsDark ? "#D6D6DC" : "#222222");
        axis.Label.ForeColor = colored ? PlotKit.Hex(g.Color) : fg;
        axis.TickLabelStyle.ForeColor = colored ? PlotKit.Hex(g.Color) : fg;
        axis.Label.FontSize = 14;
    }

    private void SetupX(Plot plot, bool last)
    {
        if (!DateX) plot.Axes.Bottom.TickGenerator = LogX ? new LogTicks(XUnit) : EngTicks(() => (plot.Axes.Bottom.Range.Min, plot.Axes.Bottom.Range.Max), () => XUnit);
        plot.Axes.Bottom.TickLabelStyle.IsVisible = last;
        plot.Axes.Bottom.Label.FontSize = 14;
        plot.Axes.Bottom.Label.IsVisible = last;
    }

    private static ScottPlot.TickGenerators.NumericAutomatic EngTicks(Func<(double, double)> range, Func<string> unit) => new()
    {
        LabelFormatter = v =>
        {
            var (a, b) = range();
            var (f, _) = Eng.AxisPrefix(Math.Max(Math.Abs(a), Math.Abs(b)), unit());
            double span = Math.Abs(b - a) / f;
            int dec = span > 0 ? Math.Clamp((int)Math.Ceiling(-Math.Log10(span / 8)), 0, 9) : 3;
            double x = v / f;
            if (Math.Abs(x) < span * 1e-9) x = 0;
            return x.ToString("0." + new string('#', dec + 1), Eng.Inv);
        },
    };

    /// <summary>Ticks of a logarithmic axis at round numbers, also when it shows less than a decade (300 Hz, 400 Hz, 500 Hz, not 316 Hz, 398 Hz).</summary>
    private sealed class LogTicks(string unit) : ITickGenerator
    {
        private static readonly double[][] Sets = [[1], [1, 3], [1, 2, 5], [1, 2, 3, 5, 7], [1, 1.5, 2, 3, 4, 5, 6, 8]];
        public Tick[] Ticks { get; set; } = []; public int MaxTickCount { get; set; } = 1000;
        public void Regenerate(CoordinateRange range, Edge edge, PixelLength size, Paint paint, LabelStyle labelStyle)
        {
            double a = Math.Min(range.Min, range.Max), b = Math.Max(range.Min, range.Max), span = b - a; if (!(span > 0) || !double.IsFinite(span) || size.Length < 10) { Ticks = []; return; }
            double least = span / size.Length * (edge is Edge.Bottom or Edge.Top ? 62 : 24), lo = Math.Pow(10, a), hi = Math.Pow(10, b); double[] best = [], minor = []; int d0 = (int)Math.Floor(a), d1 = (int)Math.Ceiling(b);
            bool Inside(double v) => v >= a - span * 1e-9 && v <= b + span * 1e-9; void Try(IEnumerable<double> values, Func<IEnumerable<double>> small) { double[] t = [.. values.Select(Math.Log10).Where(Inside)]; for (int i = 1; i < t.Length; i++) if (t[i] - t[i - 1] < least) return; if (t.Length > best.Length) (best, minor) = (t, [.. small().Select(Math.Log10).Where(Inside)]); }
            if (span < 1.2) { double k = Math.Pow(10, Math.Floor(Math.Log10(hi - lo)) - 2); foreach (double s in new[] { 1, 2, 5, 10, 20, 50, 100, 200, 500 }.Select(q => q * k)) Try(Steps(lo, hi, s), () => Steps(lo, hi, s / 5)); }
            if (best.Length < 4) { foreach (int every in new[] { 5, 3, 2 }) Try(Enumerable.Range(d0, d1 - d0 + 1).Where(d => d % every == 0).Select(d => Math.Pow(10, d)), () => Enumerable.Range(d0, d1 - d0 + 1).Select(d => Math.Pow(10, d))); foreach (var set in Sets) Try(Decades(set), () => Decades([1, 2, 3, 4, 5, 6, 7, 8, 9])); }
            Ticks = [.. best.Select(v => new Tick(v, Eng.Neat(Math.Pow(10, v), unit, 6), true)), .. minor.Take(500).Select(v => new Tick(v, "", false))];
            IEnumerable<double> Decades(double[] set) => Enumerable.Range(d0, Math.Min(400, d1 - d0 + 1)).SelectMany(d => set.Select(q => q * Math.Pow(10, d)));
            static IEnumerable<double> Steps(double from, double to, double s) { for (long i = (long)Math.Ceiling(from / s - 1e-9), n = 0; i * s <= to * (1 + 1e-12) && n < 2000; i++, n++) if (i > 0) yield return i * s; }
        }
    }

    /// <summary>Titles with the SI prefix that fits the limits: "Light power L [mW]".</summary>
    private void UpdateTitles(Pane pane)
    {
        foreach (var g in pane.Groups)
        {
            if (g.Title.Length == 0) { g.Axis.Label.Text = ""; continue; }
            // short panes have no room for long titles: the names are in the legend
            bool brief = _panes.Count > 3 || HighOf(pane) is > 0 and < 190;
            string title = brief && g.Short.Length > 0 ? g.Short : g.Title;
            string u = LogY ? g.Unit : Eng.AxisPrefix(Math.Max(Math.Abs(g.Axis.Range.Min), Math.Abs(g.Axis.Range.Max)), g.Unit).Prefix + g.Unit;
            g.Axis.Label.Text = u.Length > 0 ? HighOf(pane) is > 0 and < 150 && title.Length > 6 ? $"[{u}]" : $"{title} [{u}]" : title;
        }
        var b = pane.Control.Plot.Axes.Bottom;
        string xu = DateX || LogX ? XUnit : Eng.AxisPrefix(Math.Max(Math.Abs(b.Range.Min), Math.Abs(b.Range.Max)), XUnit).Prefix + XUnit;
        bool low = HighOf(pane) is > 0 and < 150; b.Label.Text = low ? xu.Length > 0 ? $"[{xu}]" : "" : xu.Length > 0 ? $"{XTitle} [{xu}]" : XTitle;
    }

    private (double, double) AutoRangeX()
    {
        if (Follow is { } f) return (f.Left, f.Right);
        if (BestX is { } q && q.Hi > q.Lo && _curves.Count > 0) return PlotKit.AutoRange(q.Lo, q.Hi, XUnit, 0.02);
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
        foreach (var c in _curves.Where(c => c.ForScale && c.ForX))
            foreach (var v in c.X) { double x = Tx(v); if (!double.IsFinite(x)) continue; lo = Math.Min(lo, x); hi = Math.Max(hi, x); }
        if (!(hi >= lo)) return DateX ? (DateTime.Now.AddMinutes(-5).ToOADate(), DateTime.Now.ToOADate()) : (0, 1);
        if (DateX) return hi - lo < 1.0 / 86400 ? (hi - 1.0 / 86400, hi) : (lo, hi);
        return WithLabels(PlotKit.AutoRange(lo, hi, XUnit, 0.02));
    }

    /// <summary>Every further axis gets a little more room above, so curves with the same shape (light and monitor current) do not cover each other.</summary>
    private (double, double) AutoRangeY(AxisGroup g, int index)
    {
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
        void Take(double v) { if (double.IsFinite(v)) (lo, hi) = (Math.Min(lo, v), Math.Max(hi, v)); }
        foreach (var c in g.Curves.Where(c => c.ForScale && !c.Hidden))
        {
            if (c.Across) { Take(Ty(c.Y[0])); continue; }
            if (!c.ForX) for (int i = 1; i < c.X.Length; i++) { double p = Tx(c.X[i - 1]), q = Tx(c.X[i]); foreach (double e in new[] { _x1, _x2 }) if (p <= e && q >= e && q > p) Take(Ty(c.Y[i - 1]) + (Ty(c.Y[i]) - Ty(c.Y[i - 1])) * (e - p) / (q - p)); } // a limit line whose points are outside the visible part
            if (c.Scale is { } s) { foreach (var v in new[] { Ty(s.Lo), Ty(s.Hi) }) if (double.IsFinite(v)) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); } continue; }
            for (int i = 0; i < c.X.Length; i++)
            {
                double x = Tx(c.X[i]);
                if (!double.IsFinite(x) || x < _x1 || x > _x2) continue;
                void Use(double v) { double y = Ty(v); if (double.IsFinite(y)) { lo = Math.Min(lo, y); hi = Math.Max(hi, y); } }
                if (c.Lo != null && c.Hi != null) { Use(c.Lo[i]); Use(c.Hi[i]); } else Use(c.Y[i]);
            }
        }
        if (index == 0 && _panes.Count > 0 && _panes[0].Groups.Count > 0 && g == _panes[0].Groups[0] && DecorationRange?.Invoke(Ux(_x1), Ux(_x2)) is { } more) foreach (double v in new[] { Ty(more.Lo), Ty(more.Hi) }) if (double.IsFinite(v)) (lo, hi) = (Math.Min(lo, v), Math.Max(hi, v));
        if (hi >= lo) foreach (var q in _points.Where(q => q.Group == g.Key)) { double x = Tx(q.X), y = Ty(q.Y); if (double.IsFinite(y) && x >= _x1 && x <= _x2) (lo, hi) = (Math.Min(lo, y), Math.Max(hi, y)); } // a harmonic can be below the noise of the curve
        if (!(hi >= lo)) foreach (var c in g.Curves.Where(c => c.Hidden)) for (int i = 0; i < c.X.Length; i++) if (Tx(c.X[i]) is var x && x >= _x1 && x <= _x2) Take(Ty(c.Y[i])); // nothing is drawn yet
        if (!(hi >= lo)) return (0, 1);
        if (LogY && hi - lo < 0.05) return (hi - 0.5, hi + 0.5);
        var (a, b) = PlotKit.AutoRange(lo, hi, LogY ? "" : g.Unit, 0.06);
        double top = b + (b - a) * 0.07 * index; // room for the texts of the peaks and the flags of the markers
        double high = Math.Max(120, HighOf(_panes.Find(p => p.Groups.Contains(g))) - 90), need = top; foreach (var q in _points.Where(q => !q.Dot && q.Group == g.Key)) { double x = Tx(q.X), y = Ty(q.Y), r = q.Flag ? Math.Min(.6, FlagLayer.Room(q.Text) / high) : Math.Min(.4, PeakLayer.Room(q.Text) / high); if (double.IsFinite(y) && x >= _x1 && x <= _x2) need = Math.Max(need, (y - a * r) / (1 - r)); } if (need > top) top += Math.Ceiling((need - top) / ((b - a) * .05) - 1e-6) * (b - a) * .05; // in steps, so that the axis does not move with every measurement
        return (a, top);
    }

    // ============================================================================================== navigation
    /// <summary>Scales all axes one time to all data. The automatic scales stay as they are: on or off is only the choice of the user.</summary>
    public void FitAll() { Push(); _pins.Clear(); var (x, y, f) = (AutoX, AutoY, Follow); (AutoX, AutoY) = (true, true); if (!x) Follow = null; Fitted?.Invoke(); Redraw(); (AutoX, AutoY, Follow) = (x, y, f); TellRange(); ViewChanged?.Invoke(); }
    /// <summary>Only the x axis goes back to the data, for a plot against time: a zoom, a scroll and typed limits of the time are gone. The y axes stay exactly as they are.</summary>
    public void FollowTime() { Push(); _pins.Remove(""); AutoX = true; Redraw(); TellRange(); ViewChanged?.Invoke(); }
    /// <summary>The x axis follows the data, without a limit that the user typed.</summary>
    public bool FollowsX => AutoX && !_pins.ContainsKey("");
    public void SetAuto(bool x, bool y) { (AutoX, AutoY) = (x, y); Redraw(); ViewChanged?.Invoke(); }

    private View Present() => new(_x1, _x2, new Dictionary<string, (double, double)>(_limits), AutoX, AutoY);
    private void Push(View? v = null) { _back.Add(v ?? Present()); if (_back.Count > 50) _back.RemoveAt(0); }

    /// <summary>The zoom, the automatic scales and the typed limits of now, for a plot that shows something else for a while.</summary>
    public object Remember() => (Present(), new Dictionary<string, (double? Lo, double? Hi)>(_pins), _back.Count);
    /// <summary>Puts back what <see cref="Remember"/> gave.</summary>
    public void Restore(object was)
    {
        var (v, pins, back) = ((View, Dictionary<string, (double? Lo, double? Hi)>, int))was; (_x1, _x2, AutoX, AutoY) = (v.Left, v.Right, v.AutoX, v.AutoY); _limits.Clear(); foreach (var (k, l) in v.Y) _limits[k] = l; _pins.Clear(); foreach (var (k, p) in pins) _pins[k] = p; if (_back.Count > back) _back.RemoveRange(back, _back.Count - back); ViewChanged?.Invoke();
    }

    /// <summary>Returns to the view before the last zoom or scroll.</summary>
    public void Back()
    {
        if (_back.Count == 0) return;
        var v = _back[^1]; _back.RemoveAt(_back.Count - 1);
        (_x1, _x2, AutoX, AutoY) = (v.Left, v.Right, v.AutoX, v.AutoY);
        foreach (var (k, l) in v.Y) _limits[k] = l;
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>Zooms around the middle: factor 0.5 = twice as large.</summary>
    public void Zoom(double fx, double fy)
    {
        Push();
        if (fx != 1) { AutoX = false; double c = (_x1 + _x2) / 2, h = (_x2 - _x1) / 2 * fx; (_x1, _x2) = (c - h, c + h); UserMoved?.Invoke(); }
        if (fy != 1) { AutoY = false; foreach (var k in _limits.Keys.ToList()) { var (a, b) = _limits[k]; double c = (a + b) / 2, h = (b - a) / 2 * fy; _limits[k] = (c - h, c + h); } }
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>Scrolls by a part of the visible range.</summary>
    public void Pan(double px, double py)
    {
        Push();
        if (px != 0) { AutoX = false; double d = (_x2 - _x1) * px; _x1 += d; _x2 += d; UserMoved?.Invoke(); }
        if (py != 0) { AutoY = false; foreach (var k in _limits.Keys.ToList()) { var (a, b) = _limits[k]; double d = (b - a) * py; _limits[k] = (a + d, b + d); } }
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>The present limits in real units: the x axis first, then every y axis.</summary>
    public List<(string Key, string Title, string Unit, double Lo, double Hi)> GetLimits()
    {
        var r = new List<(string, string, string, double, double)>();
        if (!DateX) r.Add(("", XTitle, XUnit, Ux(_x1), Ux(_x2)));
        foreach (var g in _panes.SelectMany(p => p.Groups).Where(g => g.Title.Length > 0))
        {
            var (a, b) = _limits[LimitKey(g)];
            r.Add((g.Key, g.Title, g.Unit, LogY ? Math.Pow(10, a) : a, LogY ? Math.Pow(10, b) : b));
        }
        return r;
    }

    public void SetLimits(string key, double lo, double hi)
    {
        if (!(hi > lo)) return;
        if (key.Length == 0) { if (LogX && lo <= 0) return; AutoX = false; (_x1, _x2) = (Tx(lo), Tx(hi)); }
        else { if (LogY && lo <= 0) return; AutoY = false; _limits[key + (LogY ? "|log" : "")] = (Ty(lo), Ty(hi)); if (!LogY) _limits[key] = (lo, hi); }
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>A click with the left button: on the flag of a marker, or anywhere else in the plot.</summary>
    private void Tap(Pane pane, Point q) { double s = Scale(pane.Control), at = Ux(XAt(pane, q)); if (pane.Flags?.Under(q.X * s, q.Y * s) is { } hit && FlagClicked != null) FlagClicked(hit); else if (double.IsFinite(at)) Clicked?.Invoke(at); }
    /// <summary>The same for the tests: a click at a part of the width and of the height of the first plot.</summary>
    public void TapAt(double x, double y) { var p = _panes[0]; Tap(p, new Point(x * p.Control.ActualWidth, y * p.Control.ActualHeight)); }
    /// <summary>The time of the last picture (ms).</summary>
    public double Drawing => _panes.Sum(p => p.Control.Plot.RenderManager.LastRender.Elapsed.TotalMilliseconds);
    private void Wire(Pane pane)
    {
        var c = pane.Control;
        PlotKit.ConfigureMouse(c, FitAll);
        c.Plot.RenderManager.RenderStarting += (_, _) => UpdateTitles(pane);
        c.Plot.RenderManager.AxisLimitsChanged += (_, _) => OnLimits(pane);
        c.PreviewMouseDown += (_, e) =>
        {
            _beforeDrag = Present();
            _down = e.GetPosition(c);
            if (e.ChangedButton == MouseButton.Right) { _menuX = XAt(pane, e.GetPosition(c)); _menuAt = (pane, e.GetPosition(c)); }
            if (e.ChangedButton == MouseButton.Left && CursorAt(pane, e.GetPosition(c)) is > 0 and var which) { _dragCursor = which; c.CaptureMouse(); e.Handled = true; return; }
            // the first click of a double click may move the line, so it counts whether that one was on it
            if (e.ChangedButton != MouseButton.Left) return; if (e.ClickCount != 2) _onMark = MarkUnder(pane, e.GetPosition(c)); else if (_onMark is { } m) { (_down, _onMark) = (null, null); e.Handled = true; MarkRemoved?.Invoke(m); }
        };
        c.PreviewMouseMove += (_, e) =>
        {
            var pos = e.GetPosition(c);
            if (_dragCursor != 0)
            {
                DragCursor(pane, _dragCursor, pos); e.Handled = true; return;
            }
            if (e.LeftButton != MouseButtonState.Pressed) { var shape = CursorAt(pane, pos) switch { 1 or 2 => Cursors.SizeWE, 3 or 4 => Cursors.SizeNS, _ => FlagClicked != null && pane.Flags?.Under(pos.X * Scale(c), pos.Y * Scale(c)) != null || MarkUnder(pane, pos) != null ? Cursors.Hand : null }; if (c.Cursor != shape) c.Cursor = shape; }
            if (RulerOn && e.LeftButton != MouseButtonState.Pressed && e.RightButton != MouseButtonState.Pressed) MoveRuler(XAt(pane, pos));
            if (_down is { } d && (e.LeftButton == MouseButtonState.Pressed || e.RightButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed) && (pos - d).Length > 5) OnUser();
        };
        c.PreviewMouseUp += (_, e) =>
        {
            if (_dragCursor != 0) { _dragCursor = 0; c.ReleaseMouseCapture(); e.Handled = true; return; }
            if (e.ChangedButton == MouseButton.Left && _down is { } q && (e.GetPosition(c) - q).Length <= 3) Tap(pane, q);
            if (_down is { } d && (e.GetPosition(c) - d).Length > 5 && _beforeDrag != null) Dispatcher.BeginInvoke(() => { Push(_beforeDrag); ViewChanged?.Invoke(); });
            _down = null;
        };
        c.PreviewMouseWheel += (_, _) => { if (_back.Count == 0 || Environment.TickCount64 - _lastWheel > 700) Push(); _lastWheel = Environment.TickCount64; OnUser(); };
        c.MouseLeave += (_, _) => { if (RulerOn) _rulerBox.Visibility = Visibility.Collapsed; };
    }

    private long _lastWheel;

    /// <summary>The user changes the view with the mouse: only the axes that are not locked leave the automatic scale.</summary>
    private void OnUser()
    {
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control), shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        bool x = !shift, y = !ctrl;
        bool changed = (x && AutoX) || (y && AutoY);
        if (x) AutoX = false;
        if (y) AutoY = false;
        if (x) UserMoved?.Invoke();
        if (changed) ViewChanged?.Invoke();
    }

    /// <summary>Limits changed by the mouse: kept for the next redraw and copied to the other panes.</summary>
    private void OnLimits(Pane pane)
    {
        if (_linking) return;
        _linking = true;
        try
        {
            var b = pane.Control.Plot.Axes.Bottom.Range;
            if (b.Max > b.Min && double.IsFinite(b.Min) && double.IsFinite(b.Max)) (_x1, _x2) = (b.Min, b.Max);
            foreach (var g in pane.Groups) if (g.Axis.Range.Max > g.Axis.Range.Min) _limits[LimitKey(g)] = (g.Axis.Range.Min, g.Axis.Range.Max);
            foreach (var other in _panes)
            {
                if (other == pane) continue;
                var r = other.Control.Plot.Axes.Bottom.Range;
                if (r.Min == _x1 && r.Max == _x2) continue;
                other.Control.Plot.Axes.SetLimitsX(_x1, _x2);
                other.Control.Refresh();
            }
        }
        finally { _linking = false; }
        TellRange(); if (LevelsOn && pane.Groups.Count > 1 && !_later) { _later = true; Dispatcher.BeginInvoke(() => { _later = false; UpdateCursorBox(); }); } // the values on the other axes
    }

    private bool _later;
    private void DragCursor(Pane pane, int which, Point p)
    {
        if (which <= 2) { double x = Ux(XAt(pane, p)); if (which == 1) CursorA = x; else CursorB = x; }
        else if (LevelAxis(pane) is { } g) { double y = Uy(YAt(pane, p, g.Axis)); if (which == 3) LevelC = y; else LevelD = y; }
        MoveCursors();
    }
    /// <summary>What the right click menu of the cursors offers (tests).</summary>
    public IEnumerable<string> MenuTexts => FullMenu.Select(q => q.Text);
    /// <summary>For the tests: the place of a cursor in the plot, what is under the mouse there, and a drag to another place.</summary>
    public Point CursorPlace(int which)
    {
        var pane = which > 2 ? _panes.First(q => LevelAxis(q) != null) : _panes[0]; var plot = pane.Control.Plot; double s = Scale(pane.Control); var area = plot.LastRender.DataRect;
        return which > 2 ? new Point(area.HorizontalCenter / s, plot.GetPixel(new Coordinates(_x1, Ty(which == 3 ? LevelC : LevelD)), plot.Axes.Bottom, LevelAxis(pane)!.Axis).Y / s) : new Point(plot.GetPixel(new Coordinates(Tx(which == 1 ? CursorA : CursorB), 0)).X / s, area.VerticalCenter / s);
    }
    public int CursorUnder(Point p, bool horizontal) => CursorAt(horizontal ? _panes.First(q => LevelAxis(q) != null) : _panes[0], p);
    public void DragCursor(int which, Point to) => DragCursor(which > 2 ? _panes.First(q => LevelAxis(q) != null) : _panes[0], which, to);
    /// <summary>The cursor under the mouse: 1 = A, 2 = B, 3 = C, 4 = D, 0 = none.</summary>
    private int CursorAt(Pane pane, Point p)
    {
        var plot = pane.Control.Plot; double s = Scale(pane.Control);
        if (CursorsOn) foreach (var (which, v) in new[] { (1, CursorA), (2, CursorB) }) if (Math.Abs(plot.GetPixel(new Coordinates(Tx(v), 0)).X - p.X * s) < 8) return which;
        if (LevelsOn && LevelAxis(pane) is { } g) foreach (var (which, v) in new[] { (3, LevelC), (4, LevelD) }) if (Math.Abs(plot.GetPixel(new Coordinates(_x1, Ty(v)), plot.Axes.Bottom, g.Axis).Y - p.Y * s) < 8) return which;
        return 0;
    }
    private static double YAt(Pane pane, Point p, IYAxis axis) { double s = Scale(pane.Control); return pane.Control.Plot.GetCoordinates(new Pixel((float)(p.X * s), (float)(p.Y * s)), pane.Control.Plot.Axes.Bottom, axis).Y; }
    private static double Scale(FrameworkElement e) => PresentationSource.FromVisual(e)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
    private static double XAt(Pane pane, Point p) { double s = Scale(pane.Control); return pane.Control.Plot.GetCoordinates((float)(p.X * s), (float)(p.Y * s)).X; }

    // ============================================================================================== ruler and cursors
    private double _rulerX = double.NaN;

    public void SetRuler(bool on) { RulerOn = on; if (!on) _rulerBox.Visibility = Visibility.Collapsed; Redraw(); }

    private void MoveRuler(double x)
    {
        _rulerX = x;
        foreach (var p in _panes) { if (p.Ruler != null) { p.Ruler.X = x; p.Control.Refresh(); } }
        double rx = Ux(x);
        _rulerText.Inlines.Clear();
        _rulerText.Inlines.Add(new Run(XText(rx)) { FontWeight = FontWeights.SemiBold });
        foreach (var c in _curves.Where(c => c.Readout && c.Lo == null))
        {
            double y = ValueAt(c, rx) - c.Shift;
            if (double.IsNaN(y)) continue;
            _rulerText.Inlines.Add(new LineBreak());
            _rulerText.Inlines.Add(new Run("● ") { Foreground = BrushOf(c.Color) });
            _rulerText.Inlines.Add(new Run($"{Short(c.Name)}  {Eng.Format(y, c.Unit, 5)}"));
        }
        _rulerBox.Visibility = Visibility.Visible;
    }

    private static string Short(string s) => s.Length > 34 ? s[..33] + "…" : s;
    private static Brush BrushOf(string hex) => (Brush)new BrushConverter().ConvertFromString(PlotKit.ForTheme(hex))!;
    private string XText(double x) => DateX ? DateTime.FromOADate(x).ToString("dd-MM HH:mm:ss.f") : $"{XTitle.Split(' ')[^1]} = {Eng.Format(x, XUnit, 5)}";

    /// <summary>The value of a curve at x, interpolated between its neighbors (the first pass of a sweep that goes up and down).</summary>
    public static double ValueAt(Curve c, double x)
    {
        for (int i = 1; i < c.X.Length; i++)
        {
            double a = c.X[i - 1], b = c.X[i];
            if ((x >= a && x <= b) || (x <= a && x >= b))
            {
                if (a == b) return c.Y[i];
                return c.Y[i - 1] + (c.Y[i] - c.Y[i - 1]) * (x - a) / (b - a);
            }
        }
        return double.NaN;
    }

    /// <summary>Switching the cursors off removes both.</summary>
    public void SetCursors(bool on)
    {
        CursorsOn = on; if (!on) CursorA = CursorB = double.NaN;
        if (on && (double.IsNaN(CursorA) || Tx(CursorA) < _x1 || Tx(CursorA) > _x2)) CursorA = Ux(_x1 + (_x2 - _x1) * 0.35);
        if (on && (double.IsNaN(CursorB) || Tx(CursorB) < _x1 || Tx(CursorB) > _x2)) CursorB = Ux(_x1 + (_x2 - _x1) * 0.75);
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>One cursor at this place; the other one is not touched.</summary>
    public void PlaceCursor(bool a, double x) { if (a) CursorA = x; else CursorB = x; CursorsOn = true; Redraw(); ViewChanged?.Invoke(); }
    public void RemoveCursor(bool a) { if (a) CursorA = double.NaN; else CursorB = double.NaN; if (double.IsNaN(CursorA) && double.IsNaN(CursorB)) CursorsOn = false; Redraw(); ViewChanged?.Invoke(); }

    /// <summary>Switching the horizontal cursors off removes both; new ones start in the visible part.</summary>
    public void SetLevels(bool on)
    {
        if (on != LevelsOn) { LevelsOn = on; LevelGroup = null; LevelC = LevelD = double.NaN; }
        Redraw(); ViewChanged?.Invoke();
    }

    /// <summary>One horizontal cursor at this value of a quantity. The other one is not touched, unless it was on the axis of another quantity.</summary>
    public void PlaceLevel(bool c, string group, double y) { if (LevelGroup != group) { LevelGroup = group; LevelC = LevelD = double.NaN; } if (c) LevelC = y; else LevelD = y; LevelsOn = true; Redraw(); ViewChanged?.Invoke(); }
    public void RemoveLevel(bool c) { if (c) LevelC = double.NaN; else LevelD = double.NaN; if (double.IsNaN(LevelC) && double.IsNaN(LevelD)) LevelsOn = false; Redraw(); ViewChanged?.Invoke(); }
    private void PlaceLevelAtMenu(bool c)
    {
        if (_menuAt is not { } m || !_panes.Contains(m.Pane) || (LevelAxis(m.Pane) ?? m.Pane.Groups.Find(g => g.Curves.Count > 0)) is not { } g) return;
        double y = Uy(YAt(m.Pane, m.At, g.Axis)); if (double.IsFinite(y)) PlaceLevel(c, g.Key, y);
    }

    private void MoveCursors()
    {
        foreach (var p in _panes)
        {
            if (p.CursorA != null) p.CursorA.X = Tx(CursorA);
            if (p.CursorB != null) p.CursorB.X = Tx(CursorB);
            if (p.LevelC != null) p.LevelC.Y = Ty(LevelC);
            if (p.LevelD != null) p.LevelD.Y = Ty(LevelD);
            p.Control.Refresh();
        }
        UpdateCursorBox();
    }

    public sealed record CursorRow(string Name, string Color, string Unit, double A, double B, double Slope);

    /// <summary>Values at both cursors, differences and slope for every curve.</summary>
    public List<CursorRow> CursorRows() => [.. _curves.Where(c => c.Readout && c.Lo == null).Select(c =>
    {
        double a = ValueAt(c, CursorA) - c.Shift, b = ValueAt(c, CursorB) - c.Shift, dx = CursorB - CursorA;
        return new CursorRow(c.Name, c.Color, c.Unit, a, b, dx == 0 ? double.NaN : (b - a) / (DateX ? dx * 86400 : dx));
    })];

    public sealed record LevelRow(string Title, string Unit, double C, double D);

    /// <summary>The values of the horizontal cursors: first on their own axis, then on the other axes of the same plot, at the same height.</summary>
    public List<LevelRow> LevelRows()
    {
        var pane = _panes.Find(p => LevelAxis(p) != null); if (!LevelsOn || pane == null) return []; var g = LevelAxis(pane)!; var (lo, hi) = _limits[LimitKey(g)]; List<LevelRow> r = [new(g.Title, g.Unit, LevelC, LevelD)];
        foreach (var o in pane.Groups.Where(o => o != g && o.Curves.Count > 0)) { var (a, b) = _limits[LimitKey(o)]; double At(double v) => Uy(a + (Ty(v) - lo) / (hi - lo) * (b - a)); r.Add(new(o.Title, o.Unit, At(LevelC), At(LevelD))); }
        return r;
    }

    /// <summary>What the box with the values of the cursors says (tests).</summary>
    public string CursorText => _cursorBox.Visibility == Visibility.Visible ? string.Concat(_cursorText.Inlines.Select(i => i is Run r ? r.Text : "\n")) : "";
    private void UpdateCursorBox()
    {
        _cursorText.Inlines.Clear(); if (_curves.Count > 0) { if (CursorsOn) TellCursors(); if (LevelsOn) TellLevels(); }
        _cursorBox.Visibility = _cursorText.Inlines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void TellLevels()
    {
        var rows = LevelRows(); for (int i = 0; i < rows.Count; i++)
        {
            var (title, unit, c, d) = rows[i]; if (_cursorText.Inlines.Count > 0) _cursorText.Inlines.Add(new LineBreak()); List<string> t = []; if (double.IsFinite(c)) t.Add("C " + Eng.Format(c, unit, 5)); if (double.IsFinite(d)) t.Add("D " + Eng.Format(d, unit, 5)); if (t.Count == 2) t.Add("Δ " + Eng.Format(d - c, Eng.Difference(unit), 4));
            _cursorText.Inlines.Add(new Run((rows.Count > 1 ? title + "  " : "") + string.Join("   ", t)) { FontWeight = i == 0 ? FontWeights.SemiBold : FontWeights.Normal });
        }
    }

    private void TellCursors()
    {
        if (double.IsNaN(CursorA) || double.IsNaN(CursorB))
        {
            bool isA = !double.IsNaN(CursorA); double at = isA ? CursorA : CursorB; _cursorText.Inlines.Add(new Run($"{(isA ? "A" : "B")} {XText(at)}") { FontWeight = FontWeights.SemiBold });
            foreach (var c in _curves.Where(c => c.Readout && c.Lo == null).Select(c => (C: c, Y: ValueAt(c, at) - c.Shift)).Where(c => double.IsFinite(c.Y)).Take(12)) { _cursorText.Inlines.Add(new LineBreak()); _cursorText.Inlines.Add(new Run("● ") { Foreground = BrushOf(c.C.Color) }); _cursorText.Inlines.Add(new Run($"{Short(c.C.Name)}  {Eng.Format(c.Y, c.C.Unit, 4)}")); }
            return;
        }
        string dx = DateX ? Eng.Span(Math.Abs(CursorB - CursorA)) : Eng.Format(CursorB - CursorA, XUnit, 4);
        _cursorText.Inlines.Add(new Run($"A {XText(CursorA)}   B {XText(CursorB)}   Δ {dx}") { FontWeight = FontWeights.SemiBold });
        foreach (var r in CursorRows().Where(r => double.IsFinite(r.A) || double.IsFinite(r.B)).Take(12))
        {
            string su = DateX ? r.Unit + "/s" : r.Unit == "V" && XUnit == "A" ? "Ω" : $"{Eng.Difference(r.Unit)}/{XUnit}";
            string slope = double.IsNaN(r.Slope) ? "—" : su == "Ω" ? Eng.Format(r.Slope, "Ω", 4) : r.Slope.ToString("G4", Eng.Inv) + " " + su;
            _cursorText.Inlines.Add(new LineBreak());
            _cursorText.Inlines.Add(new Run("● ") { Foreground = BrushOf(r.Color) });
            _cursorText.Inlines.Add(new Run($"{Short(r.Name)}  A {Eng.Format(r.A, r.Unit, 4)}  B {Eng.Format(r.B, r.Unit, 4)}  Δ {Eng.Format(r.B - r.A, Eng.Difference(r.Unit), 4)}  slope {slope}"));
        }
    }

    private (string, Action)[] CursorMenu()
    {
        List<(string, Action)> m = [("Cursor A here", () => PlaceCursor(true, Ux(_menuX))), ("Cursor B here", () => PlaceCursor(false, Ux(_menuX))), ("Horizontal cursor C here", () => PlaceLevelAtMenu(true)), ("Horizontal cursor D here", () => PlaceLevelAtMenu(false))]; bool a = CursorsOn && !double.IsNaN(CursorA), b = CursorsOn && !double.IsNaN(CursorB);
        if (a) m.Add(("Remove cursor A", () => RemoveCursor(true))); if (b) m.Add(("Remove cursor B", () => RemoveCursor(false))); if (a && b) m.Add(("Remove cursors A and B", () => SetCursors(false)));
        a = LevelsOn && !double.IsNaN(LevelC); b = LevelsOn && !double.IsNaN(LevelD); if (a) m.Add(("Remove cursor C", () => RemoveLevel(true))); if (b) m.Add(("Remove cursor D", () => RemoveLevel(false))); if (a && b) m.Add(("Remove cursors C and D", () => SetLevels(false))); return [.. m];
    }

    // ============================================================================================== pictures
    public int PaneCount => _panes.Count; /// <summary>Few enough points to be drawn with lines in a file; otherwise a picture is smaller and quicker.</summary>
    public bool IsLight => !_panes.Any(p => p.Control.Plot.PlottableList.OfType<DensityLayer>().Any()) && _curves.Where(c => !c.Hidden).Sum(c => (long)c.X.Length) < 30000;
    private (double Wide, double High)? _paper; private double HighOf(Pane? p) => _paper?.High ?? p?.Control.ActualHeight ?? 400; private double Wide => _paper?.Wide ?? ActualWidth; private double High => _paper is { } q ? q.High * _panes.Count : ActualHeight;
    /// <summary>Draws all panes on another canvas, for the PDF report: lines and texts instead of a picture, with the room for the markers and names that this size needs.</summary>
    public void DrawTo(SkiaSharp.SKCanvas canvas, float width, float height)
    {
        double total = _panes.Count > 1 ? _panes.Count + 0.22 : 1; _paper = (width, height / total); _dark = ThemeManager.IsDark; _built = false; Redraw(); float y = 0; for (int k = 0; k < _panes.Count; k++)
        {
            float h = (float)(height * (k == _panes.Count - 1 && _panes.Count > 1 ? 1.22 : 1) / total); var plot = _panes[k].Control.Plot; bool add = !plot.Legend.IsVisible && _panes[k].Labels == null && _curves.Count > 1; if (add) LegendOptions.Inside(plot, Alignment.UpperRight, true); int n = canvas.Save(); canvas.Translate(0, y); try { PlotKit.DrawOn(plot, canvas, width, h); } finally { canvas.RestoreToCount(n); if (add) plot.HideLegend(); } y += h;
        }
        _paper = null; ThemeManager.AfterPaper(() => { _dark = ThemeManager.IsDark; _built = false; Redraw(); });
    }
    /// <summary>A picture of all panes (for files, the clipboard and the report), with the legend inside.</summary>
    public BitmapSource RenderImage(int width, int height)
    {
        double total = _panes.Count > 1 ? _panes.Count + 0.22 : 1;
        var v = new DrawingVisual();
        double y = 0;
        using (var dc = v.RenderOpen())
            for (int k = 0; k < _panes.Count; k++)
            {
                int h = (int)(height * (k == _panes.Count - 1 && _panes.Count > 1 ? 1.22 : 1) / total);
                var plot = _panes[k].Control.Plot;
                bool had = plot.Legend.IsVisible;
                if (!had && _curves.Count > 0) LegendOptions.Inside(plot, Alignment.UpperRight, true);
                var bytes = plot.GetImageBytes(width, h, ImageFormat.Png);
                if (!had) plot.HideLegend();
                var bmp = new BitmapImage();
                using (var ms = new MemoryStream(bytes)) { bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = ms; bmp.EndInit(); }
                dc.DrawImage(bmp, new Rect(0, y, width, h));
                y += h;
            }
        var r = new RenderTargetBitmap(width, Math.Max(1, (int)y), 96, 96, PixelFormats.Pbgra32);
        r.Render(v); r.Freeze();
        foreach (var p in _panes) p.Control.Refresh();
        return r;
    }

    public void SaveImage(Window? owner, string name)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog { Title = "Save plot image", Filter = "PNG image|*.png", InitialDirectory = AppPaths.DataDir, FileName = $"{name}_{DateTime.Now:yyyyMMdd_HHmmss}.png" };
        if (FileDialogs.Show(dlg, owner) != true) return;
        try { PlotKit.SavePng(RenderImage(1800, 1100), dlg.FileName); }
        catch (Exception ex) { ThemedMessageBox.Show(owner, "Saving the image failed: " + ex.Message, AppInfo.ShortName, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    public void CopyImage()
    {
        try { Clipboard.SetImage(RenderImage(1600, 950)); }
        catch (Exception ex) { ThemedMessageBox.Show("Copy failed: " + ex.Message, AppInfo.ShortName, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
