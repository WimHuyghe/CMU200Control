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

/// <summary>The smooth spectrogram and vector diagram, and the same tones for both audio circuits.</summary>
public class PictureTests
{
    private const double Rate = 1e6;
    /// <summary>A carrier in noise, both in volts.</summary>
    private static IqRecord Record(int n, double volts, double f, double noise, Func<int, bool>? on = null)
    {
        var z = new Random(5); double G() => Math.Sqrt(-2 * Math.Log(1 - z.NextDouble())) * Math.Cos(2 * Math.PI * z.NextDouble()); double[] i = new double[n], q = new double[n]; for (int k = 0; k < n; k++) { double a = on == null || on(k) ? volts : 0; i[k] = a * Math.Cos(2 * Math.PI * f * k / Rate) + noise * G(); q[k] = a * Math.Sin(2 * Math.PI * f * k / Rate) + noise * G(); } return new(i, q, Rate, .8 * Rate, 1e9, DateTime.Now);
    }
    [Fact] public void Spectrogram_shows_the_level_the_frequency_and_the_time()
    {
        var r = Record(8192, .1, 100e3, 1e-5, k => k >= 4096); var p = SignalPictures.Spectrogram(r, 512, WindowKind.BlackmanHarris)!; int rows = p.Z.GetLength(0), cols = p.Z.GetLength(1); double want = 10 * Math.Log10(.1 * .1 / 50 * 1e3); Assert.InRange(p.Top, want - .5, want + .2); double F(int y) => p.Y1 - y * (p.Y1 - p.Y0) / (rows - 1); int best = Enumerable.Range(0, rows).MaxBy(y => p.Z[y, cols - 1]); Assert.InRange(F(best) - 1e9, 98e3, 102e3);
        int first = Enumerable.Range(0, cols).First(c => p.Z[best, c] > want - 6); double at = p.X0 + first * (p.X1 - p.X0) / (cols - 1); Assert.InRange(at, .00390, .00428); Assert.True(p.Z[best, 0] < want - 50); Assert.InRange(p.X0, .00025, .00026); Assert.InRange(p.X1, .0079, .0080);
    }
    [Fact] public void The_noise_is_quiet_but_its_level_is_right()
    {
        var p = SignalPictures.Spectrogram(Record(16384, 0, 0, 1e-3), 512, WindowKind.BlackmanHarris)!; int rows = p.Z.GetLength(0), cols = p.Z.GetLength(1); var v = new List<double>(); for (int y = rows / 5; y < 4 * rows / 5; y += 5) for (int c = 0; c < cols; c += 5) v.Add(p.Z[y, c]); double mean = 10 * Math.Log10(v.Average(q => Math.Pow(10, q / 10))), spread = Math.Sqrt(v.Average(q => (q - v.Average()) * (q - v.Average()))); var (_, enbw, _) = Windows.Get(WindowKind.BlackmanHarris, 512);
        Assert.InRange(spread, 0, 2.6); /* a single spectrum has 5.6 dB */ Assert.InRange(mean - 10 * Math.Log10(2 * 1e-6 / 50 * 1e3 * enbw / 512), -.7, .7);
    }
    [Fact] public void A_short_record_gives_no_spectrogram_and_a_long_one_stays_small() { Assert.Null(SignalPictures.Spectrogram(Record(256, .1, 0, 1e-5), 256, WindowKind.Hann)); var p = SignalPictures.Spectrogram(Record(65536, .1, 0, 1e-5), 4096, WindowKind.Hann)!; Assert.InRange(p.Z.GetLength(0), 200, 480); Assert.InRange(p.Z.GetLength(1), 50, 600); }
    [Fact] public void Vector_diagram_of_a_carrier_is_a_ring()
    {
        var r = Record(4096, .1, 31e3, 1e-5); var p = SignalPictures.Vector(r.I, r.Q, .12)!; int n = p.Z.GetLength(0); Assert.Equal(0, p.Top); double sum = 0, all = 0; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (!double.IsNaN(p.Z[y, x])) { double w = Math.Pow(10, p.Z[y, x] / 10), i = -.12 + .24 * x / (n - 1), q = .12 - .24 * y / (n - 1), radius = Math.Sqrt(i * i + q * q); sum += w * radius; all += w; Assert.InRange(radius, .092, .108); } Assert.InRange(sum / all, .099, .101);
        // no gaps between the samples: every direction is there
        for (int a = 0; a < 360; a += 3) { double t = a * Math.PI / 180; int x = (int)Math.Round((.1 * Math.Cos(t) + .12) / .24 * (n - 1)), y = (int)Math.Round((.12 - .1 * Math.Sin(t)) / .24 * (n - 1)); Assert.True(p.Z[y, x] > -8, $"{a}°: {p.Z[y, x]}"); }
    }
    [Fact] public void Vector_diagram_of_a_dot_and_of_nothing() { var i = Enumerable.Repeat(.05, 500).ToArray(); var q = Enumerable.Repeat(-.02, 500).ToArray(); var p = SignalPictures.Vector(i, q, .1)!; int n = p.Z.GetLength(0), best = 0; for (int k = 0; k < n * n; k++) if (p.Z[k / n, k % n] > (double.IsNaN(p.Z[best / n, best % n]) ? -999 : p.Z[best / n, best % n])) best = k; Assert.InRange(-.1 + .2 * (best % n) / (n - 1), .049, .051); Assert.InRange(.1 - .2 * (best / n) / (n - 1), -.021, -.019); Assert.Null(SignalPictures.Vector([0], [0], .1)); Assert.Null(SignalPictures.Vector(i, q, 0)); }

    // ------------------------------------------------------------ demodulation with only a few periods in the record
    [Theory, InlineData(4.3), InlineData(5.12), InlineData(7), InlineData(8.6), InlineData(9.4), InlineData(9.8), InlineData(20.3)] public void Sinad_and_distortion_are_right_with_few_periods(double periods)
    {
        const int n = 4096; const double fs = 4e6; var z = new Random(3); double f = periods * fs / n; double[] Tone(double second, double noise) => [.. Enumerable.Range(0, n).Select(i => 75e3 * (Math.Sin(2 * Math.PI * f * i / fs + .7) + second * Math.Cos(4 * Math.PI * f * i / fs) + noise * (z.NextDouble() - .5) * Math.Sqrt(12)))]; double band = Math.Min(1e6, 12 * f);
        var clean = IqAnalysis.Audio(Tone(0, 0), fs, band); Assert.InRange(clean.Rate, f * .996, f * 1.004); Assert.InRange(clean.Thd, 0, .3); Assert.InRange(clean.Sinad, 50, 400); var bad = IqAnalysis.Audio(Tone(.1, 0), fs, band); Assert.InRange(bad.Thd, 9.7, 10.3); Assert.InRange(bad.Sinad, 19.7, 20.3);
        var noisy = IqAnalysis.Audio(Tone(0, .03), fs, 0); double want = 10 * Math.Log10(.5 / (.03 * .03)); Assert.InRange(noisy.Sinad, want - 1, want + 1.5); Assert.InRange(noisy.Thd, 0, 1.2);
    }
    [Fact] public void Noise_alone_has_no_tone() { var z = new Random(8); for (int k = 0; k < 6; k++) { double[] y = [.. Enumerable.Range(0, 4096).Select(_ => z.NextDouble() - .5)]; Assert.InRange(IqAnalysis.Audio(y, 4e6, 20e3).Sinad, 0, 9); } }

    // ------------------------------------------------------------ audio
    private static Meters Open() { var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(new SimCmu { RealTime = false })); c.Connect(); var m = new Meters(c); m.ReadRanges(); return m; }
    [Fact] public void Both_audio_circuits_get_the_same_tones()
    {
        var m = Open(); var s = new MeasureSetup(); var a = s.Audio; (a.Channels, a.Mode) = (2, AudioMode.Multitone); (a.Ch[0].TotalLevel, a.Ch[0].Reference, a.Ch[0].ReferenceLevel) = (1, 0, .1); double Mean(double[] d) => d.Take(6).Average(); var t = m.Multitone(s); Assert.InRange(Mean(t.Db[0]!) - Mean(t.Db[1]!), -.5, .5); Assert.InRange(Mean(t.Db[1]!), -6.3, -5.7);
        Assert.Same(a.Ch[0].In, a.Of(1).In); Assert.Same(a.Ch[1].Out, a.Of(1).Out); Assert.Equal(1, a.Of(1).TotalLevel); Assert.Equal(.2, a.Ch[1].TotalLevel); a.SameForBoth = false; Assert.Same(a.Ch[1], a.Of(1)); t = m.Multitone(s); Assert.InRange(Mean(t.Db[1]!), -.1, .1); a.SameForBoth = true; a.Channels = 1; Assert.Same(a.Ch[1], a.Of(1)); Assert.True(a.Copy().SameForBoth);
    }
    [Fact] public void Common_settings_are_for_the_inputs_too()
    {
        var a = new AudioSettings(); Assert.True(a.Linked); Assert.Same(a.Ch[0].In, a.InOf(1)); a.Mode = AudioMode.Sweep; Assert.False(a.Linked); Assert.Same(a.Ch[1].In, a.InOf(1)); a.Channels = 2; Assert.Same(a.Ch[0].In, a.InOf(1)); a.Share(false); Assert.Same(a.Ch[1].In, a.InOf(1));
        // an input with DC coupling shows a small offset: the coupling of AF IN also counts for AUX 1, until AUX 1 has settings of its own
        var m = Open(); var s = new MeasureSetup(); var q = s.Audio; (q.Ch[0].In.Dc, q.Ch[0].In.Filter) = (true, 17); var r = m.Audio(s); Assert.InRange(r[0]!.Dc, 7e-5, 1.1e-4); Assert.InRange(r[1]!.Dc, 7e-5, 1.1e-4); q.Share(false); r = m.Audio(s); Assert.InRange(r[0]!.Dc, 7e-5, 1.1e-4); Assert.InRange(Math.Abs(r[1]!.Dc), 0, 1e-5);
    }
    [Fact] public void An_output_that_is_on_keeps_its_signal()
    {
        AudioSettings New(bool on0, bool on1) { var a = new AudioSettings(); (a.Ch[0].Out.On, a.Ch[0].Out.Level, a.Ch[1].Out.On, a.Ch[1].Out.Level, a.Ch[1].Out.FromDbm) = (on0, .1, on1, .5, -77); return a; }
        var a = New(true, false); Assert.True(a.Join()); Assert.Equal((.1, .1, false), (a.Ch[0].Out.Level, a.Ch[1].Out.Level, a.Ch[1].Out.On)); Assert.Equal(-77, a.Ch[1].Out.FromDbm); /* the settings of another source stay */ a = New(false, true); Assert.True(a.Join()); Assert.Equal((.5, .5), (a.Ch[0].Out.Level, a.Ch[1].Out.Level)); a = New(true, true); Assert.False(a.Join()); Assert.False(a.SameForBoth); Assert.Equal((.1, .5), (a.Ch[0].Out.Level, a.Ch[1].Out.Level));
        a = New(true, true); Assert.True(a.Join(0)); Assert.Equal(.1, a.Ch[1].Out.Level); a = New(false, true); Assert.True(a.Join(always: true)); Assert.Equal(.5, a.Ch[0].Out.Level); a = New(true, true); Assert.True(a.Join(always: true)); Assert.Equal(.1, a.Ch[1].Out.Level);
        // only where the outputs give a signal of their own
        a = New(true, true); (a.Mode, a.Channels) = (AudioMode.Sweep, 2); Assert.True(a.Join()); Assert.Equal(.5, a.Ch[1].Out.Level); a.Sweep.Kind = AudioSweepKind.RfLevel; Assert.False(a.Join()); a = New(true, true); a.Share(false); Assert.True(a.Join()); Assert.Equal(.5, a.Ch[1].Out.Level);
    }
    [Fact] public void Each_output_can_have_its_own_level_in_a_sweep()
    {
        var m = Open(); var s = new MeasureSetup(); var a = s.Audio; (a.Mode, a.Channels, a.Sweep.Start, a.Sweep.Stop, a.Sweep.Points, a.Sweep.Level) = (AudioMode.Sweep, 2, 500, 5000, 4, .2); AudioSweepData Go() { var d = new AudioSweepData { X = a.Sweep.Grid(), With = a.Copy() }; m.AudioSweep(s, d, default, () => { }); return d; } var d = Go(); Assert.All(d.Out, o => Assert.All(o, v => Assert.Equal(.2, v)));
        a.Share(false); Assert.Equal(.2, a.SweepLevel(1)); a.SetSweepLevel(1, .05); a.SetSweepTone(1, 100); d = Go(); Assert.All(d.Out[0], v => Assert.Equal(.2, v)); Assert.All(d.Out[1], v => Assert.Equal(.05, v)); Assert.InRange(AudioAnalysis.Gain(d, 1)[2], -.5, .5); Assert.InRange(d.V[1][0]!.Rms / d.V[0][0]!.Rms, .22, .28); a.Channels = 1; Assert.Equal(.2, a.SweepLevel(1)); d = Go(); Assert.Empty(d.V[0]); Assert.All(d.Out[0], v => Assert.True(double.IsNaN(v)));
        // a level sweep: each output has its own tone
        (a.Channels, a.Sweep.Kind, a.Sweep.LevelFrom, a.Sweep.LevelTo) = (2, AudioSweepKind.Level, .1, 1); d = Go(); Assert.InRange(d.V[0][2]!.Frequency, 999, 1001); Assert.InRange(d.V[1][2]!.Frequency, 99, 101); Assert.Equal(d.Out[0], d.Out[1]);
        var old = System.Text.Json.JsonSerializer.Deserialize<AudioSettings>("{ \"Channels\": 2, \"SameForBoth\": false, \"Sweep\": { \"Level\": 0.3 } }")!; old.Check(); Assert.Equal(.3, old.SweepLevel(1)); old.SetSweepLevel(0, .4); Assert.Equal(.3, old.SweepLevel(1));
    }
    /// <summary>The parts of a measurement follow each other without a gap from 0 to 1, so the bar only goes forward.</summary>
    private static List<Phase> Phases(Action<Meters, MeasureSetup> measure, Action<AudioSettings> set) { var m = Open(); var s = new MeasureSetup(); set(s.Audio); var l = new List<Phase>(); m.Doing = l.Add; measure(m, s); return l; }
    private static void Whole(List<Phase> l) { Assert.Equal(0, l[0].From, 6); Assert.Equal(1, l[^1].To, 6); for (int i = 1; i < l.Count; i++) Assert.Equal(l[i - 1].To, l[i].From, 6); Assert.All(l, p => Assert.True(p.To > p.From && p.Seconds > 0)); }
    [Fact] public void The_audio_tells_what_it_does()
    {
        var l = Phases((m, s) => m.Multitone(s), a => (a.Channels, a.Mode) = (2, AudioMode.Multitone)); Whole(l); Assert.Equal(["20 tones: AF OUT to AF IN", "20 tones: AUX 2 to AUX 1"], l.Select(p => p.What)); l = Phases((m, s) => m.Multitone(s), a => (a.Channels, a.Mode, a.Ch[1].Tones[3].On) = (1, AudioMode.Multitone, false)); Whole(l); Assert.Equal(["19 tones: AUX 2 to AUX 1"], l.Select(p => p.What));
        l = Phases((m, s) => m.AudioHarmonics(s), a => (a.Channels, a.Mode) = (2, AudioMode.Harmonics)); Whole(l); Assert.Equal(["The tone at AF IN", "Its harmonics at AF IN", "The tone at AUX 1", "Its harmonics at AUX 1"], l.Select(p => p.What));
        l = Phases((m, s) => m.Audio(s), a => a.Ch[1].In.On = false); var only = Assert.Single(l); Assert.Equal(("Reading AF IN", 0.0), (only.What, only.Seconds));
        l = Phases((m, s) => m.AudioSweep(s, new AudioSweepData { X = s.Audio.Sweep.Grid(), With = s.Audio }, default, () => { }), a => { a.Mode = AudioMode.Sweep; (a.Sweep.Start, a.Sweep.Stop, a.Sweep.Points) = (100, 10000, 5); }); Whole(l); Assert.Equal(["Point 1 of 5: 100 Hz", "Point 2 of 5: 316.2 Hz", "Point 3 of 5: 1 kHz", "Point 4 of 5: 3.16 kHz", "Point 5 of 5: 10 kHz"], l.Select(p => p.What)); Assert.True(l[0].To - l[0].From > l[4].To - l[4].From); /* a low frequency takes longer */
    }
    [Fact] public void The_time_of_an_audio_sweep_is_known_before() { var w = new AudioSweepSettings { Points = 11, Start = 1000, Stop = 10000 }; double[] one = w.Times(1), two = w.Times(2); Assert.Equal(11, one.Length); Assert.All(one.Zip(two), q => Assert.Equal(.2, q.Second - q.First, 6)); w.Settle = 1; Assert.All(one.Zip(w.Times(1)), q => Assert.Equal(1, q.Second - q.First, 6)); }
    [Fact] public void Settings_of_an_older_version_use_the_same_tones() { var a = System.Text.Json.JsonSerializer.Deserialize<AudioSettings>("{ \"Channels\": 2, \"Mode\": 2 }")!; Assert.True(a.SameForBoth && a.Linked); Assert.DoesNotContain("Linked", System.Text.Json.JsonSerializer.Serialize(new AudioSettings { Mode = AudioMode.Values }, new System.Text.Json.JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals })); }
}
