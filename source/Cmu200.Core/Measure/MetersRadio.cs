// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>What the tests of an FM radio need to know. Deviations and frequencies in Hz.</summary>
public sealed class RadioSetup
{
    public double Transmit { get; set; } = 145.5e6; public double Receive { get; set; } = 145.5e6; /// <summary>Highest deviation of the channel, and the deviation of the tests: 60 % of it.</summary>
    public double Highest { get; set; } = 5000; public double Deviation => .6 * Highest; public double Tone { get; set; } = 1000; public FmFilter Filter { get; set; } = FmFilter.Voice; /// <summary>The radio has pre-emphasis: 6 dB per octave.</summary>
    public bool Emphasis { get; set; } = true; public double Tau => Emphasis ? 750e-6 : 0; /// <summary>The highest voltage that may go to the microphone input.</summary>
    public double MostVolts { get; set; } = .5; public double StartVolts { get; set; } = .005;
    /// <summary>The filter of the audio analyzer that belongs to the filter of the transmitter test.</summary>
    public AudioInput Ear => new() { Filter = Filter == FmFilter.Wide ? 14 : 7, Weighting = Filter == FmFilter.Ccitt ? "CCI" : "OFF" };
    public static readonly double[] Tones = [300, 400, 500, 700, 1000, 1400, 2000, 2500, 3000, 3500];
}
/// <summary>One point of the test of a transmitter: x is the audio frequency or the microphone voltage, Deviation the peak deviation of the tone, Peak that of everything.</summary>
public readonly record struct DeviationPoint(double X, double Deviation, double Peak);
/// <summary>One point of the test of a receiver: level of the generator (dBm), SINAD in dB, voltage of the tone and of everything else.</summary>
public readonly record struct ReceiverPoint(double Level, double Sinad, double Signal, double Rest);
/// <summary>What one unwanted signal does: its distance (Hz) and how much stronger than the wanted signal it may be (dB). More = the generator could not go high enough.</summary>
public readonly record struct SelectivityPoint(double Offset, double Db, bool More);
/// <summary>Left and right output of a stereo receiver.</summary>
public readonly record struct StereoReading(AudioValues Left, AudioValues Right);

/// <summary>Tests of radios and of oscillators.</summary>
public sealed partial class Meters
{
    // ------------------------------------------------------------------ transmitter
    /// <summary>Power, frequency error, deviation and distortion of an FM transmitter.</summary>
    /// <param name="tone">0 = the strongest one is taken.</param>
    public FmReading Fm(MeasureSetup s, double frequency, FmFilter filter, double tau, double tone, int count, CancellationToken stop, int samples = 8192)
    {
        s.Signal = new() { Center = frequency, Filter = "NYQ F50K", Samples = samples }; var l = new List<FmReading>(); for (int i = 0; i < count; i++) { GoOn(stop); l.Add(FmAnalysis.Read(Signal(s, stop).Record, filter, tau, tone)); } return FmAnalysis.Mean(l);
    }
    /// <summary>Waits until the radio transmits: a signal that is steady and strong enough.</summary>
    public void Carrier(MeasureSetup s, double frequency, double seconds, CancellationToken stop)
    {
        s.Signal = new() { Center = frequency, Filter = "NYQ F50K", Samples = 512 }; var t = Stopwatch.StartNew(); double seen = -200; while (true)
        {
            GoOn(stop); try { var r = Signal(s, stop).Record; seen = IqAnalysis.Average(r); double weak = s.Input.Loss + (s.Input.Connector == "RF1" ? -25 : -40); if (seen > weak && Stability.Carrier(r).Noise < .5) { Rest(.4); return; } } catch (CmuException e) when (!e.Lost) { }
            if (t.Elapsed.TotalSeconds > seconds || c.IsSimulator && t.Elapsed.TotalSeconds > 2) throw new CmuException($"No transmitter was found within 25 kHz of {frequency / 1e6:0.####} MHz ({seen:0} dBm): check the channel and the transmit key."); Waits?.Invoke("Waiting for the transmitter: press the transmit key"); Rest(.1);
        }
    }
    /// <summary>The tone at the microphone input of the radio; 0 V = off.</summary>
    public void Microphone(double hz, double volts) { NeedAudio(); if (c.AudioOut(0, volts > 0, false, hz, volts) || volts <= 0) Rest(.3); }
    /// <summary>The voltage at the microphone input that gives this deviation.</summary>
    public double MicrophoneLevel(MeasureSetup s, RadioSetup r, double want, CancellationToken stop, Action<double>? done = null)
    {
        double v = r.StartVolts, before = 0, last = 0; for (int k = 0; k < 14; k++)
        {
            Microphone(r.Tone, v); var q = Fm(s, r.Transmit, FmFilter.Wide, 0, r.Tone, 1, stop); double d = q.ToneRms * Math.Sqrt(2); done?.Invoke(Math.Min(1, k / 8.0)); if (Math.Abs(d / want - 1) < .02) return v; if (v >= r.MostVolts && d < want) break;
            // the limiter of the radio: more voltage gives no more deviation
            if (before > 0 && v > 1.2 * before && d < 1.06 * last && d > .2 * want && d < want) throw new CmuException($"The deviation does not come above {d / 1000:0.00} kHz: the limiter of the radio, or another channel width."); bool slow = before > 0 && v > before && d < want && d < last * 1.15; (before, last) = (v, d); v = Math.Clamp(v * (d < .05 * want ? 4 : Math.Clamp(want / d, slow ? 2 : .1, 4)), 1e-5, r.MostVolts);
        }
        throw new CmuException(last < 50 ? "The tone does not modulate the transmitter: check the connection from AF OUT to the microphone input." : $"With {r.MostVolts * 1000:0.#} mV at the microphone input the deviation is only {last / 1000:0.00} kHz.");
    }
    /// <summary>The deviation against the audio frequency, with the same voltage at the microphone input.</summary>
    public List<DeviationPoint> MicrophoneResponse(MeasureSetup s, RadioSetup r, double volts, IReadOnlyList<double> tones, Action<List<DeviationPoint>> show, CancellationToken stop) { var l = new List<DeviationPoint>(); foreach (double f in tones) { Microphone(f, volts); var q = Fm(s, r.Transmit, FmFilter.Wide, 0, f, 1, stop); l.Add(new(f, q.ToneRms * Math.Sqrt(2), q.Peak)); show([.. l]); } return l; }
    /// <summary>The deviation against the voltage at the microphone input: here the limiter shows itself.</summary>
    public List<DeviationPoint> MicrophoneSweep(MeasureSetup s, RadioSetup r, IReadOnlyList<double> volts, Action<List<DeviationPoint>> show, CancellationToken stop) { var l = new List<DeviationPoint>(); foreach (double v in volts) { Microphone(r.Tone, v); var q = Fm(s, r.Transmit, FmFilter.Wide, 0, r.Tone, 1, stop); l.Add(new(v, q.ToneRms * Math.Sqrt(2), q.Peak)); show([.. l]); } return l; }

    // ------------------------------------------------------------------ receiver
    /// <summary>The generator with FM. Deviation 0 = only the carrier; the unit stays in the mode FM, so nothing has to settle again.</summary>
    public void Send(MeasureSetup s, double frequency, double level, double deviation, double tone)
    {
        var g = s.Generator; bool change = !g.On || g.Modulation != Modulation.Fm || g.FmDeviation != deviation || g.FmFrequency != tone; g.On = true; g.AuxOn = g.ListOn = g.Pulses = g.Hopping = false; g.Modulation = Modulation.Fm; (g.FmDeviation, g.FmFrequency, g.Frequency, g.Level) = (deviation, tone, frequency, Math.Round(level, 1)); g.ModFilter = 0; Generate(s); Rest(change ? .35 : .2);
    }
    /// <summary>The loudspeaker of the radio, at AF IN.</summary>
    public AudioValues Ear(AudioInput a, double tone, int n = 0) { NeedAudio(); c.AudioIn(n, a, tone, tone, Math.Clamp(tone / 5, 50, 1000), true); return c.ReadAudio(n); }
    private AudioValues Ears(AudioInput a, double tone, int count, CancellationToken stop) { var l = new List<AudioValues>(); for (int i = 0; i < count; i++) { GoOn(stop); l.Add(Ear(a, tone)); } double P(Func<AudioValues, double> f) => Math.Sqrt(l.Average(q => f(q) * f(q))); return l[^1] with { Rms = P(q => q.Rms), RmsBand = P(q => q.RmsBand), Sinad = -10 * Math.Log10(l.Average(q => Math.Pow(10, -q.Sinad / 10))) }; }
    /// <summary>One point of the receiver at this level.</summary>
    public ReceiverPoint Receive(MeasureSetup s, RadioSetup r, double level, int count, CancellationToken stop) { Send(s, r.Receive, level, r.Deviation, r.Tone); var a = Ears(r.Ear, r.Tone, count, stop); double rest = a.Rms * Math.Pow(10, -a.Sinad / 20); return new(level, a.Sinad, Math.Sqrt(Math.Max(0, a.Rms * a.Rms - rest * rest)), rest); }
    /// <summary>Is the tone there with a strong signal? Otherwise nothing is connected, or the radio is on another channel.</summary>
    public ReceiverPoint Hears(MeasureSetup s, RadioSetup r, double level, CancellationToken stop) { var p = Receive(s, r, level, 2, stop); if (p.Sinad < 15 || double.IsNaN(p.Sinad)) throw new CmuException($"The tone of the radio does not arrive at AF IN (SINAD {p.Sinad:0.0} dB at {level:0} dBm): check the channel, the volume, the squelch and the connection."); return p; }
    /// <summary>The level where the SINAD is <paramref name="want"/> dB, and all points that were measured on the way.</summary>
    public (double Level, List<ReceiverPoint> Points) Sensitivity(MeasureSetup s, RadioSetup r, double from, double lowest, double want, Action<List<ReceiverPoint>> show, CancellationToken stop)
    {
        var l = new List<ReceiverPoint>(); ReceiverPoint At(double level, int count) { var p = Receive(s, r, level, count, stop); l.Add(p); l.Sort((a, b) => a.Level.CompareTo(b.Level)); show([.. l]); return p; }
        double hi = from, lo = double.NaN; for (double v = from; ; v -= hi > -90 ? 10 : 5) { v = Math.Max(v, lowest); var p = At(v, 1); if (p.Sinad >= want) { hi = v; if (v <= lowest) return (double.NaN, l); continue; } lo = v; break; }
        while (hi - lo > .6) { double v = Math.Round((hi + lo) / 2, 1); if (At(v, hi - lo > 3 ? 1 : 3).Sinad >= want) hi = v; else lo = v; } return (Between(l, want), l);
    }
    /// <summary>The level where the SINAD crosses a value, from a straight line through the points beside it.</summary>
    private static double Between(List<ReceiverPoint> l, double want) { var near = l.Where(p => Math.Abs(p.Sinad - want) < 5).ToArray(); if (near.Length < 3) { int k = l.FindIndex(p => p.Sinad >= want); if (k <= 0) return l[Math.Max(k, 0)].Level; var (a, b) = (l[k - 1], l[k]); return a.Level + (want - a.Sinad) / (b.Sinad - a.Sinad) * (b.Level - a.Level); } double mx = near.Average(p => p.Sinad), my = near.Average(p => p.Level), d = near.Sum(p => (p.Sinad - mx) * (p.Sinad - mx)); return d < 1e-9 ? my : my + near.Sum(p => (p.Sinad - mx) * (p.Level - my)) / d * (want - mx); }
    /// <summary>The voltage of the tone at the loudspeaker against its frequency. The other tones have the same deviation.</summary>
    public List<DeviationPoint> EarResponse(MeasureSetup s, RadioSetup r, double level, IReadOnlyList<double> tones, Action<List<DeviationPoint>> show, CancellationToken stop) { var l = new List<DeviationPoint>(); var a = new AudioInput { Filter = 17 }; foreach (double f in tones) { GoOn(stop); Send(s, r.Receive, level, r.Deviation / 3, f); var q = Ear(a, f); l.Add(new(f, q.RmsBand, q.Rms)); show([.. l]); } return l; }
    /// <summary>The levels where the squelch opens and closes. <paramref name="open"/> is the voltage of the tone with an open squelch.</summary>
    public (double Opens, double Closes) Squelch(MeasureSetup s, RadioSetup r, double from, double to, double open, Action<double> done, CancellationToken stop)
    {
        bool Open(double level) { GoOn(stop); Send(s, r.Receive, level, r.Deviation, r.Tone); Rest(.35); return Ear(r.Ear, r.Tone).RmsBand > .3 * open; } double up = double.NaN; if (Open(from)) throw new CmuException($"The squelch is already open at {from:0} dBm. Close it with its setting, and measure again."); double span = Math.Max(1, to - from); for (double v = from + 2; v <= to; v += 2) { done((v - from) / span * .7); if (Open(v)) { up = v; break; } } if (double.IsNaN(up)) throw new CmuException($"The squelch stays closed up to {to:0} dBm.");
        Open(from); for (double v = up - 2; v <= up + .1; v += .5) if (Open(v)) { up = v; break; } double down = up; for (double v = up - .5; v > from; v -= .5) { done(.75 + .25 * Math.Min(1, (up - v) / 10)); if (!Open(v)) break; down = v; } return (up, down);
    }

    // ------------------------------------------------------------------ selectivity
    // noise beside the carrier, measured at 433.5 MHz from RF 3 OUT to RF 2 (generator and receiver together), in dBc/Hz
    private static readonly double[] NoiseAt = [3.7, 4.1, 4.4, 4.7, 5, 5.3, 5.7, 5.95], Noise1 = [-98, -100, -99, -97, -101, -108, -121, -125], Noise2 = [-96, -100, -101, -100, -104, -112, -128, -132];
    /// <summary>The noise of the generators themselves in dBc/Hz at a distance from the carrier.</summary>
    public static double OwnNoise(bool second, double offset) => SpectrumAnalysis.Interpolate(NoiseAt, second ? Noise2 : Noise1, Math.Clamp(Math.Log10(Math.Max(1, Math.Abs(offset))), NoiseAt[0], NoiseAt[^1]));
    /// <summary>The best selectivity that can be measured: from there the noise of the generator itself falls into the channel. 9 dB = the distance between a signal that is just good enough and the noise of the receiver.</summary>
    public static double OwnLimit(bool second, double offset, double highest) => -OwnNoise(second, offset) - 10 * Math.Log10(highest > 3000 ? 12e3 : 8e3) - 9;
    /// <summary>The noise of the receiver at AF IN with these carriers without modulation; NaN level = that generator is off.</summary>
    private double Quiet(MeasureSetup s, RadioSetup r, double wanted, double offset, double unwanted, int count, CancellationToken stop)
    {
        var g = s.Generator; g.ListOn = g.Pulses = g.Hopping = false; g.Modulation = Modulation.Off; g.On = !double.IsNaN(wanted); if (g.On) (g.Frequency, g.Level) = (r.Receive, Math.Round(wanted, 1)); bool was = g.AuxOn; g.AuxOn = !double.IsNaN(unwanted); (g.AuxOutput, g.AuxLoss) = (g.Output, g.Loss); if (g.AuxOn) (g.AuxFrequency, g.AuxLevel) = (r.Receive + offset, Math.Round(unwanted)); Generate(s); Rest(was != g.AuxOn ? .4 : .2);
        double p = 0; for (int i = 0; i < count; i++) { GoOn(stop); double v = Ear(r.Ear, r.Tone).Rms; p += v * v; } return Math.Sqrt(p / count);
    }
    /// <summary>The level where the noise is <paramref name="quiet"/> dB lower than without a signal.</summary>
    public (double Level, double Open) Quieting(MeasureSetup s, RadioSetup r, double from, double lowest, double quiet, Action<double> done, CancellationToken stop)
    {
        double open = Quiet(s, r, double.NaN, 0, double.NaN, 4, stop); if (open < 1e-3) throw new CmuException($"There is no noise at AF IN without a signal ({open * 1000:0.00} mV): open the squelch and raise the volume."); double Db(double level, int n) => 20 * Math.Log10(open / Quiet(s, r, level, 0, double.NaN, n, stop)); if (Db(from, 2) is var strong && strong < quiet + 3) throw new CmuException($"A signal of {from:0} dBm makes the noise only {strong:0.0} dB lower: check the channel and the connection.");
        double hi = from, lo = lowest; int k = 0; while (hi - lo > .4) { double v = Math.Round((hi + lo) / 2, 1); if (Db(v, hi - lo > 5 ? 1 : 4) >= quiet) hi = v; else lo = v; done(Math.Min(1, ++k / 9.0)); } return ((hi + lo) / 2, open);
    }
    /// <summary>How strong a signal beside the channel may be. The wanted signal is 3 dB stronger than for the quieting; the unwanted one is raised until the noise is as high as before these 3 dB.</summary>
    public SelectivityPoint Beside(MeasureSetup s, RadioSetup r, double level, double open, double quiet, double offset, double highest, CancellationToken stop, double lowest = -200)
    {
        double limit = open * Math.Pow(10, -quiet / 20); bool Bad(double unwanted, int n) => Quiet(s, r, level + 3, offset, unwanted, n, stop) > limit; double least = Math.Ceiling(lowest), lo = Math.Max(least, Math.Round(level)), hi = Math.Round(highest); if (!Bad(hi, 2)) return new(offset, hi - level, true); if (Bad(lo, 2)) { if (lo <= least) throw new CmuException($"The lowest level of generator 2 ({lo:0} dBm at the receiver) disturbs the reception at {offset / 1000:0.#} kHz already: use a larger attenuator."); lo = Math.Max(least, lo - 25); } while (hi - lo > 1.1) { double v = Math.Round((hi + lo) / 2); if (Bad(v, hi - lo > 8 ? 1 : 4)) hi = v; else lo = v; } return new(offset, (hi + lo) / 2 - level, false);
    }
    /// <summary>The same with one generator: how much stronger a signal at this distance must be to be heard as well as on the channel (SINAD).</summary>
    public SelectivityPoint Alone(MeasureSetup s, RadioSetup r, double level, double want, double offset, double highest, CancellationToken stop, double lowest = -200)
    {
        var there = new RadioSetup { Receive = r.Receive + offset, Highest = r.Highest, Tone = r.Tone, Filter = r.Filter }; double At(double v, int n) => Receive(s, there, v, n, stop).Sinad; double lo = Math.Max(lowest, level - 5), hi = highest; if (At(hi, 2) < want) { /* too weak, or the noise of the generator itself falls into the channel: then a lower level is not better */ hi = Math.Min(hi, level + OwnLimit(false, offset, r.Highest)); if (At(hi, 2) < want) return new(offset, hi - level, true); } while (hi - lo > .8) { double v = Math.Round((hi + lo) / 2, 1); if (At(v, hi - lo > 8 ? 1 : 3) >= want) hi = v; else lo = v; } return new(offset, (hi + lo) / 2 - level, false);
    }

    // ------------------------------------------------------------------ stereo receiver
    /// <summary>Both outputs of a broadcast receiver. <paramref name="mapping"/>: MONO, LEFT or RIGHt; pilot 0 = mono transmission.</summary>
    public StereoReading Stereo(MeasureSetup s, double frequency, double level, string mapping, double tone, double deviation, double pilot, AudioInput a, int count, CancellationToken stop, double listen = 0)
    {
        var g = s.Generator; bool change = !g.On || g.Modulation != Modulation.FmStereo || g.AudioMapping != mapping || g.AudioFrequency != tone || g.AudioDeviation != deviation || g.PilotDeviation != pilot || g.Frequency != frequency; g.On = true; g.AuxOn = g.ListOn = g.Pulses = g.Hopping = false; g.Modulation = Modulation.FmStereo; (g.AudioMapping, g.AudioFrequency, g.AudioDeviation, g.PilotDeviation, g.Frequency, g.Level) = (mapping, tone, deviation, pilot, frequency, Math.Round(level, 1)); g.ModFilter = 0; Generate(s); Rest(change ? .7 : .3);
        double f = listen > 0 ? listen : tone; AudioValues Mean(int n) { var l = new List<AudioValues>(); for (int i = 0; i < count; i++) { GoOn(stop); l.Add(Ear(a, f, n)); } double P(Func<AudioValues, double> q) => Math.Sqrt(l.Average(v => q(v) * q(v))); return l[^1] with { Rms = P(v => v.Rms), RmsBand = P(v => v.RmsBand), Sinad = -10 * Math.Log10(l.Average(v => Math.Pow(10, -v.Sinad / 10))) }; } return new(Mean(0), Mean(1));
    }

    // ------------------------------------------------------------------ oscillator
    /// <summary>
    /// The frequency of an oscillator against time. The receiver is tuned to within 1 Hz of the carrier, and the phase is followed from record to record. <paramref name="show"/> gets the track after every record.
    /// </summary>
    /// <param name="wide">How far the carrier may be from the nominal frequency at the start.</param>
    public ClockTrack Clock(MeasureSetup s, double nominal, double seconds, Action<ClockTrack, double> show, CancellationToken stop)
    {
        s.Signal = new() { Center = nominal, Filter = "NYQ F50K", Samples = 2048 }; var first = Signal(s, stop); var (off, _, bad) = Stability.Carrier(first.Record); double power = IqAnalysis.Average(first.Record); if (bad > .15 || Math.Abs(off) > 24000) throw new CmuException($"No steady carrier was found within 25 kHz of the frequency ({power:0} dBm). Check the frequency and the connection.");
        double tuned = Math.Round(nominal + off); s.Signal.Center = tuned; s.Signal.Samples = 512; bool auto = s.Input.AutoLevel; var level = Signal(s, stop).Level; if (auto) { (s.Input.AutoLevel, s.Input.Level) = (false, level); } var track = new ClockTrack(nominal); var clock = Stopwatch.StartNew(); double pause = Math.Max(0, seconds / 40000 - .04); bool broken = false; double wasOff = double.NaN; int lost = 0; try
        {
            while (clock.Elapsed.TotalSeconds is var at && at < seconds)
            {
                GoOn(stop); IqRecord rec; try { rec = Signal(s, stop).Record; } catch (CmuException e) when (!e.Lost && ++lost < 20) { broken = true; continue; } double end = clock.Elapsed.TotalSeconds; var (o, p, noise) = Stability.Carrier(rec); if (noise > .15) { if (++lost > 50) throw new CmuException("The carrier disappeared."); broken = true; continue; } lost = 0; track.Add((at + end) / 2, tuned, o, p, broken); broken = false; show(track, IqAnalysis.Average(rec)); wasOff = double.IsNaN(wasOff) ? o : .8 * wasOff + .2 * o;
                // the oscillator went away: the receiver follows it, and its phase starts again
                if (Math.Abs(wasOff) > 4) { tuned = Math.Round(tuned + wasOff); s.Signal.Center = tuned; wasOff = double.NaN; broken = true; } if (pause > 0) { if (stop.WaitHandle.WaitOne((int)(1000 * pause))) GoOn(stop); }
            }
        }
        catch (OperationCanceledException) when (track.Points.Count > 10 && stop.IsCancellationRequested) { /* what was measured until now is a result too */ } finally { s.Input.AutoLevel = auto; } return track;
    }
}
