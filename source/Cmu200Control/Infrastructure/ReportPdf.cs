// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using SkiaSharp;

namespace Cmu200.App.Infrastructure;

/// <summary>What a report can have; the writer decides where the pages end.</summary>
public abstract record ReportItem;
/// <summary>The title of a part: a page of the program, a wizard.</summary>
public sealed record ReportTitle(string Text, string Sub = "", string Color = "") : ReportItem;
public sealed record ReportText(string Text, string Color = "") : ReportItem;
/// <summary>Results in large type beside each other.</summary>
public sealed record ReportValues(IReadOnlyList<(string Caption, string Value, string Unit, string Sub, string Color)> Values) : ReportItem;
/// <summary>A plot. It is drawn with lines and texts, or as a picture when it has very many points. <paramref name="Height"/>: part of the width.</summary>
public sealed record ReportPlot(string Title, string Sub, Action<SKCanvas, float, float> Draw, bool AsPicture = false, double Height = .56, double Width = 1) : ReportItem;
/// <summary>A table. The colors are those of the rows, the marks a color in front of a row; both can be left out.</summary>
public sealed record ReportTable(string Title, IReadOnlyList<string> Head, IReadOnlyList<string[]> Rows, IReadOnlyList<string>? Colors = null, IReadOnlyList<string>? Marks = null, int Most = ReportPdf.MostRows) : ReportItem;
/// <summary>Settings: groups with a name and lines with a value, in columns beside each other.</summary>
public sealed record ReportSettings(IReadOnlyList<(string Group, IReadOnlyList<(string Name, string Value)> Lines)> Groups) : ReportItem;

/// <summary>Writes a report as a PDF file: A4 or Letter, black on white, with real text that can be searched and copied.</summary>
public sealed class ReportPdf : IDisposable
{
    private const float Mm = 72 / 25.4f, Left = 18 * Mm, Top = 16 * Mm, Bottom = 17 * Mm; public const int MostRows = 100; private readonly float _w, _h; private readonly SKDocument _doc; private SKCanvas _c = null!; private float _y; private int _page; private readonly string _foot;
    private static readonly SKColor Ink = new(0x1B, 0x1E, 0x23), Gray = new(0x5F, 0x66, 0x70), Line = new(0xD5, 0xD9, 0xDF), Accent = new(0x0A, 0x5C, 0xB8), Shade = new(0xF4, 0xF6, 0xF8);
    private static readonly SKTypeface Normal = SKTypeface.FromFamilyName("Segoe UI"), Bold = SKTypeface.FromFamilyName("Segoe UI", SKFontStyleWeight.SemiBold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
    private float Width => _w - 2 * Left; private float End => _h - Bottom; public int Pages => _page;

    private ReportPdf(Stream to, string title, string foot, bool letter)
    {
        (_w, _h) = letter ? (612f, 792f) : (595.28f, 841.89f); _foot = foot; _doc = SKDocument.CreatePdf(to, new SKDocumentPdfMetadata { Title = title, Creator = foot, Producer = foot, Creation = DateTime.Now, Modified = DateTime.Now, RasterDpi = 300, EncodingQuality = 101 });
    }
    public static int Write(Stream to, string title, string foot, bool letter, IEnumerable<ReportItem> items) { using var p = new ReportPdf(to, title, foot, letter); p.New(); p.Head(title); var l = items.ToList(); for (int i = 0; i < l.Count; i++) p.Add(l[i], i + 1 < l.Count ? l[i + 1] : null); p.Close(); return p._page; }
    public void Dispose() => _doc.Dispose(); private void Close() { Foot(); _doc.EndPage(); _doc.Close(); }

    // ------------------------------------------------------------------ pages
    private void New() { if (_page > 0) { Foot(); _doc.EndPage(); } _c = _doc.BeginPage(_w, _h); _page++; _y = Top; }
    private void Foot() { using var f = new SKFont(Normal, 7.5f); Text(_foot, Left, _h - 10 * Mm, f, Gray); string n = $"Page {_page}"; Text(n, _w - Left - Long(n, f), _h - 10 * Mm, f, Gray); }
    /// <summary>A new page when there is not this much room left.</summary>
    private void Room(float h) { if (_y + h > End && _y > Top + 1) New(); }
    private void Head(string title) { using var f = new SKFont(Bold, 19); foreach (string s in Wrap(title, f, Width)) { _y += 21; Text(s, Left, _y, f, Ink); _y += 4; } _y += 5; Rule(Accent, 1.4f); _y += 9; }
    private void Rule(SKColor c, float wide) { using var p = new SKPaint { Color = c, StrokeWidth = wide, IsAntialias = true }; _c.DrawLine(Left, _y, _w - Left, _y, p); }

    // ------------------------------------------------------------------ text
    /// <summary>The letters that this font does not have come from another one.</summary>
    private static IEnumerable<(string Text, SKTypeface Face)> Runs(string s, SKTypeface face)
    {
        if (face.ContainsGlyphs(s)) { yield return (s, face); yield break; } var b = new System.Text.StringBuilder(); var now = face; foreach (var r in s.EnumerateRunes()) { var f = face.ContainsGlyph(r.Value) ? face : SKFontManager.Default.MatchCharacter(r.Value) ?? face; if (f.FamilyName != now.FamilyName && b.Length > 0) { yield return (b.ToString(), now); b.Clear(); } now = f; b.Append(r.ToString()); } if (b.Length > 0) yield return (b.ToString(), now);
    }
    private static float Long(string s, SKFont f) { float w = 0; foreach (var (t, face) in Runs(s, f.Typeface)) { using var g = new SKFont(face, f.Size); w += g.MeasureText(t); } return w; }
    private void Text(string s, float x, float y, SKFont f, SKColor c) { using var p = new SKPaint { Color = c, IsAntialias = true }; foreach (var (t, face) in Runs(s, f.Typeface)) { using var g = new SKFont(face, f.Size) { Subpixel = true }; if (face == f.Typeface) _c.DrawText(t, x, y, SKTextAlign.Left, g, p); else { /* as shapes: a font with all Chinese characters would make the file 8 MB larger */ using var o = g.GetTextPath(t, new SKPoint(x, y)); _c.DrawPath(o, p); } x += g.MeasureText(t); } }
    private static List<string> Wrap(string text, SKFont f, float width)
    {
        var l = new List<string>(); foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            string now = ""; foreach (string word in line.Split(' ')) { string w = word, t = now.Length == 0 ? w : now + " " + w; if (Long(t, f) <= width) { now = t; continue; } if (now.Length > 0) l.Add(now); while (w.Length > 1 && Long(w, f) > width) { int n = w.Length - 1; while (n > 1 && Long(w[..n], f) > width) n--; l.Add(w[..n]); w = w[n..]; } now = w; } l.Add(now);
        }
        return l;
    }
    private static SKColor Of(string color, SKColor other) => color.Length > 0 && SKColor.TryParse(color, out var c) ? c : other;

    // ------------------------------------------------------------------ the items
    private void Add(ReportItem i, ReportItem? next)
    {
        switch (i)
        {
            case ReportTitle t: Title(t, next); break; case ReportText t: Paragraph(t); break; case ReportValues v: Values(v); break; case ReportPlot p: Plot(p); break; case ReportTable t: Table(t); break; case ReportSettings s: Settings(s); break;
        }
    }
    private float High(ReportPlot p) => Math.Min((float)(Width * p.Width * p.Height), End - Top - 40);
    private void Title(ReportTitle t, ReportItem? next)
    {
        // never alone at the end of a page
        if (_page > 1 || _y > Top + 60) _y += 8; Room(30 + (next switch { ReportPlot p => High(p) + 20, ReportValues => 60, ReportSettings s => 30 + 11.5f * Math.Min(20, s.Groups.Count > 0 ? s.Groups[0].Lines.Count : 0), _ => 50 })); using var f = new SKFont(Bold, 13); using var g = new SKFont(Normal, 8.5f); _y += 13; Text(t.Text, Left, _y, f, Accent); _y += 4; if (t.Sub.Length > 0) foreach (string s in Wrap(t.Sub, g, Width)) { _y += 10; Text(s, Left, _y, g, Of(t.Color, Gray)); _y += 1; } _y += 8;
    }
    private void Caption(string title, string sub, float room) { Room(room + 18); using var f = new SKFont(Bold, 10); using var g = new SKFont(Normal, 8); _y += 10; Text(title, Left, _y, f, Ink); if (sub.Length > 0) { float x = Left + Long(title, f) + 8; string s = sub; while (s.Length > 4 && x + Long(s, g) > _w - Left) s = s[..^2].TrimEnd('…', ' ') + "…"; Text(s, x, _y, g, Gray); } _y += 6; }
    private void Paragraph(ReportText t) { using var f = new SKFont(Normal, 9.5f); var c = Of(t.Color, Ink); foreach (string s in Wrap(t.Text, f, Width)) { Room(13); _y += 10; Text(s, Left, _y, f, c); _y += 3; } _y += 6; }
    private void Values(ReportValues v)
    {
        const int across = 3; const float gap = 6, high = 46; float w = (Width - (across - 1) * gap) / across; using var cap = new SKFont(Bold, 8); using var small = new SKFont(Normal, 7.5f); using var unit = new SKFont(Normal, 9.5f); using var box = new SKPaint { Color = Shade, IsAntialias = true };
        for (int i = 0; i < v.Values.Count; i++)
        {
            int col = i % across; if (col == 0) { if (i > 0) _y += high + gap; Room(high); } var (caption, value, u, sub, color) = v.Values[i]; float x = Left + col * (w + gap); _c.DrawRoundRect(x, _y, w, high, 3, 3, box); Text(caption, x + 7, _y + 11, cap, Accent); float size = 16; using var big = new SKFont(Bold, size); while (size > 8 && Long(value, big) + Long(u, unit) + 18 > w) big.Size = size -= .5f; Text(value, x + 7, _y + 28.5f, big, Of(color, Ink)); Text(u, x + 11 + Long(value, big), _y + 28.5f, unit, Gray); string s = sub; while (s.Length > 4 && Long(s, small) > w - 14) s = s[..^2].TrimEnd('…', ' ') + "…"; Text(s, x + 7, _y + 40, small, Gray);
        }
        if (v.Values.Count > 0) _y += high + 10;
    }
    private void Plot(ReportPlot p)
    {
        float w = (float)(Width * p.Width), h = High(p), px = 860 * (float)p.Width, scale = w / px; Caption(p.Title, p.Sub, h); var r = SKRect.Create(Left, _y, w, h); if (!p.AsPicture)
        {
            // the plots think in pixels of the screen: 860 of them on the whole width give letters of about 7 points
            int n = _c.Save(); _c.ClipRect(r); _c.Translate(r.Left, r.Top); _c.Scale(scale); p.Draw(_c, px, h / scale); _c.RestoreToCount(n);
        }
        else
        {
            const float sharp = 2.4f; using var f = SKSurface.Create(new SKImageInfo((int)(px * sharp), (int)(h / scale * sharp), SKColorType.Rgba8888, SKAlphaType.Premul)); f.Canvas.Clear(SKColors.White); f.Canvas.Scale(sharp); p.Draw(f.Canvas, px, h / scale); using var img = f.Snapshot(); using var paint = new SKPaint { IsAntialias = true }; _c.DrawImage(img, r, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), paint);
        }
        using var edge = new SKPaint { Color = Line, Style = SKPaintStyle.Stroke, StrokeWidth = .6f, IsAntialias = true }; _c.DrawRect(r, edge); _y += h + 10;
    }
    /// <summary>The widths of the columns: what they need, and with too little room the widest ones become smaller until it fits.</summary>
    private static float[] Share(float[] want, float room) { float sum = want.Sum(); if (sum <= room) return want; float lo = 0, hi = want.Max(); for (int k = 0; k < 40; k++) { float m = (lo + hi) / 2; if (want.Sum(v => Math.Min(v, m)) > room) hi = m; else lo = m; } return [.. want.Select(v => Math.Min(v, lo))]; }
    private void Table(ReportTable t)
    {
        if (t.Head.Count == 0 || t.Rows.Count == 0) return; float size = t.Head.Count > 8 ? 7 : 8, step = size + 3.2f, pad = 7, off = t.Marks != null && t.Marks.Any(m => m.Length > 0) ? 10 : 0; using var f = new SKFont(Normal, size); using var b = new SKFont(Bold, size); using var shade = new SKPaint { Color = Shade }; using var line = new SKPaint { Color = Line, StrokeWidth = .5f }; int n = t.Head.Count; var rows = t.Rows.Take(t.Most).ToList();
        var width = Share([.. Enumerable.Range(0, n).Select(c => pad + 1 + Math.Max(t.Head[c].Split('\n').Max(s => Long(s, b)), rows.Max(r => c < r.Length ? r[c].Split('\n').Max(s => Long(s, f)) : 0)))], Width - off - 4); float x0 = Left + 4 + off; float High(List<string>[] cells) => cells.Max(c => c.Count) * step + 3;
        void Line_(List<string>[] cells, SKFont font, SKColor color) { float x = x0; for (int c = 0; c < cells.Length; c++) { for (int k = 0; k < cells[c].Count; k++) Text(cells[c][k], x, _y + size + 1 + k * step, font, color); x += width[c]; } }
        List<string>[] head = [.. t.Head.Select((s, c) => Wrap(s, b, width[c] - pad))]; void Head_() { float h = High(head); _c.DrawRect(Left, _y, Width, h, shade); Line_(head, b, Ink); _y += h; } Caption(t.Title, "", High(head) + 3 * step); Head_();
        for (int r = 0; r < rows.Count; r++)
        {
            List<string>[] cells = [.. Enumerable.Range(0, n).Select(c => Wrap(c < rows[r].Length ? rows[r][c] : "", f, width[c] - pad))]; float h = High(cells); if (_y + h > End) { New(); Head_(); } if (off > 0 && t.Marks![r].Length > 0) { using var m = new SKPaint { Color = Of(t.Marks[r], Gray), IsAntialias = true }; _c.DrawRoundRect(Left + 3, _y + 2.5f, 6, size - 1, 1.5f, 1.5f, m); } Line_(cells, f, t.Colors != null && r < t.Colors.Count ? Of(t.Colors[r], Ink) : Ink); _y += h; _c.DrawLine(Left, _y, _w - Left, _y, line);
        }
        if (t.Rows.Count > t.Most) { _y += 11; Text($"and {t.Rows.Count - t.Most} more rows: the CSV file of the program has them all", Left, _y, f, Gray); } _y += 12;
    }
    private void Settings(ReportSettings s)
    {
        // two columns; a group stays together, and goes in the column that is shorter now
        const float gap = 14, step = 11.5f; float w = (Width - gap) / 2; using var f = new SKFont(Normal, 8); using var b = new SKFont(Bold, 8.5f); using var line = new SKPaint { Color = Line, StrokeWidth = .5f }; float[] y = [_y, _y]; foreach (var (group, lines) in s.Groups)
        {
            if (lines.Count == 0) continue; float names = Math.Min(w * .5f, lines.Max(l => Long(l.Name, f)) + 10); var text = lines.Select(l => (Name: Wrap(l.Name, f, names - 6), Value: Wrap(l.Value, f, w - names))).ToList(); float h = 18 + text.Sum(l => Math.Max(l.Name.Count, l.Value.Count) * step) + 6; int k = y[1] < y[0] ? 1 : 0; if (y[k] + h > End) { k = 1 - k; if (y[k] + h > End && Math.Max(y[0], y[1]) > Top + 1) { New(); y = [_y, _y]; k = 0; } } float x = Left + k * (w + gap), at = y[k] + 10; Text(group, x, at, b, Accent); at += 4; _c.DrawLine(x, at, x + w, at, line); foreach (var (name, value) in text) { for (int i = 0; i < name.Count; i++) Text(name[i], x, at + 9 + i * step, f, Gray); for (int i = 0; i < value.Count; i++) Text(value[i], x + names, at + 9 + i * step, f, Ink); at += Math.Max(name.Count, value.Count) * step; } y[k] += h;
        }
        _y = Math.Max(y[0], y[1]) + 4;
    }
}
