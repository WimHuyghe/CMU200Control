// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using Cmu200.Core.Measure;

namespace Cmu200.App.Model;

/// <summary>
/// The complete sweeps of the page Response since its settings changed: the lowest, highest and average level at every point, so that a drift is visible (an amplifier that warms up). Every level of the generator has its own statistics.
/// They are made of the levels as they were received: the page calculates the gain, the return loss and so on from the results, so another display or another calibration does not start them again.
/// </summary>
public sealed class ResponseSweeps
{
    private readonly SortedDictionary<double, TraceStatistics> _of = []; private string _key = ""; private int _window;
    /// <summary>The statistics for each level of the generator in dBm.</summary>
    public IReadOnlyDictionary<double, TraceStatistics> Levels => _of; /// <summary>The last complete sweep.</summary>
    public ResponseData? Newest { get; private set; } /// <summary>All sweeps since the reset, of all levels together.</summary>
    public int Total { get; private set; } /// <summary>Another number after every reset.</summary>
    public int Run { get; private set; }
    /// <summary>The results are of this many last sweeps at each level; 0 = all since the reset.</summary>
    public int Window { get => _window; set { _window = value; foreach (var s in _of.Values) s.Window = value; } }
    public void Reset() { _of.Clear(); (Newest, Total) = (null, 0); Run++; }
    /// <summary>What the sweeps were measured with; when it changes the statistics start again.</summary>
    public void With(string key) { if (key == _key) return; _key = key; Reset(); }
    public void Add(ResponseData d) { if (!_of.TryGetValue(d.Level, out var s)) _of[d.Level] = s = new() { Window = _window }; s.Add(d.X, d.Dbm, when: d.Time); Newest = d; Total++; }
    /// <summary>The statistics that belong to this curve; null = there are none.</summary>
    public TraceStatistics? Of(ResponseData d) => _of.TryGetValue(d.Level, out var s) && s.Count > 0 && s.X.AsSpan().SequenceEqual(d.X) ? s : null;
    /// <summary>The level with the most sweeps, for the number and the time that are shown.</summary>
    public TraceStatistics? Longest => _of.Count == 0 ? null : _of.Values.MaxBy(s => s.Count);

    /// <summary>Everything that changes the received level: other settings here give another curve, and that is no drift.</summary>
    public static string KeyOf(MeasureSetup s)
    {
        var r = s.Response; bool sweep = r.Job == ResponseJob.LevelSweep; double[] at = sweep ? [r.Frequency] : [r.Start, (r.Start + r.Stop) / 2, r.Stop];
        return $"{r.Job} {(sweep ? $"{r.Frequency}" : $"{r.Start} {r.Stop} {r.Points} {r.Log}")} {(sweep || r.Family ? $"{r.LevelFrom} {r.LevelTo} {r.LevelStep}" : $"{r.Level}")} {r.Bandwidth} {r.Factor} {r.Offset} {s.Input.Connector} {s.Input.Loss} {s.Generator.Output} {s.Generator.Loss} {string.Join(" ", at.Select(f => $"{s.Loss(true, s.Input.Connector, r.Receive(f)):0.###} {s.Loss(false, s.Generator.Output, f):0.###}"))}";
    }
}
