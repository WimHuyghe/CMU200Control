// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Cmu200.App.Infrastructure;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Wizards;

public enum PartKind { Direct, Device, Filter, Amplifier, Attenuator, Bridge, Noise, Antenna, Crystal, Series, Shunt, Load, Open, Short, Mixer, Oscillator, Scope, IqSource, IqMixer, Radio, Tuner }
/// <summary>Something between the connectors of the unit. <paramref name="New"/>: this is what changes in this step.</summary>
public sealed record Part(PartKind Kind, string Label, bool New = false, Part? Top = null);

/// <summary>
/// A drawing of the connections: the front (or rear) of the CMU 200 at the bottom with its connectors in the real order, the parts above it, and the cables between them. The cable of the generator is orange, the
/// one to the input blue.
/// </summary>
public sealed class Wiring : FrameworkElement
{
    public const double W = 580, H = 316; private readonly string? _from, _to; private readonly Part[] _parts; private readonly bool _rear; private readonly double _off; private DrawingContext _d = null!; private Brush _text = null!, _dim = null!, _box = null!, _accent = null!; private Pen _line = null!; private static readonly Brush Out = Fixed("#F59E0B"), In = Fixed("#3B8EEA");
    private static Brush Fixed(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    /// <summary>From this connector through the parts to that one; null = the chain starts or ends with a part.</summary>
    public Wiring(string? from, string? to, params Part[] parts) { (_from, _to, _parts) = (from, to, parts); _rear = IsRear(from) || IsRear(to); Width = W; Loaded += (_, _) => System.Windows.Automation.AutomationProperties.SetName(this, Describe()); _off = parts.Any(p => p.Top != null) ? 0 : 40; Height = H - _off; System.Windows.Automation.AutomationProperties.SetName(this, Describe()); }
    /// <summary>The connected unit: what its connectors can stand is written below them.</summary>
    public static Func<CmuInfo?> Unit { get; set; } = () => null; /// <summary>The audio connectors that go to the radio: AF OUT brings sound to it, AF IN and AUX 1 get sound from it.</summary>
    public string[] Sound { get; init; } = []; public bool UsesInput => _to is "RF1" or "RF2" or "RF4"; public bool UsesOutput => _from is "RF1" or "RF2" or "RF3";
    private static string Most(string key) => key switch { "RXIN" => "max. +2 dBm", "TXIN" => "max. −5 dBm", "IQ" => "max. ±0.5 V", "RXOUT" or "TXOUT" => "output only", _ => RfLimits.Short(key, Unit()) };
    public string Describe() => string.Join(" → ", new[] { _from == null ? "" : Name_(_from) }.Concat(_parts.Select(p => p.Label.Replace("\n", " ") + (p.Top != null ? $" (with {p.Top.Label.Replace("\n", " ")})" : ""))).Append(_to == null ? "" : Name_(_to)).Where(s => s.Length > 0)) + string.Concat(Sound.Select(s => s == "AF OUT" ? $"; {s} → microphone input" : $"; {(s == "AUX 1" ? "right output" : "loudspeaker")} → {s}"));
    private static bool IsRear(string? c) => c != null && !c.StartsWith("RF", StringComparison.Ordinal);
    private static readonly (string Key, string Name, double X)[] Front = [("RF4", "RF 4 IN", 262), ("RF3", "RF 3 OUT", 344), ("RF2", "RF 2", 426), ("RF1", "RF 1", 508)], Rear = [("IQ", "I/Q CH 1", 62), ("RXIN", "IF 3 RX IN", 176), ("RXOUT", "IF 3 RX OUT", 268), ("TXIN", "IF 3 TX IN", 360), ("TXOUT", "IF 3 TX OUT", 452)];
    private static string Name_(string k) => Front.Concat(Rear).First(c => c.Key == k).Name; private (string Key, string Name, double X)[] Panel => _rear ? Rear : Front;

    private FormattedText Ft(string s, double size, Brush b, bool bold = false, double max = 0) { var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, b, 1.25) { TextAlignment = TextAlignment.Center }; if (max > 0) t.MaxTextWidth = max; return t; }
    private void Text(string s, double x, double y, double size, Brush b, bool bold = false, double max = 0) { var t = Ft(s, size, b, bold, max); _d.DrawText(t, new Point(max > 0 ? x - max / 2 : x, y)); }
    private static Pen P(Brush b, double w) { var p = new Pen(b, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    private void Path(Pen p, params Point[] q) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(q[0], false, false); for (int i = 1; i < q.Length; i++) { if (i < q.Length - 1) { Vector a = q[i - 1] - q[i], b = q[i + 1] - q[i]; double r = Math.Min(10, Math.Min(a.Length, b.Length) / 2); if (r > 1) { a.Normalize(); b.Normalize(); c.LineTo(q[i] + a * r, true, true); c.QuadraticBezierTo(q[i], q[i] + b * r, true, true); continue; } } c.LineTo(q[i], true, true); } } g.Freeze(); _d.DrawGeometry(null, p, g); }
    private void Arrow(Brush b, Point at, Vector dir) { dir.Normalize(); var n = new Vector(-dir.Y, dir.X); var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(at + dir * 7, true, true); c.LineTo(at - dir * 5 + n * 6, true, true); c.LineTo(at - dir * 5 - n * 6, true, true); } g.Freeze(); _d.DrawGeometry(b, null, g); }

    protected override void OnRender(DrawingContext d)
    {
        _d = d; Brush R(string k) => (Brush)Application.Current.FindResource(k); _text = R("TextPrimary"); _dim = R("TextSecondary"); _box = R("InputBackground"); _accent = R("AccentBrush"); _line = P(_text, 1.8); d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, W, Height)); d.PushTransform(new TranslateTransform(0, -_off)); bool top = _parts.Any(p => p.Top != null); double cy = top ? 122 : 78, panel = 222;
        // the unit
        var body = Fixed(ThemeManager.IsDark ? "#D9DDE3" : "#E8EBEF"); var ink = Fixed("#22252B"); d.DrawRoundedRectangle(body, P(Fixed("#6B7280"), 1.5), new Rect(6, panel, W - 12, 88), 7, 7); d.DrawRectangle(Fixed("#5B7BB2"), null, new Rect(6, panel + 5, W - 12, 3)); bool audio = Sound.Length > 0; /* with audio connectors the screen is smaller and the name stands below it */ if (!_rear) { var (sx, sy, sw, sh) = audio ? (16.0, 16.0, 76.0, 42.0) : (24.0, 20.0, 104.0, 58.0); d.DrawRoundedRectangle(Fixed("#1E3A8A"), P(Fixed("#6B7280"), 1), new Rect(sx, panel + sy, sw, sh), 3, 3); Path(P(Fixed("#7DD3FC"), 1.4), [.. Enumerable.Range(0, 45).Select(i => new Point(sx + (6 + i * 2.1) * sw / 104, panel + sy + (48 - 38 * Math.Exp(-Math.Pow((i - 22) / 2.4, 2)) - (i * 7 % 4)) * sh / 58))]); } Text(_rear ? "CMU 200, rear side" : "CMU 200", _rear ? 520 : audio ? 54 : 176, panel + (audio ? 62 : 38), _rear ? 12 : audio ? 13 : 14, ink, true, _rear ? 84 : 0);
        double conn = panel + 32; foreach (var (key, name, x) in Panel) { bool o = key == _from, i = key == _to; Text(name, x, panel + 53, 12.5, ink, o || i); Text(Most(key), x, panel + 69, 11, i ? Fixed("#B91C1C") : ink, i); if (key == "IQ") { d.DrawRoundedRectangle(Fixed("#4B5563"), P(o ? Out : i ? In : Fixed("#6B7280"), o || i ? 4 : 1.5), new Rect(x - 34, conn - 14, 68, 28), 8, 8); for (int r = 0; r < 3; r++) for (int c = 0; c < 5; c++) d.DrawEllipse(Fixed("#E5C158"), null, new Point(x - 20 + c * 10 + (r == 1 ? 4 : 0) - 2, conn - 7 + r * 7), 1.8, 1.8); } else { d.DrawEllipse(Fixed("#5B616B"), P(o ? Out : i ? In : Fixed("#6B7280"), o || i ? 4.5 : 1.5), new Point(x, conn), 17, 17); d.DrawEllipse(Fixed("#C9CDD3"), null, new Point(x, conn), 10, 10); d.DrawEllipse(Fixed("#D9A441"), null, new Point(x, conn), 3, 3); } }
        // the parts between the connectors, in the direction of the signal
        double X(string? k, double other) => k == null ? other : Panel.First(c => c.Key == k).X; int n = _parts.Length; double xf = X(_from, double.NaN), xt = X(_to, double.NaN); bool back = xf > xt || Sound.Length > 0 && _to == null; const double bw = 94, bh = 54; double gap = n > 3 ? 32 : 40, total = n * bw + (n - 1) * gap, mid = double.IsNaN(xf) ? xt - (total / 2 - 10) : double.IsNaN(xt) ? xf + (back ? 10 - total / 2 : total / 2 - 10) : (xf + xt) / 2; if (n == 0) mid = 290; double x0 = Math.Clamp(mid - total / 2, 34, W - 34 - total);
        double Left(int k) => x0 + (back ? n - 1 - k : k) * (bw + gap); Point First(int k) => new(back ? Left(k) + bw : Left(k), cy); Point Last(int k) => new(back ? Left(k) : Left(k) + bw, cy); double s = back ? -1 : 1; Pen po = P(Out, 4), pi = P(In, 4), pm = P(_dim, 3.5);
        double up = panel - 26, up2 = panel - 14; if (n == 0 && _from != null && _to != null) { Path(po, new(xf, conn - 17), new(xf, 120), new(xt, 120), new(xt, conn - 17)); Arrow(Out, new((xf + xt) / 2, 120), new(s, 0)); }
        if (n > 0 && _from != null) { var a = First(0); double x = a.X - 18 * s; Path(po, new(xf, conn - 17), new(xf, up), new(x, up), new(x, cy), a); Arrow(Out, new(xf, (conn - 17 + up) / 2 - 4), new(0, -1)); } if (n > 0 && _to != null) { var b = Last(n - 1); double x = b.X + 18 * s; double y = _from != null && Math.Abs(xf - xt) < 1 ? up2 : up; Path(pi, b, new(x, cy), new(x, y), new(xt, y), new(xt, conn - 17)); Arrow(In, new(xt, (conn - 17 + y) / 2 - 2), new(0, 1)); }
        for (int k = 0; k + 1 < n; k++) { var a = Last(k); var b = First(k + 1); d.DrawLine(pm, a, b); Arrow(_dim, new((a.X + b.X) / 2, cy), new(s, 0)); }
        for (int k = 0; k < Sound.Length; k++)
        {
            // the audio connectors stand between the screen and the RF connectors; their cables go to the left side of the radio, that is always the leftmost part
            double x = 126 + 64 * k, side = x0 - 40 + 20 * k, y = cy - 13 + 26 * k; bool o = Sound[k] == "AF OUT"; var pen = o ? po : pi; Text(Sound[k], x, panel + 53, 12.5, ink, true); Text(o ? "up to 5 V" : "max. 30 V", x, panel + 69, 11, ink); d.DrawEllipse(Fixed("#5B616B"), P(o ? Out : In, 4), new Point(x, conn), 13, 13); d.DrawEllipse(Fixed("#C9CDD3"), null, new Point(x, conn), 7.5, 7.5); d.DrawEllipse(Fixed("#22252B"), null, new Point(x, conn), 3, 3);
            double turn = up - 14 * k; if (Math.Abs(side - x) < 14) { side = x; Path(pen, new(x, conn - 13), new(x, y), new(x0, y)); } else Path(pen, new(x, conn - 13), new(x, turn), new(side, turn), new(side, y), new(x0, y)); Arrow(o ? Out : In, new(x, panel + 2), new(0, o ? -1 : 1));
        }
        for (int k = 0; k < n; k++) { var r = new Rect(Left(k), cy - bh / 2, bw, bh); if (_parts[k].Top is { } t) { var q = new Rect(r.X, 26, bw, 46); d.DrawLine(pm, new(r.X + bw / 2, q.Bottom), new(r.X + bw / 2, r.Y)); Draw(t, q, true); } Draw(_parts[k], r, false); }
        d.Pop();
    }
    private void Draw(Part p, Rect r, bool labelAbove)
    {
        _d.DrawRoundedRectangle(_box, P(p.New ? Fixed("#22C55E") : _dim, p.New ? 3 : 1.4), r, 7, 7); double x = r.X + r.Width / 2, y = r.Y + r.Height / 2; Text(p.Label, x, labelAbove ? r.Y - 20 : r.Bottom + 4, 12.5, p.New ? _text : _dim, p.New, 128); var l = _line; void L(double a, double b, double c, double e) => _d.DrawLine(l, new(x + a, y + b), new(x + c, y + e)); void C(double a, double b, double q, Brush? f = null) => _d.DrawEllipse(f, l, new(x + a, y + b), q, q); void G(double w, Func<double, double> f, Pen? pen = null, double at = 0) => Path(pen ?? l, [.. Enumerable.Range(0, 41).Select(i => new Point(x + at - w + i * w / 20, y - f(i / 20.0 - 1)))]); void Ground(double a, double b) { L(a - 9, b, a + 9, b); L(a - 6, b + 4, a + 6, b + 4); L(a - 2, b + 8, a + 2, b + 8); }
        void Zig(double a, double b, bool down = false) { var q = new List<Point>(); for (int i = 0; i <= 7; i++) { double t = i == 0 || i == 7 ? 0 : i % 2 == 0 ? 6 : -6, u = i * 26.0 / 7; q.Add(down ? new(x + a + t, y + b + u) : new(x + a + u, y + b + t)); } Path(l, [.. q]); }
        switch (p.Kind)
        {
            case PartKind.Direct: _d.DrawRoundedRectangle(Fixed("#D9A441"), l, new(x - 20, y - 8, 40, 16), 3, 3); L(-44, 0, -20, 0); L(20, 0, 44, 0); L(-6, -8, -6, 8); L(6, -8, 6, 8); break;
            case PartKind.Filter: G(34, t => 17 / (1 + Math.Pow(t * 2.2, 6)) - 8, P(_accent, 2.4)); break;
            case PartKind.Amplifier: Path(l, new(x - 16, y - 18), new(x + 20, y), new(x - 16, y + 18), new(x - 16, y - 18)); L(-44, 0, -16, 0); L(20, 0, 44, 0); break;
            case PartKind.Attenuator: Zig(-13, -4); L(-44, -4, -13, -4); L(13, -4, 44, -4); Text("dB", x, y + 6, 12, _text); break;
            case PartKind.Bridge: Path(l, new(x, y - 22), new(x + 26, y), new(x, y + 22), new(x - 26, y), new(x, y - 22)); L(-44, 0, -26, 0); L(26, 0, 44, 0); L(0, -26, 0, -22); Path(P(_accent, 2), new(x - 10, y + 6), new(x, y - 8), new(x + 10, y + 6)); break;
            case PartKind.Noise: { var rnd = new Random(5); Path(P(_accent, 1.8), [.. Enumerable.Range(0, 34).Select(i => new Point(x - 33 + i * 2, y + rnd.Next(-15, 15)))]); break; }
            case PartKind.Antenna: L(0, 18, 0, -16); L(0, -2, -14, -16); L(0, -2, 14, -16); break;
            case PartKind.Crystal: L(-9, -14, -9, 14); L(9, -14, 9, 14); _d.DrawRectangle(null, l, new(x - 4.5, y - 16, 9, 32)); L(-44, 0, -9, 0); L(9, 0, 44, 0); break;
            case PartKind.Series: _d.DrawRectangle(null, P(_accent, 2.4), new(x - 16, y - 8, 32, 16)); L(-44, 0, -16, 0); L(16, 0, 44, 0); Text("Z", x, y - 9, 12.5, _text, true); break;
            case PartKind.Shunt: L(-44, -14, 44, -14); L(0, -14, 0, -8); _d.DrawRectangle(null, P(_accent, 2.4), new(x - 9, y - 8, 18, 20)); Text("Z", x, y - 7, 12, _text, true); L(0, 12, 0, 16); Ground(0, 16); break;
            case PartKind.Load: Zig(0, -14, true); L(0, -20, 0, -14); Ground(0, 12); break;
            case PartKind.Open: L(0, 20, 0, 4); C(0, 0, 4); break;
            case PartKind.Short: L(0, -18, 0, 8); Ground(0, 8); break;
            case PartKind.Mixer: C(0, 0, 18); L(-12.7, -12.7, 12.7, 12.7); L(-12.7, 12.7, 12.7, -12.7); L(-44, 0, -18, 0); L(18, 0, 44, 0); break;
            case PartKind.Oscillator: C(0, 0, 17); G(10, t => 6 * Math.Sin(Math.PI * t), P(_accent, 2)); break;
            case PartKind.Scope: _d.DrawRoundedRectangle(Fixed("#0F172A"), l, new(x - 26, y - 18, 40, 32), 3, 3); G(17, t => 9 * Math.Sin(2 * Math.PI * t), P(Fixed("#4ADE80"), 1.8), -6); C(24, -8, 4); C(24, 6, 4); break;
            case PartKind.IqSource: G(26, t => 7 * Math.Sin(2 * Math.PI * t) + 9, P(Out, 2)); G(26, t => 7 * Math.Cos(2 * Math.PI * t) - 9, P(In, 2)); break;
            case PartKind.IqMixer: C(-14, 0, 13); C(16, 0, 13); foreach (double a in new[] { -14.0, 16 }) { L(a - 9, -9, a + 9, 9); L(a - 9, 9, a + 9, -9); } break;
            case PartKind.Radio: _d.DrawRoundedRectangle(null, l, new(x - 11, y - 12, 22, 34), 3, 3); L(7, -12, 7, -23); _d.DrawRectangle(_accent, null, new(x - 7, y - 8, 14, 8)); for (int i = 0; i < 3; i++) L(-6, 7 + 5 * i, 6, 7 + 5 * i); break;
            case PartKind.Tuner: _d.DrawRoundedRectangle(null, l, new(x - 34, y - 15, 68, 30), 3, 3); C(-21, 0, 8); C(21, 0, 8); _d.DrawRectangle(_accent, null, new(x - 9, y - 8, 18, 5)); C(0, 6, 3); break;
            default: Text("DUT", x, y - 11, 16, _text, true); break;
        }
    }
}
