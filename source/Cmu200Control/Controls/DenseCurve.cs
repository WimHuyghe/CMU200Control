// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using ScottPlot;
using ScottPlot.Plottables;

namespace Cmu200.App.Controls;

/// <summary>
/// A curve or a band with more points than the screen has columns. Only the highest and the lowest point of each column of dots are drawn: it looks the same, but a spectrum of 28000 points is drawn many times faster. It is done while drawing, so
/// after zooming in all points are there. A curve with few points is drawn as it is.
/// </summary>
internal sealed class DenseCurve : IPlottable
{
    /// <summary>From so many points on it is worth it.</summary>
    public const int Least = 1500;
    private readonly IPlottable _all; private readonly double[] _x, _lo, _hi; private readonly Scatter? _line; private readonly FillY? _band;
    public DenseCurve(Scatter all, double[] x, double[] y) { (_all, _line, _x, _lo, _hi) = (all, all, x, y, y); }
    public DenseCurve(FillY all, double[] x, double[] lo, double[] hi) { (_all, _band, _x, _lo, _hi) = (all, all, x, lo, hi); }
    public bool IsVisible { get => _all.IsVisible; set => _all.IsVisible = value; } public IAxes Axes { get => _all.Axes; set => _all.Axes = value; } public IEnumerable<LegendItem> LegendItems => _all.LegendItems; public AxisLimits GetAxisLimits() => _all.GetAxisLimits();
    /// <summary>Are the frequencies in order? Otherwise the points cannot be put together.</summary>
    public static bool Fits(double[] x) { if (x.Length < Least) return false; for (int i = 1; i < x.Length; i++) if (!(x[i] >= x[i - 1])) return false; return true; }

    public void Render(RenderPack rp)
    {
        double left = Axes.XAxis.Min, right = Axes.XAxis.Max, wide = rp.DataRect.Width; if (!(right > left) || !(wide > 1)) { _all.Render(rp); return; }
        // one point more at both sides, so the line goes on to the edge
        int a = Math.Max(0, First(left) - 1), b = Math.Min(_x.Length, First(right) + 2); if (b - a < 2) return; var pick = Pick(_x, _lo, _hi, a, b, left, wide * Math.Max(1, rp.Canvas.TotalMatrix.ScaleX) / (right - left));
        if (_line is { } l) { var s = new Scatter(new ScottPlot.DataSources.ScatterSourceDoubleArray([.. pick.Select(i => _x[i])], [.. pick.Select(i => _lo[i])])) { LineStyle = l.LineStyle, MarkerSize = 0, Axes = l.Axes }; s.Render(rp); return; }
        // a band: the highest and the lowest value of each column at the same place
        var f = new FillY { FillStyle = _band!.FillStyle, LineStyle = _band.LineStyle, MarkerStyle = _band.MarkerStyle, Axes = _band.Axes }; f.SetDataSource([.. Columns(_x, _lo, _hi, a, b, left, wide * Math.Max(1, rp.Canvas.TotalMatrix.ScaleX) / (right - left))]); f.Render(rp);
    }
    private int First(double v) { int i = Array.BinarySearch(_x, v); return i < 0 ? ~i : i; }
    /// <summary>The lowest and the highest point of each column, in the order of the curve; all points when there are not more than two for a column.</summary>
    internal static List<int> Pick(double[] x, double[] lo, double[] hi, int a, int b, double from, double perX)
    {
        var l = new List<int>(4096); int i = a; while (i < b) { double col = Math.Floor((x[i] - from) * perX); int m = i, n = i, j = i; for (; j < b && Math.Floor((x[j] - from) * perX) == col; j++) { if (lo[j] < lo[m]) m = j; if (hi[j] > hi[n]) n = j; } if (j - i < 3) for (int k = i; k < j; k++) l.Add(k); else { l.Add(Math.Min(m, n)); if (m != n) l.Add(Math.Max(m, n)); } i = j; } return l;
    }
    internal static List<(double X, double Top, double Bottom)> Columns(double[] x, double[] lo, double[] hi, int a, int b, double from, double perX)
    {
        var l = new List<(double, double, double)>(4096); int i = a; while (i < b) { double col = Math.Floor((x[i] - from) * perX), bottom = lo[i], top = hi[i]; int j = i + 1; for (; j < b && Math.Floor((x[j] - from) * perX) == col; j++) { bottom = Math.Min(bottom, lo[j]); top = Math.Max(top, hi[j]); } l.Add((x[(i + j - 1) / 2], top, bottom)); i = j; } return l;
    }
}
