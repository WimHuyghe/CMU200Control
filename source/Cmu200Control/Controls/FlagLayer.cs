// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using ScottPlot;
using SkiaSharp;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Controls;

/// <summary>
/// The markers of a plot: an arrow at the curve and a small flag with the name and the values. The places of the flags are found while the plot is drawn, so they are also right after zooming, in a larger window and in a picture:
/// a flag never covers another flag or the arrow of another marker, and stays inside the plot. A flag that had to move away has a line to its arrow.
/// </summary>
internal sealed class FlagLayer(IReadOnlyList<(double X, double Y, PlotPoint Point)> points, PeakLayer? beside = null) : IPlottable
{
    public bool IsVisible { get; set; } = true; public IAxes Axes { get; set; } = new Axes(); public IEnumerable<LegendItem> LegendItems => []; public AxisLimits GetAxisLimits() => AxisLimits.NoLimits;
    private const float Line = 15.5f, Size = 12.5f, PadX = 7, PadY = 4;
    /// <summary>Height that a flag with this many lines needs above its point.</summary>
    public static double Room(string text) => text.Length == 0 ? 14 : 20 + Line * text.Split('\n').Length + 2 * PadY;
    private static readonly SKTypeface Bold = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold), Normal = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Normal);
    internal static readonly SKTypeface Narrow = SKTypeface.FromFamilyName("Segoe UI Semibold") ?? Normal;
    /// <summary>The markers with the places of their arrows and flags, as they were drawn the last time.</summary>
    public IReadOnlyList<(PlotPoint Point, System.Windows.Rect Arrow, System.Windows.Rect Flag)> Drawn { get; private set; } = [];
    /// <summary>The marker at a place in the picture.</summary>
    public PlotPoint? Under(double x, double y) { var at = new System.Windows.Point(x, y); foreach (var (p, a, f) in Drawn.Reverse()) if (a.Contains(at) || f.Contains(at)) return p; return null; }
    internal static System.Windows.Rect Box(SKRect r) => new(r.Left, r.Top, r.Width, r.Height);

    public void Render(RenderPack rp)
    {
        var area = new SKRect(rp.DataRect.Left, rp.DataRect.Top, rp.DataRect.Right, rp.DataRect.Bottom); var c = rp.Canvas; var taken = new List<SKRect>(); var all = new List<(float X, float Y, PlotPoint P)>(); foreach (var (x, y, p) in points) { float px = Axes.GetPixelX(x), py = Axes.GetPixelY(y); if (px < area.Left - 1 || px > area.Right + 1 || !float.IsFinite(py)) continue; py = Math.Clamp(py, area.Top + 12, area.Bottom); all.Add((px, py, p)); taken.Add(new(px - 7, py - 13, px + 7, py + 2)); } if (beside != null) foreach (var (_, _, r) in beside.Drawn) if (!r.IsEmpty) taken.Add(new((float)r.Left, (float)r.Top, (float)r.Right, (float)r.Bottom));
        using var head = new SKFont(Bold, Size); using var body = new SKFont(Narrow, Size); using var paint = new SKPaint { IsAntialias = true }; var drawn = new List<(PlotPoint, System.Windows.Rect, System.Windows.Rect)>(); bool dark = ThemeManager.IsDark; var back = dark ? new SKColor(0x1B, 0x1E, 0x23, 0xE6) : new SKColor(0xFF, 0xFF, 0xFF, 0xEB); var fore = dark ? new SKColor(0xEC, 0xEE, 0xF2) : new SKColor(0x1C, 0x1E, 0x22);
        foreach (var (px, py, p) in all)
        {
            var color = SKColor.Parse(PlotKit.ForTheme(p.Color)); var place = System.Windows.Rect.Empty; if (p.Text.Length > 0)
            {
                var text = p.Text.Split('\n'); float w = 2 * PadX, h = Line * text.Length + 2 * PadY; for (int i = 0; i < text.Length; i++) w = Math.Max(w, (i == 0 ? head : body).MeasureText(text[i]) + 2 * PadX); var box = Place(px, py, w, h, area, taken); taken.Add(box); place = Box(box);
                // the line to a flag that is not directly at its arrow
                float ex = Math.Clamp(px, box.Left, box.Right), ey = Math.Clamp(py - 6, box.Top, box.Bottom); paint.Style = SKPaintStyle.Stroke; paint.Color = color; if (Math.Abs(ex - px) + Math.Abs(ey - py + 6) > 12) { paint.StrokeWidth = 1; c.DrawLine(px, py - 8, ex, ey, paint); }
                paint.Style = SKPaintStyle.Fill; paint.Color = back; c.DrawRoundRect(box, 4, 4, paint); paint.Style = SKPaintStyle.Stroke; paint.Color = color; paint.StrokeWidth = p.Strong ? 2.2f : 1; c.DrawRoundRect(box, 4, 4, paint); paint.Style = SKPaintStyle.Fill; for (int i = 0; i < text.Length; i++) { paint.Color = i == 0 ? color : fore; c.DrawText(text[i], box.Left + PadX, box.Top + PadY + Line * i + 11.8f, i == 0 ? head : body, paint); }
            }
            paint.Style = SKPaintStyle.Fill; paint.Color = color; float s = p.Strong ? 7 : 5; using var a = new SKPath(); a.MoveTo(px, py - 1); a.LineTo(px - s, py - 1 - 1.7f * s); a.LineTo(px + s, py - 1 - 1.7f * s); a.Close(); c.DrawPath(a, paint); drawn.Add((p, Box(new(px - 7, py - 14, px + 7, py + 3)), place));
        }
        Drawn = drawn;
    }
    /// <summary>The free place that is nearest to the arrow; above it when that is possible.</summary>
    private static SKRect Place(float px, float py, float w, float h, SKRect area, List<SKRect> taken)
    {
        SKRect best = default; double cost = double.MaxValue; float up = -(h / 2 + 15); foreach (float dx in new[] { 0, w / 2 + 11, -w / 2 - 11, w + 16, -w - 16, 1.5f * w + 20, -1.5f * w - 20 }) for (float dy = -area.Height; dy <= area.Height; dy += 4)
        {
            double q = .8 * Math.Abs(dx) + Math.Abs(dy - up) + (dy > up + 2 && Math.Abs(dx) < w ? 60 : 0);/* not over the curve below the arrow */ if (q >= cost) continue; float x = Math.Clamp(px + dx - w / 2, area.Left + 3, Math.Max(area.Left + 3, area.Right - w - 3)), y = py + dy - h / 2; if (y < area.Top + 3 || y + h > area.Bottom - 3) continue; var r = new SKRect(x, y, x + w, y + h); var wide = SKRect.Inflate(r, 2, 2); if (taken.Any(t => t.IntersectsWith(wide))) continue; (best, cost) = (r, q);
        }
        if (cost < double.MaxValue) return best; float left = Math.Clamp(px - w / 2, area.Left + 3, Math.Max(area.Left + 3, area.Right - w - 3)), top = Math.Max(area.Top + 3, py - h - 15); return new(left, top, left + w, top + h);
    }
}

/// <summary>
/// The arrows at the peaks with their text upright above them, so that peaks close to each other have room for all texts. A text that would still cover another one moves aside, with a thin line to its arrow. Only when there is no room
/// within a few lines of text it is left out; the arrow stays.
/// </summary>
internal sealed class PeakLayer(IReadOnlyList<(double X, double Y, PlotPoint Point)> points) : IPlottable
{
    public bool IsVisible { get; set; } = true; public IAxes Axes { get; set; } = new Axes(); public IEnumerable<LegendItem> LegendItems => []; public AxisLimits GetAxisLimits() => AxisLimits.NoLimits;
    private const float Size = 12, Wide = 15, Above = 12;
    /// <summary>Height that the arrow and the text need above the point.</summary>
    public static double Room(string text) => text.Length == 0 ? 14 : 20 + 6.9 * text.Length;
    /// <summary>The places that are tried: straight above the arrow first, then further aside and higher.</summary>
    private static readonly (float X, float Y, float Cost)[] Places = [.. from x in Enumerable.Range(-20, 41) from y in Enumerable.Range(0, 6) where Math.Abs(x) > 1 || y == 0 let dx = 4f * x let dy = 8f * y orderby Math.Abs(dx) + 1.2 * dy select (dx, dy, Math.Abs(dx) + 1.2f * dy)];
    /// <summary>The peaks with the places of their arrows and texts, as they were drawn the last time.</summary>
    public IReadOnlyList<(PlotPoint Point, System.Windows.Rect Arrow, System.Windows.Rect Text)> Drawn { get; private set; } = [];

    public void Render(RenderPack rp)
    {
        var area = new SKRect(rp.DataRect.Left, rp.DataRect.Top, rp.DataRect.Right, rp.DataRect.Bottom); var c = rp.Canvas; var taken = new List<SKRect>(); var all = new List<(float X, float Y, PlotPoint P)>(); foreach (var (x, y, p) in points) { float px = Axes.GetPixelX(x), py = Axes.GetPixelY(y); if (!(px >= area.Left - 1 && px <= area.Right + 1 && py >= area.Top - 1 && py <= area.Bottom + 1)) continue; all.Add((px, py, p)); taken.Add(Arrow(px, py)); }
        using var font = new SKFont(FlagLayer.Narrow, Size); using var paint = new SKPaint { IsAntialias = true }; var back = PlotKit.Hex(ThemeManager.IsDark ? "#1A1A1E" : "#FFFFFF"); var drawn = new List<(PlotPoint, System.Windows.Rect, System.Windows.Rect)>(); foreach (var (px, py, p) in all)
        {
            var color = SKColor.Parse(PlotKit.ForTheme(p.Color)); var place = System.Windows.Rect.Empty; if (p.Text.Length > 0)
            {
                float high = font.MeasureText(p.Text) + 6; var near = taken.Where(t => Math.Abs(t.MidX - px) < 4 * 20 + Wide + 4).ToArray(); foreach (var (dx, dy, _) in Places)
                {
                    // near the top of the plot the text goes beside the arrow
                    float x = Math.Clamp(px + dx - Wide / 2, area.Left + 1, Math.Max(area.Left + 1, area.Right - Wide - 1)), y = Math.Max(area.Top + 2, py - Above - dy - high); var r = new SKRect(x, y, x + Wide, y + high); if (r.Bottom > area.Bottom || near.Any(t => t.IntersectsWith(r))) continue; taken.Add(r); place = FlagLayer.Box(r); float mid = r.MidX;
                    if (Math.Abs(mid - px) > 3 || dy > 0) { paint.Style = SKPaintStyle.Stroke; paint.StrokeWidth = 1; paint.Color = color.WithAlpha(0xB0); c.DrawLine(px, py - 9, mid, Math.Min(r.Bottom, Math.Max(r.Top, py - 9)), paint); }
                    paint.Style = SKPaintStyle.Fill; paint.Color = new SKColor(back.R, back.G, back.B, 0xB8); c.DrawRoundRect(r, 3, 3, paint); paint.Color = color; c.Save(); c.Translate(mid + 4.2f, r.Bottom - 3); c.RotateDegrees(-90); c.DrawText(p.Text, 0, 0, font, paint); c.Restore(); break;
                }
            }
            paint.Style = SKPaintStyle.Fill; paint.Color = color; using var a = new SKPath(); a.MoveTo(px, py - 1); a.LineTo(px - 4.5f, py - 9); a.LineTo(px + 4.5f, py - 9); a.Close(); c.DrawPath(a, paint); drawn.Add((p, FlagLayer.Box(Arrow(px, py)), place));
        }
        Drawn = drawn;
    }
    private static SKRect Arrow(float x, float y) => new(x - 4.5f, y - 10, x + 4.5f, y);
}
