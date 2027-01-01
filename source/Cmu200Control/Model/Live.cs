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
    public SignalData Data { get; } public IqRecord Whole => Data.Record; public IqRecord Part { get; } public double From { get; } private readonly UiState _u; private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<object>> _done = new(); /// <summary>Everything that the user can set for the calculations, as it was when this result was made.</summary>
    public string With { get; } public static string Settings(UiState u) => $"{u.From} {u.To} {u.FftSize} {u.FftWindow} {u.AudioLimit} {u.CenterCarrier} {System.Text.Json.JsonSerializer.Serialize(u.Known)} {System.Text.Json.JsonSerializer.Serialize(u.Digital)}";
    public SignalResult(SignalData d, UiState u) { (Data, _u, With) = (d, u, Settings(u)); double len = d.Record.Duration, a = Math.Clamp(u.From, 0, len), b = u.To <= 0 || u.To > len ? len : u.To; if (b - a < 32 / d.Record.SampleRate) (a, b) = (0, len); From = a; Part = IqAnalysis.Cut(d.Record, a, b); }
    private T Get<T>(string k, Func<T> make) where T : notnull => (T)_done.GetOrAdd(k, _ => new(() => { long t = System.Diagnostics.Stopwatch.GetTimestamp(); var v = make(); _took[k] = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; return v; })).Value; private readonly System.Collections.Concurrent.ConcurrentDictionary<string, double> _took = new();
    /// <summary>The time of all calculations of <see cref="Prepare"/> together (ms); they run at the same time.</summary>
    public double Spent { get; private set; }
    /// <summary>The time of the calculations for one view (ms): of the longest one, because they run at the same time.</summary>
    public double TimeOf(SignalView v) => Needs(v).Select(n => _took.GetValueOrDefault(n.Key)).DefaultIfEmpty().Max();
    /// <summary>Calculates what these views and the large values show, everything at the same time. It may run beside the window, so that only the drawing is left for it.</summary>
    /// <param name="digital">Also search for a digital modulation.</param><param name="least">Without a signal in the record nothing more than the report is needed.</param>
    public void Prepare(IEnumerable<SignalView> views, bool digital, bool least = false)
    {
        long from = System.Diagnostics.Stopwatch.GetTimestamp(); try { Calculate(views, digital, least); } finally { if (Spent == 0) Spent = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds; }
    }
    private void Calculate(IEnumerable<SignalView> views, bool digital, bool least)
    {
        var l = new List<Action>(); void Do(string k, Action a) { if (!(_done.TryGetValue(k, out var o) && o.IsValueCreated)) l.Add(() => { try { a(); } catch (Exception) { /* the same error comes when the value is used */ } }); } Do("report", () => _ = Report); if (least) { foreach (var a in l) a(); if (!Report.Present) return; l.Clear(); } Do("average", () => _ = Average); Do("peak", () => _ = Peak); Do("sorted", () => _ = Sorted); if (_u.SignalMemory > 0) Do("column", () => _ = Column);
        foreach (var v in views) if (digital || !DigitalView(v)) foreach (var (k, a) in Needs(v)) Do(k, a);
        if (l.Count == 1) l[0](); else if (l.Count > 1) Parallel.Invoke([.. l]);
    }
    /// <summary>The calculations that a view needs.</summary>
    private (string Key, Action Make)[] Needs(SignalView v) => v switch
    {
        SignalView.Spectrum => [("spectrum", () => _ = Spectrum)], SignalView.Spectrogram => [("gram", () => _ = Gram), ("spectrum", () => _ = Spectrum)], SignalView.Constellation => [("plane", () => _ = Plane), ("offset", () => _ = Offset)], SignalView.Level => [("level", () => _ = Level)], SignalView.Frequency => [("frequency", () => _ = Frequency), ("offset", () => _ = Offset)], SignalView.Phase => [("phase", () => _ = Phase)],
        SignalView.Ccdf => [("sorted", () => _ = Sorted)], SignalView.Pulses => [("pulses", () => _ = Pulses)], SignalView.Am => [("demodAm", () => Demod(IqAnalysis.Kind.Am))], SignalView.Fm => [("demodFm", () => Demod(IqAnalysis.Kind.Fm))], SignalView.Pm => [("demodPm", () => Demod(IqAnalysis.Kind.Pm))], SignalView.Audio => [("demod" + _u.AudioKind, () => Demod(_u.AudioKind))], SignalView.Report => [("report", () => _ = Report)], _ => DigitalView(v) ? [("digital", () => _ = Digital)] : []
    };
    /// <summary>The spectrum in a few points, for the strip with all records.</summary>
    public float[] Column => Get("column", () => { var y = Spectrum.Dbm; var c = new float[KeptRecord.Rows]; for (int r = 0; r < c.Length; r++) { int a = (int)((long)(c.Length - 1 - r) * y.Length / c.Length), b = Math.Max(a + 1, (int)((long)(c.Length - r) * y.Length / c.Length)); double m = -300; for (int k = a; k < b && k < y.Length; k++) if (y[k] > m) m = y[k]; c[r] = (float)m; } return c; });
    private string Sorted => Get("sorted", () => { IqAnalysis.Sort(Whole); return ""; });
    private static bool DigitalView(SignalView v) => v is SignalView.Symbols or SignalView.Eye or SignalView.EyeQ or SignalView.Bits or SignalView.Digital;
    /// <summary>The digital modulation, or the reason why there is none.</summary>
    public (DigitalResult? Result, string Problem) Digital => Get("digital", () => { try { var (r, p) = Core.Dsp.Digital.Analyze(Part, _u.Digital.Copy()); if (r != null) _ = r.PathI; return new Found(r, p); } catch (Exception e) { Infrastructure.Log.Error($"Digital modulation: {e.Message}"); return new Found(null, "This record could not be analyzed."); } }).V; public bool DigitalDone => _done.TryGetValue("digital", out var o) && o.IsValueCreated;
    public IqSpectrum Spectrum => Get("spectrum", () => IqAnalysis.Spectrum(Part, Points(2), _u.FftWindow));
    public double[] Time => Get("time", () => IqAnalysis.Time(Whole)); public double[] Level => Get("level", () => IqAnalysis.Level(Whole)); public double Average => Get("average", () => new Box(IqAnalysis.Average(Part))).V; public double Peak => Get("peak", () => new Box(IqAnalysis.Level(Part).Max())).V; public double Offset => Get("offset", () => new Box(IqAnalysis.CarrierOffset(Part))).V;
    public Demodulated Demod(IqAnalysis.Kind k) => Get("demod" + k, () => IqAnalysis.Demodulate(Part, k, Math.Min(_u.AudioLimit, Part.SampleRate / 2.2)));
    public double[] PartTime => Get("ptime", () => { var t = IqAnalysis.Time(Part); for (int i = 0; i < t.Length; i++) t[i] += From; return t; });
    /// <summary>Frequency of every sample relative to the center; where the signal is much weaker than its average there is no frequency.</summary>
    public double[] Frequency => Get("frequency", () => { var p = IqAnalysis.Phase(Part); var y = new double[p.Length]; double fs = Part.SampleRate, min = Average - 25; var l = IqAnalysis.Level(Part); for (int i = 1; i < y.Length - 1; i++) y[i] = l[i] < min ? double.NaN : (p[i + 1] - p[i - 1]) / (4 * Math.PI) * fs; if (y.Length > 2) { y[0] = y[1]; y[^1] = y[^2]; } return y; });
    public double[] Phase => Get("phase", () => { var p = IqAnalysis.Phase(Part); double w = _u.CenterCarrier ? 2 * Math.PI * Offset / Part.SampleRate : 0; for (int i = 0; i < p.Length; i++) p[i] = (p[i] - w * i) * 180 / Math.PI; double m = p.Average(); for (int i = 0; i < p.Length; i++) p[i] -= m; return p; });
    public (double[] I, double[] Q) Turned => Get("turned", () => new Pair(Turn())).V;
    private (double[], double[]) Turn() { var r = Part; if (!_u.CenterCarrier) return (r.I, r.Q); return Fast.Turn(r.I, r.Q, -2 * Math.PI * Offset / r.SampleRate); }
    /// <summary>The level against time and frequency; null = the record is too short for this number of FFT points.</summary>
    /// <summary>The FFT points that are used: at most this part of the samples, as a power of two.</summary>
    private int Points(int part) { int n = 32; while (2 * n <= Math.Min(_u.FftSize, Part.Length / part)) n *= 2; return n; }
    /// <summary>A spectrogram needs at least eight parts of the record beside each other. With more FFT points every line of the picture would have nearly one level over the whole time: noise becomes bright and black lines.</summary>
    public int GramPoints => Points(8);
    public SignalPicture? Gram => Get("gram", () => new Picture(SignalPictures.Spectrogram(Part, GramPoints, _u.FftWindow))).V;
    /// <summary>How often the signal is at each place in the plane of I and Q.</summary>
    public SignalPicture? Plane => Get("plane", () => { var (i, q) = Turned; double m = 0; for (int k = 0; k < i.Length; k++) m = Math.Max(m, i[k] * i[k] + q[k] * q[k]); /* the amplitude, not I or Q alone: the phase is another one in every record, and the range would jump with it */ m = Math.Sqrt(m); if (!(m > 0)) return new Picture(null); double e = Math.Pow(10, Math.Floor(Math.Log10(m))); return new Picture(SignalPictures.Vector(i, q, Math.Ceiling(m * 1.1 / e * 5) / 5 * e)); }).V;
    /// <summary>What kind of signal this is, with its values.</summary>
    public SignalReport Report => Get("report", () => SignalAnalysis.Analyze(Part, _u.Known));
    public List<Pulse> Pulses => Get("pulses", () => IqAnalysis.Pulses(Time, Level));
    private sealed record Found(DigitalResult? R, string P) { public (DigitalResult?, string) V => (R, P); }
    private sealed record Box(double V); private sealed record Pair((double[], double[]) V); private sealed record Picture(SignalPicture? V);
}

/// <summary>The last results, with their history.</summary>
public sealed class Live(UiState ui)
{
    public UiState Ui = ui; public SpectrumData? Spectrum { get; private set; } /// <summary>The last spectrum after the noise correction and smoothing (dBm).</summary>
    public double[] Y { get; private set; } = []; public double[] X => Spectrum?.X ?? []; /// <summary>The curve that markers, peaks and measurements use: the last spectrum, or the average or maximum when only that one is shown.</summary>
    public double[] Base => !Ui.ShowNow && Ui.ShowMean && Stats.Mean != null ? Stats.Mean : !Ui.ShowNow && Ui.ShowMax && Stats.Max != null ? Stats.Max : Y; public TraceStatistics Stats { get; } = new(); public Persistence Persistence { get; } = new(); public List<Moment> History { get; } = []; private DateTime _kept; private string _axis = "";
    /// <summary>The last result of a range table.</summary>
    public RangeResult? Ranges { get; set; }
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
    /// The part of a long spectrum that is measured already. When the spectrum before had the same span, RBW and detector, its other points stay until the new ones come; otherwise only the new points are there. Another level setting does not count: the automatic level changes it at any moment, and all levels stay right. Statistics, persistence and the
    /// memory of the page Time only get complete spectra.
    /// </summary>
    public void Add(SweepProgress p)
    {
        if (p.X is not { } x || p.Y is not { } all || p.Got < 5) return; var w = _whole; bool same = w != null && w.X.Length == x.Length && w.X[0] == x[0] && w.X[^1] == x[^1] && w.Rbw == p.Rbw && w.Detector == p.Detector; var d = new SpectrumData(x[..p.Got], all[..p.Got], p.Rbw, p.Detector, p.Level, InputState.Ok, DateTime.Now); var y = Corrected(d);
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
        Now(d, Corrected(d));
        if ((d.Time - _kept).TotalSeconds is >= 0 and var gone && gone < HistoryStep) return; /* the clock of the computer can go back */ if (Recorded.Length > 0) { ClearHistory(); RecordingClosed?.Invoke(); } _kept = d.Time; var y = Y; var x = History.Count > 0 && History[^1].X.AsSpan().SequenceEqual(d.X) ? History[^1].X : d.X; History.Add(new(d.Time, x, [.. y.Select(v => (float)v)], d.Rbw, d.Detector == Detector.Peak)); foreach (var t in Ui.Follows) Value(t, History[^1]); Forget();
    }
    /// <summary>The time in ms of the statistics (minimum, maximum, average, envelope) for the last spectrum, and to put it into the persistence.</summary>
    public double StatisticsTime { get; private set; } public double PersistenceTime { get; private set; }
    /// <summary>A new spectrum for all pages, with its corrected levels.</summary>
    private void Now(SpectrumData d, double[] y)
    {
        (Spectrum, _whole, Y, _wholeY, Ready, PlannedStop) = (d, d, y, y, 1, double.NaN); string axis = $"{d.X[0]} {d.X[^1]} {d.X.Length} {d.Rbw} {d.Detector}"; if (axis != _axis) { _axis = axis; Stats.Reset(); Persistence.Reset(); }
        long from = System.Diagnostics.Stopwatch.GetTimestamp(); double Since() { double t = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds; from = System.Diagnostics.Stopwatch.GetTimestamp(); return t; } Stats.Window = Ui.Averages; Stats.Add(d.X, y, when: d.Time); StatisticsTime = Since(); if (Ui.Persistence) { Persistence.Follow(Stats); PersistenceTime = Since(); } Track();
    }
    // ------------------------------------------------------------ recordings
    /// <summary>The name of the recording that is in the memory; empty = the memory has what was measured now.</summary>
    public string Recorded { get; private set; } = ""; /// <summary>The recording left the memory because a measurement started.</summary>
    public Action? RecordingClosed { get; set; }
    /// <summary>The spectra of a file take the place of the memory. They all stay there until the next measurement, also when they are older than the time window.</summary>
    public void Load(IEnumerable<Moment> l, string name) { ClearHistory(); History.AddRange(l); Recorded = name; ResetStatistics(); }
    /// <summary>A spectrum of the memory again, for all pages: as if it was measured now. The memory itself does not change.</summary>
    public void Replay(Moment m) => Now(new SpectrumData(m.X, Numbers(m), m.Rbw, m.Peak ? Detector.Peak : Detector.Rms, Spectrum?.Level ?? 0, InputState.Ok, m.Time), Numbers(m));
    /// <summary>Most spectra that are kept when the memory has a length in time: with more of them only every so many spectra is kept.</summary>
    public const int MostKept = 20000;
    /// <summary>Most points of all kept spectra together. Only the 32-bit program needs a limit: it can use 2 GB for everything.</summary>
    public static long MostPoints { get; set; } = Environment.Is64BitProcess ? long.MaxValue : 75_000_000;
    /// <summary>Time between two spectra that are kept.</summary>
    public double HistoryStep => Ui.HistoryTime > 0 ? Math.Max(Ui.HistoryEvery, Ui.HistoryTime > MostKept * .05 ? Ui.HistoryTime / MostKept : 0) : Ui.HistoryEvery;
    /// <summary>Usual time between two spectra: measured, or calculated from the settings before the first ones.</summary>
    public double SpectrumTime => Stats.Every is var e && e > 0 && Spectrum is { X.Length: > 1 } s && Math.Abs(s.Rbw - Ui.Sweep.UsedRbw) < .5 && Math.Abs((s.X[^1] - s.X[0]) / Ui.Sweep.Span - 1) < .05 ? e : Ui.Sweep.Every; /* a time that was measured with other settings tells nothing */
    /// <summary>About this many spectra belong to a time.</summary>
    public double SpectraIn(double seconds) => seconds / Math.Max(1e-3, Math.Max(HistoryStep, SpectrumTime));
    /// <summary>Removes what is too old, one by one, so that the plots against time move evenly.</summary>
    public void Forget()
    {
        if (Recorded.Length > 0) return; int n = 0; if (Ui.HistoryTime > 0) { if (History.Count > 0) { var from = History[^1].Time.AddSeconds(-Ui.HistoryTime); while (n < History.Count - 1 && History[n].Time < from) n++; } } else n = History.Count - Ui.HistoryMax; n = Math.Max(n, 0); if (MostPoints < long.MaxValue) { long points = 0; for (int i = n; i < History.Count; i++) points += History[i].Y.Length; while (points > MostPoints && n < History.Count - 1) points -= History[n++].Y.Length; } if (n <= 0) return; bool all = Ui.Follows.All(t => t.Values.Count == History.Count); History.RemoveRange(0, n); foreach (var t in Ui.Follows) if (t.Values.Count >= n && (all || t.Values.Count == History.Count + n)) t.Values.RemoveRange(0, n);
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
    public void ClearHistory() { Recorded = ""; History.Clear(); foreach (var t in Ui.Follows) t.Values.Clear(); }
    public void ResetStatistics() { Stats.Reset(); Persistence.Reset(); }
    /// <summary>Applies another smoothing or noise correction to the present spectrum.</summary>
    public void Again() { if (_whole is { } d) { var keep = Ui.HistoryEvery; Ui.HistoryEvery = double.MaxValue; ResetStatistics(); Add(d); Ui.HistoryEvery = keep; } }

    public void Add(PowerReading r) { Readings.Add(r); if (Readings.Count > 100000) Readings.RemoveRange(0, 10000); }
    public void Add(BurstData b) => Burst = b;
    /// <summary>Records without a signal that were left out since the last one that had a signal.</summary>
    public int Skipped { get; private set; }
    /// <returns>Is there something new to show?</returns>
    public bool Add(SignalData d, bool all = true) => Add(new SignalResult(d, Ui), all);
    /// <param name="show">Not when the user looks at an older record after Stop: a last record that was still on its way only goes into the memory.</param>
    public bool Add(SignalResult n, bool all, bool show = true)
    {
        // the user changed something while it was calculated: once more
        var d = n.Data; if (n.With != SignalResult.Settings(Ui)) n = new(d, Ui); if (!all && !n.Report.Present) { Skipped++; if (Signal is not { } was || was.Data.Record.Center == d.Record.Center && was.Data.Record.SampleRate == d.Record.SampleRate) return false; Signal = null; ClearSignal(); return true; }
        Skipped = 0; if (Ui.SignalMemory > 0) Memory.Add(new(n), Ui.SignalMemory); if (!show) return true; Memory.Chosen = null; Signal = n; if (Records.Count > 0 && (Records[^1].SampleRate != d.Record.SampleRate || Records[^1].Center != d.Record.Center)) Records.Clear(); Records.Add(d.Record); while (Records.Count > Math.Max(1, Ui.PeakRecords)) Records.RemoveAt(0); Ccdf = null; return true;
    }
    /// <summary>The records of the page Signal of the last seconds.</summary>
    public SignalMemory Memory { get; } = new();
    /// <summary>A record of the memory again, with the records before it for the distribution: everything is as it was at that moment, with the present settings of the analysis.</summary>
    public void ShowKept(int i)
    {
        var l = Memory.All; if (l.Count == 0) return; i = Math.Clamp(i, 0, l.Count - 1); var k = l[i]; Memory.Chosen = i == l.Count - 1 ? null : k; Signal = new(k.Data, Ui); int a = i; while (a > 0 && i - a < Ui.PeakRecords - 1 && l[a - 1].Like(k)) a--; IqRecord[] now = [.. l.GetRange(a, i - a + 1).Select(q => q.Record)]; Records.Clear(); Records.AddRange(now); Ccdf = null;
    }
    /// <summary>Another number of records counts for the peak above the average.</summary>
    public void CountRecords() { int i = Memory.Chosen is { } k ? Memory.All.IndexOf(k) : Memory.All.Count - 1; if (i >= 0) ShowKept(i); }
    public CcdfResult? GetCcdf() => Records.Count == 0 ? null : Ccdf ??= IqAnalysis.Ccdf(Records);
    public void AgainSignal() { if (Signal != null) Signal = new(Signal.Data, Ui); }
    public void ClearSignal() { Records.Clear(); Ccdf = null; }
    public void Clear() { Spectrum = _whole = null; Y = _wholeY = []; Ready = 1; PlannedStop = double.NaN; Stats.Reset(); Persistence.Reset(); ClearHistory(); Readings.Clear(); Burst = null; Signal = null; Memory.Clear(); Records.Clear(); Ccdf = null; Response = null; Family.Clear(); Sweeps.Reset(); AudioReadings.Clear(); AudioSweep = null; Multitone = null; AudioHarmonics = null; Ranges = null; }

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
