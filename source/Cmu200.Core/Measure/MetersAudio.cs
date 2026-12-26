// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>The measurements with the audio generator and analyzer (option B41).</summary>
public sealed partial class Meters
{
    /// <summary>The two outputs and the two inputs.</summary>
    public static readonly string[] AudioOutputNames = ["AF OUT", "AUX 2"], AudioInputNames = ["AF IN", "AUX 1"];
    private void NeedAudio() { if (!c.AudioReady) throw new CmuException(c.Info.AudioProblem.Length > 0 ? c.Info.AudioProblem : "This unit does not have the audio generator and analyzer (option B41)."); }
    /// <summary>Takes over what the outputs of the unit do now. An output that is off keeps the settings of the program.</summary>
    public AudioSettings ReadAudio(AudioSettings now) { var a = now.Copy(); for (int n = 0; n < 2; n++) { var o = a.Ch[n].Out; o.On = false; if (!c.AudioReady) continue; var (on, dc, f, v) = c.AudioNow(n); if (!on) continue; bool mine = now.Ch[n].Out is { On: true } was && was.IsDc == dc && (was.Source is not (AudioSource.Dc or AudioSource.Tone) || Math.Abs(was.UsedVolts - v) < 1e-3 * Math.Max(.01, Math.Abs(v)) + 6e-6 && (dc || Math.Abs(was.UsedFrequency - f) < .6)); o.On = true; if (mine) continue; /* still the signal of this program, also when it follows a measured level */ o.Source = dc ? AudioSource.Dc : AudioSource.Tone; o.Frequency = f; if (dc) o.Volts = v; else o.Level = v; } return a; }
    /// <summary>Gives both outputs what their settings say.</summary>
    /// <returns>Did one of them change?</returns>
    public bool AudioOutputs(MeasureSetup s) { bool any = false; if (c.AudioReady) for (int n = 0; n < 2; n++) { var o = s.Audio.Ch[n].Out; any |= c.AudioOut(n, o.On, o.IsDc, o.UsedFrequency, o.UsedVolts); } return any; }
    private void Rest(double seconds) { if (!c.IsSimulator && seconds > 0) Thread.Sleep((int)(1000 * seconds)); }
    /// <summary>The tone at an input: from its output, or the modulation of the RF generator when a receiver is measured; otherwise the frequency that the user gave.</summary>
    private static (double F, bool Known) ToneAt(MeasureSetup s, int n)
    {
        var a = (s.Audio.Ch[n].Out, In: s.Audio.InOf(n)); if (!a.In.ToneFromOutput) return (a.In.Tone, false); if (a.Out.On && !a.Out.IsDc) return (a.Out.UsedFrequency, true); var g = s.Generator; return g.Modulation switch { Modulation.Fm when g.On => (g.FmFrequency, false), Modulation.Am or Modulation.Dsb or Modulation.Ssb when g.On => (Math.Abs(g.ModFrequency), false), Modulation.FmStereo when g.On => (g.AudioFrequency, false), _ => (a.In.Tone, false) };
    }
    private void Analyzer(MeasureSetup s, int n, double tone, bool known) { var i = s.Audio.InOf(n); c.AudioIn(n, i, tone, i.BandAtTone ? tone : i.BandCenter, i.BandWidth, known); }
    /// <summary>All values of the inputs that are switched on.</summary>
    public AudioReading Audio(MeasureSetup s)
    {
        NeedAudio(); c.Clean(); var v = new AudioValues?[2]; if (!s.Audio.Ch[0].In.On && !s.Audio.Ch[1].In.On) throw new CmuException("Both audio inputs are switched off: switch on AF IN or AUX 1."); Doing?.Invoke(new("Reading " + string.Join(" and ", AudioInputNames.Where((_, n) => s.Audio.Ch[n].In.On)), 0, 1, 0)); if (AudioOutputs(s)) Rest(.4); for (int n = 0; n < 2; n++) if (s.Audio.Ch[n].In.On) { var (f, known) = ToneAt(s, n); Analyzer(s, n, f, known); if (c.Error() is { } e) throw new CmuException($"{(n == 0 ? "AF IN" : "AUX 1")}: {e}"); v[n] = c.ReadAudio(n); } return new(DateTime.Now, v[0], v[1]);
    }
    /// <summary>An output that a measurement does not use goes on with its own signal.</summary>
    private void Others(MeasureSetup s) { for (int n = 0; n < 2; n++) if (!s.Audio.Uses(n)) { var o = s.Audio.Ch[n].Out; c.AudioOut(n, o.On, o.IsDc, o.UsedFrequency, o.UsedVolts); } }
    public MultitoneData Multitone(MeasureSetup s)
    {
        NeedAudio(); Others(s); var db = new double[]?[2]; var volts = new double[]?[2]; var state = new ToneState[2]; int all = Enumerable.Range(0, 2).Count(s.Audio.Uses), k = 0; for (int n = 0; n < 2; n++) if (s.Audio.Uses(n))
        {
            var h = s.Audio.Of(n); Doing?.Invoke(new($"{h.Tones.Count(t => t.On)} tones: {AudioOutputNames[n]} to {AudioInputNames[n]}", (double)k / all, (double)++k / all, .7 * all)); if (h.Reference > 0 && !h.Tones[h.Reference - 1].On) throw new CmuException($"Multitone: 0 dB is tone {h.Reference}, but this tone is switched off. Switch it on, or choose something else for 0 dB."); double[] r = c.ReadTones(n, h); volts[n] = [.. r.Select(v => Math.Pow(10, v / 20))]; state[n] = AudioSignal.Judge(r);
            if (state[n] == ToneState.Good) db[n] = [.. r.Select((v, i) => v - (h.Reference > 0 ? r[h.Reference - 1] : 20 * Math.Log10(h.Reference == 0 ? h.ReferenceLevel : h.ToneVolts(i))))];
        }
        return new(DateTime.Now, db, volts, state, s.Audio);
    }
    /// <summary>One tone at an output, measured at its input.</summary>
    private AudioValues Tone(MeasureSetup s, int n, double f, double volts, double extra = 0) { bool on = c.AudioOut(n, true, false, f, volts); c.AudioIn(n, s.Audio.InOf(n), f, f, 100, true); if (c.Error() is { } e) throw new CmuException($"{(n == 0 ? "AF IN" : "AUX 1")}: {e}"); if (on) Rest(.4 + extra); return c.ReadAudio(n); }
    /// <summary>First the tone itself: the unit gives only ratios for the harmonics, which look like results when no tone arrives.</summary>
    public HarmonicData AudioHarmonics(MeasureSetup s)
    {
        NeedAudio(); Others(s); var r = new double[]?[2]; double[] t = [double.NaN, double.NaN]; var tone = new AudioValues?[2]; var state = new ToneState[2]; int all = Enumerable.Range(0, 2).Count(s.Audio.Uses), k = 0; void Now(string what, double a, double b) => Doing?.Invoke(new(what, (k + a) / all, (k + b) / all, 1.6 * all));
        for (int n = 0; n < 2; n++) if (s.Audio.Uses(n)) { var h = s.Audio.Of(n); Now($"The tone at {AudioInputNames[n]}", 0, .45); var v = Tone(s, n, h.HarmonicFrequency, h.HarmonicLevel); tone[n] = v; state[n] = AudioSignal.Judge(v, h.HarmonicLevel); if (state[n] != ToneState.None) { Now($"Its harmonics at {AudioInputNames[n]}", .45, 1); (r[n], t[n]) = c.ReadHarmonics(n, h); } k++; } return new(DateTime.Now, r, t, tone, state, s.Audio);
    }
    /// <summary>The frequencies of the test with a cable: when the audio part of the unit is out of step, only multiples of 375 Hz are clean.</summary>
    public static readonly double[] LoopFrequencies = [100, 375, 700, 1000, 1125, 1234, 3000, 7000, 10000, 15000, 20000];
    /// <summary>Measures tones over a cable from AF OUT to AF IN (0) or from AUX 2 to AUX 1 (1).</summary>
    public AudioLoopData AudioLoop(int n, CancellationToken stop, Action<AudioLoopData>? part = null)
    {
        NeedAudio(); var s = new MeasureSetup(); s.Audio.Ch[n].In.Filter = 16; var d = new AudioLoopData(n, []); foreach (double f in LoopFrequencies) { stop.ThrowIfCancellationRequested(); d.Points.Add((f, Tone(s, n, f, AudioLoopData.Volts, f < 300 ? .2 : 0))); part?.Invoke(d); if (d.Points.Count == 1 && d.State == ToneState.None) break; } c.AudioOut(n, false, false, 1000, AudioLoopData.Volts); return d;
    }
    /// <summary>The same as a self-test with lines and a judgment.</summary>
    public UnitTestResult AudioTest(UnitTest t, CancellationToken stop, Action<UnitTestResult, double>? part = null)
    {
        int n = t == UnitTest.Audio[1] ? 1 : 0; string input = n == 0 ? "AF IN" : "AUX 1"; var clock = System.Diagnostics.Stopwatch.StartNew(); var r = new UnitTestResult(t) { State = UnitTestState.Running }; void Take(AudioLoopData d) { r.Seconds = clock.Elapsed.TotalSeconds; r.Lines = [.. d.Points.SelectMany(p => new UnitTestLine[] { new($"{p.F:0} Hz: level at {input}", $"{p.V.Rms:0.0000} V", $"{AudioLoopData.Volts * (1 - AudioLoopData.MostDifference / 100):0.000} to {AudioLoopData.Volts * (1 + AudioLoopData.MostDifference / 100):0.000} V", Math.Abs(p.V.Rms / AudioLoopData.Volts - 1) * 100 < AudioLoopData.MostDifference), new($"{p.F:0} Hz: distortion and noise", double.IsNaN(p.V.ThdN) ? "–" : $"{p.V.ThdN:0.000} %", $"below {AudioLoopData.MostDistortion:0} %", p.V.ThdN < AudioLoopData.MostDistortion) })]; }
        try { var d = AudioLoop(n, stop, q => { Take(q); part?.Invoke(r, (double)q.Points.Count / LoopFrequencies.Length); }); Take(d); r.State = d.AllGood ? UnitTestState.Passed : UnitTestState.Failed; r.Remark = d.State == ToneState.None ? $"No tone arrives at {input}: is the cable connected?" : d.OutOfStep ? "The audio part is out of step: only tones at multiples of 375 Hz are clean. Switch the unit off and on again, then repeat this test. It is no fault of a board when the test is good after that" : !d.AllGood && d.Points.All(p => p.V.ThdN < AudioLoopData.MostDistortion) ? "The tones are clean, but their level is not the same as at the output: is there only a cable, with nothing else connected to it?" : ""; } catch (OperationCanceledException) { c.AudioOut(n, false, false, 1000, AudioLoopData.Volts); r.State = UnitTestState.Stopped; } r.Seconds = clock.Elapsed.TotalSeconds; return r;
    }
    private static string Shown(AudioSweepKind k, double x) => k switch { AudioSweepKind.RfLevel => FormattableString.Invariant($"{x:0.0} dBm"), AudioSweepKind.Level => x < 1e-3 ? FormattableString.Invariant($"{x * 1e6:0} µV") : x < 1 ? FormattableString.Invariant($"{x * 1e3:0.##} mV") : FormattableString.Invariant($"{x:0.###} V"), _ => x < 1000 ? FormattableString.Invariant($"{x:0.#} Hz") : FormattableString.Invariant($"{x / 1000:0.##} kHz") };
    /// <summary>Steps the frequency or the level of the audio outputs, or the level of the RF generator, and measures the inputs in every point.</summary>
    public void AudioSweep(MeasureSetup s, AudioSweepData d, CancellationToken stop, Action progress)
    {
        NeedAudio(); Others(s); var w = s.Audio.Sweep; bool rf = w.Kind == AudioSweepKind.RfLevel; int n = d.X.Length; for (int k = 0; k < 2; k++) (d.V[k], d.Out[k]) = (new AudioValues?[s.Audio.Uses(k) ? n : 0], [.. Enumerable.Repeat(double.NaN, n)]); var g = s.Generator; if (rf) { s.Generator = g = g.Copy(); (g.On, g.ListOn) = (true, false); g.Level = d.X[0]; if (g.Modulation == Modulation.Off) throw new CmuException("The RF generator has no modulation: choose AM or FM on the page Generator, so the receiver gives a tone."); AudioOutputs(s); Generate(s); }
        double[] fWas = [double.NaN, double.NaN], vWas = [double.NaN, double.NaN]; double gone = 0; double[] times = s.Audio.SweepTimes(); double total = times.Sum(); for (int i = 0; i < n; i++)
        {
            stop.ThrowIfCancellationRequested(); if (Ending) throw new OperationCanceledException(); double x = d.X[i], settle = 0; if (times.Length == n) { Doing?.Invoke(new($"Point {i + 1} of {n}: {Shown(w.Kind, x)}", gone / total, (gone + times[i]) / total, total)); gone += times[i]; } if (rf) c.Generator(F(s, g.Frequency), Math.Round(Drive(s, g.Frequency, x), 2));
            for (int k = 0; k < 2; k++) if (s.Audio.Uses(k)) { double f = w.Kind == AudioSweepKind.Frequency ? x : s.Audio.SweepTone(k), v = w.Kind == AudioSweepKind.Level ? x : s.Audio.SweepLevel(k); if (!rf) { c.AudioOut(k, true, false, f, v); d.Out[k][i] = v; settle = Math.Max(settle, AudioSignal.SettleTime(f, v, fWas[k], vWas[k])); (fWas[k], vWas[k]) = (f, v); } double tone = rf ? ToneAt(s, k).F : f; var q = s.Audio.InOf(k); c.AudioIn(k, q, tone, tone, Math.Clamp(tone / 4, 10, 1000), !rf); } if (i == 0 && c.Error() is { } e) throw new CmuException("Audio sweep: " + e); Rest(w.Settle + (rf ? i == 0 ? .4 : .15 : settle)); for (int k = 0; k < 2; k++) if (s.Audio.Uses(k)) d.V[k][i] = c.ReadAudio(k);
            d.Done = i + 1; d.Complete = i == n - 1; progress();
        }
    }
}
