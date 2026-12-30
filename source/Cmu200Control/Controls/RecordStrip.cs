// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;

namespace Cmu200.App.Controls;

/// <summary>All records of the memory beside each other, the newest one at the right: each one is a narrow column with its spectrum in colors, so a record that is different can be seen at once.</summary>
public sealed class RecordStrip : FrameworkElement
{
    private static readonly Brush Shade = Dark(); private static Brush Dark() { var b = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)); b.Freeze(); return b; } private const double Widest = 10; private IReadOnlyList<KeptRecord> _l = []; private int _at = -1, _over = -1, _picked = -1; private string _colors = "Turbo"; private BitmapSource? _image; private double _lo = double.NaN, _hi = double.NaN; private int[] _of = [];
    /// <summary>The user clicked on a record, or drags over the strip.</summary>
    public event Action<int>? Picked; /// <summary>The mouse is over this record; −1 = not over the strip.</summary>
    public event Action<int>? Over; /// <summary>The wheel of the mouse: so many records further.</summary>
    public event Action<int>? Stepped; public (double Lo, double Hi) Scale => (_lo, _hi); public int Shown => _l.Count;
    public RecordStrip() { Cursor = Cursors.Hand; ClipToBounds = true; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); SizeChanged += (_, _) => { Paint(); InvalidateVisual(); }; }
    /// <summary>Shows these records. <paramref name="at"/>: the record with the marker line; −1 = none.</summary>
    public void Set(IReadOnlyList<KeptRecord> l, int at, string colors) { (_l, _at, _colors) = (l, at, colors); if (_over >= l.Count) _over = -1; Paint(); InvalidateVisual(); }
    private double Each => _l.Count == 0 ? Widest : Math.Min(Widest, ActualWidth / _l.Count); private double Left => ActualWidth - Each * _l.Count;
    private void Paint()
    {
        int n = _l.Count, wide = (int)ActualWidth; if (n == 0 || wide < 8) { _image = null; _of = []; return; } int cols = Math.Min(n, wide); const int all = KeptRecord.Rows; int rows = Math.Clamp((int)ActualHeight, 16, all);
        // more records than dots: the strongest one of each dot is shown, and a click finds this one
        _of = new int[cols]; for (int c = 0; c < cols; c++) { int a = (int)((long)c * n / cols), b = Math.Max(a + 1, (int)((long)(c + 1) * n / cols)), best = a; for (int k = a + 1; k < b; k++) if (_l[k].Peak > _l[best].Peak) best = k; _of[c] = best; }
        // the ends of the color scale are whole steps of 5 dB that only move when they have to, so the colors do not flicker
        var some = new List<float>(); // in a low strip the highest one of some values is shown, so a narrow signal does not disappear
        var cols_ = new float[cols][]; for (int c = 0; c < cols; c++) { var y = _l[_of[c]].Column; if (rows == all) { cols_[c] = y; continue; } var z = cols_[c] = new float[rows]; Array.Fill(z, -400); for (int r = 0; r < all; r++) { int to = r * rows / all; if (y[r] > z[to]) z[to] = y[r]; } }
        double top = double.MinValue; int step = Math.Max(1, cols / 100); for (int c = 0; c < cols; c++) { var y = cols_[c]; foreach (float v in y) if (v > top) top = v; if (c % step == 0) for (int r = 0; r < rows; r += 4) some.Add(y[r]); }
        some.Sort(); double low = some[some.Count / 5]; if (double.IsNaN(_lo) || low < _lo || low > _lo + 9) _lo = 5 * Math.Floor(low / 5); if (double.IsNaN(_hi) || top > _hi || top < _hi - 9 && _hi > _lo + 40) _hi = 5 * Math.Ceiling(top / 5); if (_hi < _lo + 40) _hi = _lo + 40; /* only noise: all of it in the lower colors */
        var lut = Tint.Lut(_colors); var px = new uint[rows * cols]; double k0 = 255 / (_hi - _lo); for (int c = 0; c < cols; c++) { var y = cols_[c]; for (int r = 0; r < rows; r++) px[r * cols + c] = lut[(int)Math.Clamp((y[r] - _lo) * k0, 0, 255)]; }
        var b0 = BitmapSource.Create(cols, rows, 96, 96, PixelFormats.Bgr32, null, px, 4 * cols); b0.Freeze(); _image = b0;
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); if (_image == null) return; double x0 = _l.Count <= (int)ActualWidth ? Left : 0; dc.DrawImage(_image, new Rect(x0, 0, ActualWidth - x0, ActualHeight)); void Line(int i, Brush b, double w) { if (i < 0 || i >= _l.Count) return; double x = Left + (i + .5) * Each; x = Math.Clamp(x, w / 2 + 1, ActualWidth - w / 2 - 1); dc.DrawRectangle(Brushes.Black, null, new Rect(x - w / 2 - 1, 0, w + 2, ActualHeight)); dc.DrawRectangle(b, null, new Rect(x - w / 2, 0, w, ActualHeight)); }
        if (_over != _at) Line(_over, Brushes.Silver, 1); Line(_at, Brushes.White, 2); if (ActualHeight >= 130 && ActualWidth > 300) Scales(dc);
    }
    /// <summary>In a high strip there is room for some numbers: the frequency at the left, the time at the bottom.</summary>
    private void Scales(DrawingContext dc)
    {
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; void Text(string s, double x, double y, double ax, double ay) { var t = new FormattedText(s, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), 12, Brushes.White, dpi); x = Math.Clamp(x - ax * t.Width, 4, Math.Max(4, ActualWidth - t.Width - 4)); y = Math.Clamp(y - ay * t.Height, 2, Math.Max(2, ActualHeight - t.Height - 2)); dc.DrawRoundedRectangle(Shade, null, new Rect(x - 3, y - 1, t.Width + 6, t.Height + 2), 3, 3); dc.DrawText(t, new Point(x, y)); }
        var k = _l[_at >= 0 && _at < _l.Count ? _at : _l.Count - 1]; for (int i = 0; i <= 4; i++) { double f = k.Center + k.SampleRate * (.5 - i / 4.0); if (ActualHeight < 220 && i % 2 == 1) continue; Text(Eng.Neat(Math.Round(f), "Hz", 7), 4, ActualHeight * i / 4, 0, i / 4.0); }
        for (double x = ActualWidth; x > 180; x -= 150) { int i = IndexAt(x - 1); if (i < 0) break; Text(i == _l.Count - 1 ? $"{_l[i].Time:HH:mm:ss}" : $"−{Eng.Duration((_l[^1].Time - _l[i].Time).TotalSeconds)}", x, ActualHeight, x >= ActualWidth ? 1 : .5, 1); }
    }
    /// <summary>The record at a place in the strip; −1 = none.</summary>
    public int IndexAt(double x) { int n = _l.Count; if (n == 0) return -1; if (_of.Length < n && _of.Length > 0) return _of[Math.Clamp((int)(x / ActualWidth * _of.Length), 0, _of.Length - 1)]; return x < Left ? -1 : Math.Clamp((int)((x - Left) / Each), 0, n - 1); }
    private void Hover(int i) { if (i == _over) return; _over = i; Over?.Invoke(i); InvalidateVisual(); }
    private void Pick(double x) { int i = IndexAt(Math.Clamp(x, Math.Max(0, Left), Math.Max(1, ActualWidth - 1))); if (i < 0 || i == _picked) return; _picked = i; Picked?.Invoke(i); }
    protected override void OnMouseMove(MouseEventArgs e) { double x = e.GetPosition(this).X; if (IsMouseCaptured) Pick(x); Hover(x < 0 || x > ActualWidth ? -1 : IndexAt(x)); base.OnMouseMove(e); }
    protected override void OnMouseLeave(MouseEventArgs e) { Hover(-1); base.OnMouseLeave(e); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { _picked = -1; CaptureMouse(); Pick(e.GetPosition(this).X); e.Handled = true; base.OnMouseLeftButtonDown(e); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); base.OnMouseLeftButtonUp(e); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { Stepped?.Invoke(e.Delta > 0 ? -1 : 1); e.Handled = true; base.OnMouseWheel(e); }
    public BitmapSource? Image => _image;
}
