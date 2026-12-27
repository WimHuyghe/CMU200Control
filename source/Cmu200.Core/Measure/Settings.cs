// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>The spectrum analyzer. The number of points follows from the span and the resolution bandwidth.</summary>
public sealed class SweepSettings
{
    public double Start { get; set; } = 10e6; public double Stop { get; set; } = 2.7e9; public bool AutoRbw { get; set; } = true; public double Rbw { get; set; } = 1e6; public Detector Detector { get; set; } = Detector.Rms; /// <summary>The detector is chosen by the distance of the points: in a wide span the RMS detector shows lines up to 9 dB too low (measured), Peak is right.</summary>
    public bool AutoDetector { get; set; } = true; /// <summary>What starts every spectrum.</summary>
    public TriggerSettings Trigger { get; set; } = new(); public SweepSettings Copy() { var s = (SweepSettings)MemberwiseClone(); s.Trigger = Trigger.Copy(); return s; }
    /// <summary>A wizard can ask for its own number of sweeps beside each other; 0 = as many as the resolution bandwidth needs.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int FixedParts { get; set; }
    public double Center => (Start + Stop) / 2; public double Span => Stop - Start;
    /// <summary>The narrowest resolution bandwidth for this span: a spectrum has never more than 50 sweeps of 560 points.</summary>
    public double SmallestRbw => FixedParts > 0 ? Cmu.MinRbw(Span / FixedParts) : Cmu.SmallestRbw(Span);
    public double UsedRbw => AutoRbw ? Cmu.AutoRbw(Span / Math.Max(1, FixedParts)) : Math.Max(Rbw, SmallestRbw);
    /// <summary>Number of sweeps of the unit that are put beside each other: span / resolution bandwidth gives the points, each sweep has 560 of them.</summary>
    public int Parts => FixedParts > 0 ? FixedParts : Cmu.PartsFor(Span, UsedRbw);
    public int Points => Parts * Cmu.SpectrumPoints; public double Step => Span / Parts / (Cmu.SpectrumPoints - 1); public Detector UsedDetector => !AutoDetector ? Detector : Step > .7 * UsedRbw ? Detector.Peak : Detector.Rms;
    /// <summary>How long one spectrum takes, in seconds.</summary>
    public double Seconds => Cmu.SpectrumTime(Span, UsedRbw, Parts);
    /// <summary>Moves the span inside the range of the unit. A resolution bandwidth that is too narrow for the new span becomes wider.</summary>
    public void Set(double start, double stop) { if (stop < start) (start, stop) = (stop, start); double s = Math.Clamp(stop - start, 100, 2.69e9), c = (start + stop) / 2; start = c - s / 2; if (start < 10e6) start = 10e6; if (start + s > 2.7e9) start = 2.7e9 - s; (Start, Stop) = (Math.Round(start), Math.Round(start + s)); if (FixedParts == 0) Rbw = Math.Max(Rbw, SmallestRbw); }
}
/// <summary>How far a spectrum is. <paramref name="Left"/> = seconds until it is complete; <paramref name="Got"/> = points that are measured, X and Y are only there after a new part.</summary>
public sealed record SweepProgress(double Done, double Left, int Part, int Parts, string Stage, int Got = 0, double[]? X = null, double[]? Y = null, double Rbw = 0, Detector Detector = Detector.Rms, double Level = 0);
public sealed record SpectrumData(double[] X, double[] Y, double Rbw, Detector Detector, double Level, InputState State, DateTime Time)
{
    /// <summary>Points that were weaker than the unit can tell at this level setting; they are drawn at half of its smallest step.</summary>
    public int Below { get; init; }
}

public enum PowerMode { Selective, Wideband, Tracking }
/// <summary>The power meter.</summary>
public sealed class PowerSettings
{
    public PowerMode Mode { get; set; } public double Frequency { get; set; } = 1e9; public double Bandwidth { get; set; } = 1e6; public double ReadTime { get; set; } = .05; public int Averages { get; set; } = 1; /// <summary>0 = numbers in time, 1 = power against time inside a burst.</summary>
    public double PulseSpan { get; set; } = 1e-3; public double PulseDelay { get; set; } = -1e-4; public double PulseBandwidth { get; set; } = 1e6; public TriggerSettings Trigger { get; set; } = new(); public PowerSettings Copy() { var p = (PowerSettings)MemberwiseClone(); p.Trigger = Trigger.Copy(); return p; }
}
public sealed record PowerReading(DateTime Time, double Dbm, double Min, double Max, double Frequency, double Level, InputState State);
public sealed record BurstData(double[] T, double[] Dbm, double Level, InputState State, DateTime Time);

/// <summary>The I/Q recorder.</summary>
public sealed class SignalSettings
{
    public double Center { get; set; } = 1e9; public string Filter { get; set; } = "NYQ F2M"; public int Samples { get; set; } = 4096; public int Delay { get; set; } public bool SwapIq { get; set; } public TriggerSettings Trigger { get; set; } = new();
    public IqFilter IqFilter => Cmu.Filters.FirstOrDefault(f => $"{f.Kind} {f.Code}" == Filter) ?? Cmu.Filters[6];
    public SignalSettings Copy() { var p = (SignalSettings)MemberwiseClone(); p.Trigger = Trigger.Copy(); return p; }
}
public sealed record SignalData(IqRecord Record, double Level, InputState State);

public enum ResponseJob { Transmission, Reflection, LevelSweep }
/// <summary>The frequency response analyzer: the generator steps and the selective power meter follows.</summary>
public sealed class ResponseSettings
{
    /// <summary>The first frequency of a response: the generator can go lower, but the input of the unit starts here.</summary>
    public const double Lowest = 10e6;
    public ResponseJob Job { get; set; } public double Start { get; set; } = 100e6; public double Stop { get; set; } = 2.2e9; public int Points { get; set; } = 201; public bool Log { get; set; } public double Level { get; set; } = -10; public double Bandwidth { get; set; } = 1e5; public double DwellMs { get; set; } public int Averages { get; set; } = 1; public bool AutoRange { get; set; } = true;
    /// <summary>The receiver measures at Factor × generator frequency + Offset (a negative result is mirrored).</summary>
    public double Factor { get; set; } = 1; public double Offset { get; set; }
    // several levels: a family of curves; or the level sweep at one frequency
    public bool Family { get; set; } public double LevelFrom { get; set; } = -40; public double LevelTo { get; set; } = 10; public double LevelStep { get; set; } = 1; public double Frequency { get; set; } = 1e9;
    public double Receive(double f) => Math.Abs(Factor * f + Offset); /// <summary>What starts every sweep; only the external trigger makes sense here.</summary>
    public TriggerSettings Trigger { get; set; } = new(); public ResponseSettings Copy() { var s = (ResponseSettings)MemberwiseClone(); s.Trigger = Trigger.Copy(); return s; }
    public double[] Grid() { int n = Math.Clamp(Points, 2, 10001); var x = new double[n]; for (int i = 0; i < n; i++) { double t = (double)i / (n - 1); x[i] = Math.Round(Log ? Start * Math.Pow(Stop / Start, t) : Start + t * (Stop - Start)); } return x; }
    public double[] Levels() { double s = Math.Max(.1, Math.Abs(LevelStep)); int n = Math.Clamp((int)Math.Floor(Math.Abs(LevelTo - LevelFrom) / s + 1e-6) + 1, 1, 500); double d = LevelTo >= LevelFrom ? s : -s; return [.. Enumerable.Range(0, n).Select(i => Math.Round(LevelFrom + i * d, 2))]; }
}
/// <summary>One curve of a response measurement: received level in dBm at each point, NaN = not measured yet.</summary>
public sealed class ResponseData { public required double[] X; public required double[] Dbm; public double Level; public bool OverLevel; public DateTime Time = DateTime.Now; public bool Complete; public int Done; public double Weakest = double.NaN; }

/// <summary>All settings that the measuring thread needs; the window gives it a new copy after every change.</summary>
public sealed class MeasureSetup
{
    public InputSettings Input = new(); public SweepSettings Sweep = new(); public PowerSettings Power = new(); public SignalSettings Signal = new(); public ResponseSettings Response = new(); public GeneratorSettings Generator = new(); public AudioSettings Audio = new(); public Correction[] Corrections = []; /// <summary>Error of the reference oscillator in parts per million: all frequencies are corrected for it.</summary>
    public double Ppm; public double IOffset, QOffset;
    /// <summary>Loss between the connector and the measuring point according to the tables.</summary>
    public double Loss(bool input, string connector, double f) { double s = 0; foreach (var c in Corrections) if (c.For(input, connector)) s += c.At(f); return s; }
    public bool HasTable(bool input, string connector) => Corrections.Any(c => c.For(input, connector));
}
