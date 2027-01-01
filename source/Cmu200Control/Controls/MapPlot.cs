// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using ScottPlot;
using ScottPlot.WPF;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Controls;

/// <summary>A plot without curves (a color map, or points) with the same choices for its view as the plots with curves.</summary>
public interface IPlane
{
    bool AutoX { get; } bool AutoY { get; } void SetAuto(bool x, bool y); /// <summary>Scales both axes one time to all data, and gives fixed limits free.</summary>
    void Fit(); /// <summary>The user zoomed or scrolled, or an automatic scale was switched.</summary>
    event Action? ViewChanged; /// <summary>The scales that can have fixed ends: title and unit.</summary>
    (string Title, string Unit)[] Scales { get; } /// <summary>The ends as they are drawn now.</summary>
    (double Lo, double Hi) Ends(int scale); /// <summary>The fixed ends; null = follows the data.</summary>
    double?[] Fixed { get; } /// <summary>Fixes an end of a scale, or gives it free with null.</summary>
    void Fix(int scale, bool low, double? v);
}

/// <summary>A color map: spectra against time, or how often each level occurs. The value under the mouse is shown.</summary>
public sealed class MapPlot : UserControl, IPlane
{
    public sealed record Data(double[,] Z, double X0, double X1, double Y0, double Y1, string XTitle, string XUnit, string YTitle, string YUnit, string ZTitle, string ZUnit, (double Lo, double Hi)? Range = null, (double Lo, double Hi)? Shown = null, bool Smooth = false);
    /// <summary>The time of the last picture (ms).</summary>
    public double Drawing => _p.Plot.RenderManager.LastRender.Elapsed.TotalMilliseconds;
    private readonly WpfPlot _p = new(); private readonly TextBlock _text = new() { FontSize = 12 }; private readonly Border _box; private Data? _d; private string _colors = "Turbo"; private double? _mark; private bool _autoX = true, _autoY = true; private System.Windows.Point _down; private ScottPlot.Panels.ColorBar? _bar; private SmoothMap? _soft; private readonly bool _date; private readonly string _empty;
    /// <summary>A click without moving the mouse, in units of the axes.</summary>
    public event Action<double, double>? Clicked; /// <summary>The user wants the marker line away: a double click on it, or the right mouse button.</summary>
    public event Action? MarkRemoved; private bool _onMark, _skip; private readonly string _image;
    public (double Lo, double Hi) Range { get; private set; } public bool HasData => _d != null; public Data? Shown => _d;
    public MapPlot(string empty, bool dateX, string image)
    {
        _date = dateX; _empty = empty; _image = image; _text.FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("NumberFont"); _text.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); _box = new Border { Child = _text, Padding = new Thickness(8, 3, 8, 3), CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), IsHitTestVisible = false, Visibility = Visibility.Collapsed, HorizontalAlignment = System.Windows.HorizontalAlignment.Left, VerticalAlignment = System.Windows.VerticalAlignment.Top, Margin = new Thickness(92, 12, 0, 0), Opacity = .94 }; _box.SetResourceReference(Border.BackgroundProperty, "CardBackground"); _box.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        var over = new Grid(); over.Children.Add(_p); over.Children.Add(_box); Content = over; _p.MouseMove += (_, e) => { var q = e.GetPosition(_p); Read(q); if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed) { var shape = OnMark(q) ? System.Windows.Input.Cursors.Hand : null; if (_p.Cursor != shape) _p.Cursor = shape; } }; _p.MouseLeave += (_, _) => _box.Visibility = Visibility.Collapsed; PlotKit.ConfigureMouse(_p, Fit, UserMoved); Menu(); if (_date && _p.Plot.Axes.DateTimeTicksBottom().TickGenerator is ScottPlot.TickGenerators.DateTimeAutomatic a) a.LabelFormatter = t => _p.Plot.Axes.GetLimits().HorizontalSpan > 2 ? t.ToString("dd-MM HH:mm") : t.ToString("HH:mm:ss");
        _p.PreviewMouseLeftButtonDown += (_, e) => { if (Press(e.GetPosition(_p), e.ClickCount)) e.Handled = true; }; _p.PreviewMouseLeftButtonUp += (_, e) => Release(e.GetPosition(_p));
        Loaded += (_, _) => { ThemeManager.ThemeChanged -= Redraw; ThemeManager.ThemeChanged += Redraw; Redraw(); }; Unloaded += (_, _) => { if (!IsLoaded) ThemeManager.ThemeChanged -= Redraw; }; SizeChanged += (_, _) => { if (Low != _low && _d != null) Redraw(); };
    }
    // ------------------------------------------------------------ follow the time, or stand still
    /// <summary>The x axis follows the data. On a time axis: the newest side is always at the right. After a zoom or a scroll in time it is off, and that part stands still.</summary>
    public bool FollowsX => _autoX; /// <summary>The user zoomed or scrolled, or the axis follows again.</summary>
    public event Action? ViewChanged;
    /// <summary>Ctrl leaves the y axis alone and Shift the x axis: only an axis that moves leaves the automatic scale.</summary>
    private void UserMoved() { var m = System.Windows.Input.Keyboard.Modifiers; if (!m.HasFlag(System.Windows.Input.ModifierKeys.Shift)) { _autoX = false; Fixed[0] = Fixed[1] = null; } if (!m.HasFlag(System.Windows.Input.ModifierKeys.Control)) { _autoY = false; Fixed[2] = Fixed[3] = null; } ViewChanged?.Invoke(); }
    public bool AutoX => _autoX; public bool AutoY => _autoY; public void SetAuto(bool x, bool y) { (_autoX, _autoY) = (x, y); Redraw(); ViewChanged?.Invoke(); }
    /// <summary>Fixed ends: x low and high, y low and high, colors low and high.</summary>
    public double?[] Fixed { get; } = new double?[6]; public (string Title, string Unit)[] Scales => [("Horizontal", _d?.XUnit ?? ""), ("Vertical", _d?.YUnit ?? ""), ("Colors", _d?.ZUnit ?? "")]; public (double Lo, double Hi) Ends(int s) { var l = Visible; return s == 0 ? (l.Left, l.Right) : s == 1 ? (l.Bottom, l.Top) : Range; } public void Fix(int s, bool low, double? v) { Fixed[2 * s + (low ? 0 : 1)] = v; Redraw(); ViewChanged?.Invoke(); }
    /// <summary>The x axis follows the data again (or stands still); the y axis stays as it is.</summary>
    public void FollowX(bool on) { _autoX = on; if (on) Redraw(); ViewChanged?.Invoke(); }
    /// <summary>Extra items of the menu of the right mouse button.</summary>
    public Func<(string Text, Action Do)[]>? ViewItems { get; set; }
    /// <summary>The menu as the user sees it now, "-" for a divider (for the help and the self test).</summary>
    public string[] ShownMenu() { Menu(); return PlotKit.MenuNames(_p); }
    // ------------------------------------------------------------ the marker line
    /// <summary>The marker line in the picture, in units of the window; NaN = there is none.</summary>
    public double MarkPlace => _mark is { } m && _d != null ? _p.Plot.GetPixel(new Coordinates(m, _d.Y0)).X / _p.DisplayScale : double.NaN;
    private bool OnMark(Point q) => MarkRemoved != null && Math.Abs(MarkPlace - q.X) < 8;
    /// <summary>The left button goes down. The first click of a double click may move the line, so it counts whether that one was on the line; true = this was the second one, and the line is away.</summary>
    public bool Press(Point q, int clicks) { _down = q; if (clicks != 2) _onMark = OnMark(q); if (clicks != 2 || !_onMark) return false; (_onMark, _skip) = (false, true); MarkRemoved?.Invoke(); return true; }
    public void Release(Point q) { if (_skip) { _skip = false; return; } if ((q - _down).Length > 3 || _d == null) return; double s = _p.DisplayScale; var c = _p.Plot.GetCoordinates((float)(q.X * s), (float)(q.Y * s)); Clicked?.Invoke(c.X, c.Y); }
    private void Menu() => PlotKit.BuildMenu(_p, _image, MenuItems); /// <summary>What the menu of the right mouse button has besides the usual things.</summary>
    public (string Text, Action Do)[] MenuItems => [("Fit all", Fit), .. ViewItems?.Invoke() ?? [], .. _mark != null && MarkRemoved != null ? new (string, Action)[] { ("Remove the marker line   [double click on it]", () => MarkRemoved?.Invoke()) } : []];
    /// <summary>The visible part in units of the axes; for the tests also a zoom as with the mouse.</summary>
    public AxisLimits Visible => _p.Plot.Axes.GetLimits(); public double At(double x) => _p.Plot.GetCoordinates((float)(x * _p.DisplayScale), 50).X; public void Zoom(double x0, double x1) { _autoX = false; _p.Plot.Axes.SetLimitsX(x0, x1); _p.Refresh(); ViewChanged?.Invoke(); } public void ZoomY(double y0, double y1) { _autoY = false; _p.Plot.Axes.SetLimitsY(y0, y1); _p.Refresh(); ViewChanged?.Invoke(); }

    /// <summary>Too low for titles along the axes: they would run into each other.</summary>
    private bool Low => (_paper?.High ?? ActualHeight) is > 0 and < 170; private bool _low;
    /// <summary>The number of dots on the screen in both directions for all data: more than the size of the plot when a part of it is enlarged. On a time axis the number for the visible part: the page makes the columns for exactly that part.</summary>
    public (int Wide, int High) Dots(int most)
    {
        var r = _p.Plot.RenderManager.LastRender.DataRect; double w = r.Width, h = r.Height; if (!(w > 20 && h > 20)) return (500, 400); if (_d is { } d) { var l = _p.Plot.Axes.GetLimits(); if (!_autoX && !_date) w *= Math.Max(1, (d.X1 - d.X0) / l.HorizontalSpan); if (!_autoY) h *= Math.Max(1, (d.Y1 - d.Y0) / l.VerticalSpan); } while (w > most) w /= 2; while (h > most) h /= 2; return ((int)Math.Round(w), (int)Math.Round(h));
    }
    /// <summary>Scales both axes to all data. On a time axis this is one time: a plot that stands still does not start to follow the time by it.</summary>
    public void Fit() { var (x, y) = (_autoX, _autoY); Array.Clear(Fixed); (_autoX, _autoY) = (true, true); if (_date && !x) Fitted?.Invoke(); Redraw(); (_autoX, _autoY) = (x, y); ViewChanged?.Invoke(); }
    /// <summary>All data must be there now, not only the part that was shown.</summary>
    public event Action? Fitted;
    private void Read(Point q)
    {
        double s = _p.DisplayScale; var c = _p.Plot.GetCoordinates((float)(q.X * s), (float)(q.Y * s)); if (_d is not { } d || c.X < d.X0 || c.X > d.X1 || c.Y < d.Y0 || c.Y > d.Y1) { _box.Visibility = Visibility.Collapsed; return; }
        int k = (int)Math.Round((c.X - d.X0) / (d.X1 - d.X0) * (d.Z.GetLength(1) - 1)), r = (int)Math.Round((d.Y1 - c.Y) / (d.Y1 - d.Y0) * (d.Z.GetLength(0) - 1)); double v = d.Z[r, k]; string One(double x, string unit) => unit.Length == 0 ? Units.Digits(x, 5) : Eng.Neat(x, unit, 7);
        _text.Text = $"{(_date ? DateTime.FromOADate(c.X).ToString("HH:mm:ss.f") : One(c.X, d.XUnit))}   {One(c.Y, d.YUnit)}   {(double.IsFinite(v) ? $"{v.ToString("0.0", Eng.Inv)} {d.ZUnit}" : "–")}"; _box.Visibility = Visibility.Visible;
    }
    /// <summary>Rows from the highest to the lowest y, columns along x (OLE date on a time axis).</summary>
    public void Set(Data? d, string colors, double? mark = null)
    {
        // another range of frequencies: the old part of it means nothing any more. The part of the time stays
        // the automatic scale is the choice of the user. It only comes back by itself when another kind of picture is shown, or another frequency range of which nothing would be visible
        if (_d is { } o && d is { } n && (o.XUnit != n.XUnit || o.YUnit != n.YUnit || n.YUnit == "Hz" && !_autoY && _p.Plot.Axes.GetLimits() is var see && (Math.Max(see.Bottom, see.Top) <= Math.Min(n.Y0, n.Y1) || Math.Min(see.Bottom, see.Top) >= Math.Max(n.Y0, n.Y1)))) { if (o.XUnit != n.XUnit || o.YUnit != n.YUnit) Array.Clear(Fixed); bool same = _autoY && (_autoX || _date); _autoY = true; if (!_date) _autoX = true; if (!same) ViewChanged?.Invoke(); }
        bool menu = mark != null != (_mark != null); (_d, _colors, _mark) = (d, colors, mark); if (menu) Menu(); Redraw();
    }
    private (double Wide, double High)? _paper; /// <summary>Draws the map with its axes and its color scale on another canvas, for the PDF report.</summary>
    public void DrawTo(SkiaSharp.SKCanvas canvas, float width, float height) { _paper = (width, height); Redraw(); PlotKit.DrawOn(_p.Plot, canvas, width, height); _paper = null; ThemeManager.AfterPaper(Redraw); }
    private void Redraw()
    {
                var p = _p.Plot; var lim = p.Axes.GetLimits(); p.Clear(); _soft?.Dispose(); _soft = null; if (_bar != null) { p.Axes.Remove(_bar); _bar = null; } if (_d is not { } d) { PlotKit.ApplyTheme(p); PlotKit.Note(p, _empty); p.Axes.Bottom.Label.Text = ""; p.Axes.Left.Label.Text = ""; _p.Refresh(); return; }
        double lo = double.MaxValue, hi = double.MinValue; foreach (double v in System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref d.Z[0, 0], d.Z.Length)) { if (v < lo && v >= double.MinValue) lo = v; if (v > hi && v <= double.MaxValue) hi = v; } if (d.Range is { } g) (lo, hi) = g; (lo, hi) = (Fixed[4] ?? lo, Fixed[5] ?? hi); if (!(hi > lo)) hi = lo + 1; Range = (lo, hi); int cols = d.Z.GetLength(1), rows = d.Z.GetLength(0); double dx = (d.X1 - d.X0) / Math.Max(1, cols - 1), dy = (d.Y1 - d.Y0) / Math.Max(1, rows - 1);
        // ScottPlot calculates the whole picture again for every property that changes: first all settings on an empty map, then the data
        var h = p.Add.Heatmap(new double[1, 1]); h.Colormap = Tint.Map(_colors); h.ManualRange = new ScottPlot.Range(lo, hi); h.Extent = new CoordinateRect(d.X0 - dx / 2, d.X1 + dx / 2, d.Y0 - dy / 2, d.Y1 + dy / 2); h.NaNCellColor = Colors.Transparent; if (d.Smooth) { h.IsVisible = false; p.Add.Plottable(_soft = new SmoothMap(d, lo, hi, _colors)); } /* the empty map is only there for the color scale */ else { h.Intensities = d.Z; h.Update(); } _bar = p.Add.ColorBar(h); _low = Low; _bar.Label = _low ? "" : $"{d.ZTitle} [{d.ZUnit}]"; _bar.LabelStyle.FontSize = 13; if (_mark is { } m) PlotKit.AddRuler(p, m);
        PlotKit.ApplyTheme(p); _bar.LabelStyle.ForeColor = PlotKit.Hex(ThemeManager.IsDark ? "#D6D6DC" : "#222222"); if (_autoX) p.Axes.SetLimitsX(d.Shown?.Lo ?? d.X0 - dx / 2, d.Shown?.Hi ?? d.X1 + dx / 2); else p.Axes.SetLimitsX(lim.Left, lim.Right); if (_autoY) p.Axes.SetLimitsY(d.Y0 - dy / 2, d.Y1 + dy / 2); else p.Axes.SetLimitsY(lim.Bottom, lim.Top); PlotKit.Hold(p, Fixed);
        PlotKit.EngineeringTicks(p, true, () => _d?.YUnit ?? ""); if (!_date) PlotKit.EngineeringTicks(p, false, () => _d?.XUnit ?? ""); string Title(bool v, string t, string u) => u.Length == 0 ? t : $"{t} [{PlotKit.AxisScale(p, v, u).Prefix}{u}]"; p.Axes.Left.Label.Text = _low ? "" : Title(true, d.YTitle, d.YUnit); p.Axes.Left.Label.FontSize = 14; p.Axes.Left.MinimumSize = 82; p.Axes.Bottom.Label.Text = _date || _low ? "" : Title(false, d.XTitle, d.XUnit); p.Axes.Bottom.Label.FontSize = 14; _p.Refresh();
    }
    /// <summary>Rows with the first column y, the other columns the values at each x.</summary>
    public string Csv()
    {
        if (_d is not { } d) return ""; int rows = d.Z.GetLength(0), cols = d.Z.GetLength(1); var b = new System.Text.StringBuilder(); b.Append($"{d.YTitle} ({d.YUnit})"); for (int c = 0; c < cols; c++) { double x = d.X0 + (d.X1 - d.X0) * c / Math.Max(1, cols - 1); b.Append(',').Append(_date ? DateTime.FromOADate(x).ToString("yyyy-MM-dd HH:mm:ss.fff") : Eng.Sci(x)); } b.Append("\r\n");
        for (int r = rows - 1; r >= 0; r--) { b.Append(Eng.Sci(d.Y1 - (d.Y1 - d.Y0) * r / Math.Max(1, rows - 1))); for (int c = 0; c < cols; c++) { b.Append(','); if (double.IsFinite(d.Z[r, c])) b.Append(Eng.Sci(d.Z[r, c], 5)); } b.Append("\r\n"); } return b.ToString();
    }
}
