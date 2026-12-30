// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

[Collection(TimeTests.Name)] public class SimTests
{
    private static (SimCmu Sim, Meters M) Open(SimDut d = SimDut.Cable) { var sim = new SimCmu { RealTime = false, Dut = d }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    private static MeasureSetup Setup(double f = 1e9, double level = -20, Modulation mod = Modulation.Off) { var s = new MeasureSetup(); s.Generator.On = true; s.Generator.Frequency = f; s.Generator.Level = level; s.Generator.Modulation = mod; return s; }

    /// <summary>The list of the generator: up, down, and up and down without the ends twice; the points may be given in any order.</summary>
    [Theory, InlineData(ListDirection.Up, 5, "100 110 120 130 140"), InlineData(ListDirection.Down, 5, "140 130 120 110 100"), InlineData(ListDirection.UpAndDown, 5, "100 110 120 130 140 130 120 110"), InlineData(ListDirection.UpAndDown, 2, "100 140"), InlineData(ListDirection.UpAndDown, 1, "100")]
    public void List_steps_in_every_direction(ListDirection way, int n, string expected)
    {
        foreach (var (a, b) in new[] { ((100e6, -20.0), (140e6, -10.0)), ((140e6, -10.0), (100e6, -20.0)) })
        {
            var l = ListStep.Fill(a, b, n, false, way); Assert.Equal(expected, string.Join(" ", l.Select(s => s.Frequency / 1e6))); Assert.Equal(ListStep.Count(n, way), l.Count); if (n > 1) Assert.All(l, s => Assert.Equal(-20 + (s.Frequency - 100e6) / 4e6, s.Level, 1));
        }
        foreach (var w in Enum.GetValues<ListDirection>()) Assert.True(ListStep.Count(ListStep.MostFor(w), w) == ListStep.Most);
    }
    [Fact] public void List_steps_logarithmic() => Assert.Equal([1e6, 1e7, 1e8, 1e7], ListStep.Fill((1e6, 0), (1e8, 0), 3, true, ListDirection.UpAndDown).Select(s => s.Frequency));
    /// <summary>RF 1 takes 50 W only without a second generator and without the sensitive RF 1; unknown options count as the lower limit.</summary>
    [Theory, InlineData("", 47), InlineData("B95", 33), InlineData("B96", 33), InlineData("U99", 33), InlineData("B99", 33), InlineData("B41 B17", 47), InlineData("B96 U99", 33), InlineData("B96V04", 33)]
    public void Highest_power_follows_the_options(string installed, double rf1)
    {
        var i = new CmuInfo { Options = [new("PCMCIA", "available", "", "", false), new("B95", "", "", "", true), .. installed.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(o => new CmuOption(o, "available", "", "", true))] };
        Assert.Equal(rf1, RfLimits.Highest("RF1", i)); Assert.Equal(33, RfLimits.Highest("RF2", i)); Assert.Equal(0, RfLimits.Highest("RF4", i)); Assert.True(double.IsNaN(RfLimits.Highest("RF3", i))); Assert.Contains(rf1 == 47 ? "50 W" : "2 W", RfLimits.Text("RF1", i)); Assert.Equal(rf1 == 47, !RfLimits.TooMuch("RF1", 40, i)); Assert.False(RfLimits.TooMuch("RF3", 100, i));
    }
    [Fact] public void Unknown_options_are_the_safe_side() { Assert.Equal(33, RfLimits.Highest("RF1", null)); Assert.Equal(33, RfLimits.Highest("RF1", new CmuInfo())); Assert.Contains("not known", RfLimits.Text("RF1", null)); }
    [Fact] public void Connects_and_reads_options() { var (_, m) = Open(); var i = m.Unit.Info; Assert.True(i.Has("B17") && i.Has("B96") && i.Has("K14") && i.Has("K47") && i.Has("B12")); Assert.True(i.HasAudio && i.AudioReady); Assert.False(i.Has("U99") || i.Has("U65")); Assert.Equal(6, i.Connectors.Count); Assert.Equal(13, i.Connectors.Find(c => c.Name == "RF3")!.Hi, 1); }
    [Fact] public void Spectrum_shows_the_generator()
    {
        var (_, m) = Open(); var s = Setup(); m.Generate(s); s.Sweep.Set(999e6, 1001e6); var d = m.Spectrum(s); Assert.Equal(560, d.X.Length); var p = SpectrumAnalysis.Peaks(d.X, d.Y, 10)[0]; Assert.InRange(p.X, 999.99e6, 1000.01e6); Assert.InRange(p.Y, -26, -22); Assert.Equal(InputState.Ok, d.State);
        s.Sweep.FixedParts = 3; var e = m.Spectrum(s); Assert.Equal(1680, e.X.Length); Assert.True(e.X.Zip(e.X.Skip(1)).All(q => q.Second > q.First)); Assert.InRange(SpectrumAnalysis.Peaks(e.X, e.Y, 10)[0].Y, -26, -22);
    }
    [Fact] public void Channel_power_equals_the_line() { var (_, m) = Open(); var s = Setup(); m.Generate(s); s.Sweep.Set(999.5e6, 1000.5e6); var d = m.Spectrum(s); double line = SpectrumAnalysis.Peaks(d.X, d.Y, 10)[0].Y; Assert.Equal(line, SpectrumAnalysis.BandPower(d.X, d.Y, 999.9e6, 1000.1e6, d.Rbw), .4); }
    [Fact] public void Power_meter_finds_its_level() { var (_, m) = Open(); foreach (double l in new[] { 5.0, -30, -70 }) { var s = Setup(level: l); m.Generate(s); var p = m.Power(s); Assert.InRange(p.Dbm, l - 6, l - 2); Assert.Equal(InputState.Ok, p.State); } }
    [Fact] public void Tracking_power_gives_the_frequency() { var (_, m) = Open(); var s = Setup(1.0001e9); s.Power.Frequency = 1e9; s.Power.Mode = PowerMode.Tracking; m.Generate(s); Assert.InRange(m.Power(s).Frequency, 1.0001e9 - 5, 1.0001e9 + 5); }
    [Fact] public void Losses_in_series_are_added_and_are_zero_outside_their_range()
    {
        Correction a = new() { Connector = "RF2", F = [1e8, 1e9], Loss = [1, 2] }, b = new() { Connector = "RF2", F = [5e8, 2e9], Loss = [3, 3] }, all = new() { F = [1e9], Loss = [10] }, other = new() { Connector = "RF1", F = [1e6, 3e9], Loss = [50, 50] }, off = new() { Connector = "RF2", Enabled = false, F = [1e6, 3e9], Loss = [70, 70] };
        var s = Setup(); s.Corrections = [a, b, other, off]; double L(double f) => s.Loss(true, "RF2", f); Assert.Equal(0, L(9.9e7)); Assert.Equal(1, L(1e8), 9); Assert.Equal(1, L(1e8 - 1), 6); Assert.Equal(1 + 4 / 9.0 * .9, L(4.6e8), 9); Assert.Equal(1.5 + .5 / 9 + 3, L(6e8), 9); Assert.Equal(5, L(1e9), 9); Assert.Equal(3, L(1.01e9), 9); Assert.Equal(0, L(2.1e9)); Assert.Equal(0, s.Loss(false, "RF2", 6e8));
        s.Corrections = [a, b, all]; Assert.Equal(10, L(5e7), 9); Assert.Equal(15, L(1e9), 9); Assert.Equal(10, s.Loss(true, "RF4", 1e9), 9);
        var (x, y) = Correction.Total([a, b], 1e5, 2.7e9); Assert.Equal(1e8, x[0]); Assert.Equal(2e9, x[^1]); Assert.Equal(x.Order(), x); s.Corrections = [a, b]; foreach (double f in new[] { 1e8, 3e8, 4.99e8, 5.01e8, 9.99e8, 1.001e9, 1.9e9 }) Assert.Equal(L(f), SpectrumAnalysis.Interpolate(x, y, f), 6);
        (x, y) = Correction.Total([all], 1e5, 2.7e9); Assert.Equal([1e5, 2.7e9], x); Assert.Equal([10, 10], y); Assert.Empty(Correction.Total([], 1e5, 2.7e9).X);
    }
    [Fact] public void Corrections_are_added() { var (_, m) = Open(); var s = Setup(); m.Generate(s); double a = m.Power(s).Dbm; s.Corrections = [new Correction { F = [1e8, 2e9], Loss = [6, 6] }]; Assert.Equal(a + 6, m.Power(s).Dbm, .1); s.Corrections = [new Correction { ForInput = false, F = [1e8, 2e9], Loss = [6, 6] }]; m.Generate(s); Assert.Equal(a + 6, m.Power(s).Dbm, .1); }
    [Theory, InlineData(Modulation.Am), InlineData(Modulation.Fm)] public void Demodulates(Modulation mod)
    {
        var (_, m) = Open(); var s = Setup(level: -10, mod: mod); s.Generator.ModFrequency = 5000; s.Generator.AmDepth = 40; s.Generator.FmFrequency = 5000; s.Generator.FmDeviation = 20000; s.Signal.Samples = 16384; s.Signal.Filter = "NYQ F500K"; m.Generate(s); var r = m.Signal(s).Record; Assert.Equal(16384, r.Length); var d = IqAnalysis.Demodulate(r, mod == Modulation.Am ? IqAnalysis.Kind.Am : IqAnalysis.Kind.Fm, 50e3); Assert.InRange(d.Rate, 4950, 5050);
        if (mod == Modulation.Am) Assert.InRange(d.Half, 37, 44); else Assert.InRange(d.Half, 19000, 22000); Assert.InRange(IqAnalysis.CarrierOffset(r), -500, 500);
    }
    [Fact] public void Iq_spectrum_has_the_right_level() { var (_, m) = Open(); var s = Setup(1.0002e9); s.Signal.Samples = 8192; m.Generate(s); var r = m.Signal(s).Record; var q = IqAnalysis.Spectrum(r, 1024, WindowKind.FlatTop); var p = SpectrumAnalysis.Peaks(q.F, q.Dbm, 10)[0]; Assert.InRange(p.X, 1.000195e9, 1.000205e9); Assert.Equal(IqAnalysis.Average(r), p.Y, .6); Assert.True(q.Frames.Length > 10); }
    [Fact] public void Response_of_the_filter()
    {
        var (sim, m) = Open(); var s = Setup(level: 0); s.Response = new() { Start = 840e6, Stop = 960e6, Points = 121, Level = 0, Bandwidth = 1e4 }; double[] x = s.Response.Grid(); ResponseData Run() { var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = s.Response.Level }; m.Response(s, d, default, () => { }); return d; }
        var thru = Run(); sim.Dut = SimDut.BandPass; var dut = Run(); var g = dut.Dbm.Zip(thru.Dbm, (a, b) => a - b).ToArray(); for (int i = 0; i < x.Length; i++) Assert.Equal(sim.Through(x[i]), g[i], .8); var f = ResponseAnalysis.Filter(x, g); Assert.Equal(FilterShape.BandPass, f.Shape); Assert.InRange(f.Center, 898e6, 902e6); Assert.InRange(f.Best, -2, -1);
    }
    [Fact] public void Refuses_impossible_settings() { var (_, m) = Open(); var s = Setup(level: 40); Assert.Throws<CmuException>(() => m.Generate(s)); s = Setup(); m.Generate(s); Assert.True(m.Unit.Running("RFG:TX")); }
    [Fact] public void Too_long_pulses_and_lists() { var (_, m) = Open(); var s = Setup(); m.Generate(s); s.Power.PulseSpan = .5; s.Power.PulseBandwidth = 1e6; var b = m.Burst(s); Assert.InRange(b.T[^1] - b.T[0], .009, .011); s.Generator.ListOn = true; s.Generator.List = [new() { Frequency = 9e8, Level = -30 }, new() { Frequency = 9.1e8, Level = -30 }]; m.Generate(s); Assert.True(m.Unit.Running("RFG:GLIS")); s.Generator.ListOn = false; m.Generate(s); Assert.False(m.Unit.Running("RFG:GLIS")); }
    [Fact] public void Audio_values_of_the_amplifier()
    {
        var (_, m) = Open(); var s = new MeasureSetup(); foreach (var c in s.Audio.Ch) (c.Out.On, c.Out.Level, c.Out.Frequency) = (true, .1, 1000); s.Audio.Channels = 2; m.AudioOutputs(s); var r = m.Audio(s); Assert.InRange(r[0]!.Rms, .095, .099); Assert.InRange(r[1]!.Rms, .099, .1); Assert.InRange(r[0]!.Frequency, 999.5, 1000.5); Assert.True(r[0]!.ThdN > r[1]!.ThdN); foreach (var c in s.Audio.Ch) c.Out.On = false; m.AudioOutputs(s); Assert.All(m.ReadAudio(new()).Ch, c => Assert.False(c.Out.On));
    }
    [Fact] public void Audio_multitone_and_sweep_agree()
    {
        var (_, m) = Open(); var s = new MeasureSetup(); s.Audio.Mode = AudioMode.Multitone; var db = m.Multitone(s).Db[0]!; var tones = s.Audio.Ch[0].Tones; double At(double f) { s.Audio.Mode = AudioMode.Sweep; (s.Audio.Sweep.Start, s.Audio.Sweep.Stop, s.Audio.Sweep.Points, s.Audio.Sweep.Settle) = (f, f * 1.01, 2, 0); var d = new AudioSweepData { X = s.Audio.Sweep.Grid(), With = s.Audio }; m.AudioSweep(s, d, default, () => { }); Assert.True(d.Complete); return AudioAnalysis.Gain(d, 0)[0]; } int hi = tones.ToList().FindIndex(t => t.Frequency > 2900), refer = s.Audio.Ch[0].Reference - 1; Assert.Equal(At(tones[hi].Frequency) - At(tones[refer].Frequency), db[hi] - db[refer], 1);
    }
    private static MeasureSetup Two(string first = "RF3", string second = "RF3", bool on = true) { var s = Setup(900e6); var g = s.Generator; (g.On, g.Output, g.AuxOn, g.AuxOutput, g.AuxFrequency, g.AuxLevel) = (on, first, true, second, 910e6, -23); if (first != "RF3") g.Level = -60; if (second == "RF1") g.AuxLevel = -60; return s; }
    [Theory, InlineData(true), InlineData(false)] public void Generator_2_works_with_and_without_generator_1(bool on) { var (_, m) = Open(); m.Generate(Two(on: on)); var g = m.ReadGenerator(new()); Assert.Equal(on, g.On); Assert.True(g.AuxOn); Assert.Equal(910e6, g.AuxFrequency, 0); Assert.Equal(-23, g.AuxLevel, 1); }
    [Theory, InlineData("RF1", "RF3"), InlineData("RF3", "RF1")] public void Generators_at_RF1_and_RF3_exclude_each_other(string a, string b) { var (_, m) = Open(); Assert.Contains("RF 1", Assert.Throws<CmuException>(() => m.Generate(Two(a, b))).Message); var s = Two(a, b, false); m.Generate(s); Assert.True(m.ReadGenerator(new()).AuxOn); }
    [Theory, InlineData("RF1", "RF1"), InlineData("RF2", "RF3"), InlineData("RF3", "RF2"), InlineData("RF1", "RF2"), InlineData("RF2", "RF1")] public void All_other_pairs_of_outputs_work(string a, string b) { var (_, m) = Open(); var s = Two(a, b); m.Generate(s); var g = m.ReadGenerator(new()); Assert.True(g.On && g.AuxOn); Assert.Equal((a, b), (g.Output, g.AuxOutput)); }
    [Fact] public void Generator_2_cannot_work_with_FM_or_a_list() { var (_, m) = Open(); var s = Two(); s.Generator.Modulation = Modulation.Fm; Assert.Throws<CmuException>(() => m.Generate(s)); s.Generator.Modulation = Modulation.Am; m.Generate(s); Assert.True(m.ReadGenerator(new()).AuxOn); s.Generator.ListOn = true; s.Generator.List.Add(new()); Assert.Contains("list", Assert.Throws<CmuException>(() => m.Generate(s)).Message); }
    [Fact] public void Generator_2_has_its_own_external_loss_and_range() { var (_, m) = Open(); var s = Two(); (s.Generator.AuxLoss, s.Generator.Loss) = (10, 0); m.Generate(s); var g = m.ReadGenerator(new()); Assert.Equal((10d, 0d), (g.AuxLoss, g.Loss)); Assert.Equal(-23, g.AuxLevel, 1); s.Generator.AuxLevel = 0; Assert.Throws<CmuException>(() => m.Generate(s)); s.Generator.AuxLevel = -1; m.Generate(s); }
    [Fact] public void Generator_2_can_move_while_it_runs() { var (_, m) = Open(); var s = Two(); foreach (string c in new[] { "RF2", "RF3", "RF2" }) { s.Generator.AuxOutput = c; m.Generate(s); var g = m.ReadGenerator(new()); Assert.True(g.AuxOn); Assert.Equal(c, g.AuxOutput); } s.Generator.AuxOn = false; m.Generate(s); Assert.False(m.ReadGenerator(new()).AuxOn); }
    [Theory, InlineData(2000, 75e3, 5e5), InlineData(5000, 100e3, 8e5), InlineData(1000, 30e3, 2e5)] public void The_peak_of_FM_is_its_center_frequency(double fm, double deviation, double span)
    {
        var (_, m) = Open(); var s = Setup(1e9, -20, Modulation.Fm); (s.Generator.FmFrequency, s.Generator.FmDeviation) = (fm, deviation); m.Generate(s); s.Sweep.Set(1e9 - span / 2, 1e9 + span / 2); (s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, Math.Max(fm * 2, span / 200)); for (int i = 0; i < 5; i++) { var d = m.Spectrum(s); var p = SpectrumAnalysis.Peaks(d.X, d.Y, 10, -80); Assert.Single(p); Assert.InRange(p[0].X, 1e9 - deviation * .04, 1e9 + deviation * .04); Assert.InRange(p[0].Width, 1.6 * deviation, 3.2 * deviation); }
    }
    [Fact] public void Harmonics_tell_how_far_they_are_and_stop() { var (_, m) = Open(); var s = Setup(400e6); m.Generate(s); s.Sweep.Set(300e6, 500e6); var seen = new List<(int, int)>(); var l = m.Harmonics(s, 400e6, 5, 1e6, (a, b) => seen.Add((a, b))); Assert.Equal(5, l.Count); Assert.Equal(Enumerable.Range(1, 6).Select(i => (i, 6)), seen); using var stop = new CancellationTokenSource(); Assert.Throws<OperationCanceledException>(() => m.Harmonics(s, 400e6, 5, 1e6, (a, _) => { if (a == 3) stop.Cancel(); }, stop.Token)); }
    /// <summary>WLAN: short bursts with only noise between them. The records may not be taken again and again.</summary>
    [Theory, InlineData(3), InlineData(5), InlineData(20)] public void Bursts_do_not_repeat_every_record(int every)
    {
        var a = new AutoLevel(); int taken = 0, most = 0; for (int k = 0; k < 60; k++)
        {
            int rounds = 0; bool again = true; while (again && rounds < 6) { double level = a.Begin("x", 0, -77, 10), peak = taken++ % every == every - 1 ? -52 - taken % 7 : -87; bool over = peak > level; again = a.Judge(over ? double.NaN : peak, over, -77, 10, 4, 10, 10000); rounds++; } Assert.False(again); most = Math.Max(most, rounds);
        }
        Assert.True(taken <= 66, $"{taken} records taken for 60"); Assert.True(most <= 5); Assert.InRange(a.Level, -50, -10);
    }
    [Fact] public void The_level_follows_a_signal_without_overload()
    {
        var a = new AutoLevel(); a.Begin("x", 0, -77, 10); Assert.False(a.Judge(-6, false, -77, 10, 4, 10, 10000)); a.Begin("x", 0, -77, 10); Assert.False(a.Judge(-1, false, -77, 10, 4, 10, 10000)); /* good, but the next one gets more room */ Assert.Equal(5, a.Level); Assert.True(a.Judge(-60, false, -77, 10, 4, 10, 10000)); Assert.Equal(-55, a.Level); Assert.False(a.Judge(-60, false, -77, 10, 4, 10, 10000));
    }
    [Fact] public void Automatic_level_reaches_a_strong_signal_after_a_weak_one()
    {
        // the power with frequency gives no value at an overload; from -77 dBm the level for a signal of -3 dBm must be found in the 5 repetitions of one reading
        var a = new AutoLevel(); a.Begin("x", 0, -77, 0); a.Judge(-90, false, -77, 0, 5, 10); Assert.Equal(-77, a.Level); int n = 0; double Read() => a.Level < -8 ? double.NaN : -3.2; while (true) { double p = Read(); if (!a.Judge(p, double.IsNaN(p), -77, 0, 5, 10)) break; n++; } Assert.InRange(n, 1, 5); Assert.InRange(a.Level, -3.2, 0);
    }
    [Fact] public void Audio_option_is_needed() { var sim = new SimCmu { RealTime = false, NoAudio = true }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); Assert.False(c.Info.HasAudio); Assert.Throws<CmuException>(() => new Meters(c).Audio(new MeasureSetup())); }
    [Fact] public void Audio_settings_are_put_back() { var (_, m) = Open(); var a = m.Unit.Snapshot(); var s = new MeasureSetup(); (s.Audio.Ch[0].Out.On, s.Audio.Ch[0].Out.Level, s.Audio.Ch[0].In.Weighting) = (true, .3, "A"); m.AudioOutputs(s); m.Audio(s); m.Unit.Restore(a); var b = m.Unit.Snapshot(); foreach (var k in a.Keys.Where(k => k.StartsWith("A:") || k.StartsWith("*AF"))) Assert.Equal(a[k], b[k]); }
    [Fact] public void Settings_are_put_back() { var (_, m) = Open(); var a = m.Unit.Snapshot(); var s = Setup(1.5e9, -40, Modulation.Am); m.Generate(s); m.Spectrum(s); m.Unit.Restore(a); var b = m.Unit.Snapshot(); Assert.Empty(a.Where(q => b[q.Key] != q.Value).Select(q => $"{q.Key}: {q.Value} → {b[q.Key]}")); }
    [Fact] public async Task The_unit_keeps_its_settings_at_the_end()
    {
        var sim = GpibFactory.Simulator; sim.RealTime = false; using var e = new Engine(); var with = new GpibConnection { Backend = GpibBackend.Simulator }; await e.Connect(with); var s = Setup(1.5e9, -40, Modulation.Am); s.Ppm = 1.2; s.Corrections = [new() { ForInput = false, F = [1e8, 2e9], Loss = [.37, 1.21] }]; s.Generator.On = true; await e.Run(m => m.Generate(s)); var before = await e.Run(m => m.Unit.Snapshot()); await e.Disconnect(m => m.Generate(s)); await e.Connect(with); var after = await e.Run(m => m.Unit.Snapshot()); Assert.Empty(before.Where(q => after[q.Key] != q.Value).Select(q => $"{q.Key}: {q.Value} → {after[q.Key]}"));
        var g = await e.Run(m => m.ReadGenerator(s.Generator, s)); Assert.True(g.On); Assert.Equal((s.Generator.Frequency, s.Generator.Level, s.Generator.Modulation), (g.Frequency, g.Level, g.Modulation)); /* also a program that does not know them shows what comes out of the cable */ var other = await e.Run(m => m.ReadGenerator(new(), s)); Assert.Equal(1.5e9, other.Frequency, 5.0); Assert.Equal(-40, other.Level, .1); s.Generator.On = false; await e.Run(m => m.Generate(s));
    }
    [Fact] public void A_list_that_runs_is_found_again() { var (_, m) = Open(); var s = Setup(); (s.Generator.On, s.Generator.ListOn) = (true, true); s.Generator.List.AddRange([new() { Frequency = 1e9, Level = -30 }, new() { Frequency = 1.1e9, Level = -30 }]); m.Generate(s); Assert.True(m.Unit.Running("RFG:GLIS")); Assert.True(m.ReadGenerator(s.Generator, s).On); Assert.True(m.Unit.Running("RFG:GLIS")); Assert.False(m.ReadGenerator(new(), s).On); Assert.False(m.Unit.Running("RFG:GLIS")); }
    [Fact] public void Audio_outputs_are_found_again() { var (_, m) = Open(); var s = new MeasureSetup(); var (a, b) = (s.Audio.Ch[0].Out, s.Audio.Ch[1].Out); (a.On, a.Level, a.Frequency) = (true, .1, 1000); (b.On, b.Source, b.NowVolts) = (true, AudioSource.Follow, 1.5); m.AudioOutputs(s); var r = m.ReadAudio(s.Audio); Assert.True(r.Ch.All(c => c.Out.On)); Assert.Equal((AudioSource.Tone, AudioSource.Follow), (r.Ch[0].Out.Source, r.Ch[1].Out.Source)); r = m.ReadAudio(new()); Assert.Equal((AudioSource.Tone, AudioSource.Dc), (r.Ch[0].Out.Source, r.Ch[1].Out.Source)); Assert.Equal(1.5, r.Ch[1].Out.Volts, .001); }
    [Fact] public async Task Engine_runs_jobs_between_the_measurements()
    {
        GpibFactory.Simulator.RealTime = false; using var e = new Engine(); await e.Connect(new GpibConnection { Backend = GpibBackend.Simulator }); int n = 0; var s = Setup(); e.Loop((m, t) => { m.Spectrum(s, t); n++; }); await Task.Delay(300); Assert.Equal(e.Info!.Serial, await e.Run(m => m.Unit.Info.Serial)); Assert.True(n > 2); e.Loop(null); await Task.Delay(100); int k = n; await Task.Delay(150); Assert.Equal(k, n);
        await Assert.ThrowsAsync<CmuException>(() => e.Run(m => m.Unit.Q("NONSENSE?"))); Assert.Equal(LinkState.On, e.State); await e.Disconnect(); Assert.Equal(LinkState.Off, e.State);
    }
}

public class MathTests
{
    private static readonly double[] X = Cmu.Axis(0, 1e6, 1001);
    [Fact] public void Fourier_there_and_back() { var r = new Random(1); double[] a = [.. Enumerable.Range(0, 256).Select(_ => r.NextDouble())], b = [.. a.Reverse()], c = [.. a], d = [.. b]; Fft.Run(c, d); Fft.Run(c, d, true); for (int i = 0; i < 256; i++) { Assert.Equal(a[i], c[i], 1e-12); Assert.Equal(b[i], d[i], 1e-12); } }
    private static double[] Sum(double floor, params (double F, double Db)[] lines) => [.. X.Select(x => SpectrumAnalysis.Log(SpectrumAnalysis.Lin(floor) + lines.Sum(l => SpectrumAnalysis.Lin(l.Db - 3 * Math.Pow((x - l.F) / 5e3, 2)))))]; // filter: 10 kHz at −3 dB
    [Theory, InlineData(0), InlineData(1), InlineData(2), InlineData(3)] public void Ripple_on_a_broad_signal_is_one_peak_at_its_center(int highest)
    {
        // seven lines, the valleys between them are less than 10 dB deep; another ripple is the highest one every time
        var y = Sum(-90, [.. Enumerable.Range(0, 7).Select(k => (4e5 + k * 15e3, -20.0 - (k == highest ? 0 : 1.5 + k % 2)))]); var p = Assert.Single(SpectrumAnalysis.Peaks(X, y, 10, -80)); Assert.InRange(p.X, 4.45e5 - 1.5e3, 4.45e5 + 1.5e3); Assert.Equal(-20, p.Y, 1); Assert.InRange(p.Width, 90e3, 115e3); Assert.Equal(p.X, SpectrumAnalysis.PeakAt(X, y, 390, 10).X, 1); Assert.True(SpectrumAnalysis.Peaks(X, y, .5, -80).Count >= 7);
    }
    private sealed record Recorded(double ModFrequency, double Deviation, double Span, double Rbw, double[][] Y);
    /// <summary>FM at 1 GHz, recorded with the real unit: while it sweeps, the signal moves, so there are many deep and narrow valleys.</summary>
    [Fact] public void Recorded_FM_is_one_peak_at_the_carrier()
    {
        var all = System.Text.Json.JsonSerializer.Deserialize<Recorded[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "fm_spectra.json")))!; Assert.Equal(13, all.Length); int seen = 0;
        foreach (var r in all) foreach (var y in r.Y)
        {
            var x = Cmu.Axis(1e9 - r.Span / 2, 1e9 + r.Span / 2, y.Length); double step = r.Span / (y.Length - 1), floor = SpectrumAnalysis.Floor(y); string name = $"FM {r.ModFrequency} Hz, ±{r.Deviation} Hz, RBW {r.Rbw} Hz"; if (r.ModFrequency >= 2 * r.Rbw) { Assert.True(SpectrumAnalysis.Peaks(x, y, 6, floor + 6, rbw: r.Rbw).Count > 5, name + ": lines that are apart stay apart"); continue; }
            var p = SpectrumAnalysis.Peaks(x, y, 15, floor + 15, rbw: r.Rbw); Assert.True(p.Count == 1, $"{name}: {p.Count} peaks"); double error = Math.Abs(p[0].X - 1e9); Assert.True(error < Math.Max(.03 * r.Deviation, r.Rbw), $"{name}: {error:0} Hz from the carrier"); if (r.Deviation > 4 * step * 20) Assert.True(error < .03 * r.Deviation, $"{name}: {error:0} Hz"); seen++;
        }
        Assert.True(seen >= 30, $"{seen}");
    }
    [Theory, InlineData(10, 2.3), InlineData(6, 1.9)] public void Lines_that_the_filter_separates_stay_two_peaks(double excursion, double apart) { var y = Sum(-90, (4e5, -20), (4e5 + apart * 1e4, -20)); var l = SpectrumAnalysis.Peaks(X, y, excursion, -80, rbw: 1e4); Assert.Equal(2, l.Count); Assert.All(l, p => Assert.Equal(0, p.Width)); }
    [Fact] public void A_line_keeps_its_own_top() { var y = Sum(-90, (3e5, -20), (6e5, -20)); var l = SpectrumAnalysis.Peaks(X, y, 10, -80); Assert.Equal(2, l.Count); Assert.All(l, p => Assert.Equal(0, p.Width)); Assert.Equal([3e5, 6e5], l.Select(p => Math.Round(p.X / 100) * 100).Order()); y = Sum(-90, (3e5, -20), (3.12e5, -28)); var a = Assert.Single(SpectrumAnalysis.Peaks(X, y, 10, -80)); Assert.InRange(a.X, 2.99e5, 3.01e5); /* a much weaker line beside it does not move the peak */ }
    [Fact] public void A_signal_that_goes_on_outside_the_spectrum_has_no_center() { var y = Sum(-90, [.. Enumerable.Range(0, 7).Select(k => (k * 15e3, k == 4 ? -20.0 : -22))]); var p = Assert.Single(SpectrumAnalysis.Peaks(X, y, 10, -80)); Assert.Equal(0, p.Width); Assert.InRange(p.X, 59e3, 61e3); }
    [Fact] public void Occupied_band_of_a_flat_block() { var y = X.Select(x => x is >= 4e5 and <= 6e5 ? -20.0 : -120).ToArray(); var o = SpectrumAnalysis.Occupied(X, y, 99, 1e3)!; Assert.InRange(o.Bandwidth, 1.96e5, 2.0e5); Assert.InRange(o.Center, 4.99e5, 5.01e5); var ch = SpectrumAnalysis.Channels(X, y, 5e5, 2e5, 1e3, [(3e5, 1e5)]); Assert.Equal(3, ch.Count); Assert.True(ch[1].Relative < -90); }
    [Fact] public void Channels_beside_have_the_right_side() { var y = X.Select(x => x < 5e5 ? -60.0 : -40).ToArray(); var l = SpectrumAnalysis.Channels(X, y, 5e5, 1e5, 1e3, [(1.5e5, 1e5), (3e5, 1e5)]); Assert.Equal(["Channel", "Lower 1", "Upper 1", "Lower 2", "Upper 2"], l.Select(c => c.Name)); Assert.True(l[1].Offset < 0 && l[1].Dbm < l[2].Dbm - 15 && l[4].Offset == 3e5); }
    [Fact] public void Broadband_power_without_lines()
    {
        var r = new Random(1); double Looks(int n) { double e = 0; for (int i = 0; i < n; i++) e -= Math.Log(1 - r.NextDouble()); return e / n; } double step = 2.69e9 / 559; var noise = Enumerable.Range(0, 560).Select(_ => 10 * Math.Log10(1e-2 * Looks(14))).ToArray(); double all = -20 + 10 * Math.Log10(2.69e9 / 1e6 / 1.0645);
        Assert.InRange(SpectrumAnalysis.Broadband(noise, step, 1e6, false) - all, -1, 1); var line = noise.Select(v => v - 60).ToArray(); line[300] = 0; line[301] = -4; Assert.InRange(SpectrumAnalysis.Broadband(line, step, 1e6, false) - all + 60, -1, 1);
    }
    [Fact] public void Other_pass_bands_are_reported()
    {
        // passes below 24 MHz and from 280 to 540 MHz, 12 dB down in between; one single high point at 700 MHz does not count
        double[] x = [.. Enumerable.Range(0, 560).Select(i => 10e6 + i * 790e6 / 559)], y = [.. x.Select(f => f < 140e6 ? -1.5 - 11 * (f - 10e6) / 130e6 : f < 300e6 ? -12.5 + 11.6 * (f - 140e6) / 160e6 : f < 540e6 ? -.9 : f < 700e6 ? -.9 - 50 * (f - 540e6) / 160e6 : -50.9)]; y[500] = -2; y[300] = -.8;
        var q = ResponseAnalysis.Filter(x, y); Assert.Equal(FilterShape.BandPass, q.Shape); var o = Assert.Single(q.Others); Assert.True(double.IsNaN(o.Low)); Assert.InRange(o.High, 36e6, 38e6); Assert.InRange(o.DipAt, 138e6, 142e6); Assert.InRange(o.Dip, -12.6, -12.3); Assert.Equal(-1.5, o.Best, 2); Assert.Equal(10e6, o.BestAt);
        Assert.Empty(ResponseAnalysis.Filter(x, [.. x.Select(f => f < 300e6 ? -1.0 : -60)]).Others); double[] two = [.. x.Select(f => f is > 100e6 and < 200e6 ? -1.0 : f is > 400e6 and < 500e6 ? -2.0 : -40)]; o = Assert.Single(ResponseAnalysis.Filter(x, two).Others); Assert.InRange(o.Low, 397e6, 402e6); Assert.InRange(o.High, 498e6, 503e6); Assert.Equal(-40, o.Dip);
    }
    [Fact] public void No_value_stays_no_value() { Assert.True(double.IsNaN(SpectrumAnalysis.Log(double.NaN))); Assert.Equal(-300, SpectrumAnalysis.Log(0)); }
    [Fact] public void Line_of_one_point_is_not_overestimated() { double[] x = [0, 1, 2, 3, 4], y = [-90, -88, -20, -30, -90]; Assert.Equal(-20, SpectrumAnalysis.Vertex(x, y, 2).Y, 1); y = [-23, -21, -20, -21, -23]; Assert.Equal(2, SpectrumAnalysis.Vertex(x, y, 2).X, 6); }
    [Fact] public void Balance_of_i_and_q()
    {
        const int n = 4000; double[] i = new double[n], q = new double[n]; for (int k = 0; k < n; k++) { double p = 2 * Math.PI * .02 * k; i[k] = .1 * Math.Cos(p) + .002; q[k] = .1 * Math.Pow(10, .5 / 20) * Math.Sin(p + 2 * Math.PI / 180) - .001; } var r = IqImbalance.Of(new IqRecord(i, q, 1e6, 5e5, 1e9, DateTime.Now));
        Assert.InRange(Math.Abs(r.GainDb), .48, .52); Assert.InRange(Math.Abs(r.PhaseDeg), 1.95, 2.05); Assert.InRange(r.OffsetI, .0019, .0021); Assert.InRange(r.OffsetQ, -.0011, -.0009); Assert.InRange(Math.Abs(r.ImageDb), 28, 33);
    }
    [Fact] public void Width_of_a_gauss() { var y = X.Select(x => -10 - 3.0103 * Math.Pow((x - 5e5) / 5e4, 2)).ToArray(); var w = SpectrumAnalysis.Width(X, y, 3.0103)!.Value; Assert.InRange(w.High - w.Low, 0.999e5, 1.001e5); }
    [Fact] public void Noise_figure_of_known_numbers()
    {
        double kt = -173.83, enr = 15, k = 296, f2 = 8, f1 = 3, g = 20; double L(double d) => Math.Pow(10, d / 10); double T(double f) => 290 * (L(f) - 1); double On = 290 * L(enr) + k; double P(double t, double gain) => 10 * Math.Log10(t * L(gain)) + kt; double tb = T(f2);
        var r = ResponseAnalysis.NoiseFigure(1e9, P(On + tb, 0), P(k + tb, 0), 10 * Math.Log10((On + T(f1)) * L(g) + tb) + kt, 10 * Math.Log10((k + T(f1)) * L(g) + tb) + kt, enr, k); Assert.Equal(g, r.Gain, 1e-6); Assert.Equal(f1, r.Nf, 1e-6);
    }
    [Fact] public void Audio_crossings_and_limits()
    {
        double[] x = [100, 200, 400, 800], y = [-6, 0, 0, -12]; Assert.Equal(Math.Sqrt(2) * 100, AudioAnalysis.Cross(x, y, -3, 1, -1, true), 3); Assert.Equal(500, AudioAnalysis.Cross(x, y, -3, 1, 1, false), 6); Assert.True(double.IsNaN(AudioAnalysis.Cross(x, y, -20, 1, 1, true))); var t = new AudioTone { On = true, Lower = -1, Upper = 1 }; Assert.Equal(1, AudioAnalysis.Judge(t, 1.2)); Assert.Equal(-1, AudioAnalysis.Judge(t, -1.2)); Assert.Equal(0, AudioAnalysis.Judge(t, 0)); t.Lower = t.Upper = double.NaN; Assert.Null(AudioAnalysis.Judge(t, 0));
    }
    [Fact] public void Compression_point() { double[] pin = [.. Enumerable.Range(0, 41).Select(i => -30.0 + i)], g = [.. pin.Select(p => 20 - 10 * Math.Log10(1 + Math.Pow(10, (p - 5) / 10)))]; var c = ResponseAnalysis.Compression(pin, g); Assert.InRange(c.Gain, 19.8, 20.01); Assert.InRange(c.InputP1, -1.6, -.6); }
    [Fact] public void Impedance_of_a_fixture() { foreach (var k in new[] { FixtureKind.Series, FixtureKind.Shunt }) { Assert.Equal(75, ResponseAnalysis.Impedance(ResponseAnalysis.Transmission(new Cx(75, 0), k), k, false), 1e-6); Assert.Equal(75, ResponseAnalysis.Impedance(ResponseAnalysis.Transmission(new Cx(0, 75), k), k, true), 1e-6); } }
    [Fact] public void Finds_the_parts_of_a_crystal() { var x = Cmu.Axis(9.98e6, 10.05e6, 401); var m = CircuitModel.All.First(q => q.Name == "Quartz crystal"); double[] p = [12, 10e-3, 25.33e-15, 5e-12]; var y = x.Select(f => ResponseAnalysis.Transmission(m.Z(p, f), FixtureKind.Series)).ToArray(); var r = m.Fit(x, y, FixtureKind.Series)!; for (int i = 0; i < 4; i++) Assert.Equal(1, r.P[i] / p[i], .02); }
    [Fact] public void Finds_an_inductor() { var x = Cmu.Axis(1e6, 1e9, 201); var m = CircuitModel.All.First(q => q.Name == "Inductor"); double[] p = [1e-7, .15, 2.5e-13]; var y = x.Select(f => ResponseAnalysis.Transmission(m.Z(p, f), FixtureKind.Series)).ToArray(); var r = m.Fit(x, y, FixtureKind.Series)!; Assert.Equal(1, r.P[0] / p[0], .02); Assert.True(r.Rms < .05); }
    [Fact] public void Pulses_are_measured() { double[] t = [.. Enumerable.Range(0, 1000).Select(i => i * 1e-6)], y = [.. t.Select(v => v % 200e-6 is > 50e-6 and < 100e-6 ? -10.0 : -80)]; var p = IqAnalysis.Pulses(t, y); Assert.Equal(5, p.Count); Assert.Equal(50e-6, p[0].Width, 1.5e-6); Assert.Equal(200e-6, p[0].Period, 1e-6); }
    [Fact] public void Phase_noise_of_a_known_modulation() { double fs = 2e5, fm = 5000, beta = .01; int n = 32768; double[] i = new double[n], q = new double[n]; for (int k = 0; k < n; k++) { double ph = beta * Math.Sin(2 * Math.PI * fm * k / fs) + 2 * Math.PI * 100 * k / fs; (i[k], q[k]) = (Math.Cos(ph), Math.Sin(ph)); } var (f, s) = IqAnalysis.PhaseDensity(new IqRecord(i, q, fs, 5e4, 1e9, DateTime.Now)); double a = 0; for (int k = 0; k < f.Length; k++) if (Math.Abs(f[k] - fm) < 60) a += s[k] * (f[1] - f[0]); Assert.Equal(beta * beta / 2, a, beta * beta * .02); }
    [Fact] public void Traces_survive_a_file() { var t = new Trace { Name = "Test", X = [1e8, 2e8, 3e8], Y = [-10.5, -20.25, double.NaN], Rbw = 1e4 }; string f = Path.Combine(Path.GetTempPath(), $"cmu_{Guid.NewGuid():N}.csv"); try { File.WriteAllText(f, t.ToCsv()); var r = Trace.Read(f)[0]; Assert.Equal(t.X, r.X); Assert.Equal(t.Y[1], r.Y[1]); Assert.Equal(1e4, r.Rbw); Assert.Equal("dBm", r.YUnit); Assert.Contains("1E+08,-1.05E+01", File.ReadAllText(f)); } finally { File.Delete(f); } }
}
