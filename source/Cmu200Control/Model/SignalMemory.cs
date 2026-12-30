// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Model;

/// <summary>One record of the page Signal in the memory. The samples are kept as they come from the unit, with 32 bits: half of the memory, and nothing gets lost.</summary>
public sealed class KeptRecord
{
    /// <summary>Points of the small spectrum in the strip under the plots.</summary>
    public const int Rows = 160;
    private readonly float[] _i, _q; private readonly WeakReference<IqRecord> _whole; private readonly double _rate, _width, _level; private readonly InputState _state;
    public DateTime Time { get; } public double Center { get; } public double Average { get; } public double Peak { get; } public string Kind { get; set; } /// <summary>The highest level (dBm) in each of the <see cref="Rows"/> parts of the spectrum, the highest frequency first.</summary>
    public float[] Column { get; } public int Samples => _i.Length; public double SampleRate => _rate; public long Bytes => 8L * _i.Length + 4 * Rows + 300;
    public KeptRecord(SignalResult s)
    {
        var r = s.Whole; (_i, _q, _rate, _width, _level, _state) = (Small(r.I), Small(r.Q), r.SampleRate, r.Bandwidth, s.Data.Level, s.Data.State); _whole = new(r); (Time, Center, Average, Peak, Column) = (r.Time, r.Center, s.Average, s.Peak, s.Column); Kind = s.Report.Present ? SignalAnalysis.Name(s.Report.Kind) : "only noise";
    }
    /// <summary>Was this record made from these samples?</summary>
    public bool Is(SignalResult s) => _whole.TryGetTarget(out var r) && ReferenceEquals(r, s.Whole);
    private static float[] Small(double[] v) { var y = new float[v.Length]; for (int k = 0; k < y.Length; k++) y[k] = (float)v[k]; return y; }
    private static double[] Large(float[] v) { var y = new double[v.Length]; for (int k = 0; k < y.Length; k++) y[k] = v[k]; return y; }
    /// <summary>The record for the calculations. It stays the same object as long as something uses it, so what was calculated from it is not lost.</summary>
    public IqRecord Record { get { if (_whole.TryGetTarget(out var r)) return r; r = new(Large(_i), Large(_q), _rate, _width, Center, Time); _whole.SetTarget(r); return r; } }
    public SignalData Data => new(Record, _level, _state); public bool Like(KeptRecord o) => _rate == o._rate && Center == o.Center;
}

/// <summary>The records of the last seconds, to look at them again after Stop.</summary>
public sealed class SignalMemory
{
    public List<KeptRecord> All { get; } = []; /// <summary>The record that the user looks at; null = the newest one.</summary>
    public KeptRecord? Chosen { get; set; } public int Index => Chosen == null ? All.Count - 1 : All.IndexOf(Chosen); public long Bytes { get; private set; }
    /// <summary>The memory never becomes larger than this, also when the time is not reached. The 32-bit program can use 2 GB for everything.</summary>
    public static long Most { get; set; } = Environment.Is64BitProcess ? 1L << 30 : 200L << 20; public bool Full { get; private set; }
    public void Add(KeptRecord k, double seconds) { if (seconds <= 0) { Clear(); return; } All.Add(k); Bytes += k.Bytes; Forget(seconds); }
    /// <summary>Removes the records that are older than this, counted from the newest one.</summary>
    public void Forget(double seconds)
    {
        if (seconds <= 0) { Clear(); return; } if (All.Count == 0) return; int n = 0; var from = All[^1].Time.AddSeconds(-seconds); while (n < All.Count - 1 && All[n].Time < from) Bytes -= All[n++].Bytes; Full = false; while (n < All.Count - 1 && Bytes > Most) { Bytes -= All[n++].Bytes; Full = true; } if (n > 0) All.RemoveRange(0, n); if (Chosen != null && !All.Contains(Chosen)) Chosen = null;
    }
    public void Clear() { All.Clear(); Bytes = 0; Chosen = null; Full = false; }
}
