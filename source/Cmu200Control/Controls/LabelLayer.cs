// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using ScottPlot;
using SkiaSharp;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Controls;

/// <summary>
/// The names of curves at the left side of the plot, each with a thin line to its curve, so that curves do not have to be recognized by their color alone. The places are found while the plot is drawn: labels never cover each other,
/// they stand in the order of the curves from top to bottom, and with very many of them there is a second column.
/// </summary>
/// <param name="curves">The points of every curve as they are drawn (after the logarithm of a logarithmic axis).</param>
internal sealed class LabelLayer(IReadOnlyList<(string Text, string Color, double[] X, double[] Y, IYAxis Axis)> curves) : IPlottable
{
    public bool IsVisible { get; set; } = true; public IAxes Axes { get; set; } = new Axes(); public IEnumerable<LegendItem> LegendItems => []; public AxisLimits GetAxisLimits() => AxisLimits.NoLimits;
    private const float Size = 12.5f, High = 18, Pad = 6, Bar = 4, Edge = 5, Gap = 12;
    /// <summary>Width of the texts together with the line to the curve: so much room is kept free at the left of the curves.</summary>
    public static double Room(IEnumerable<string> texts) { using var f = new SKFont(FlagLayer.Narrow, Size); double w = texts.Select(t => (double)f.MeasureText(t)).DefaultIfEmpty(0).Max(); return w > 0 ? Edge + Bar + 2 * Pad + w + 2 * Gap : 0; }
    /// <summary>Columns that this many labels need in a plot of this height.</summary>
    public static int Columns(int labels, double height) => Math.Max(1, (int)Math.Ceiling(labels * High / Math.Max(High, height - 2 * Edge)));
    /// <summary>The labels with their places, and the point of the curve where the line of each one ends, as they were drawn the last time.</summary>
    public IReadOnlyList<(string Text, System.Windows.Rect Box, System.Windows.Point Curve)> Drawn { get; private set; } = [];

    public void Render(RenderPack rp)
    {
        var area = new SKRect(rp.DataRect.Left, rp.DataRect.Top, rp.DataRect.Right, rp.DataRect.Bottom); var c = rp.Canvas; using var font = new SKFont(FlagLayer.Narrow, Size); using var paint = new SKPaint { IsAntialias = true };
        int cols = Columns(curves.Count, area.Height); float width = curves.Select(q => font.MeasureText(q.Text)).DefaultIfEmpty(0).Max() + Bar + 2 * Pad, right = area.Left + Edge + cols * (width + Edge); var all = new List<(float X, float Y, int I)>();
        for (int i = 0; i < curves.Count; i++) if (Place(curves[i].X, curves[i].Y, curves[i].Axis, rp.DataRect, right + Gap) is { } p) all.Add((p.X, Math.Clamp(p.Y, area.Top, area.Bottom), i)); if (all.Count == 0) { Drawn = []; return; } all.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.I.CompareTo(b.I));
        // each column on its own: the labels are as near to their curves as the others allow
        var at = new float[all.Count]; for (int col = 0; col < cols; col++) { int[] mine = [.. Enumerable.Range(0, all.Count).Where(k => k % cols == col)]; if (mine.Length == 0) continue; double[] y = Spread([.. mine.Select(k => (double)all[k].Y)], High, area.Top + Edge + High / 2, area.Bottom - Edge - High / 2); for (int k = 0; k < mine.Length; k++) at[mine[k]] = (float)y[k]; }
        bool dark = ThemeManager.IsDark; var back = dark ? new SKColor(0x1B, 0x1E, 0x23, 0xE6) : new SKColor(0xFF, 0xFF, 0xFF, 0xEB); var fore = dark ? new SKColor(0xEC, 0xEE, 0xF2) : new SKColor(0x1C, 0x1E, 0x22); var drawn = new List<(string, System.Windows.Rect, System.Windows.Point)>(); SKRect Box(int k) { float x = area.Left + Edge + k % cols * (width + Edge); return new(x, at[k] - High / 2 + 1, x + width, at[k] + High / 2 - 1); }
        paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = 1; for (int k = 0; k < all.Count; k++) { var b = Box(k); paint.Color = SKColor.Parse(PlotKit.ForTheme(curves[all[k].I].Color)); c.DrawLine(b.Right, b.MidY, all[k].X, all[k].Y, paint); }
        paint.Style = SKPaintStyle.Fill; for (int k = 0; k < all.Count; k++)
        {
            var b = Box(k); var color = SKColor.Parse(PlotKit.ForTheme(curves[all[k].I].Color)); paint.Color = back; c.DrawRoundRect(b, 3, 3, paint); paint.Color = color; c.DrawRoundRect(new SKRect(b.Left, b.Top, b.Left + Bar, b.Bottom), 2, 2, paint); c.DrawCircle(all[k].X, all[k].Y, 2.5f, paint);
            paint.Color = fore; c.DrawText(curves[all[k].I].Text, b.Left + Bar + Pad, b.MidY + 4.4f, font, paint); drawn.Add((curves[all[k].I].Text, FlagLayer.Box(b), new(all[k].X, all[k].Y)));
        }
        Drawn = drawn;
    }
    /// <summary>The point of the curve beside the labels: its first point that is visible, or where it comes out from under the labels. Null = nothing of it is visible.</summary>
    private (float X, float Y)? Place(double[] x, double[] y, IYAxis axis, PixelRect area, float from)
    {
        (float X, float Y)? last = null; for (int i = 0; i < x.Length; i++)
        {
            if (!double.IsFinite(x[i]) || !double.IsFinite(y[i])) { last = null; continue; } float px = Axes.GetPixelX(x[i]), py = axis.GetPixel(y[i], area); if (px > area.Right + 1) return last is { } q && q.X < from && px > q.X ? (from, q.Y + (py - q.Y) * (from - q.X) / (px - q.X)) : null;
            if (px >= from) return last is { } l && l.X < from ? (from, l.Y + (py - l.Y) * (from - l.X) / (px - l.X)) : (px, py); last = (px, py);
        }
        return last is { } e && e.X >= area.Left ? e : null; // the whole curve is under the labels
    }
    /// <summary>The places nearest to the wanted ones (in ascending order) with at least this distance between them, inside the limits.</summary>
    internal static double[] Spread(double[] want, double step, double lo, double hi)
    {
        // without the distance it is a list that may not go down: neighbors that do are taken together, at their average
        var block = new List<(double Sum, int Count)>(); for (int i = 0; i < want.Length; i++) { block.Add((want[i] - i * step, 1)); while (block.Count > 1 && block[^2].Sum / block[^2].Count > block[^1].Sum / block[^1].Count) { block[^2] = (block[^2].Sum + block[^1].Sum, block[^2].Count + block[^1].Count); block.RemoveAt(block.Count - 1); } }
        double top = Math.Max(lo, hi - (want.Length - 1) * step); return [.. block.SelectMany(b => Enumerable.Repeat(b.Sum / b.Count, b.Count)).Select((v, i) => Math.Clamp(v, lo, top) + i * step)];
    }
}
