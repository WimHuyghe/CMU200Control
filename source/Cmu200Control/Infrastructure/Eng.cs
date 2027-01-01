// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace Cmu200.App.Infrastructure;

/// <summary>Number formatting: SI prefixes, readings with the resolution of the instrument, parsing of user input ("1.5m", "2k", "1e-3").</summary>
public static class Eng
{
    public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static readonly (double Factor, string Prefix)[] Prefixes =
    {
        (1e15, "P"), (1e12, "T"), (1e9, "G"), (1e6, "M"), (1e3, "k"), (1, ""), (1e-3, "m"), (1e-6, "µ"), (1e-9, "n"), (1e-12, "p"), (1e-15, "f"),
    };

    /// <summary>A duration for people: "0.1 s", "26 s", "3 min 5 s", "2 h 34 min".</summary>
    public static string Duration(double s) { if (double.IsNaN(s)) return "–"; s = Math.Max(0, s); if (s < 9.95) return s.ToString("0.0", Inv) + " s"; long t = (long)Math.Round(s); return t < 60 ? $"{t} s" : t < 3600 ? $"{t / 60} min{(t % 60 > 0 ? $" {t % 60} s" : "")}" : $"{t / 3600} h{(t % 3600 / 60 > 0 ? $" {t % 3600 / 60} min" : "")}"; }

    /// <summary>Value with an SI prefix and <paramref name="significant"/> significant digits ("1.23457 mV").</summary>
    public static string Format(double v, string unit, int significant = 6)
    {
        if (double.IsNaN(v)) return "—";
        if (double.IsInfinity(v)) return v > 0 ? "+∞" : "−∞";
        if (unit is "%" or "" || unit.StartsWith("dB", StringComparison.Ordinal))
            return (Math.Abs(v) < 0.5 * Math.Pow(10, -Math.Clamp(significant - 2, 2, 5)) ? 0 : v).ToString(significant >= 7 ? "0.00000" : significant >= 6 ? "0.0000" : significant >= 5 ? "0.000" : "0.00##", Inv) + (unit.Length > 0 ? " " + unit : "");
        // SI prefixes only on the units of the instrument; a unit of the user (MX+B: "°C", "kPa", "mV rel.") gets a plain number
        if (!Prefixable(unit))
            return v.ToString("G" + Math.Clamp(significant, 3, 15), Inv) + " " + unit;
        double a = Math.Abs(v);
        var (f, p) = a == 0 ? (1.0, "") : Prefixes.FirstOrDefault(x => a >= x.Factor * 0.9999999, Prefixes[^1]);
        double m = v / f;
        int intDigits = Math.Abs(m) < 1 ? 1 : (int)Math.Floor(Math.Log10(Math.Abs(m))) + 1;
        int dec = Math.Clamp(significant - intDigits, 0, 9);
        return m.ToString("F" + dec, Inv) + " " + p + unit;
    }

    /// <summary>The units of the instrument get SI prefixes; units of the user (MX+B: "°C", "mV rel."), dB and % do not.</summary>
    /// <summary>The unit of a difference: two levels in dBm differ in dB.</summary>
    public static string Difference(string unit) => unit.StartsWith("dB", StringComparison.Ordinal) ? "dB" : unit;
    public static bool Prefixable(string unit) => unit is "V" or "Bd" or "A" or "Ω" or "W" or "s" or "Hz" or "C" or "F" or "H" or "A/s" or "V/s" or "C/s" or "Ω/s" or "Ω·cm" or "S/cm" or "S"; // not the meter: 3m is 3 meters there, not 3 milli

    /// <summary>Engineering prefix for an axis that shows values up to <paramref name="magnitude"/>: (1e-3, "m") for 0.0123 V.</summary>
    public static (double Factor, string Prefix) AxisPrefix(double magnitude, string unit)
    {
        if (!Prefixable(unit) || !(magnitude > 0) || double.IsInfinity(magnitude)) return (1, "");
        int e = Math.Clamp((int)Math.Floor(Math.Log10(magnitude * 1.0000001) / 3) * 3, -15, 15);
        string p = e switch { -15 => "f", -12 => "p", -9 => "n", -6 => "µ", -3 => "m", 3 => "k", 6 => "M", 9 => "G", 12 => "T", 15 => "P", _ => "" };
        return (Math.Pow(10, e), p);
    }

    /// <summary>
    /// A value in the same unit and with the same digits as a displayed reading (the main display: "−000.0009" "µA"): same prefix, same number of
    /// digits before and after the decimal point. Null when the template is not a number.
    /// </summary>
    public static string? FormatLike(double v, string template, string templateUnit, string baseUnit)
    {
        if (double.IsNaN(v)) return null;
        var t = template.Trim().TrimStart('+', '−', '-');
        if (t.Length == 0 || !t.All(c => char.IsDigit(c) || c == '.')) return null;
        string prefix = templateUnit.EndsWith(baseUnit, StringComparison.Ordinal) ? templateUnit[..^baseUnit.Length] : "";
        double f = prefix switch { "f" => 1e-15, "p" => 1e-12, "n" => 1e-9, "µ" => 1e-6, "m" => 1e-3, "k" => 1e3, "M" => 1e6, "G" => 1e9, "T" => 1e12, "P" => 1e15, "E" => 1e18, "" => 1, _ => double.NaN };
        if (double.IsNaN(f)) return null;
        int dot = t.IndexOf('.');
        int dec = dot < 0 ? 0 : t.Length - dot - 1, intDigits = dot < 0 ? t.Length : dot;
        // the trend values come from readings with these digits: formatting to the same digits gives them back exactly
        string s = Math.Abs(v / f).ToString("F" + dec, Inv);
        int have = s.IndexOf('.') < 0 ? s.Length : s.IndexOf('.');
        if (have < intDigits) s = new string('0', intDigits - have) + s;
        return (v < 0 ? "−" : "+") + s + " " + templateUnit;
    }

    /// <summary>
    /// A number for CSV files and the clipboard: always scientific notation with a two-digit signed exponent ("1.00003E-10", "-2E+00", "0E+00"),
    /// invariant culture, with the fewest digits that give the value back exactly – at most <paramref name="maxDigits"/> significant digits
    /// . NaN gives an empty cell. One format for every value in a column, so programs that
    /// read the file never guess the type differently per row.
    /// </summary>
    public static string Sci(double v, int maxDigits = 10)
    {
        if (double.IsNaN(v)) return "";
        if (double.IsInfinity(v)) return v > 0 ? "INF" : "-INF";
        if (v == 0) return "0E+00";
        // significant digits of the shortest round-trip text
        string r = Math.Abs(v).ToString("R", Inv);
        int ePos = r.IndexOfAny(new[] { 'E', 'e' });
        string mant = (ePos >= 0 ? r[..ePos] : r).Replace(".", "").TrimStart('0').TrimEnd('0');
        int digits = Math.Clamp(mant.Length, 1, Math.Clamp(maxDigits, 1, 17));
        string s = v.ToString("E" + (digits - 1), Inv);            // "1.00003E-010"
        int e = s.IndexOf('E');
        int exp = int.Parse(s[(e + 1)..], NumberStyles.AllowLeadingSign, Inv);
        string m = s[..e];
        if (m.Contains('.')) m = m.TrimEnd('0').TrimEnd('.');
        return m + "E" + (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString("00", Inv);
    }

    /// <summary>Plain number for text boxes (G7, invariant).</summary>
    public static string Plain(double v) => double.IsNaN(v) ? "" : v.ToString("G7", Inv);

    /// <summary>Value with an SI prefix without trailing zeros: "88 mA", "3.5 mA", "0 mA" (text boxes).</summary>
    public static string Neat(double v, string unit, int digits = 6)
    {
        if (double.IsNaN(v)) return "";
        if (v == 0) return unit.Length > 0 ? "0 " + unit : "0";
        if (!Prefixable(unit)) return v.ToString("G" + digits, Inv) + (unit.Length > 0 ? " " + unit : "");
        var (f, p) = Prefixes.FirstOrDefault(x => Math.Abs(v) >= x.Factor * 0.9999999, Prefixes[^1]);
        // rounded to the number of digits, without an exponent: "200 mA", not "2E+02 mA"
        double Rounded() { double m = v / f; return Math.Round(m, Math.Clamp(digits - 1 - (int)Math.Floor(Math.Log10(Math.Abs(m))), 0, 12)); }
        double r = Rounded(); if (Math.Abs(r) >= 1000 && Array.FindIndex(Prefixes, x => x.Factor == f) is > 0 and var k) { (f, p) = Prefixes[k - 1]; r = Rounded(); } // 999.9999 MHz in 4 digits is 1 GHz, not 1000 MHz
        return r.ToString("0.############", Inv) + " " + p + unit;
    }

    /// <summary>A time difference in days as text.</summary>
    public static string Span(double days) { double s = days * 86400; return s < 60 ? s.ToString("0.0", Inv) + " s" : s < 3600 ? $"{(int)(s / 60)} min {s % 60:0} s" : $"{(int)(s / 3600)} h {s % 3600 / 60:0} min"; }

    private static readonly (string Letter, string Name, double Factor, string Text)[] Known = [("G", "giga", 1e9, "× 1 000 000 000"), ("M", "mega", 1e6, "× 1 000 000"), ("k", "kilo", 1e3, "× 1000"), ("m", "milli", 1e-3, "÷ 1000"), ("µ or u", "micro", 1e-6, "÷ 1 000 000"), ("n", "nano", 1e-9, "÷ 1 000 000 000"), ("p", "pico", 1e-12, "÷ 1 000 000 000 000")];
    /// <summary>All letters that can stand behind a number for this range: every one with which a number from 0.001 to 99999 gives a value in it. Empty for units without them (dB, %).</summary>
    public static List<(string Letter, string Name, double Factor, string Text)> LettersFor(string unit, double min, double max)
    {
        if (!Prefixable(unit)) return []; double hi = Math.Max(Math.Abs(min), Math.Abs(max)), lo = min > 0 ? min : max < 0 ? -max : unit == "Hz" ? 1e-3 : 1e-9; return [.. Known.Where(k => k.Factor * .001 <= hi * 1.001 && k.Factor * 99999 >= lo && (min > 0 || k.Factor >= lo * .999))];
    }
    /// <summary>For the tooltip of a box with a number: what a bare number means, and every letter that can be used, one on each line. Empty for units without them (dB, %).</summary>
    public static string Letters(string unit, double min, double max)
    {
        var l = LettersFor(unit, min, max); if (!Prefixable(unit)) return ""; string bare = $"\nA number without a letter is always in {unit}."; if (l.Count == 0) return bare; return bare + " Letters that can stand behind it:" + string.Concat(l.Select(k => $"\n   {k.Letter} = {k.Name}, {k.Text}")) + (l.Any(k => k.Letter == "M") && l.Any(k => k.Letter == "m") ? "\nM and m are not the same." : "");
    }
    /// <summary>A value of a range, with a real minus sign.</summary>
    public static string Bound(double v, string unit, int digits = 7) => Neat(v, unit, digits).Replace('-', '−');
    /// <summary>The two ends of a range; the unit is only there once when both have the same one.</summary>
    public static string RangeText(double lo, double hi, string unit, int digits = 7)
    {
        if (hi >= 1e11 && lo <= -1e11) return "any value"; string a = Bound(lo, unit, digits), b = Bound(hi, unit, digits), ua = Tail(a), ub = Tail(b); return ua.Length > 0 && (ua == ub || lo == 0) ? $"{a[..^ua.Length].TrimEnd()} … {b}" : $"{a} … {b}"; static string Tail(string s) { int i = s.LastIndexOf(' '); return i < 0 ? "" : s[(i + 1)..]; }
    }
    /// <summary>The tooltip of a box with a number: first the range, then what it is, then how to type it.</summary>
    public static string FieldTip(string range, string about, string unit, double lo, double hi, string end) => "Range: " + range + (about.Length > 0 ? "\n" + about : "") + Letters(unit, lo, hi) + (Prefixable(unit) || unit.Length == 0 ? "" : $"\nThe number is in {unit}, without letters.") + "\n" + end;
    /// <summary>What to say when a text is not a value for this unit.</summary>
    public static string NotValue(string typed, string unit) => $"'{typed.Trim()}' is not a value: " + (Prefixable(unit) ? $"type a number in {unit}, with a letter behind it when needed (the tooltip has them all)." : unit.Length > 0 ? $"type a number in {unit}, without a letter." : "type a number.");
    /// <summary>For a number that was typed without a letter and does not fit: what the user probably means ("900M"). Empty when no letter helps.</summary>
    public static string Meant(string typed, string unit, double lo, double hi, double shown)
    {
        if (!Prefixable(unit) || !TryParseUnit(typed, unit, out double v) || v == 0 || !(char.IsDigit(typed.Trim()[^1]) || typed.Trim()[^1] == '.')) return ""; bool Fits(double f) => v * f >= lo * (1 - Math.Sign(lo) * 1e-9) && v * f <= hi * (1 + Math.Sign(hi) * 1e-9);
        double was = Prefixes.FirstOrDefault(x => Math.Abs(shown) >= x.Factor * .9999999, Prefixes[^1]).Factor; var l = Known.Where(k => Fits(k.Factor)).OrderBy(k => Math.Abs(Math.Log10(k.Factor / was))).ToList(); if (l.Count == 0) return ""; string n = typed.Trim(), a = l[0].Letter[..1]; return $" A number without a letter is in {unit}: type {n}{a} for {n} {a}{unit}.";
    }
    public static double PrefixFactor(string prefix) => prefix switch
    {
        "p" => 1e-12, "n" => 1e-9, "µ" or "μ" or "u" => 1e-6, "m" => 1e-3, "" => 1, "k" or "K" => 1e3, "M" => 1e6, "G" => 1e9, "f" => 1e-15, "T" => 1e12, _ => double.NaN,
    };

    /// <summary>
    /// Parses a typed value: "50 mA", "50m", "0.05 A", "5e-2 A". A number without a letter is always in the unit itself (Hz, s, V), whatever the box showed before: the same number must always mean the same.
    /// </summary>
    public static bool TryParseUnit(string? text, string unit, out double value)
    {
        value = double.NaN;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = text.Trim().Replace('−', '-').Replace(" ", "");
        if (s.Contains(',') && !s.Contains('.')) s = s.Replace(',', '.');
        int k = s.Length;
        while (k > 0 && !char.IsDigit(s[k - 1]) && s[k - 1] != '.') k--;
        string tail = s[k..];
        if (!double.TryParse(s[..k], NumberStyles.Float, Inv, out var v)) return false;
        double f;
        if (tail.Length == 0) f = 1;
        else
        {
            if (unit.Length > 0 && tail.EndsWith(unit, StringComparison.Ordinal)) tail = tail[..^unit.Length];
            else if (unit.Length > 0 && tail.EndsWith(unit, StringComparison.OrdinalIgnoreCase) && tail.Length > 1) tail = tail[..^unit.Length];
            // a dBm, a dBu or a % has no milli, kilo or mega: "-20m" must not become -0.02 dBm without a word. A plain count may have k and M; "-20 dB" in a box with dBm is clear
            f = Prefixable(unit) ? PrefixFactor(tail) : unit.Length == 0 && tail is "k" or "K" or "M" ? PrefixFactor(tail) : tail.Length == 0 || unit.StartsWith("dB", StringComparison.Ordinal) && tail.Equals("dB", StringComparison.OrdinalIgnoreCase) ? 1 : double.NaN;
        }
        if (double.IsNaN(f)) return false;
        // decimal arithmetic: 50 mA is exactly 0.05 and not 0.050000000000000003
        try { value = f is >= 1e-15 and <= 1e12 && Math.Abs(v) is < 1e12 and > 1e-12 or 0 ? (double)((decimal)v * (decimal)f) : v * f; } catch (OverflowException) { value = v * f; }
        return true;
    }

    private static string FormatSigned(double v, int dec)
    {
        return (v < 0 || (v == 0 && double.IsNegative(v)) ? "−" : "+") + Truncated(Math.Abs(v), dec);
    }

    /// <summary>|v| with <paramref name="dec"/> decimals, cut off (not rounded); exact in decimal arithmetic.</summary>
    public static string Truncated(double a, int dec)
    {
        try
        {
            decimal d = (decimal)a, f = 1m;
            for (int i = 0; i < dec; i++) f *= 10m;
            return (decimal.Truncate(d * f) / f).ToString("F" + dec, Inv);
        }
        catch (OverflowException) { return a.ToString("F" + dec, Inv); }
    }
}
