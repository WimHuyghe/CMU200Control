// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>Measurements that are made of several spectra or records: the check of lines, the range table, and AM/AM with AM/PM.</summary>
public sealed partial class Meters
{
    // ------------------------------------------------------------------ is this line real?
    /// <summary>The level setting and attenuator with about 10 dB more attenuation. Below 0 dBm at RF 2 the unit hardly changes its attenuator with the level setting (measured from the noise), so the setting goes at least above that.</summary>
    private static (RxAttenuation A, double Level) More(RxAttenuation a, double level, string connector, double loss)
    {
        double zero = (connector switch { "RF1" => 13, "RF4" => -22, _ => 0 }) + loss; return (RxAttenuation.LowDistortion, a switch { RxAttenuation.LowNoise => level, RxAttenuation.Normal => Math.Max(level, zero) + 5, _ => Math.Max(level, zero) + 10 });
    }
    /// <summary>Measures the spectrum three times: as it is, with more attenuation at the input, and once more as it is.</summary>
    public LineCheck CheckLines(MeasureSetup s, double excursion, double threshold, int most, Action<double, string>? progress = null, CancellationToken stop = default)
    {
        double far = 0; /* a sweep that is repeated with another level setting does not put the bar back */ void Tell(int k, string text, SweepProgress? p) => progress?.Invoke(far = Math.Max(far, (k + (p?.Done ?? 0)) / 3), text); string[] t = ["The spectrum as it is", "With more attenuation", "The spectrum as it is, once more"]; s = Fixed(s); Tell(0, t[0], null); var a = Spectrum(s, stop, p => Tell(0, t[0], p)); GoOn(stop); var had = s.Input.Attenuation; s.Input.AutoLevel = false; s.Input.Level = a.Level;
        var (_, hi) = Range(s.Input, true); (s.Input.Attenuation, s.Input.Level) = More(had, a.Level, s.Input.Connector, s.Input.Loss); s.Input.Level = Math.Min(s.Input.Level, hi); if (had == RxAttenuation.LowDistortion && s.Input.Level < a.Level + 5) throw new CmuException("The input already has its highest attenuation. Put an attenuator of 10 dB in front, and type its loss as External loss: lines that change are made by the receiver.");
        var b = Spectrum(s, stop, p => Tell(1, t[1], p)); GoOn(stop); double more = s.Input.Level; (s.Input.Attenuation, s.Input.Level) = (had, a.Level); var c = Spectrum(s, stop, p => Tell(2, t[2], p)); double rise = SpectrumAnalysis.Floor(b.Y) - SpectrumAnalysis.Floor(a.Y); return LineCheck.Of(a.X, a.Y, b.Y, c.Y, a.Rbw, excursion, threshold, most, a.Level, more, Math.Clamp(double.IsNaN(rise) ? 10 : rise, 7, 15));
    }
    /// <summary>A copy of the settings that this job may change.</summary>
    private static MeasureSetup Fixed(MeasureSetup s) { s = s.Copy(); s.Input = s.Input.Copy(); s.Sweep = s.Sweep.Copy(); return s; }

    // ------------------------------------------------------------------ range table
    /// <summary>Measures all ranges of a table. The level setting is the same in all of them: it fits the strongest signal of the whole range of the unit, so that a carrier beside a range cannot overload the receiver.</summary>
    public RangeResult Ranges(MeasureSetup s, RangeTable t, int each = 6, Action<double, string>? progress = null, Action<RangeCurve>? ready = null, CancellationToken stop = default)
    {
        if (t.Fault() is { Length: > 0 } fault) throw new CmuException(fault); s = Fixed(s); s.Sweep.Trigger = new(); s.Sweep.FixedParts = 0; var state = InputState.Ok; double all = Math.Max(1, t.Seconds), past = 1, far = 0; void Tell(double p, string text) => progress?.Invoke(far = Math.Max(far, Math.Min(.99, p)), text); Tell(0, t.NeedsCarrier ? "Looking for the carrier" : "Looking for the strongest signal");
        (s.Sweep.AutoRbw, s.Sweep.AutoDetector, s.Sweep.Detector) = (true, false, Detector.Peak); s.Sweep.Set(LowRange.Lowest, LowRange.Highest); double f0 = t.Carrier, p0 = double.NaN; var wide = Spectrum(s, stop); state |= wide.State; int top = SpectrumAnalysis.MaxIndex(wide.Y); if (top < 0) throw new CmuException("There is no signal at the input."); if (s.Input.AutoLevel) { s.Input.AutoLevel = false; s.Input.Level = wide.Level; }
        if (t.NeedsCarrier)
        {
            if (!(f0 > 0)) { if (wide.Y[top] < SpectrumAnalysis.Floor(wide.Y) + 15) throw new CmuException("There is no carrier: switch the transmitter on, or type the frequency of the carrier."); f0 = SpectrumAnalysis.Vertex(wide.X, wide.Y, top).X; } double band = t.CarrierBand > 0 ? t.CarrierBand : t.Mask ? 2 * t.Ranges.Where(r => r.Enabled).Min(r => r.Stop) : 0;
            // the carrier exactly: from 20 MHz to a span that fits the signal. The carrier of a modulated signal is the middle of its power, and its level is the whole power
            double span = t.Carrier > 0 ? Math.Clamp(8 * band, 1e5, 2e7) : 2e7; for (int turn = 0; turn < 6; turn++)
            {
                s.Sweep.Set(f0 - span / 2, f0 + span / 2); s.Sweep.Detector = Detector.Rms; var q = Spectrum(s, stop); state |= q.State; var v = SpectrumAnalysis.Vertex(q.X, q.Y, SpectrumAnalysis.MaxIndex(q.Y)); double at = v.X, width = 0; p0 = v.Y; if (SpectrumAnalysis.Occupied(q.X, q.Y, 99, q.Rbw) is { } o && o.Bandwidth > 4 * q.Rbw) { (at, width) = (o.Center, o.Bandwidth); p0 = SpectrumAnalysis.BandPower(q.X, q.Y, o.Low - .1 * width, o.High + .1 * width, q.Rbw); } if (!(t.Carrier > 0)) f0 = at; double next = Math.Max(1e4, width > 0 ? 4 * width : span / 20); if (next > .6 * span) break; span = next;
            }
            if (t.CarrierBand > 0) { s.Sweep.Set(f0 - t.CarrierBand, f0 + t.CarrierBand); var q = Spectrum(s, stop); p0 = SpectrumAnalysis.BandPower(q.X, q.Y, f0 - t.CarrierBand / 2, f0 + t.CarrierBand / 2, q.Rbw); } if (double.IsFinite(t.CarrierLevel)) p0 = t.CarrierLevel; past++;
        }
        var parts = t.Parts(f0); if (parts.Count == 0) throw new CmuException("No range of the table is inside 100 kHz to 2.7 GHz."); var curves = new List<RangeCurve>(); foreach (var part in parts)
        {
            GoOn(stop); var r = t.Ranges[part.Range]; string what = $"{(r.Name.Length > 0 ? r.Name : $"Range {part.Range + 1}")}{(t.Mask ? part.Below ? ", below the carrier" : ", above the carrier" : "")}"; s.Sweep.Set(part.Start, part.Stop); (s.Sweep.AutoRbw, s.Sweep.Rbw, s.Sweep.Detector) = (false, Math.Max(part.Rbw, Cmu.SmallestRbw(s.Sweep.Span)), r.Detector); double took = s.Sweep.Seconds + .15; Tell(past / all, what); var q = Spectrum(s, stop, p => Tell((past + took * p.Done) / all, what)); past += took; state |= q.State;
            double Place(double f) => t.Mask ? Math.Abs(f - f0) : f; double floor = SpectrumAnalysis.Floor(q.Y); double[] y = new double[q.X.Length], lim = new double[q.X.Length], noise = new double[q.X.Length]; for (int i = 0; i < y.Length; i++) { double add = t.Add(q.X[i], p0); y[i] = q.Y[i] + add; noise[i] = floor + add; lim[i] = r.At(Place(q.X[i])); } var c = new RangeCurve(part, q.X, y, lim, q.Rbw, noise); curves.Add(c); ready?.Invoke(c);
        }
        return new(t.Copy(), t.NeedsCarrier ? f0 : double.NaN, p0, curves, RangeResult.Find(t, curves, each), s.Input.Level, state, DateTime.Now);
    }

    // ------------------------------------------------------------------ amplifier: AM/AM and AM/PM
    /// <summary>One record of the generator with 100 % amplitude modulation: the level goes through the whole range in every period.</summary>
    /// <param name="peak">The highest level that the envelope reaches, in dBm at the generator.</param>
    public (IqRecord Record, double Fm) AmRecord(MeasureSetup s, double f, double peak, double fm = 1000, CancellationToken stop = default)
    {
        s = Fixed(s); s.Signal = s.Signal.Copy(); s.Generator = s.Generator.Copy(); var g = s.Generator; (g.On, g.AuxOn, g.ListOn) = (true, false, false); (g.Frequency, g.Level) = (f, peak - AmPm.Above); (g.Modulation, g.ModFrequency, g.AmDepth) = (Modulation.Am, fm, 100); (g.Pulses, g.Hopping, g.ModFilter) = (false, false, 0); Generate(s); s.Signal.Trigger = new(); (s.Signal.Center, s.Signal.Samples, s.Signal.Delay, s.Signal.Filter, s.Signal.SwapIq) = (f, 32768, 0, "NYQ F200k", false); s.Input.RxPath = IqPath.Bypass; return (Signal(s, stop).Record, fm);
    }
}
