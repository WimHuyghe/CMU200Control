// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>
/// Finds the level setting of the input: as low as possible for a low noise floor, but without overload. The unit reports an overload itself, also when the strong signal is outside the span.
/// After an overload the lower settings are not tried again for some time.
/// </summary>
public sealed class AutoLevel
{
    private double _low = double.NegativeInfinity, _at; private long _until, _down = -1000000; private string _for = ""; /// <summary>The signal came back soon after the level went down: it comes in bursts.</summary>
    public bool Bursts { get; private set; } public double Level { get; private set; } = double.NaN;
    public void Reset() { Level = double.NaN; _low = double.NegativeInfinity; (_down, Bursts) = (-1000000, false); }
    /// <summary>The level for the next measurement.</summary>
    public double Begin(string key, double start, double min, double max) { if (_for != key) { _for = key; Reset(); } if (double.IsNaN(Level)) Level = start; return Level = Math.Clamp(Level, min, max); }
    /// <summary>Judges a result; true = the level was changed and the measurement must be repeated.</summary>
    /// <param name="hold">For signals that come in short bursts, such as WLAN: so many milliseconds after an overload the level does not go down again, although there may be only noise until the next burst. And a result
    /// without overload is good, also when the next one gets a higher level. Without this nearly every record would be taken several times.</param>
    /// <param name="learn">Only hold the level after the signal has come back once, less than <paramref name="hold"/> after the level went down. A signal that is switched off gets its lower level at once then.</param>
    public bool Judge(double peak, bool overload, double min, double max, double margin, double slack, int hold = 0, bool learn = false)
    {
        double old = Level, need = Up(peak + margin); long now = Environment.TickCount64; bool over = overload || peak > Level;
        if (learn) { if (over && now - _down < hold) Bursts = true; else if (now > _until) Bursts = false; if (!Bursts) hold = 0; }
        if (now > _until || hold == 0 && peak < _at - 10) _low = double.NegativeInfinity;
        if (over)
        {
            (_low, _at, _until) = (Level + 5, double.IsNaN(peak) ? Level : peak, now + (hold > 0 ? hold : 30000)); Level = Math.Min(max, double.IsNaN(peak) ? Level + 30 /* no value at all: from the lowest to the highest level in three steps */ : Math.Max(Level + 10, need)); if (hold > 0) _low = Level;
        }
        else if (!double.IsNaN(peak))
        {
            double want = Math.Clamp(Math.Max(need, _low), min, max); if (hold > 0 && need >= Level - slack) _until = now + hold; // a burst that needs this level
            if (want > Level && hold > 0) { Level = want; if (learn) _low = want; return false; } if (want < Level - slack) _down = now; if (want < Level - slack || want > Level) Level = want;
        }
        return Math.Abs(Level - old) > .01;
    }
    internal static double Up(double v) => 5 * Math.Ceiling(v / 5);
}

/// <summary>The measurements of the program, made of commands to the unit. One object belongs to one connection.</summary>
public sealed partial class Meters(Cmu c)
{
    public Cmu Unit => c; private readonly AutoLevel _spec = new(), _pow = new(), _iq = new(), _burst = new(), _low = new();
    /// <summary>Range of the level setting of the connector (without the external loss).</summary>
    /// <summary>The program is ending or disconnecting: the measurement that runs now is given up.</summary>
    public volatile bool Ending; /// <summary>True = another job waits. Only set for the measurement that is repeated: a long sweep then makes room and starts again afterwards.</summary>
    public Func<bool>? Waiting; private string _looked = ""; private long _lookedAt;
    /// <summary>Hears that the unit waits for a trigger, about half a second after the start.</summary>
    public Action<string>? Waits; private const string WaitText = "Waiting for the trigger";
    /// <summary>Hears what is measured now, at the start of every part of an audio measurement.</summary>
    public Action<Phase>? Doing;
    /// <summary>For the time that the unit waits for a trigger: tells it, and ends the waiting when the measurement is stopped.</summary>
    private Action<double> Patient(CancellationToken stop) { bool told = false; return t => { GoOn(stop); if (told || t < .4) return; told = true; Waits?.Invoke(WaitText); }; }
    /// <summary>Waits for the trigger before a measurement that the unit cannot trigger itself (spectrum, selective and wideband power, response).</summary>
    /// <summary>
    /// Waits for the trigger and then makes the unit free running for the measurement itself: the selective power (RFAN) and the power with frequency (NPOW) give up without a value when a trigger is set, also when there are pulses.
    /// </summary>
    private void Await(TriggerSettings t, double f, CancellationToken stop) { if (!t.On) return; c.SetTrigger(t); c.Await(f, Patient(stop)); c.SetTrigger(new()); }
    private void GoOn(CancellationToken stop) { stop.ThrowIfCancellationRequested(); if (Ending || Waiting?.Invoke() == true) throw new OperationCanceledException(); }
    /// <summary>
    /// The lowest level setting for a spectrum. Below −25 dBm (at RF 2) the noise does not get lower, but the unit gives its results in steps of the level setting minus 100 dB: with a narrow resolution bandwidth
    /// the noise is weaker than that step, and half of the points would be "nothing". So the setting goes down together with the bandwidth.
    /// </summary>
    public static double LowestLevel(double normal, double rbw) => rbw >= 1e4 ? normal : 5 * Math.Floor((normal + 10 * Math.Log10(rbw / 1e4)) / 5);
    private (double Lo, double Hi) Range(InputSettings i, bool spectrum, double f = 1e9) { var r = c.Info.Connectors.Find(q => q.IsInput && q.Name == i.Connector); double lo = r?.Lo ?? -54, hi = r?.Hi ?? 39; if (i.AutoLevel) hi = Math.Min(hi, RfLimits.Highest(i.Connector, c.Info)); if (f < LowRange.Edge) lo += LowRange.NotBelow; if (spectrum) lo = i.Connector switch { "RF1" => -10, "RF4" => -45, _ => -25 }; return (lo + i.Loss, hi + i.Loss); }
    private static string Key(MeasureSetup s, string more) => $"{s.Input.Connector} {s.Input.Loss} {s.Input.Attenuation} {s.Input.RxPath} {more}";
    private void Prepare(MeasureSetup s) { c.SetPath(s.Input.RxPath, s.Generator.TxPath); c.SetInput(s.Input.Connector, s.Input.Loss, s.Input.Attenuation); }
    /// <summary>What must be added to a reading: the tables of the user, and what the receiver reads too low below 10 MHz.</summary>
    private static double Correction(MeasureSetup s, double f, double level) => s.Loss(true, s.Input.Connector, f) + LowRange.Loss(s.Input.Connector, f, f, level - s.Input.Loss);
    private static double F(MeasureSetup s, double f) => f / (1 + s.Ppm * 1e-6);
    /// <summary>Forgets the automatic levels, for example when something else is connected.</summary>
    public void NewSignal() { _spec.Reset(); _pow.Reset(); _iq.Reset(); _burst.Reset(); _low.Reset(); _allKnown = false; }

    /// <summary>
    /// The total power of a broadband signal may be this much above the level setting. Measured with a noise source of +10.5 dBm at RF 2: right from +3 dBm on; at 0 dBm the unit does not report an overload yet,
    /// but reads 0.5 dB too low and shows signals that do not exist 4 dB above the real spectrum.
    /// </summary>
    public const double Headroom = 6;

    // ------------------------------------------------------------------ spectrum
    /// <summary>
    /// One spectrum of as many sweeps as the resolution bandwidth needs. <paramref name="progress"/> hears about ten times per second how far it is, and gets the points after every part. It can be stopped at any
    /// moment. Before a spectrum that takes long, a fast sweep finds the level setting, so that the long one is right at the first time.
    /// </summary>
    public SpectrumData Spectrum(MeasureSetup s, CancellationToken stop = default, Action<SweepProgress>? progress = null, bool goOn = false)
    {
        if (s.Sweep.Low) return LowSpectrum(s, stop, progress); Prepare(s); var w = s.Sweep; c.SetTrigger(w.Trigger); bool auto = s.Input.AutoLevel; int parts = Math.Clamp(w.Parts, 1, Cmu.MaxParts), n = Cmu.SpectrumPoints; double rbw = w.UsedRbw, span = w.Span / parts, one = Cmu.SpectrumTime(w.Span, rbw, parts) / parts; bool slow = one * parts > 1.5; var det = w.UsedDetector;
        var (lo, hi) = Range(s.Input, true); double start = Math.Max(lo, s.Input.Connector == "RF1" ? 20 : s.Input.Connector == "RF4" ? -20 : 5), least = -100 + s.Input.Loss; lo = LowestLevel(lo, rbw); if (auto) lo = Others(s.Input, lo, hi); start = Math.Max(start, lo); string key = Key(s, $"{w.Start:0} {w.Stop:0}"); goOn &= Cmu.CanRun(w.Span, rbw, parts) && !w.Trigger.On && !c.Slow; if (goOn) one = Cmu.RunTime(w.Span, rbw); int hold = (int)Math.Max(Hold, 3000 * one * parts);
        if (auto && slow && (_looked != key || Environment.TickCount64 - _lookedAt > 60000)) { progress?.Invoke(new(0, one * parts, 0, parts, "Finding the level")); double wide = Math.Max(rbw, Cmu.Rbws.Where(v => v >= w.Span / 9000 && Cmu.SweepTime(w.Span, v) < .25).DefaultIfEmpty(1e6).Min()); for (int i = 0; i < 6; i++) { GoOn(stop); double l = _spec.Begin(key, start, lo, hi); c.SetLevel(l, true); c.Input(); Await(w.Trigger, F(s, w.Center), stop); var q = c.Sweep(F(s, w.Start), F(s, w.Stop), wide, Detector.Peak); if (!_spec.Judge(Strongest(q, w.Span / (n - 1), wide, true), c.Input().HasFlag(InputState.Overload), lo, hi, 2 + s.Reserve, 5)) break; } _looked = key; _lookedAt = Environment.TickCount64; }
        for (int round = 0; ; round++)
        {
            double level = auto ? _spec.Begin(key, start, lo, hi) : Math.Clamp(s.Input.Level, least, hi); c.SetLevel(level, true); double[] x = new double[parts * n], y = new double[parts * n]; Array.Fill(y, double.NaN); for (int i = 0; i < x.Length; i++) x[i] = parts > 1 ? w.Start + span * i / n : w.Start + w.Span * i / (n - 1);
            if (!c.Sweeping) c.Input(); /* otherwise it was asked after the last sweep */ Await(w.Trigger, F(s, w.Center), stop); var state = InputState.Ok; int below = 0; bool again = false; var clock = System.Diagnostics.Stopwatch.StartNew(); for (int p = 0; p < parts; p++)
            {
                double a = w.Start + p * span, b = parts > 1 ? a + span * (n - 1) / n : w.Stop, began = clock.Elapsed.TotalSeconds, each = p > 0 ? began / p : one; int now = p; long told = 0;
                void Tell(int k, double t, bool points) { double part = Math.Min(.98, t / each), left = Math.Max(0, (parts - k) * each - t); var m = points ? (double[])y.Clone() : null; if (m != null && s.HasTable(true, s.Input.Connector)) for (int i = 0; i < k * n; i++) m[i] += s.Loss(true, s.Input.Connector, x[i]); progress(new((k + part) / parts, left, Math.Min(parts, k + 1), parts, "", k * n, points ? x : null, m, rbw, det, level)); }
                void Watch(double t) { if (one > .4) GoOn(stop); else stop.ThrowIfCancellationRequested(); if (progress != null && Environment.TickCount64 - told > 90) { told = Environment.TickCount64; Tell(now, t, false); } }
                var q = goOn ? c.NextSweep(F(s, a), F(s, b), rbw, det, Watch) : c.Sweep(F(s, a), F(s, b), rbw, det, Watch); below += Cmu.Lift(q, level); q.AsSpan(0, Math.Min(n, q.Length)).CopyTo(y.AsSpan(p * n)); if (parts == 1) { stop.ThrowIfCancellationRequested(); continue; } GoOn(stop); if (progress != null && p < parts - 1) Tell(p + 1, 0, true);
                // an overload is found after the first part that has it, not at the end
                if (p == parts - 1 || !auto || round >= 5) continue; var st = c.Input(); state |= st; if (st.HasFlag(InputState.Overload) || q.Max() > level) { _spec.Judge(Strongest(y, span / n, rbw, det == Detector.Peak), true, lo, hi, 2 + s.Reserve, 5, hold, true); again = true; break; }
            }
            if (again) continue; state |= c.Input(); if (auto) { double used = _spec.Level; bool other = _spec.Judge(Strongest(y, span / (n - 1), rbw, det == Detector.Peak), state.HasFlag(InputState.Overload), lo, hi, 2 + s.Reserve, 5, hold, true); if (other && (slow ? _spec.Level > used && round < 2 : round < 5)) continue; }
            if (s.HasTable(true, s.Input.Connector)) for (int i = 0; i < y.Length; i++) y[i] += s.Loss(true, s.Input.Connector, x[i]); return new(x, y, rbw, det, level, state, DateTime.Now) { Below = below };
        }
    }
    /// <summary>The level that the input must be able to handle: the highest line, or the total power of a broadband signal.</summary>
    private static double Strongest(double[] y, double step, double rbw, bool peakDetector) { var known = y.Where(v => !double.IsNaN(v)).ToArray(); double peak = known.DefaultIfEmpty(double.NaN).Max(); return !double.IsNaN(peak) && SpectrumAnalysis.Broadband(known, step, rbw, peakDetector) - Headroom is var wide && wide > peak ? wide : peak; }
    /// <summary>
    /// The level setting for harmonics. Just above the signal the receiver makes harmonics itself (measured with a sine at 5 and 20 MHz: about −50 dBc), and they add to the ones of the signal or cancel them. From 14 dB above the signal, with the
    /// input setting Low noise, the 2nd harmonic of the receiver is below about −62 dBc and the 3rd below −70 dBc. A higher setting does not help.
    /// </summary>
    public const double Clean = 14;
    /// <summary>The signal nearest to <paramref name="f0"/> and its harmonics, each with a narrow sweep. The frequency is refined first, so the 20th harmonic is still found. With the automatic level every harmonic is measured with two
    /// level settings: when it changes, a part of it is made by the receiver (<see cref="HarmonicResult.Uncertain"/>).</summary>
    /// <param name="progress">Gets the number of steps that are done, and of all steps.</param>
    public List<HarmonicResult> Harmonics(MeasureSetup s, double f0, int count, double near, Action<int, int>? progress = null, CancellationToken stop = default)
    {
        int all = 1 + (int)Math.Min(count, Math.Ceiling((2.7e9 - 5e4) / f0) - 1), done = 0; void Step() { stop.ThrowIfCancellationRequested(); progress?.Invoke(++done, Math.Max(all, done)); } bool auto = s.Input.AutoLevel; if (auto) (s.Reserve, s.Input.Attenuation) = (Clean - 2, RxAttenuation.LowNoise);
        s.Sweep.Trigger = new(); (s.Sweep.AutoDetector, s.Sweep.Detector) = (false, Detector.Rms); s.Sweep.FixedParts = 1; s.Sweep.AutoRbw = true; double span = Math.Clamp(near * 2, 2e4, 2e7); s.Sweep.Set(f0 - span / 2, f0 + span / 2); var a = Spectrum(s, stop); int k = SpectrumAnalysis.MaxIndex(a.Y); f0 = SpectrumAnalysis.Vertex(a.X, a.Y, k).X; Step();
        s.Sweep.Set(f0 - 1e4, f0 + 1e4); a = Spectrum(s, stop); k = SpectrumAnalysis.MaxIndex(a.Y); var top = SpectrumAnalysis.Vertex(a.X, a.Y, k); f0 = top.X; var l = new List<HarmonicResult> { new(1, f0, top.Y, 0) { X = f0, Y = top.Y, Own = true } }; var (lo, hi) = Range(s.Input, true); if (auto) (s.Input.AutoLevel, s.Input.Level) = (false, Math.Clamp(5 * Math.Ceiling((top.Y + Clean) / 5), lo, hi)); double level = s.Input.Level; Step();
        (double F, double Dbm, bool Weak) One(double f, double set) { s.Input.Level = set; s.Sweep.Set(f - 1.5e4, f + 1.5e4); var q = Spectrum(s, stop); int m = SpectrumAnalysis.MaxIndex(q.Y); return (q.X[m], q.Y[m], q.Y[m] < SpectrumAnalysis.Floor(q.Y) + 9); }
        for (int n = 2; n <= count && n * f0 < 2.7e9 - 5e4; n++)
        {
            var q = One(n * f0, level); double differ = 0; if (auto && !q.Weak && level + 5 <= hi) { var r = One(n * f0, level + 5); if (!r.Weak) { differ = Math.Abs(r.Dbm - q.Dbm); q = r; } } l.Add(new(n, n * f0, q.Dbm, q.Dbm - top.Y) { X = q.F, Y = q.Dbm, Weak = q.Weak, Uncertain = differ, Own = true }); Step();
        }
        return l;
    }
    // ------------------------------------------------------------------ power
    /// <summary>One reading. With a trigger every measurement of the average waits for its own trigger.</summary>
    public PowerReading Power(MeasureSetup s, CancellationToken stop = default)
    {
        Prepare(s); var p = s.Power; c.SetTrigger(p.Trigger); bool wait = p.Trigger.On; bool auto = s.Input.AutoLevel; var (lo, hi) = Range(s.Input, false, p.Frequency); double corr, f = F(s, p.Frequency); if (auto && p.Mode != PowerMode.Wideband) lo = Others(s.Input, lo, hi); if (p.Mode == PowerMode.Wideband) { Await(p.Trigger, f, stop); double v = c.WidebandPower() + s.Loss(true, s.Input.Connector, p.Frequency); return new(DateTime.Now, v, v, v, double.NaN, double.NaN, c.Input()); }
        for (int round = 0; ; round++)
        {
            double level = auto ? _pow.Begin(Key(s, $"{p.Frequency:0} {p.Bandwidth}"), 0, lo, hi) : Math.Clamp(s.Input.Level, lo, hi); c.SetLevel(level, false); corr = Correction(s, p.Frequency, level); double v, a, b, fr = double.NaN; if (round == 0) c.Input();
            if (p.Mode == PowerMode.Tracking && wait) { double sum = 0; a = double.MaxValue; b = double.MinValue; int n = Math.Max(1, p.Averages); for (int i = 0; i < n; i++) { Await(p.Trigger, f, stop); var q = c.Narrow(f, Math.Min(1e6, p.Bandwidth)); sum += SpectrumAnalysis.Lin(q.Average); a = Math.Min(a, q.Min); b = Math.Max(b, q.Max); fr = q.Frequency * (1 + s.Ppm * 1e-6); } v = SpectrumAnalysis.Log(sum / n); }
            else if (p.Mode == PowerMode.Tracking) { var q = c.Narrow(f, Math.Min(1e6, p.Bandwidth), Math.Max(1, p.Averages)); (v, a, b, fr) = (q.Average, q.Min, q.Max, q.Frequency * (1 + s.Ppm * 1e-6)); }
            else { double sum = 0; a = double.MaxValue; b = double.MinValue; int n = Math.Max(1, p.Averages); for (int i = 0; i < n; i++) { if (p.Averaging) { var q = Averaged(f, p, stop); sum += q.Lin; a = Math.Min(a, q.Min); b = Math.Max(b, q.Max); } else { Await(p.Trigger, f, stop); double q = c.Power(f, p.Bandwidth, p.ReadTime); sum += SpectrumAnalysis.Lin(q); a = Math.Min(a, q); b = Math.Max(b, q); } } v = SpectrumAnalysis.Log(sum / n); }
            var state = c.Input(); if (auto && _pow.Judge(b, state.HasFlag(InputState.Overload) || double.IsNaN(b), lo, hi, 5, 10) && round < 5) continue; return new(DateTime.Now, v + corr, a + corr, b + corr, fr, level, state);
        }
    }
    /// <summary>
    /// The average over a time, with the highest and the lowest momentary value. The power meter of the unit gives a very short sample whatever its read time is (measured: with 80 % AM its readings jump by 6 dB), so the average is made of curves of
    /// the power against time: right within 0.1 dB. One curve is as long as the bandwidth allows (9.7 ms at 1 MHz); a longer time takes more of them. With a trigger it is one curve, that starts at the trigger.
    /// </summary>
    private (double Lin, double Min, double Max) Averaged(double f, PowerSettings p, CancellationToken stop)
    {
        double sum = 0, got = 0, a = double.MaxValue, b = double.MinValue; do { stop.ThrowIfCancellationRequested(); var (t, y) = c.PowerVersusTime(f, p.Bandwidth, p.AverageTime - got, 0, p.Trigger.On ? Patient(stop) : null); if (y.Length < 2) throw new CmuException("The unit gave no power reading."); double span = Math.Max(1e-9, t[^1] - t[0]); sum += span * y.Average(SpectrumAnalysis.Lin); got += span; a = Math.Min(a, y.Min()); b = Math.Max(b, y.Max()); } while (got < .97 * p.AverageTime && !p.Trigger.On); return (sum / got, a, b);
    }
    public BurstData Burst(MeasureSetup s, CancellationToken stop = default)
    {
        Prepare(s); var p = s.Power; c.SetTrigger(p.Trigger); bool auto = s.Input.AutoLevel; var (lo, hi) = Range(s.Input, false, p.Frequency); if (auto) lo = Others(s.Input, lo, hi); for (int round = 0; ; round++)
        {
            double level = auto ? _burst.Begin(Key(s, $"{p.Frequency:0}"), 0, lo, hi) : Math.Clamp(s.Input.Level, lo, hi), corr = Correction(s, p.Frequency, level); c.SetLevel(level, false); if (round == 0) c.Input(); var (t, y) = c.PowerVersusTime(F(s, p.Frequency), p.PulseBandwidth, p.PulseSpan, p.PulseDelay, p.Trigger.On ? Patient(stop) : null); var state = c.Input(); if (auto && _burst.Judge(y.Max(), state.HasFlag(InputState.Overload), lo, hi, 5, 10) && round < 5) continue; if (corr != 0) for (int i = 0; i < y.Length; i++) y[i] += corr; return new(t, y, level, state, DateTime.Now);
        }
    }
    // ------------------------------------------------------------------ I/Q
    private const int Hold = 10000;
    public SignalData Signal(MeasureSetup s, CancellationToken stop = default)
    {
        Prepare(s); var g = s.Signal; c.SetTrigger(g.Trigger); bool auto = s.Input.AutoLevel && s.Input.RxPath is IqPath.Bypass or IqPath.BypassWithOutput; auto &= s.Input.AutoLevel; var (lo, hi) = Range(s.Input, false, g.Center); if (auto) lo = Others(s.Input, lo, hi); var fl = g.IqFilter; if (fl.Bandwidth > 2.5e6 && !c.Info.Has("U65")) fl = Cmu.Filters[6]; for (int round = 0; ; round++)
        {
            double level = auto ? _iq.Begin(Key(s, $"{g.Center:0}"), 0, lo, hi) : Math.Clamp(s.Input.Level, lo, hi), corr = Correction(s, g.Center, level); c.SetLevel(level, false); if (round == 0) c.Input(); IqRecord? got; while ((got = c.Record(F(s, g.Center), fl, Math.Clamp(g.Samples, 64, 32768), g.Delay)) == null) { if (!g.Trigger.On) throw new CmuException("The I/Q recorder gave no data."); Waits?.Invoke(WaitText); GoOn(stop); } var r = got with { Center = g.Center }; var state = c.Input(); if (r.Length == 0) { if (auto && _iq.Judge(double.NaN, true, lo, hi, 4, 10, Hold) && round < 6) continue; throw new CmuException("The signal is too strong for the level setting of the input: raise the highest level, or choose the automatic level."); } double peak = -200; for (int i = 0; i < r.Length; i++) peak = Math.Max(peak, r.I[i] * r.I[i] + r.Q[i] * r.Q[i]); peak = peak > 0 ? 10 * Math.Log10(peak / 50 * 1e3) : -200; if (auto && _iq.Judge(peak, state.HasFlag(InputState.Overload), lo, hi, 4, 10, Hold) && round < 5) continue;
            r = IqAnalysis.WithoutOffset(r, s.IOffset, s.QOffset); if (g.SwapIq) r = r with { I = r.Q, Q = r.I }; if (corr != 0) { double k = Math.Pow(10, corr / 20); r = r with { I = [.. r.I.Select(v => v * k)], Q = [.. r.Q.Select(v => v * k)] }; } return new(r, level, state);
        }
    }
    // ------------------------------------------------------------------ response
    /// <summary>Limits of the generator level at the connector, for the present modulation and external loss.</summary>
    public (double Lo, double Hi) OutputRange(string connector) { var r = c.Info.Connectors.Find(q => !q.IsInput && q.Name == connector); return (r?.Lo ?? -90, r?.Hi ?? 13); }
    /// <summary>The level of the generator that gives <paramref name="wanted"/> after the cable according to the correction table.</summary>
    public double Drive(MeasureSetup s, double f, double wanted) { var (lo, hi) = OutputRange(s.Generator.Output); return Math.Clamp(wanted + s.Extra(s.Generator.Output, f), lo - s.Generator.Loss, hi - s.Generator.Loss); }
    /// <summary>
    /// Steps the generator over the frequencies (or levels) and measures each point. The level setting of the receiver follows the signal: a point that is much weaker than the setting is measured again with a more
    /// sensitive one, which gives about 40 dB more range.
    /// </summary>
    public void Response(MeasureSetup s, ResponseData d, CancellationToken stop, Action progress)
    {
        var before = _swept; _swept = null; /* what the generator gives now, when the sweep before this one left it on */
        if (Choices.OneConnector(s)) throw new CmuException($"The generator and the receiver both use {s.Input.Connector.Insert(2, " ")}: that measures the CMU 200 itself, not the device. Choose two different connectors."); Prepare(s); c.SetTrigger(s.Response.Trigger); if (_list) { c.StopList(); _list = false; } var r = s.Response; bool sweepLevel = r.Job == ResponseJob.LevelSweep; var g = s.Generator.Copy(); g.Modulation = Modulation.Off; g.Hopping = g.Pulses = g.ListOn = false; g.On = true; if (c.Info.HasAux && g.Conflict is { } bad) throw new CmuException(bad); c.SetOutput(g.Output, g.Loss); c.Modulate(g); var (lo, hi) = Range(s.Input, false, r.Receive(sweepLevel ? r.Frequency : d.X.FirstOrDefault(1e9))); double level = Math.Clamp(sweepLevel ? r.LevelFrom + 10 : d.Level + 5, lo, hi), last = double.NaN; bool run = false; double leaks = double.NegativeInfinity; int n = d.X.Length; double bw = r.Bandwidth, time = Math.Max(.001, Math.Min(.2, 3 / bw)); if (bw < 1e4) time = Math.Max(time, 2 / bw); c.Input(); long tick = 0;
        for (int i = 0; i < n; i++)
        {
            stop.ThrowIfCancellationRequested(); if (Ending) throw new OperationCanceledException(); double f = sweepLevel ? r.Frequency : d.X[i], set = sweepLevel ? d.X[i] : d.Level, rx = r.Receive(f); if (rx < LowRange.Lowest - 1 || rx > 2.7e9) { d.Dbm[i] = double.NaN; d.Done = i + 1; continue; } /* the range of the level setting is smaller below 10 MHz */ (lo, hi) = Range(s.Input, false, rx); level = Math.Clamp(level, lo, hi);
            c.Generator(F(s, f), Math.Round(Drive(s, f, set), 2)); if (!run) { c.Output(true); run = true; c.Q("*OPC?"); Thread.Sleep(c.IsSimulator ? 0 : 120); if (sweepLevel || before != (g.Output, set)) Pause(r.InitialMs, stop); } if (i == 0) Await(r.Trigger, F(s, rx), stop); if (i == 0 && r.AutoRange && (r.OwnSignals || Math.Abs(rx - f) > 1)) { leaks = Others(s.Input, lo, hi); c.Input(); } if (r.AutoRange) level = Math.Max(level, lo = Math.Clamp(leaks, lo, hi)); /* a mixer: its oscillator and the signal itself also arrive */ Pause(r.DwellMs, stop); double sum = 0, least = lo; int count = Math.Max(1, r.Averages);
            for (int k = 0; k < count; k++)
            {
                double v = double.NaN; for (int round = 0; round < 6; round++)
                {
                    c.SetLevel(level, false); v = c.Power(F(s, rx), LowRange.Bandwidth(rx, bw), time); bool over = double.IsNaN(v) || v > level + 1 || v > level - 3 && c.Input().HasFlag(InputState.Overload); if (over && level < hi) { least = Math.Min(hi, level + 3); /* not down to this setting again: it would go up and down without a result */ level = Math.Min(hi, double.IsNaN(v) ? level + 15 : Math.Max(level + 5, v + 8)); c.Input(); continue; } if (over) { d.OverLevel = true; break; }
                    // the noise of the receiver follows the level setting: a weak signal is measured with a lower one
                    if (r.AutoRange && v < level - 32 && level > least + .5) { double next = Math.Max(least, v + 10); if (level - next < 5) break; level = next; continue; } break;
                }
                if (!r.AutoRange && !double.IsNaN(v)) level = Math.Max(level, v + 6); sum += SpectrumAnalysis.Lin(v);
            }
            double res = SpectrumAnalysis.Log(sum / count); d.Dbm[i] = res + Correction(s, rx, level); d.Done = i + 1; last = res; if (r.AutoRange && !double.IsNaN(last)) level = Math.Clamp(Math.Max(level, last + 6), lo, hi); if (Environment.TickCount64 - tick > 120) { tick = Environment.TickCount64; progress(); }
        }
        d.Complete = true; d.Time = DateTime.Now; if (!sweepLevel) _swept = (g.Output, d.Level); progress();
    }
    /// <summary>The output and the level of a sweep that ended with the generator on: the next sweep with the same level does not need the initial wait.</summary>
    private (string Output, double Level)? _swept;
    /// <summary>A wait that ends at once when the measurement is stopped.</summary>
    private void Pause(double ms, CancellationToken stop) { for (long until = Environment.TickCount64 + (long)ms; ;) { long left = until - Environment.TickCount64; if (left <= 0) return; stop.WaitHandle.WaitOne((int)Math.Min(100, left)); stop.ThrowIfCancellationRequested(); if (Ending) throw new OperationCanceledException(); } }
    // ------------------------------------------------------------------ generator
    /// <summary>Gives the unit all settings of the generator; the output is switched last.</summary>
    public void Generate(MeasureSetup s)
    {
        _swept = null; var g = s.Generator; Sent(g); if (g.On && g.IsLive && !g.ListOn) { Live(s); return; } c.StopLive(); if (c.Info.HasAux) { if (g.Conflict is { } bad) throw new CmuException(bad); c.AuxiliaryLeaves(g.AuxOn, g.AuxOutput); } c.SetPath(s.Input.RxPath, g.TxPath); bool list = g.On && g.ListOn && c.Info.HasList && g.List.Count > 0; if (_list) { c.StopList(); _list = false; } if (!g.On || list) c.Output(false); c.SetOutput(g.Output, g.Loss); c.Modulate(g); double f = F(s, g.Frequency), l = Math.Round(g.Level + s.Extra(g.Output, g.Frequency), 2); InRange(g, l); c.Put("SOUR:RFG:TX:FREQ", f); c.Put("SOUR:RFG:TX:LEV", l); c.Check("Generator"); if (list) { c.StartList([.. g.List.Select(q => (F(s, q.Frequency), Math.Round(q.Level + s.Extra(g.Output, q.Frequency), 1)))], g.DwellMs); _list = true; } else if (g.On && !c.Running("RFG:TX")) c.Output(true); if (g.ClockOn != _clock) { c.Clock(g.ClockOn, g.ClockDivider); _clock = g.ClockOn; _divider = g.ClockDivider; } else if (_clock && _divider != g.ClockDivider) { c.Clock(true, g.ClockDivider); _divider = g.ClockDivider; } if (c.Info.HasAux && g.AuxOn) Second(s);
    }
    /// <summary>Can the connector give this level? The unit counts levels behind the external loss, so its range moves with it.</summary>
    private void InRange(GeneratorSettings g, double l) { var can = c.Info.Connectors.Find(q => !q.IsInput && q.Name == g.Output); double less = l - g.Level + g.Loss; if (can != null && (l + g.Loss > can.Hi + .001 || l + g.Loss < can.Lo - .001)) throw new CmuException($"The generator cannot make {Sign(g.Level)} dBm at {g.Output}: the range of this output is {Sign(can.Lo - less)} to {Sign(can.Hi - less)} dBm{(g.Loss != 0 ? $" behind the external loss of {g.Loss:0.##} dB" : "")}."); }
    /// <summary>Another level when the one of the settings is not possible at this output: for measurements that begin with the generator off.</summary>
    public void Fit(GeneratorSettings g) { if (c.Info.Connectors.Find(q => !q.IsInput && q.Name == g.Output) is { } can && (g.Level + g.Loss > can.Hi || g.Level + g.Loss < can.Lo)) g.Level = Math.Round(Math.Clamp(-60, can.Lo + 5, can.Hi - 5) - g.Loss, 1); }
    /// <summary>The generator with the sound from AUX 1: another function group of the unit makes this signal.</summary>
    private void Live(MeasureSetup s)
    {
        var g = s.Generator; if (g.Conflict is { } bad) throw new CmuException(bad); if (_list) { c.StopList(); _list = false; } double l = Math.Round(g.Level + s.Extra(g.Output, g.Frequency), 1); InRange(g, l); c.Live(g.Output, F(s, g.Frequency), l + g.Loss);
    }
    private void Second(MeasureSetup s)
    {
        var g = s.Generator; double want = Math.Round(g.AuxLevel + s.Loss(false, g.AuxOutput, g.AuxFrequency)); var (lo, hi) = c.AuxRange(g.AuxOutput); double less = g.Lower + g.AuxLoss, more = want - g.AuxLevel; if (want < lo - less - .001 || want > hi - less + .001) throw new CmuException($"Generator 2 cannot make {Sign(g.AuxLevel)} dBm at {g.AuxOutput}: the range of this output is {Sign(lo - less - more)} to {Sign(hi - less - more)} dBm."); c.Auxiliary(true, g.AuxOutput, F(s, g.AuxFrequency), want, g.AuxLoss);
    }
    private bool _list, _clock; private int _divider; private static string Sign(double v) => (v < 0 ? "−" : "+") + Math.Abs(v).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>What the generator of the unit does now.</summary>
    /// <param name="app">The corrections of the program. With them the frequencies and levels are those that the user typed, not those that were sent; and what the unit still has from this program stays exactly as it was.</param>
    public GeneratorSettings ReadGenerator(GeneratorSettings keep, MeasureSetup? app = null)
    {
        double Hz(double unit, double was) => app == null ? unit : Math.Abs(unit - F(app, was)) < .6 ? was : Math.Round(unit * (1 + app.Ppm * 1e-6), 1); double Dbm(double unit, double was, double loss, double step) { if (app == null) return unit; return Math.Abs(unit - was - loss) <= step ? was : Math.Round(unit - loss, 2); }
        var g = keep.Copy(); try
        {
            g.Output = c.Q("OUTP?"); if (!g.Output.StartsWith("RF")) g.Output = "RF3"; g.Loss = c.Num($"CORR:LOSS:OUTP{g.Output[^1]}:TX?"); g.Frequency = Hz(c.Num("SOUR:RFG:TX:FREQ?"), keep.Frequency); g.Level = Dbm(c.Num("SOUR:RFG:TX:LEV?"), keep.Level, app?.Extra(g.Output, g.Frequency) ?? 0, .06); g.On = c.Running("RFG:TX"); if (!g.On && c.Info.HasList && c.Running("RFG:GLIS")) { /* the list goes on without the program; one that this program does not have cannot be shown, so it is stopped */ if (keep.ListOn && keep.List.Count > 0) g.On = _list = true; else c.StopList(); } g.Modulation = c.Q("SOUR:RFG:MOD?") switch { "SSB" => Modulation.Ssb, "AM" => Modulation.Am, "DSB" => Modulation.Dsb, "FM" => Modulation.Fm, "FMST" => Modulation.FmStereo, _ => Modulation.Off };
            if (g.Modulation == Modulation.Ssb) g.ModFrequency = c.Num("SOUR:RFG:MOD:SSB:FREQ?"); else if (g.Modulation is Modulation.Am or Modulation.Dsb) g.ModFrequency = c.Num("SOUR:RFG:MOD:FREQ1?"); g.AmDepth = c.Num("SOUR:RFG:MOD:AM:IND?"); g.FmFrequency = c.Num("SOUR:RFG:MOD:FM:FREQ?"); g.FmDeviation = c.Num("SOUR:RFG:MOD:FM:DEV?"); g.Pulses = c.Q("SOUR:RFG:PULS:STAT?") == "ON"; g.Hopping = c.Q("SOUR:RFG:FHOP:STAT?") == "ON"; if (c.Info.HasAux)
            {
                // the level is off when the second generator was never used with its strong output: then the settings of the program stay
                g.AuxOn = c.Running("RFG:AUXT"); double level = c.Num("SOUR:RFG:AUXT:OLEV?"); if (!double.IsNaN(level)) { g.AuxOutput = c.Q("OUTP:AUXT:OLEV?"); g.AuxLoss = c.Num($"CORR:LOSS:OUTP{g.AuxOutput[^1]}:AUXT:OLEV?"); g.AuxFrequency = Hz(c.Num("SOUR:RFG:AUXT:FREQ:" + c.Q("SOUR:RFG:AUXT:PATH?") + "?"), keep.AuxFrequency); g.AuxLevel = Dbm(level, keep.AuxLevel, app?.Loss(false, g.AuxOutput, g.AuxFrequency) ?? 0, .51); }
            }
            g.TxPath = c.TxPath(); g.ClockOn = c.Q("SOUR:DM:CLOC:STAT?") is "ON" or "1"; double clock = c.Num("SOUR:DM:CLOC:FREQ?"); if (clock > 0) g.ClockDivider = (int)Math.Clamp(Math.Round(40 / (clock > 1000 ? clock / 1e6 : clock)), 1, 32);
        }
        catch (CmuException e) when (!e.Lost) { } return g;
    }
    /// <summary>
    /// Asks the unit for the level range of every connector. The ranges depend on the options, on the external attenuation and on the modulation. The outputs are only asked when the generators are off, because
    /// the signal would jump to another connector.
    /// </summary>
    public void ReadRanges()
    {
        var i = c.Info; i.Connectors.Clear(); bool u99 = RfLimits.Sensitive(i); string inp = c.Q("INP?"), outp = c.Q("OUTP?"); bool quiet = !c.Running("RFG:TX") && !(i.HasAux && c.Running("RFG:AUXT")); string[] ins = i.Has("U65") && false ? ["RF1", "RF2"] : ["RF1", "RF2", "RF4"];
        static double Capped(string k, double hi, CmuInfo i) => k == "RF1" && !RfLimits.HighPower(i) ? Math.Min(hi, RfLimits.Highest(k, i)) : hi; // the unit itself accepts higher settings at RF 1, whatever its options are
        foreach (string k in ins) { double lo = double.NaN, hi = double.NaN; try { c.W("INP " + k); double loss = c.Num($"CORR:LOSS:INP{k[^1]}?"); (lo, hi) = c.Range("LEV:MAX"); lo -= loss; hi -= loss; } catch (CmuException e) when (!e.Lost) { if (k != "RF2") continue; } if (double.IsNaN(lo)) (lo, hi) = k switch { "RF1" => (-40, 53), "RF4" => (-77, 0), _ => (-54, 39) }; i.Connectors.Add(new() { Name = k, IsInput = true, Lo = lo, Hi = Capped(k, hi, i), Limit = RfLimits.Text(k, i), Note = k switch { "RF1" => u99 ? "Same range as RF 2" : RfLimits.HighPower(i) ? "For high power: transmitters and amplifiers" : "For strong signals", "RF2" => "For normal signals", _ => "Most sensitive: weak signals, noise sources, antennas" } }); } c.W("INP " + inp);
        foreach (string k in new[] { "RF1", "RF2", "RF3" }) { double lo = k == "RF3" ? -90 : -137, hi = k == "RF1" ? u99 ? -10 : -27 : k == "RF2" ? -10 : 13; if (quiet) try { c.W("OUTP " + k); double loss = c.Num($"CORR:LOSS:OUTP{k[^1]}:TX?"); (lo, hi) = c.Range("SOUR:RFG:TX:LEV"); lo += loss; hi += loss; } catch (CmuException e) when (!e.Lost) { } i.Connectors.Add(new() { Name = k, IsInput = false, Lo = lo, Hi = hi, Limit = RfLimits.Text(k, i), Note = k == "RF3" ? "Highest level" : "Lowest levels; the same connector can be the input" }); } if (quiet) c.W("OUTP " + outp); c.Error(); c.Forget();
    }
}
