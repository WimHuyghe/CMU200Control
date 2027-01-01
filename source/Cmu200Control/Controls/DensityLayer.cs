// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using ScottPlot;
using SkiaSharp;

namespace Cmu200.App.Controls;

/// <summary>
/// The persistence behind the curves of a plot: the color tells how often a level occurs. It is drawn as one smooth picture; levels that hardly ever occur fade into the background instead of ending at a hard edge.
/// </summary>
/// <param name="map">Gives the picture for the smallest detail (in dB) that the screen can show.</param><param name="offset">Difference between the unit of the axis and dBm.</param>
/// <summary>The last picture of a persistence, so that it is made only once.</summary>
internal sealed class DensityPicture { public PersistenceMap? Made; public string With = ""; public SKImage? Image; }
internal sealed class DensityLayer(Func<double, PersistenceMap?> map, string colors, double offset, DensityPicture? keep = null) : IPlottable
{
    public bool IsVisible { get; set; } = true; public IAxes Axes { get; set; } = new Axes(); public IEnumerable<LegendItem> LegendItems => []; public AxisLimits GetAxisLimits() => AxisLimits.NoLimits;
    private static readonly DensityPicture Common = new(); private readonly DensityPicture _k = keep ?? Common;

    public void Render(RenderPack rp)
    {
        double dot = 1 / Math.Max(1e-9, Math.Abs(Axes.GetPixelY(1) - Axes.GetPixelY(0))), least = Math.Pow(1.25, Math.Ceiling(Math.Log(Math.Max(1e-3, .9 * dot * rp.Plot.ScaleFactor), 1.25))); if (map(least) is not { } m) return;
        if (!ReferenceEquals(m, _k.Made) || _k.With != colors || _k.Image == null) { _k.Image?.Dispose(); (_k.Image, _k.Made, _k.With) = (Picture(m, colors), m, colors); }
        float x0 = Axes.GetPixelX(m.X - m.Pitch / 2), x1 = Axes.GetPixelX(m.X + (m.Columns - .5) * m.Pitch), y0 = Axes.GetPixelY(m.Bottom + offset - m.Step / 2), y1 = Axes.GetPixelY(m.Bottom + offset + (m.Rows - .5) * m.Step); if (!(x1 > x0) || !(y0 > y1)) return;
        bool smaller = m.Columns > 1.5 * (x1 - x0) || m.Rows > 1.5 * (y0 - y1); rp.Canvas.Save(); rp.Canvas.ClipRect(new SKRect(rp.DataRect.Left, rp.DataRect.Top, rp.DataRect.Right, rp.DataRect.Bottom)); using var paint = new SKPaint();
        rp.Canvas.DrawImage(_k.Image, new SKRect(0, 0, m.Columns, m.Rows), new SKRect(x0, y1, x1, y0), smaller ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear) : new SKSamplingOptions(SKFilterMode.Linear), paint); rp.Canvas.Restore();
    }
    /// <summary>The colors, with the highest level in the first row. The lowest part of the scale becomes transparent.</summary>
    private static SKImage Picture(PersistenceMap m, string colors)
    {
        var table = Tint.Fading(colors);
        var p = new int[m.Columns * m.Rows]; Parallel.For(0, m.Rows, r => { int at = (m.Rows - 1 - r) * m.Columns; for (int c = 0; c < m.Columns; c++) p[at + c] = (int)table[(int)(m.Part[c * m.Rows + r] * (table.Length - 1))]; });
        return Image(p, m.Columns, m.Rows);
    }
    internal static SKImage Image(int[] p, int wide, int high) { var info = new SKImageInfo(wide, high, SKColorType.Bgra8888, SKAlphaType.Premul); using var data = SKData.CreateCopy(System.Runtime.InteropServices.MemoryMarshal.AsBytes(p.AsSpan())); return SKImage.FromPixels(info, data, wide * 4); }
}

/// <summary>A color map that is drawn as one smooth picture, without blocks when it is enlarged: the spectrogram and the vector diagram.</summary>
/// <param name="d">The values; the first row is the highest one.</param><param name="lo">This value and what is lower is transparent.</param>
internal sealed class SmoothMap(MapPlot.Data d, double lo, double hi, string colors) : IPlottable, IDisposable
{
    public bool IsVisible { get; set; } = true; public IAxes Axes { get; set; } = new Axes(); public IEnumerable<LegendItem> LegendItems => []; public AxisLimits GetAxisLimits() => AxisLimits.NoLimits; private SKImage? _image;
    public void Render(RenderPack rp)
    {
        int rows = d.Z.GetLength(0), cols = d.Z.GetLength(1); if (_image == null) { var table = Tint.Fading(colors); var p = new int[rows * cols]; Parallel.For(0, rows, r => { for (int c = 0; c < cols; c++) { double v = d.Z[r, c]; p[r * cols + c] = double.IsNaN(v) ? 0 : (int)table[(int)(Math.Clamp((v - lo) / (hi - lo), 0, 1) * (table.Length - 1))]; } }); _image = DensityLayer.Image(p, cols, rows); }
        double dx = (d.X1 - d.X0) / Math.Max(1, cols - 1) / 2, dy = (d.Y1 - d.Y0) / Math.Max(1, rows - 1) / 2; float x0 = Axes.GetPixelX(d.X0 - dx), x1 = Axes.GetPixelX(d.X1 + dx), y0 = Axes.GetPixelY(d.Y0 - dy), y1 = Axes.GetPixelY(d.Y1 + dy); if (!(x1 > x0) || !(y0 > y1)) return;
        bool smaller = cols > 1.5 * (x1 - x0) || rows > 1.5 * (y0 - y1); rp.Canvas.Save(); rp.Canvas.ClipRect(new SKRect(rp.DataRect.Left, rp.DataRect.Top, rp.DataRect.Right, rp.DataRect.Bottom)); using var paint = new SKPaint(); rp.Canvas.DrawImage(_image, new SKRect(0, 0, cols, rows), new SKRect(x0, y1, x1, y0), smaller ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear) : new SKSamplingOptions(SKFilterMode.Linear), paint); rp.Canvas.Restore();
    }
    public void Dispose() { _image?.Dispose(); _image = null; }
}
