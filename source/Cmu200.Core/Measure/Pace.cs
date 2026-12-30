// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Measure;

/// <summary>
/// How many results per second come and how many of them are drawn, and the time of each step of the work.
/// The rate is the number of intervals divided by their time, so it is right for fast and for slow measurements: counting the results of one second would give 4 or 5 for 4.4, and 0 or 1 for a sweep of 3 s.
/// All times are in ms, of the same clock.
/// </summary>
public sealed class Pace(double window = 3000)
{
    private sealed class Row { public readonly List<double> At = [], Ms = []; public void Add(double at, double ms, double window) { At.Add(at); Ms.Add(ms); int n = 0; while (n < At.Count - 2 && At[n] < at - window) n++; At.RemoveRange(0, n); Ms.RemoveRange(0, n); } }
    private readonly Dictionary<string, Row> _rows = []; private readonly Row _came = new(), _shown = new();
    public void Reset() { _rows.Clear(); foreach (var r in new[] { _came, _shown }) { r.At.Clear(); r.Ms.Clear(); } }
    /// <summary>A result came from the unit at this moment.</summary>
    public void Came(double at) => _came.Add(at, 0, window);
    /// <summary>A new result was drawn.</summary>
    public void Shown(double at) => _shown.Add(at, 0, window);
    /// <summary>The time that one step of the work took.</summary>
    public void Took(string step, double ms, double at) { if (!_rows.TryGetValue(step, out var r)) _rows[step] = r = new(); r.Add(at, ms, window); }
    /// <summary>Results per second; NaN = fewer than two results until now. When the next result is late, the value goes down.</summary>
    public double Rate(double now) => Rate(_came, now);
    /// <summary>Drawn results per second.</summary>
    public double Drawn(double now) => Rate(_shown, now);
    private static double Rate(Row r, double now) { int n = r.At.Count - 1; if (n < 1) return double.NaN; double t = r.At[^1] - r.At[0]; return 1000 * Math.Min(n / Math.Max(t, .001), (n + 1) / Math.Max(now - r.At[0], .001)); }
    /// <summary>The average time of a step over the last seconds; NaN = not known.</summary>
    public double Time(string step) => _rows.TryGetValue(step, out var r) && r.Ms.Count > 0 ? r.Ms.Average() : double.NaN;
}
