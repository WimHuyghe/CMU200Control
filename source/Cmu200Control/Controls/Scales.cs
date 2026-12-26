// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Controls;

/// <summary>A plot whose scale can be held, so a change of the optical set-up shows as a change of the plot.</summary>
public interface IScalable
{
    bool Frozen { get; set; }
    event Action? FrozenChanged;
}

/// <summary>Number texts.</summary>
public static class Units
{
    public static string F(double v, string f = "0.000") => double.IsNaN(v) ? "–" : double.IsInfinity(v) ? (v > 0 ? "∞" : "−∞") : Signed(v.ToString(f, Eng.Inv)); private static string Signed(string s) => s.StartsWith('-') && s.All(c => c is '-' or '0' or '.') ? s[1..] : s.Replace('-', '−');
    /// <summary>Fewer decimals for larger values: 0.0123, 0.123, 1.23, 12.3, 123.</summary>
    public static string Digits(double v, int n = 3)
    {
        if (double.IsNaN(v)) return "–"; if (double.IsInfinity(v)) return "∞";
        double a = Math.Abs(v); if (a != 0 && (a < 1e-4 || a >= 1e7)) return v.ToString("0." + new string('0', n - 1) + "E+0", Eng.Inv).Replace('-', '−'); int dec = a < 1e-12 ? n : Math.Clamp(n - 1 - (int)Math.Floor(Math.Log10(a)), 0, n + 3);
        return v.ToString("F" + dec, Eng.Inv).Replace('-', '−');
    }
}

/// <summary>Color tables and shared drawing helpers.</summary>
public static class Tint
{
    public static readonly string[] Names = ["Turbo", "Viridis", "Plasma", "Inferno", "Magma", "Thermal", "Haline", "Balance", "Jet", "Grayscale"];
    private static readonly Dictionary<string, uint[]> Cache = [];

    public static ScottPlot.IColormap Map(string name) => (name ?? "").ToLowerInvariant() switch
    {
        "viridis" => new ScottPlot.Colormaps.Viridis(), "plasma" => new ScottPlot.Colormaps.Plasma(), "inferno" => new ScottPlot.Colormaps.Inferno(), "magma" => new ScottPlot.Colormaps.Magma(),
        "thermal" => new ScottPlot.Colormaps.Thermal(), "haline" => new ScottPlot.Colormaps.Haline(), "balance" => new ScottPlot.Colormaps.Balance(), "jet" => new ScottPlot.Colormaps.Jet(),
        "grayscale" or "gray" => new ScottPlot.Colormaps.Grayscale(), _ => new ScottPlot.Colormaps.Turbo(),
    };

    private static readonly Dictionary<string, uint[]> Soft = [];
    /// <summary>1024 colors for the smooth pictures, premultiplied: the lowest part of the scale fades into the background, so what hardly ever occurs does not end at a hard edge.</summary>
    public static uint[] Fading(string name)
    {
        lock (Soft)
        {
            if (Soft.TryGetValue(name, out var l)) return l; var lut = Lut(name); l = new uint[1024]; for (int i = 0; i < l.Length; i++) { double t = i / (l.Length - 1.0), a = Math.Clamp(t / .2, 0, 1); a = a * a * (3 - 2 * a); var c = At(lut, .04 + .96 * t); uint P(byte v) => (uint)Math.Round(v * a); l[i] = (uint)Math.Round(255 * a) << 24 | P(c.R) << 16 | P(c.G) << 8 | P(c.B); } return Soft[name] = l;
        }
    }

    /// <summary>256 colors as 0xAARRGGBB.</summary>
    public static uint[] Lut(string name)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(name, out var l)) return l;
            var m = Map(name); l = new uint[256];
            for (int i = 0; i < 256; i++) { var c = m.GetColor(i / 255.0); l[i] = 0xFF000000u | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B; }
            return Cache[name] = l;
        }
    }

    public static Color At(uint[] lut, double t) { uint c = lut[Math.Clamp((int)(t * 255 + 0.5), 0, 255)]; return Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c); }

    public static LinearGradientBrush Bar(string name)
    {
        var l = Lut(name); var g = new LinearGradientBrush { StartPoint = new Point(0, 1), EndPoint = new Point(0, 0) };
        for (int i = 0; i <= 16; i++) g.GradientStops.Add(new GradientStop(At(l, i / 16.0), i / 16.0));
        g.Freeze(); return g;
    }


    public static Brush B(Color c, double opacity = 1) { var b = new SolidColorBrush(Color.FromArgb((byte)(c.A * opacity), c.R, c.G, c.B)); b.Freeze(); return b; }
    public static Pen P(Color c, double w, double opacity = 1, DashStyle? dash = null) { var p = new Pen(B(c, opacity), w) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; if (dash != null) p.DashStyle = dash; p.Freeze(); return p; }

    public static FormattedText Text(string s, double size, Brush brush, bool bold = false, bool mono = false)
        => new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(mono ? "Cascadia Mono, Consolas" : "Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, brush, 1.0);

    /// <summary>Round axis values between a and b: 1, 2 or 5 × 10ⁿ apart.</summary>
    public static List<double> Ticks(double a, double b, int about = 5)
    {
        var r = new List<double>(); double span = b - a; if (!(span > 0) || !double.IsFinite(span)) return r;
        double raw = span / about, p = Math.Pow(10, Math.Floor(Math.Log10(raw))), m = raw / p, step = (m < 1.5 ? 1 : m < 3.5 ? 2 : m < 7.5 ? 5 : 10) * p;
        for (double v = Math.Ceiling(a / step - 1e-9) * step; v <= b + step * 1e-9; v += step) r.Add(Math.Abs(v) < step * 1e-9 ? 0 : v);
        return r;
    }

    public static string TickText(double v, double step) => v.ToString("F" + Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 0, 6), Eng.Inv).Replace('-', '−');
}
