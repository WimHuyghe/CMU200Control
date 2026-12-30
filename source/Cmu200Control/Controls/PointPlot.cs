// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ScottPlot;
using ScottPlot.WPF;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Controls;

/// <summary>Points and paths in a plane, where one x can have many values: a constellation or an eye diagram.</summary>
public sealed class PointPlot : UserControl, IPlane
{
    /// <summary>One group of points, or a path. NaN makes a gap in a path. <paramref name="Rings"/>: open circles, for the places where the points should be. <paramref name="Layers"/>: the path is drawn in so many layers on top of each other, so that places where it often comes are brighter.</summary>
    public sealed record Layer(string Name, double[] X, double[] Y, string Color, bool Path = false, double Alpha = 1, float Size = 4, bool Rings = false, int Layers = 1);
    public sealed record Data(IReadOnlyList<Layer> Layers, string XTitle, string XUnit, string YTitle, string YUnit, (double X0, double X1, double Y0, double Y1) Range, bool Square = false);
    /// <summary>The time of the last picture (ms).</summary>
    public double Drawing => _p.Plot.RenderManager.LastRender.Elapsed.TotalMilliseconds;
    private readonly WpfPlot _p = new(); private Data? _d; private bool _autoX = true, _autoY = true; private string _empty; private readonly string _image; private (double, double, double, double) _was;
    public PointPlot(string empty, string image)
    {
        (_empty, _image) = (empty, image); Content = _p; PlotKit.ConfigureMouse(_p, Fit, UserMoved); PlotKit.BuildMenu(_p, image, ("Fit all", Fit)); Loaded += (_, _) => { ThemeManager.ThemeChanged -= Redraw; ThemeManager.ThemeChanged += Redraw; Redraw(); }; Unloaded += (_, _) => { if (!IsLoaded) ThemeManager.ThemeChanged -= Redraw; }; SizeChanged += (_, _) => { if ((_autoX || _autoY) && _d is { Square: true }) Redraw(); };
    }
    public Data? Shown => _d; public string EmptyText => _empty; public AxisLimits Visible => _p.Plot.Axes.GetLimits();
    /// <summary>The text in the middle of the plot when there is nothing to show.</summary>
    public void Set(Data? d, string empty = "") { if (empty.Length > 0) _empty = empty; if (d != null && _d is { } o && (o.XTitle != d.XTitle || o.YUnit != d.YUnit || o.Square != d.Square)) { (_autoX, _autoY) = (true, true); Array.Clear(Fixed); ViewChanged?.Invoke(); } _d = d; Redraw(); }
    public void Fit() { var (x, y) = (_autoX, _autoY); Array.Clear(Fixed); (_autoX, _autoY) = (true, true); Redraw(); (_autoX, _autoY) = (x, y); ViewChanged?.Invoke(); }
    public bool AutoX => _autoX; public bool AutoY => _autoY; public void SetAuto(bool x, bool y) { (_autoX, _autoY) = (x, y); Redraw(); ViewChanged?.Invoke(); } public event Action? ViewChanged;
    /// <summary>Ctrl leaves the y axis alone and Shift the x axis, as in all plots.</summary>
    private void UserMoved() { var m = System.Windows.Input.Keyboard.Modifiers; if (!m.HasFlag(System.Windows.Input.ModifierKeys.Shift)) { _autoX = false; Fixed[0] = Fixed[1] = null; } if (!m.HasFlag(System.Windows.Input.ModifierKeys.Control)) { _autoY = false; Fixed[2] = Fixed[3] = null; } ViewChanged?.Invoke(); }
    public double?[] Fixed { get; } = new double?[4]; public (string Title, string Unit)[] Scales => [("Horizontal", _d?.XUnit ?? ""), ("Vertical", _d?.YUnit ?? "")]; public (double Lo, double Hi) Ends(int s) { var l = Visible; return s == 0 ? (l.Left, l.Right) : (l.Bottom, l.Top); } public void Fix(int s, bool low, double? v) { Fixed[2 * s + (low ? 0 : 1)] = v; Redraw(); ViewChanged?.Invoke(); }
    /// <summary>A zoom as with the mouse, for the tests.</summary>
    public void Zoom(double x0, double x1, double y0, double y1) { UserMoved(); _p.Plot.Axes.SetLimits(x0, x1, y0, y1); _p.Refresh(); }
    private (double Wide, double High)? _paper; /// <summary>Draws the plot on another canvas, for the PDF report.</summary>
    public void DrawTo(SkiaSharp.SKCanvas canvas, float width, float height) { _paper = (width, height); Redraw(); PlotKit.DrawOn(_p.Plot, canvas, width, height); _paper = null; ThemeManager.AfterPaper(Redraw); }
    private void Redraw()
    {
                var p = _p.Plot; var lim = p.Axes.GetLimits(); p.Clear(); p.Axes.Rules.Clear(); if (_d is not { } d) { PlotKit.ApplyTheme(p); PlotKit.Note(p, _empty); p.Axes.Bottom.Label.Text = p.Axes.Left.Label.Text = ""; _p.Refresh(); return; }
        foreach (var l in d.Layers)
        {
            if (l.X.Length == 0) continue; var c = PlotKit.Hex(PlotKit.ForTheme(l.Color)).WithAlpha(l.Alpha); if (l.Path) foreach (var (a, b) in Pieces(l)) { var s = p.Add.ScatterLine(l.X[a..b], l.Y[a..b], c); s.LineWidth = l.Size; } else { var m = p.Add.Markers(l.X, l.Y, l.Rings ? MarkerShape.OpenCircle : MarkerShape.FilledCircle, l.Size, c); if (l.Rings) m.MarkerStyle.LineWidth = 1.6f; }
        }
        PlotKit.ApplyTheme(p); bool first = _was == default; Limits(p, d); var all = p.Axes.GetLimits(); if (!first && !(_autoX && _autoY)) { if (!_autoX) p.Axes.SetLimitsX(lim.Left, lim.Right); else p.Axes.SetLimitsX(all.Left, all.Right); if (!_autoY) p.Axes.SetLimitsY(lim.Bottom, lim.Top); else p.Axes.SetLimitsY(all.Bottom, all.Top); } PlotKit.Hold(p, Fixed); _was = d.Range; PlotKit.EngineeringTicks(p, true, () => _d?.YUnit ?? ""); PlotKit.EngineeringTicks(p, false, () => _d?.XUnit ?? "");
        bool low = (_paper?.High ?? ActualHeight) is > 0 and < 170; string Title(bool v, string t, string u) => low ? "" : u.Length == 0 ? t : $"{t} [{PlotKit.AxisScale(p, v, u).Prefix}{u}]"; p.Axes.Left.Label.Text = Title(true, d.YTitle, d.YUnit); p.Axes.Bottom.Label.Text = Title(false, d.XTitle, d.XUnit); p.Axes.Left.Label.FontSize = p.Axes.Bottom.Label.FontSize = 14; p.Axes.Left.MinimumSize = 82; _p.Refresh();
    }
    /// <summary>The path in pieces of about the same length that end at a gap.</summary>
    private static IEnumerable<(int, int)> Pieces(Layer l) { int a = 0, n = Math.Max(2, l.X.Length / Math.Max(1, l.Layers)); for (int i = n; i < l.X.Length; i++) if (double.IsNaN(l.Y[i]) && i - a >= n) { yield return (a, i); a = i + 1; } if (l.X.Length - a > 1) yield return (a, l.X.Length); }
    /// <summary>All data; in a constellation both axes have the same scale, so that a circle is round.</summary>
    private void Limits(Plot p, Data d)
    {
        var (x0, x1, y0, y1) = d.Range; if (!(x1 > x0)) x1 = x0 + 1; if (!(y1 > y0)) y1 = y0 + 1; if (d.Square) { double w = Math.Max(50, (_paper?.Wide ?? ActualWidth) - 110), h = Math.Max(50, (_paper?.High ?? ActualHeight) - 60), per = Math.Max((x1 - x0) / w, (y1 - y0) / h), cx = (x0 + x1) / 2, cy = (y0 + y1) / 2; (x0, x1, y0, y1) = (cx - per * w / 2, cx + per * w / 2, cy - per * h / 2, cy + per * h / 2); } p.Axes.SetLimits(x0, x1, y0, y1);
    }
    /// <summary>The points of every group in two columns; the gaps of a path are empty lines.</summary>
    public string Csv()
    {
        if (_d is not { } d) return ""; string T(string t, string u) => u.Length == 0 ? t : $"{t} ({u})"; var b = new StringBuilder(string.Join(',', d.Layers.SelectMany(l => new[] { $"{l.Name} {T(d.XTitle, d.XUnit)}", $"{l.Name} {T(d.YTitle, d.YUnit)}" }))); b.Append("\r\n"); int n = d.Layers.Count == 0 ? 0 : d.Layers.Max(l => l.X.Length); for (int i = 0; i < n; i++) b.Append(string.Join(',', d.Layers.SelectMany(l => i < l.X.Length && !double.IsNaN(l.Y[i]) ? new[] { Eng.Sci(l.X[i]), Eng.Sci(l.Y[i]) } : ["", ""]))).Append("\r\n"); return b.ToString();
    }
    public BitmapSource RenderImage(int width, int height) { var b = new BitmapImage(); using var ms = new System.IO.MemoryStream(_p.Plot.GetImageBytes(width, height, ImageFormat.Png)); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = ms; b.EndInit(); b.Freeze(); _p.Refresh(); return b; }
}
