// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.RegularExpressions;

namespace Cmu200.App.Views;

/// <summary>Sorts the rows of a table by the texts in one column, by what they mean: 900 MHz comes before 1.2 GHz, 5 µs before 1 ms, "9" before "10".</summary>
public static partial class TableSort
{
    /// <summary>The rows in the wanted order. Rows without a value are always at the end. The groups stay together: a row with a lower number is above all rows with a higher one.</summary>
    public static int[] Order(IReadOnlyList<string[]> rows, int column, bool down, Func<int, int>? group = null)
    {
        var all = Enumerable.Range(0, rows.Count); if (column < 0) return [.. all.OrderBy(r => group?.Invoke(r) ?? 0)]; var keys = rows.Select(r => Of(column < r.Length ? r[column] : "")).ToArray();
        return [.. all.OrderBy(r => group?.Invoke(r) ?? 0).ThenBy(r => keys[r].Kind == 2 ? 1 : 0).ThenBy(r => r, Comparer<int>.Create((a, b) => down ? Compare(keys[b], keys[a]) : Compare(keys[a], keys[b])))];
    }
    private readonly record struct Key(int Kind, double Number, string Text);
    private static int Compare(Key a, Key b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Kind == 0 ? a.Number.CompareTo(b.Number) : a.Kind == 1 ? Natural(a.Text, b.Text) : 0;

    /// <summary>0 = a number with its unit, 1 = a text, 2 = nothing.</summary>
    private static Key Of(string cell) { string s = cell.Split('\n')[0].Replace('−', '-').Trim(); return s is "" or "–" or "-" ? new(2, 0, "") : Value(s) is { } v ? new(0, v, s) : new(1, 0, s); }
    [GeneratedRegex(@"^(?:±|≈|about |<|>|≤|≥)?\s*([+-]?\s?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)(?:\s*([A-Za-zµμΩ%°]+))?(?![\w.:-]*\d)(.*)$")] private static partial Regex Pattern();
    /// <summary>The number at the start of a text, in the unit without prefix; null when the text is not a value: a date, "2. harmonic".</summary>
    public static double? Value(string s)
    {
        s = s.Replace('−', '-'); var m = Pattern().Match(s); if (!m.Success || !double.TryParse(m.Groups[1].Value.Replace(" ", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) return null; string unit = m.Groups[2].Value, rest = m.Groups[3].Value; if (unit.Length == 0 && rest.Trim().Length > 0 && rest.TrimStart()[0] != ',') return null;
        if (unit is "min" or "h") return v * (unit == "h" ? 3600 : 60) + (Value(rest.Trim()) ?? 0); return v * Factor(unit);
    }
    private static readonly HashSet<string> Units = ["Hz", "V", "W", "s", "A", "F", "H", "Ω", "B", "S"];
    private static double Factor(string unit) => unit.Length < 2 || !Units.Contains(unit[1..]) ? 1 : unit[0] switch { 'p' => 1e-12, 'n' => 1e-9, 'µ' or 'μ' or 'u' => 1e-6, 'm' => 1e-3, 'k' => 1e3, 'M' => 1e6, 'G' => 1e9, 'T' => 1e12, _ => 1 };

    /// <summary>Texts as a person sorts them: the numbers in them count as numbers.</summary>
    public static int Natural(string a, string b)
    {
        int i = 0, k = 0; while (i < a.Length && k < b.Length)
        {
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[k])) { string p = Digits(a, ref i), q = Digits(b, ref k); int c = p.Length != q.Length ? p.Length.CompareTo(q.Length) : string.CompareOrdinal(p, q); if (c != 0) return c; }
            else { int c = string.Compare(a, i, b, k, 1, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase); if (c != 0) return c; i++; k++; }
        }
        return (a.Length - i).CompareTo(b.Length - k);
    }
    private static string Digits(string s, ref int i) { int a = i; while (i < s.Length && char.IsAsciiDigit(s[i])) i++; string d = s[a..i].TrimStart('0'); return d; }
}
