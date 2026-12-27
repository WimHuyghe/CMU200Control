// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.App.Controls;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Model;

/// <summary>What is measured on a page.</summary>
public enum Job { Spectrum, Signal, Power, Response, Audio }

/// <summary>One spectrum in the memory of the page Time.</summary>
public sealed record Moment(DateTime Time, double[] X, float[] Y, double Rbw, bool Peak = false);

/// <summary>A record of the I/Q recorder with everything that is calculated from it; a part is only calculated when a plot shows it.</summary>
public sealed class SignalResult
{
    public SignalData Data { get; } public IqRecord Whole => Data.Record; public IqRecord Part { get; } public double From { get; } private readonly UiState _u; private readonly Dictionary<string, object> _done = [];
    public SignalResult(SignalData d, UiState u) { (Data, _u) = (d, u); double len = d.Record.Duration, a = Math.Clamp(u.From, 0, len), b = u.To <= 0 || u.To > len ? len : u.To; if (b - a < 32 / d.Record.SampleRate) (a, b) = (0, len); From = a; Part = IqAnalysis.Cut(d.Record, a, b); }
    private T Get<T>(string k, Func<T> make) where T : notnull { if (_done.TryGetValue(k, out var o)) return (T)o; var v = make(); _done[k] = v; return v; }
    public IqSpectrum Spectrum => Get("spectrum", () => IqAnalysis.Spectrum(Part, Math.Min(_u.FftSize, Part.Length), _u.FftWindow));
    public double[] Time => Get("time", () => IqAnalysis.Time(Whole)); public double[] Level => Get("level", () => IqAnalysis.Level(Whole)); public double Average => Get("average", () => new Box(IqAnalysis.Average(Part))).V; public double Peak => Get("peak", () => new Box(IqAnalysis.Level(Part).Max())).V; public double Offset => Get("offset", () => new Box(IqAnalysis.CarrierOffset(Part))).V;
    public Demodulated Demod(IqAnalysis.Kind k) => Get("demod" + k, () => IqAnalysis.Demodulate(Part, k, Math.Min(_u.AudioLimit, Part.SampleRate / 2.2)));
    public double[] PartTime => Get("ptime", () => { var t = IqAnalysis.Time(Part); for (int i = 0; i < t.Length; i++) t[i] += From; return t; });
    /// <summary>Frequency of every sample relative to the center; where the signal is much weaker than its average there is no frequency.</summary>
    public double[] Frequency => Get("frequency", () => { var p = IqAnalysis.Phase(Part); var y = new double[p.Length]; double fs = Part.SampleRate, min = Average - 25; var l = IqAnalysis.Level(Part); for (int i = 1; i < y.Length - 1; i++) y[i] = l[i] < min ? double.NaN : (p[i + 1] - p[i - 1]) / (4 * Math.PI) * fs; if (y.Length > 2) { y[0] = y[1]; y[^1] = y[^2]; } return y; });
    public double[] Phase => Get("phase", () => { var p = IqAnalysis.Phase(Part); double w = _u.CenterCarrier ? 2 * Math.PI * Offset / Part.SampleRate : 0; for (int i = 0; i < p.Length; i++) p[i] = (p[i] - w * i) * 180 / Math.PI; double m = p.Average(); for (int i = 0; i < p.Length; i++) p[i] -= m; return p; });
    public (double[] I, double[] Q) Turned => Get("turned", () => new Pair(Turn())).V;
    private (double[], double[]) Turn() { var r = Part; if (!_u.CenterCarrier) return (r.I, r.Q); double w = -2 * Math.PI * Offset / r.SampleRate; var a = new double[r.Length]; var b = new double[r.Length]; for (int i = 0; i < a.Length; i++) { double c = Math.Cos(w * i), s = Math.Sin(w * i); a[i] = r.I[i] * c - r.Q[i] * s; b[i] = r.I[i] * s + r.Q[i] * c; } return (a, b); }
    /// <summary>The level against time and frequency; null = the record is too short for this number of FFT points.</summary>
    public SignalPicture? Gram => Get("gram", () => new Picture(SignalPictures.Spectrogram(Part, Math.Min(_u.FftSize, Part.Length), _u.FftWindow))).V;
    /// <summary>How often the signal is at each place in the plane of I and Q.</summary>
    public SignalPicture? Plane => Get("plane", () => { var (i, q) = Turned; double m = 0; for (int k = 0; k < i.Length; k++) m = Math.Max(m, Math.Max(Math.Abs(i[k]), Math.Abs(q[k]))); if (!(m > 0)) return new Picture(null); double e = Math.Pow(10, Math.Floor(Math.Log10(m))); return new Picture(SignalPictures.Vector(i, q, Math.Ceiling(m * 1.1 / e * 5) / 5 * e)); }).V;
    /// <summary>What kind of signal this is, with its values.</summary>
    public SignalReport Report => Get("report", () => SignalAnalysis.Analyze(Part, _u.Known));
    public List<Pulse> Pulses => Get("pulses", () => IqAnalysis.Pulses(Time, Level));
    private sealed record Box(double V); private sealed record Pair((double[], double[]) V); private sealed record Picture(SignalPicture? V);
}

/// <summary>The last results, with their history.</summary>
public sealed class Live(UiState ui)
{
    public UiState Ui = ui; public SpectrumData? Spectrum { get; private set; } /// <summary>The last spectrum after the noise correction and smoothing (dBm).</summary>
    public double[] Y { get; private set; } = []; public double[] X => Spectrum?.X ?? []; /// <summary>The curve that markers, peaks and measurements use: the last spectrum, or the average or maximum when only that one is shown.</summary>
    public double[] Base => !Ui.ShowNow && Ui.ShowMean && Stats.Mean != null ? Stats.Mean : !Ui.ShowNow && Ui.ShowMax && Stats.Max != null ? Stats.Max : Y; public TraceStatistics Stats { get; } = new(); public Persistence Persistence { get; } = new(); public List<Moment> History { get; } = []; private DateTime _kept; private string _axis = "";
    public string FloorText { get; private set; } = ""; public bool FloorUsed { get; private set; }
    public List<PowerReading> Readings { get; } = []; public BurstData? Burst { get; private set; } public SignalResult? Signal { get; private set; } public List<IqRecord> Records { get; } = []; public CcdfResult? Ccdf { get; private set; }
    public List<AudioReading> AudioReadings { get; } = []; public AudioSweepData? AudioSweep; public MultitoneData? Multitone; public HarmonicData? AudioHarmonics; public void Add(AudioReading r) { AudioReadings.Add(r); if (AudioReadings.Count > 100000) AudioReadings.RemoveRange(0, 10000); }
    /// <summary>The level of the present spectrum at a frequency, in dBm.</summary>
    public double LevelAt(double f) => Y.Length == 0 || double.IsNaN(f) ? double.NaN : SpectrumAnalysis.Interpolate(X, Base, f);
    public ResponseData? Response; public ResponseSettings? ResponseWith; public MeasureSetup? ResponseSetup; public List<ResponseData> Family { get; } = []; /// <summary>The complete sweeps of the response, for the minimum, maximum, average and persistence.</summary>
    public ResponseSweeps Sweeps { get; } = new();

    public NoiseFloor? FloorFor(SpectrumData d, InputSettings i) => Ui.Floors.Find(f => ThisUnit.Made(f.Unit) && f.Connector == i.Connector && f.Attenuation == i.Attenuation && f.Detector == d.Detector && Math.Abs(f.Level - (d.Level - i.Loss)) < .1 && Math.Abs(f.Rbw - d.Rbw) < .5 && f.X.Length > 1 && f.X[0] <= d.X[0] + 1 && f.X[^1] >= d.X[^1] - 1);
    /// <summary>The spectrum for calculations with the power in a band; with the peak detector it is an estimate.</summary>
    public static double[] Energy(double[] x, double[] y, double rbw, bool peak) => peak ? SpectrumAnalysis.AsRms(x, y, rbw) : y;
    /// <summary>0 to 1: how much of the spectrum that is shown belongs to the last sweep; 1 = all of it.</summary>
    public double Ready { get; private set; } = 1; /// <summary>A spectrum that is not complete yet: the frequency where it will end, for the axis of the plot; NaN = complete.</summary>
    public double PlannedStop { get; private set; } = double.NaN; private SpectrumData? _whole; private double[] _wholeY = [];
    /// <summary>
    /// The part of a long spectrum that is measured already. When the spectrum before had the same settings, its other points stay until the new ones come; otherwise only the new points are there. Statistics, persistence and the
    /// memory of the page Time only get complete spectra.
    /// </summary>
    public void Add(SweepProgress p)
    {
        if (p.X is not { } x || p.Y is not { } all || p.Got < 5) return; var w = _whole; bool same = w != null && w.X.Length == x.Length && w.X[0] == x[0] && w.X[^1] == x[^1] && w.Rbw == p.Rbw && w.Detector == p.Detector && Math.Abs(w.Level - p.Level) < .1; var d = new SpectrumData(x[..p.Got], all[..p.Got], p.Rbw, p.Detector, p.Level, InputState.Ok, DateTime.Now); var y = Corrected(d);
        if (same) { double[] raw = (double[])w!.Y.Clone(), old = (double[])_wholeY.Clone(); d.Y.CopyTo(raw, 0); y.CopyTo(old, 0); (Spectrum, Y, PlannedStop) = (d with { X = w.X, Y = raw }, old, double.NaN); } else { (Spectrum, Y, PlannedStop) = (d, y, x[^1]); if (_axis.Length > 0) { _axis = ""; ResetStatistics(); } } Ready = (double)p.Got / x.Length; Track();
    }
    /// <summary>The markers that follow a peak go to the highest point near them. In a spectrum that is not complete only where the measured part goes far enough.</summary>
    public void Track() { var y = Base; if (y.Length < 5 || y.Length != X.Length) return; foreach (var m in Ui.Markers.Where(m => m.Follow)) if (double.IsNaN(PlannedStop) || m.F + Near * (PlannedStop - X[0]) < X[^1]) m.F = Top(X, y, m.F, Ui.Excursion, Spectrum?.Rbw ?? 0, double.IsNaN(PlannedStop) ? X[^1] - X[0] : PlannedStop - X[0]); }
    /// <summary>How far a marker looks for its peak, as a part of the span at each side.</summary>
    private const double Near = .03;
    private static double Top(double[] x, double[] y, double f, double excursion, double rbw, double span) { if (!(f >= x[0] && f <= x[^1])) return f; int a = SpectrumAnalysis.Index(x, f - Near * span), b = Math.Min(y.Length, SpectrumAnalysis.Index(x, f + Near * span) + 1), k = SpectrumAnalysis.MaxIndex(y, a, b); if (k < 0) return f; double center = SpectrumAnalysis.PeakAt(x, y, k, excursion, rbw).X; /* a signal of which the center is far away: the highest point near the marker */ return Math.Abs(center - f) <= Near * span ? center : SpectrumAnalysis.Vertex(x, y, k).X; }
    private double[] Corrected(SpectrumData d)
    {
        double[] y = d.Y; FloorText = ""; FloorUsed = false; if (Ui.SubtractNoise)
        {
            if (FloorFor(d, Ui.Input) is { } f) { FloorUsed = true; y = [.. y.Select((v, k) => { double n = f.X.Length == d.X.Length && f.X[0] == d.X[0] && f.X[^1] == d.X[^1] ? f.Y[k] : SpectrumAnalysis.Interpolate(f.X, f.Y, Math.Clamp(d.X[k], f.X[0], f.X[^1])); n += Ui.Input.Loss; double p = SpectrumAnalysis.Lin(v) - SpectrumAnalysis.Lin(n); return Math.Max(n - 12, p > 0 ? SpectrumAnalysis.Log(p) : -300); })]; }
            else FloorText = $"The noise is not subtracted: there is no noise calibration of {Ui.Input.Connector} for this span, RBW and level setting ({d.Level:0} dBm). Make one with the button Calibration.";
        }
        return Ui.Smooth > 1 ? SpectrumAnalysis.Smooth(y, Ui.Smooth) : y;
    }
    public void Add(SpectrumData d)
    {
        var y = Corrected(d); (Spectrum, _whole, Y, _wholeY, Ready, PlannedStop) = (d, d, y, y, 1, double.NaN); string axis = $"{d.X[0]} {d.X[^1]} {d.X.Length} {d.Rbw} {d.Detector}"; if (axis != _axis) { _axis = axis; Stats.Reset(); Persistence.Reset(); }
        Stats.Window = Ui.Averages; Stats.Add(d.X, y, when: d.Time); if (Ui.Persistence) Persistence.Follow(Stats); Track();
        if ((d.Time - _kept).TotalSeconds < HistoryStep) return; _kept = d.Time; var x = History.Count > 0 && History[^1].X.AsSpan().SequenceEqual(d.X) ? History[^1].X : d.X; History.Add(new(d.Time, x, [.. y.Select(v => (float)v)], d.Rbw, d.Detector == Detector.Peak)); foreach (var t in Ui.Follows) Value(t, History[^1]); Forget();
    }
    /// <summary>Most spectra that are kept when the memory has a length in time: with more of them only every so many spectra is kept.</summary>
    public const int MostKept = 20000;
    /// <summary>Most points of all kept spectra together. Only the 32-bit program needs a limit: it can use 2 GB for everything.</summary>
    public static long MostPoints { get; set; } = Environment.Is64BitProcess ? long.MaxValue : 75_000_000;
    /// <summary>Time between two spectra that are kept.</summary>
    public double HistoryStep => Ui.HistoryTime > 0 ? Math.Max(Ui.HistoryEvery, Ui.HistoryTime > MostKept * .05 ? Ui.HistoryTime / MostKept : 0) : Ui.HistoryEvery;
    /// <summary>Usual time between two spectra: measured, or calculated from the settings before the first ones.</summary>
    public double SpectrumTime => Stats.Every is var e && e > 0 ? e : Ui.Sweep.Seconds;
    /// <summary>About this many spectra belong to a time.</summary>
    public double SpectraIn(double seconds) => seconds / Math.Max(1e-3, Math.Max(HistoryStep, SpectrumTime));
    /// <summary>Removes what is too old, one by one, so that the plots against time move evenly.</summary>
    public void Forget()
    {
        int n = 0; if (Ui.HistoryTime > 0) { if (History.Count > 0) { var from = History[^1].Time.AddSeconds(-Ui.HistoryTime); while (n < History.Count - 1 && History[n].Time < from) n++; } } else n = History.Count - Ui.HistoryMax; n = Math.Max(n, 0); if (MostPoints < long.MaxValue) { long points = 0; for (int i = n; i < History.Count; i++) points += History[i].Y.Length; while (points > MostPoints && n < History.Count - 1) points -= History[n++].Y.Length; } if (n <= 0) return; bool all = Ui.Follows.All(t => t.Values.Count == History.Count); History.RemoveRange(0, n); foreach (var t in Ui.Follows) if (t.Values.Count >= n && (all || t.Values.Count == History.Count + n)) t.Values.RemoveRange(0, n);
    }
    private void Value(Follow t, Moment m) { if (t.DoneFor != Ui.KeyOf(t) || t.Values.Count != History.Count - 1) { Refill(t); return; } t.Values.Add(Ui.MarkerOf(t) is { } k ? Of(t.Kind, k.Down, k.F, Ui.Reference?.F ?? double.NaN, m) : Of(t, m, Ui.Excursion)); }
    /// <summary>The values of a followed quantity from the whole memory, after its settings changed. A marker that follows a peak is traced back from the newest spectrum to the oldest one.</summary>
    public void Refill(Follow t)
    {
        t.Values.Clear(); t.DoneFor = Ui.KeyOf(t); if (Ui.MarkerOf(t) is not { } k) { foreach (var m in History) t.Values.Add(Of(t, m, Ui.Excursion)); return; }
        var v = new double[History.Count]; var r = Ui.Reference; double f = k.F, f0 = r?.F ?? double.NaN; bool both = t.Kind is FollowKind.Difference or FollowKind.Offset && r is { Follow: true }; for (int i = v.Length - 1; i >= 0; i--) { var m = History[i]; if (k.Follow || both) { double[] y = Numbers(m); if (k.Follow) f = Top(m.X, y, f, Ui.Excursion, m.Rbw, m.X[^1] - m.X[0]); if (both) f0 = Top(m.X, y, f0, Ui.Excursion, m.Rbw, m.X[^1] - m.X[0]); } v[i] = Of(t.Kind, k.Down, f, f0, m); } t.Values.AddRange(v);
    }
    private static double[] Numbers(Moment m) { var y = new double[m.Y.Length]; for (int i = 0; i < y.Length; i++) y[i] = m.Y[i]; return y; }
    /// <summary>What a marker at <paramref name="f"/> shows in a spectrum of the memory; <paramref name="f0"/> = the reference marker.</summary>
    private static double Of(FollowKind kind, double down, double f, double f0, Moment m)
    {
        double At(double q) { var x = m.X; if (!(q >= x[0] && q <= x[^1])) return double.NaN; int i = SpectrumAnalysis.Index(x, q); if (i == 0 || x[i] == q) return m.Y[i]; double t = (q - x[i - 1]) / (x[i] - x[i - 1]); return m.Y[i - 1] + t * (m.Y[i] - m.Y[i - 1]); }
        if (double.IsNaN(At(f))) return double.NaN; return kind switch { FollowKind.PeakFrequency => f, FollowKind.Difference => At(f) - At(f0), FollowKind.Offset => f - f0, FollowKind.NoiseDensity => SpectrumAnalysis.NoiseDensity(m.X, Numbers(m), f, m.Rbw, m.Peak), FollowKind.Width => SpectrumAnalysis.Width(m.X, Numbers(m), down, f) is { } w ? w.High - w.Low : double.NaN, _ => At(f) };
    }
    public static double Of(Follow t, Moment m, double excursion = 10)
    {
        int a = 0, b = m.X.Length; if (!double.IsNaN(t.F)) { double w = Math.Max(t.Width, m.X[^1] / m.X.Length * 0 + (m.X[^1] - m.X[0]) / (m.X.Length - 1)); a = SpectrumAnalysis.Index(m.X, t.F - w / 2); b = Math.Min(m.X.Length, SpectrumAnalysis.Index(m.X, t.F + w / 2) + 1); if (a >= m.X.Length || b <= a || t.F < m.X[0] || t.F > m.X[^1]) return double.NaN; }
        var y = new double[b - a]; for (int i = a; i < b; i++) y[i - a] = m.Y[i]; var x = m.X[a..b]; int k = SpectrumAnalysis.MaxIndex(y); if (k < 0) return double.NaN; if (t.Kind == FollowKind.BandPower) return SpectrumAnalysis.BandPower(m.X, Energy(m.X, [.. m.Y.Select(v => (double)v)], m.Rbw, m.Peak), double.IsNaN(t.F) ? m.X[0] : t.F - t.Width / 2, double.IsNaN(t.F) ? m.X[^1] : t.F + t.Width / 2, m.Rbw); return t.Kind == FollowKind.PeakFrequency ? SpectrumAnalysis.PeakAt(x, y, k, excursion, m.Rbw).X : SpectrumAnalysis.Vertex(x, y, k).Y;
    }
    public void ClearHistory() { History.Clear(); foreach (var t in Ui.Follows) t.Values.Clear(); }
    public void ResetStatistics() { Stats.Reset(); Persistence.Reset(); }
    /// <summary>Applies another smoothing or noise correction to the present spectrum.</summary>
    public void Again() { if (_whole is { } d) { var keep = Ui.HistoryEvery; Ui.HistoryEvery = double.MaxValue; ResetStatistics(); Add(d); Ui.HistoryEvery = keep; } }

    public void Add(PowerReading r) { Readings.Add(r); if (Readings.Count > 100000) Readings.RemoveRange(0, 10000); }
    public void Add(BurstData b) => Burst = b;
    /// <summary>Records without a signal that were left out since the last one that had a signal.</summary>
    public int Skipped { get; private set; }
    /// <returns>Is there something new to show?</returns>
    public bool Add(SignalData d, bool all = true)
    {
        var n = new SignalResult(d, Ui); if (!all && !n.Report.Present) { Skipped++; if (Signal is not { } was || was.Data.Record.Center == d.Record.Center && was.Data.Record.SampleRate == d.Record.SampleRate) return false; Signal = null; ClearSignal(); return true; }
        Skipped = 0; Signal = n; if (Records.Count > 0 && (Records[^1].SampleRate != d.Record.SampleRate || Records[^1].Center != d.Record.Center)) Records.Clear(); Records.Add(d.Record); if (Records.Count > 40) Records.RemoveAt(0); Ccdf = null; return true;
    }
    public CcdfResult? GetCcdf() => Records.Count == 0 ? null : Ccdf ??= IqAnalysis.Ccdf(Records);
    public void AgainSignal() { if (Signal != null) Signal = new(Signal.Data, Ui); }
    public void ClearSignal() { Records.Clear(); Ccdf = null; }
    public void Clear() { Spectrum = _whole = null; Y = _wholeY = []; Ready = 1; PlannedStop = double.NaN; Stats.Reset(); Persistence.Reset(); ClearHistory(); Readings.Clear(); Burst = null; Signal = null; Records.Clear(); Ccdf = null; Response = null; Family.Clear(); Sweeps.Reset(); AudioReadings.Clear(); AudioSweep = null; Multitone = null; AudioHarmonics = null; }

    /// <summary>The curve that a name in a calculation means: the live spectrum or response, or a stored one.</summary>
    public (double[] X, double[] Y)? Curve(string name, IEnumerable<Trace> stored, TraceKind kind)
    {
        if (name == "live") return kind == TraceKind.Spectrum ? Y.Length > 0 ? (X, Y) : null : Response is { } r ? (r.X, r.Dbm) : null; if (name == "average") return Stats.Mean != null && kind == TraceKind.Spectrum ? (X, Stats.Mean) : null;
        var t = stored.FirstOrDefault(q => q.Name == name && q.Kind == kind); return t == null ? null : (t.X, t.Y);
    }
    public (double[] X, double[] Y)? Calculate(MathCurve m, IEnumerable<Trace> stored, TraceKind kind)
    {
        if (Curve(m.A, stored, kind) is not { } a) return null; if (m.B.Length == 0) return (a.X, [.. a.Y.Select(v => v + m.Offset)]); if (Curve(m.B, stored, kind) is not { } b) return null; var y = ReferenceEquals(a.X, b.X) || a.X.AsSpan().SequenceEqual(b.X) ? b.Y : SpectrumAnalysis.Resample(b.X, b.Y, a.X); var op = SpectrumAnalysis.Maths[Math.Clamp(m.Op, 0, SpectrumAnalysis.Maths.Length - 1)].Do; return (a.X, [.. a.Y.Select((v, i) => op(v, y[i]) + m.Offset)]);
    }
}
