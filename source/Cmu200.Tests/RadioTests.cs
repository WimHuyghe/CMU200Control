// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Comm;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

/// <summary>FM measurements, oscillator stability and sound from a record.</summary>
public class RadioTests
{
    /// <summary>An FM signal: deviation and tone in Hz, second harmonic in the modulation in %, noise in the I/Q samples.</summary>
    private static IqRecord Fm(double dev, double tone, double offset = 0, double second = 0, double noise = 0, int n = 8192, double fs = 200e3, double dbm = -20)
    {
        var r = new Random(3); double g() => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); double a = Math.Sqrt(Math.Pow(10, dbm / 10) * 50 / 1e3), ph = .4; double[] i = new double[n], q = new double[n]; for (int k = 0; k < n; k++) { double t = k / fs; ph += 2 * Math.PI * (offset + dev * (Math.Sin(2 * Math.PI * tone * t) + second / 100 * Math.Sin(4 * Math.PI * tone * t))) / fs; i[k] = a * (Math.Cos(ph) + noise * g()); q[k] = a * (Math.Sin(ph) + noise * g()); } return new(i, q, fs, 50e3, 145.5e6, DateTime.Now);
    }
    [Theory, InlineData(3000, 1000, 0), InlineData(2500, 1000, 420), InlineData(5000, 400, -1300), InlineData(1500, 2700, 75)] public void Deviation_and_offset(double dev, double tone, double offset)
    {
        var m = FmAnalysis.Read(Fm(dev, tone, offset), FmFilter.Wide); Assert.Equal(dev, m.Peak, dev * .01); Assert.Equal(offset, m.Offset, 3.0); Assert.Equal(tone, m.Tone, tone * .003); Assert.Equal(dev / Math.Sqrt(2), m.Rms, dev * .01); Assert.Equal(-20, m.Power, .05); Assert.True(m.Sinad > 50, $"{m.Sinad}"); Assert.True(m.Distortion < .3, $"{m.Distortion}");
    }
    [Fact] public void Distortion_and_sinad() { var m = FmAnalysis.Read(Fm(3000, 1000, 0, 5), FmFilter.Wide); Assert.Equal(5, m.Distortion, .1); Assert.Equal(20 * Math.Log10(Math.Sqrt(1 + .0025) / .05), m.Sinad, .2); }
    [Fact] public void The_telephone_filter()
    {
        Assert.Equal(1, FmAnalysis.Weight(FmFilter.Ccitt, 800), .001); Assert.Equal(1.122, FmAnalysis.Weight(FmFilter.Ccitt, 1000), .002); Assert.Equal(-41, 20 * Math.Log10(FmAnalysis.Weight(FmFilter.Ccitt, 100)), .1); Assert.Equal(-15, 20 * Math.Log10(FmAnalysis.Weight(FmFilter.Ccitt, 4000)), .1); Assert.Equal(1, FmAnalysis.DeEmphasis(750e-6, 1000), 1e-9); Assert.Equal(.5, FmAnalysis.DeEmphasis(750e-6, 2000), .02);
        // hum far below the voice band hardly counts
        var a = FmAnalysis.Read(Fm(100, 100, n: 32768), FmFilter.Ccitt, 0, 1000); Assert.True(a.Rms < 1.5, $"{a.Rms}");
    }
    [Fact] public void Noise_gives_the_sinad_of_theory()
    {
        // white phase noise: the noise of the frequency grows with f, so in 300-3000 Hz it can be calculated
        double s = .03; var l = Enumerable.Range(0, 1).Select(_ => FmAnalysis.Read(Fm(3000, 1000, 0, 0, s, 65536), FmFilter.Voice)).ToList(); double fs = 200e3, dens = 2 * s * s / fs, want = Math.Sqrt(dens * (Math.Pow(3000, 3) - Math.Pow(300, 3)) / 3); double have = Math.Sqrt(Math.Pow(l[0].Rms, 2) / Math.Pow(10, l[0].Sinad / 10)); Assert.Equal(1, have / want, .15);
    }
    [Fact] public void The_carrier_of_a_record()
    {
        foreach (double f in new[] { 0.0, .37, -212.4, 3127.77 }) { var (o, p, noise) = Stability.Carrier(Fm(0, 1000, f, n: 1024)); Assert.Equal(f, o, .02); double mid = (.4 / (2 * Math.PI) + f * 1024 / 200e3 / 2) % 1, d = p - mid; Assert.Equal(0, d - Math.Round(d), .01); Assert.True(noise < 1e-3); }
    }
    [Fact] public void Frequency_from_the_phase_between_records()
    {
        // 10 MHz + 0.05 Hz, received with a receiver that is 0.3 Hz too high, times that are not equal
        var t = new ClockTrack(10e6); var r = new Random(2); double at = 0; for (int i = 0; i < 400; i++) { double off = .05 - .3; t.Add(at, 10e6 + .3, off + .4 * (r.NextDouble() - .5), off * at + .2 + .001 * (r.NextDouble() - .5)); at += .1 + .05 * r.NextDouble(); }
        Assert.Equal(0, t.Jumps); Assert.Equal(5e-9, t.Points[^1].Phase / t.Points[^1].Time, 2e-11); Assert.Equal(5e-9, t.Points.Skip(5).Average(p => p.Error), 5e-11);
    }
    [Fact] public void Allan_deviation_of_white_frequency_noise()
    {
        // white frequency noise of 1e-9 per second falls with the root of the time
        var r = new Random(7); double g() => Math.Sqrt(-2 * Math.Log(1 - r.NextDouble())) * Math.Cos(2 * Math.PI * r.NextDouble()); var x = new double[20000]; for (int i = 1; i < x.Length; i++) x[i] = x[i - 1] + 1e-9 * g(); var (t, d) = Stability.Allan(x, 1); Assert.Equal(1, t[0], .01); Assert.Equal(1e-9, d[0], 3e-11); int k = Array.FindIndex(t, v => Math.Abs(v - 100) < 1); Assert.Equal(1e-10, d[k], 1.5e-11);
        // a straight drift gives a deviation that grows with the time
        for (int i = 0; i < x.Length; i++) x[i] = .5e-12 * i * i; (t, d) = Stability.Allan(x, 1); Assert.Equal(1e-12 * t[^1] / Math.Sqrt(2), d[^1], 1e-13 * t[^1]);
    }
    [Fact] public void Sound_of_a_tone()
    {
        var y = SoundMaker.Audio(Fm(3000, 1000), IqAnalysis.Kind.Fm, 5000); Assert.Equal(8192 / 200e3 * 48000, y.Length, 2.0); Assert.Equal(3000, y.Skip(200).Take(1500).Max(), 60.0); var z = SoundMaker.Loop(y); Assert.True(z.Length > y.Length / 2);
        // repeated ten times it must still be one clean tone
        var many = Enumerable.Repeat(z, 10).SelectMany(v => v).ToArray(); double step = 0; for (int i = 1; i < many.Length; i++) step = Math.Max(step, Math.Abs(many[i] - many[i - 1])); Assert.True(step < 1.25 * 3000 * 2 * Math.PI * 1000 / 48000, $"{step}"); var w = SoundMaker.Wav(SoundMaker.Samples(z, 100)); Assert.Equal(44 + 2 * z.Length, w.Length); Assert.Equal((byte)'R', w[0]); Assert.Equal(26214.0, SoundMaker.Samples(z, 100).Max(v => Math.Abs((double)v)), 2.0);
    }

    // ------------------------------------------------------------------ with the simulated radios
    private static (SimCmu Sim, Meters M, MeasureSetup S) Open(SimDut dut, double f, double loss) { var sim = new SimCmu { RealTime = false, Dut = dut }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); var s = new MeasureSetup(); s.Input.Connector = s.Generator.Output = "RF2"; s.Input.Loss = s.Generator.Loss = loss; s.Generator.Frequency = f; m.Fit(s.Generator); return (sim, m, s); }
    private static readonly CancellationToken Go = CancellationToken.None;
    [Fact] public void Test_of_a_transmitter()
    {
        var (sim, m, s) = Open(SimDut.Radio, SimCmu.RadioChannel, 30); s.Generator.On = false; m.Generate(s); var r = new RadioSetup { Transmit = SimCmu.RadioChannel }; m.Microphone(1000, 0); var quiet = m.Fm(s, r.Transmit, r.Filter, r.Tau, r.Tone, 2, Go, 32768); Assert.Equal(36.8, quiet.Power, .3); Assert.Equal(214, quiet.Offset, 5.0);
        double v = m.MicrophoneLevel(s, r, 3000, Go); Assert.Equal(.0108, v, .0015); m.Microphone(1000, v); var tone = m.Fm(s, r.Transmit, FmFilter.Voice, r.Tau, r.Tone, 2, Go); Assert.Equal(3000, tone.ToneRms * Math.Sqrt(2), 90.0); Assert.True(tone.Sinad is > 25 and < 50, $"{tone.Sinad}"); Assert.InRange(20 * Math.Log10(tone.ToneRms / quiet.Rms), 40, 70);
        var resp = m.MicrophoneResponse(s, r, v / 5, [500, 1000, 2000], _ => { }, Go); Assert.Equal(6, 20 * Math.Log10(resp[2].Deviation / resp[1].Deviation), .6); var up = m.MicrophoneSweep(s, r, [v / 10, v, 10 * v], _ => { }, Go); Assert.InRange(up[2].Peak, 4300, 5200); Assert.Contains("limiter", Assert.Throws<CmuException>(() => m.MicrophoneLevel(s, r, 6000, Go)).Message); Assert.Null(m.Unit.Error());
    }
    [Fact] public void Test_of_a_receiver()
    {
        var (sim, m, s) = Open(SimDut.Radio, SimCmu.RadioChannel, 30); var r = new RadioSetup { Receive = SimCmu.RadioChannel }; var good = m.Hears(s, r, -60, Go); Assert.True(good.Sinad > 30, $"{good.Sinad}"); var (level, points) = m.Sensitivity(s, r, -60, -130, 12, _ => { }, Go); Assert.Equal(-119, level, 1.5); Assert.True(points.Count > 5);
        sim.Squelch = -116; var (opens, closes) = m.Squelch(s, r, -130, -90, good.Signal, _ => { }, Go); Assert.Equal(-116, opens, .8); Assert.Equal(-118.5, closes, .8); sim.Squelch = -200; Assert.Throws<CmuException>(() => m.Hears(s, new() { Receive = 434e6 }, -60, Go)); Assert.Null(m.Unit.Error());
    }
    [Fact] public void Selectivity_with_both_generators()
    {
        var (sim, m, s) = Open(SimDut.Radio, SimCmu.RadioChannel, 30); var r = new RadioSetup { Receive = SimCmu.RadioChannel }; var (level, open) = m.Quieting(s, r, -60, -130, 20, _ => { }, Go); Assert.InRange(level, -121, -117); /* 3 dB more signal: the unwanted one may give as much noise as the receiver has itself */ double Want(double off) => -10 * Math.Log10(Math.Pow(10, -SimCmu.RadioSkirt(off) / 10) + Math.Pow(10, (Meters.OwnNoise(true, off) + 40.8) / 10)) - 131;
        foreach (double off in new[] { 25e3, -12.5e3 }) { var p = m.Beside(s, r, level, open, 20, off, -46, Go); Assert.False(p.More); Assert.Equal(Want(off) - level, p.Db, 2.5); } var far = m.Beside(s, r, level, open, 20, 5e6, -46, Go); Assert.Equal(-46 - level, far.Db, 6.0); Assert.InRange(Meters.OwnLimit(true, 5e6, 5000), 78, 86); var (sens, _) = m.Sensitivity(s, r, -60, -130, 12, _ => { }, Go); var one = m.Alone(s, r, sens, 12, 25e3, -40, Go); Assert.True(one.More); Assert.Equal(Meters.OwnLimit(false, 25e3, 5000), one.Db, 1.0); Assert.InRange(one.Db, 45, 55); one = m.Alone(s, r, sens, 12, -12.5e3, -40, Go); Assert.False(one.More); Assert.Equal(34, one.Db, 2.0); Assert.Null(m.Unit.Error());
    }
    [Fact] public void Test_of_a_stereo_receiver()
    {
        var (sim, m, s) = Open(SimDut.Tuner, SimCmu.TunerChannel, 0); s.Generator.Output = "RF2"; var a = new AudioInput { Filter = 14 }; double Db(double x, double y) => 20 * Math.Log10(x / y); var both = m.Stereo(s, SimCmu.TunerChannel, -47, "MONO", 1000, 67500, 6750, a, 1, Go); Assert.Equal(both.Left.RmsBand, both.Right.RmsBand, .04); var left = m.Stereo(s, SimCmu.TunerChannel, -47, "LEFT", 1000, 67500, 6750, a, 1, Go); Assert.Equal(41, Db(left.Left.RmsBand, left.Right.RmsBand), 1.5);
        var pilot = m.Stereo(s, SimCmu.TunerChannel, -47, "MONO", 1000, 0, 6750, new() { Filter = 17 }, 1, Go, 19000); Assert.Equal(-52, Db(pilot.Left.RmsBand, .775), 1.5); Assert.Null(m.Unit.Error());
    }
    [Fact] public void Sound_from_outside_modulates_the_generator()
    {
        var (sim, m, s) = Open(SimDut.Cable, 145.5125e6, 0); s.Generator.Output = "RF3"; s.Input.Connector = "RF2"; s.Generator.Modulation = Modulation.FmLive; s.Generator.Level = -30; s.Generator.On = true; m.Generate(s); m.Unit.AudioOut(1, true, false, 1000, .1); var q = m.Fm(s, 145.5125e6, FmFilter.Wide, 0, 1000, 1, Go); Assert.Equal(2830, q.Peak, 60.0); Assert.Equal(0, q.Offset, 5.0); Assert.Contains("AMPS", string.Join(',', m.Unit.Info.Mapped)); Assert.True(double.IsNaN(m.Unit.ReadAudio(1).Rms));
        s.Generator.Frequency = 433.9e6; m.Generate(s); Assert.Equal(-30, m.Fm(s, 433.9e6, FmFilter.Wide, 0, 1000, 1, Go).Power, 6.0); s.Generator.AuxOn = true; Assert.Throws<CmuException>(() => m.Generate(s)); s.Generator.AuxOn = false; s.Generator.Modulation = Modulation.Off; m.Generate(s); Assert.False(m.Unit.LiveOn); Assert.DoesNotContain("AMPS", string.Join(',', m.Unit.Info.Mapped)); Assert.Null(m.Unit.Error()); Assert.False(double.IsNaN(m.Unit.ReadAudio(1).Rms));
    }
    [Fact] public void Stability_of_an_oscillator()
    {
        var (sim, m, s) = Open(SimDut.Clock, 10e6, 0); int seen = 0; var t = m.Clock(s, 10e6, 2.5, (_, _) => { seen++; Thread.Sleep(4); }, Go); Assert.True(seen > 50 && t.Points.Count == seen); double at = t.Points[^1].Time; Assert.True(t.Jumps == 0, $"{t.Jumps} jumps of {seen}"); Assert.InRange(t.Points.Skip(10).Average(p => p.Error), -1.3e-6, 2e-8);
        // the frequency from the first to the last record must follow the model, whatever the time since the start of the test
        double slope = (t.Points[^1].Phase - t.Points[0].Phase) / (t.Points[^1].Time - t.Points[0].Time); Assert.InRange(slope, -1.2e-6, 1.5e-8);
    }
}
