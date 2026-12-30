// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using Cmu200.Core.Dsp;

namespace Cmu200.Core.Data;

/// <summary>What a stored curve is; every page shows its own kinds.</summary>
public enum TraceKind { Spectrum, Response, Time, Signal, Distribution, Offset, Level, Audio, AudioTime, AudioLevel, AudioRf }

/// <summary>A curve that is kept in the list, in a file or in the settings.</summary>
public sealed class Trace
{
    public string Name { get; set; } = "Trace"; public TraceKind Kind { get; set; } public double[] X { get; set; } = []; public double[] Y { get; set; } = []; public string XTitle { get; set; } = "Frequency"; public string XUnit { get; set; } = "Hz"; public string YTitle { get; set; } = "Level"; public string YUnit { get; set; } = "dBm"; public double Rbw { get; set; } public DateTime Time { get; set; } = DateTime.Now; public Dictionary<string, string> Notes { get; set; } = [];
    /// <summary>What the user wrote about this curve; can have more than one line.</summary>
    public string Note { get; set; } = "";
    public string Color { get; set; } = ""; public bool Visible { get; set; } = true; public float Width { get; set; } = 1.6f; public int Pattern { get; set; }
    public Trace Clone(string? name = null) { var t = (Trace)MemberwiseClone(); t.X = [.. X]; t.Y = [.. Y]; t.Notes = new(Notes); if (name != null) t.Name = name; return t; }

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public string ToCsv() { var s = new StringBuilder(); s.AppendLine($"# {Name}"); s.AppendLine($"# Kind: {Kind}"); s.AppendLine($"# Time: {Time:yyyy-MM-dd HH:mm:ss}"); if (Rbw > 0) s.AppendLine($"# RBW: {Sci(Rbw)} Hz"); foreach (var (k, v) in Notes) s.AppendLine($"# {k}: {v}"); if (Note.Trim().Length > 0) s.AppendLine($"# Note: {Note.Trim().Replace("\\", "\\\\").Replace("\r", "").Replace("\n", "\\n")}"); s.AppendLine($"{XTitle} ({XUnit}),{YTitle}{(YUnit.Length > 0 ? $" ({YUnit})" : "")}"); for (int i = 0; i < X.Length; i++) s.Append(Sci(X[i])).Append(',').AppendLine(Sci(Y[i])); return s.ToString(); }
    /// <summary>Scientific notation with a two-digit exponent, always the same form.</summary>
    public static string Sci(double v) { if (double.IsNaN(v)) return ""; if (double.IsInfinity(v)) return v > 0 ? "INF" : "-INF"; string s = v.ToString("E9", Inv); int e = s.IndexOf('E'); string m = s[..e].TrimEnd('0').TrimEnd('.'); int x = int.Parse(s[(e + 1)..], Inv); return $"{m}E{(x < 0 ? '-' : '+')}{Math.Abs(x):00}"; }

    /// <summary>The line ends of a note are written as \\n, so that it stays one line of the file.</summary>
    private static string Lines(string s) { var b = new StringBuilder(); for (int i = 0; i < s.Length; i++) if (s[i] == '\\' && i + 1 < s.Length && s[i + 1] is 'n' or '\\') b.Append(s[++i] == 'n' ? '\n' : '\\'); else b.Append(s[i]); return b.ToString(); }

    /// <summary>Reads a file of this program or any table with a first column of frequencies; more columns give more traces.</summary>
    public static List<Trace> Read(string path)
    {
        var lines = File.ReadAllLines(path); var head = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); string title = Path.GetFileNameWithoutExtension(path); string[]? names = null; var rows = new List<double[]>(); bool first = true, touch = path.EndsWith("p", StringComparison.OrdinalIgnoreCase) && Path.GetExtension(path).StartsWith(".s", StringComparison.OrdinalIgnoreCase); double scale = 1; string form = "";
        foreach (string raw in lines)
        {
            string l = raw.Trim(); if (l.Length == 0 || l[0] == '!') continue; if (l[0] == '#') { if (touch) { var o = l.ToUpperInvariant(); scale = o.Contains("GHZ") ? 1e9 : o.Contains("MHZ") ? 1e6 : o.Contains("KHZ") ? 1e3 : 1; form = o.Contains(" DB") ? "DB" : o.Contains(" RI") ? "RI" : "MA"; continue; } string h = l[1..].Trim(); int c = h.IndexOf(':'); if (first) title = h; else if (c > 0) head[h[..c].Trim()] = h[(c + 1)..].Trim(); first = false; continue; }
            char sep = l.Contains(';') ? ';' : l.Contains('\t') ? '\t' : l.Contains(',') ? ',' : ' '; var p = l.Split(sep, sep == ' ' ? StringSplitOptions.RemoveEmptyEntries : StringSplitOptions.None).Select(q => q.Trim().Trim('"')).ToArray(); var v = new double[p.Length]; int ok = 0; for (int i = 0; i < p.Length; i++) { string q = sep == ';' ? p[i].Replace(',', '.') : p[i]; if (double.TryParse(q, NumberStyles.Float, Inv, out v[i])) ok++; else v[i] = double.NaN; } if (p.Length < 2 || double.IsNaN(v[0]) || ok < 1) { if (rows.Count == 0) names = p; continue; } rows.Add(v);
        }
        if (rows.Count < 2) throw new InvalidDataException("no table with numbers was found"); int n = rows.Max(r => r.Length); var res = new List<Trace>(); double[] x = [.. rows.Select(r => r[0] * scale)]; if (touch) { for (int k = 1; k + 1 < n; k += 2) { string s = n <= 4 ? "S11" : new[] { "S11", "S21", "S12", "S22" }[Math.Min(3, (k - 1) / 2)]; res.Add(new() { Name = $"{title} {s}", Kind = TraceKind.Response, X = x, Y = [.. rows.Select(r => form == "DB" ? r[k] : 20 * Math.Log10(Math.Max(1e-12, form == "RI" ? Math.Sqrt(r[k] * r[k] + r[k + 1] * r[k + 1]) : r[k])))], YTitle = "Gain", YUnit = "dB" }); } return res; }
        (string T, string U) Split(string s, string t, string u) { int a = s.LastIndexOf('('); return a > 0 && s.EndsWith(')') ? (s[..a].Trim(), s[(a + 1)..^1]) : s.Length > 0 ? (s, u) : (t, u); } var (xt, xu) = Split(names is { Length: > 0 } ? names[0] : "", "Frequency", "Hz"); double f = xu.ToUpperInvariant() switch { "GHZ" => 1e9, "MHZ" => 1e6, "KHZ" => 1e3, _ => 1 }; if (f != 1) { x = [.. x.Select(v => v * f)]; xu = "Hz"; }
        for (int k = 1; k < n; k++) { double[] y = [.. rows.Select(r => k < r.Length ? r[k] : double.NaN)]; if (y.All(double.IsNaN)) continue; var (yt, yu) = Split(names != null && k < names.Length ? names[k] : "", "Level", "dBm"); var t = new Trace { Name = n > 2 && yt.Length > 0 && yt != "Level" ? $"{title} {yt}" : title, X = x, Y = y, XTitle = xt, XUnit = xu, YTitle = yt, YUnit = yu, Kind = head.TryGetValue("Kind", out var ks) && Enum.TryParse<TraceKind>(ks, out var kind) ? kind : yu == "dB" ? TraceKind.Response : xu == "s" ? TraceKind.Time : TraceKind.Spectrum }; if (head.TryGetValue("RBW", out var rb) && double.TryParse(rb.Split(' ')[0], NumberStyles.Float, Inv, out double w)) t.Rbw = w; if (head.TryGetValue("Time", out var tm) && DateTime.TryParse(tm, Inv, out var when)) t.Time = when; foreach (var (hk, hv) in head) if (hk.Equals("Note", StringComparison.OrdinalIgnoreCase)) t.Note = Lines(hv); else if (hk is not ("Kind" or "Time" or "RBW")) t.Notes[hk] = hv; res.Add(t); } return res;
    }
}

/// <summary>External loss: loss or gain of a cable, an attenuator, an amplifier or an antenna against frequency. It is added to what is measured, or to the level of the generator. Several of them at the same connector are in series: their losses are added.</summary>
public sealed class Correction
{
    public string Name { get; set; } = "Cable"; /// <summary>For the input (else for the generator output).</summary>
    public bool ForInput { get; set; } = true; public bool Enabled { get; set; } = true; public string Connector { get; set; } = ""; public double[] F { get; set; } = []; /// <summary>Loss in dB: positive for a cable or attenuator, negative for an amplifier.</summary>
    public double[] Loss { get; set; } = []; public DateTime Time { get; set; } = DateTime.Now; public string Note { get; set; } = ""; /// <summary>The time of the reference of the frequency response that this table was made of; null = another origin.</summary>
    public DateTime? Reference { get; set; }
    /// <summary>Rounded frequencies at the ends still belong to the range.</summary>
    private const double Edge = 1e-7;
    /// <summary>Between the points along straight lines. Outside its frequencies a correction is 0 dB; with only one point it is the same at every frequency.</summary>
    public double At(double f) { if (F.Length == 0) return 0; if (F.Length == 1) return Loss[0]; if (f < F[0] * (1 - Edge) || f > F[^1] * (1 + Edge)) return 0; if (f <= F[0]) return Loss[0]; if (f >= F[^1]) return Loss[^1]; return SpectrumAnalysis.Interpolate(F, Loss, f); }
    /// <summary>Is it in use for this connector of the input or of the generator?</summary>
    public bool For(bool input, string connector) => Enabled && ForInput == input && (Connector.Length == 0 || Connector == connector);
    /// <summary>All of them together, as a curve: with every point of every table, and a step where one of them begins or ends.</summary>
    /// <param name="lo">The range when they all have only one point.</param><param name="hi">The end of that range.</param>
    public static (double[] X, double[] Y) Total(IReadOnlyCollection<Correction> l, double lo, double hi)
    {
        if (!l.Any(c => c.F.Length > 0)) return ([], []); var t = l.Where(c => c.F.Length > 1).ToArray(); if (t.Length > 0) (lo, hi) = (t.Min(c => c.F[0]), t.Max(c => c.F[^1]));
        double[] x = [.. t.SelectMany(c => c.F.Append(c.F[0] * (1 - 2 * Edge)).Append(c.F[^1] * (1 + 2 * Edge))).Append(lo).Append(hi).Where(f => f >= lo && f <= hi).Distinct().Order()]; return (x, [.. x.Select(f => l.Sum(c => c.At(f)))]);
    }
}
/// <summary>A limit line: segments between points; a spectrum must stay below (or above) it.</summary>
/// <summary>The carrier that a limit line belongs to: limits in dBc, and masks around the carrier.</summary>
public sealed class LimitCarrier
{
    public double F { get; set; } public double Level { get; set; } /// <summary>The level is the power in this bandwidth; 0 = the whole signal.</summary>
    public double Band { get; set; } /// <summary>A mask: the line goes along with the frequency.</summary>
    public bool Mask { get; set; } /// <summary>Limits in dBc: the line goes along with the level.</summary>
    public bool Relative { get; set; } /// <summary>The frequency was typed: only the level is looked for.</summary>
    public bool Fixed { get; set; } public bool Follow { get; set; } = true;
}
public sealed class LimitLine
{
    /// <summary>The range table that this line was made from; empty = the user drew it.</summary>
    public string Table { get; set; } = ""; public LimitCarrier? Carrier { get; set; }
    /// <summary>Goes along with the carrier: the line keeps its distance to the level, and a mask also its place around the frequency.</summary>
    public bool Follow(double f, double level)
    {
        if (Carrier is not { Follow: true } c || !double.IsFinite(f) || !double.IsFinite(level)) return false; double df = c.Mask && !c.Fixed ? f - c.F : 0, dl = c.Relative ? level - c.Level : 0; if (df == 0 && dl == 0) return false; F = [.. F.Select(v => v + df)]; Level = [.. Level.Select(v => v + dl)]; if (!c.Fixed) c.F = f; c.Level = level; return true;
    }
    public string Name { get; set; } = "Limit"; public bool Upper { get; set; } = true; public bool Enabled { get; set; } = true; public bool Beep { get; set; } public double[] F { get; set; } = []; public double[] Level { get; set; } = []; public double At(double f) => SpectrumAnalysis.Interpolate(F, Level, f);
    /// <summary>The smallest distance between the curve and the limit; negative = the limit is exceeded.</summary>
    public (double Margin, double At) Check(double[] x, double[] y) { double m = double.PositiveInfinity, a = double.NaN; for (int i = 0; i < x.Length; i++) { double l = At(x[i]); if (double.IsNaN(l) || double.IsNaN(y[i])) continue; double d = Upper ? l - y[i] : y[i] - l; if (d < m) (m, a) = (d, x[i]); } return (m, a); }
}
