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

/// <summary>Self-tests of the unit, audio without a cable, slope of filters, notes of curves.</summary>
public class FunctionTests
{
    private static (SimCmu Sim, Meters M) Open() { var sim = new SimCmu { RealTime = false }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }

    // ------------------------------------------------------------ answers that a real unit gave
    [Fact] public void Voltages_of_a_board_are_read()
    {
        var l = Cmu.Lines("\"IQIF eeprom access tested --- OK !\",\"1 +28V [ 24.300 .. 29.500] : 27.442 V\",\"6 -12V [-13.200 ..-10.800] : -12.504 V\",\"91 Boardtemp [ 0.0 .. 80.0 ] : 47.9 Deg C\",\"8 DIAG+0.8V [ 1.000 .. 2.000] : 0.000 V\",\"END_OF_TEST\"", out _);
        Assert.Equal(5, l.Count); Assert.True(l[0].Good); Assert.True(l[1].Good); Assert.StartsWith("27.442", l[1].Value); Assert.True(l[2].Good); Assert.True(l[3].Good); Assert.Contains("47.9", l[3].Value); Assert.False(l[4].Good);
    }
    [Fact] public void Levels_of_a_loop_are_read()
    {
        var l = Cmu.Lines("\"1->1 Ok : 10.000 M, Bd.1, Exp. -33.0 dBm, Meas. -32.7 dBm\",\"1->1 Ok :1000.000 M, Bd.2, Exp. -72.0 dBm, Meas. -73.0 dBm\",\"1->4 Err.: 20.000 M, Bd.1, Exp. -35.0 dBm, Meas. ---\",\"END_OF_TEST\"", out _);
        Assert.Equal(3, l.Count); Assert.Equal(new bool?[] { true, true, false }, l.Select(q => q.Good)); Assert.Contains("1000 MHz", l[1].Name); Assert.Equal("no signal", l[2].Value);
    }
    [Fact] public void Boards_that_passed_and_boards_that_are_missing()
    {
        var l = Cmu.Lines("\"REF\",\":\",\"passed\",\"CMU-B21Var14\",\":\",\"Base Board\",\":\",\"passed\",\"FE\",\":\",\"failed\",\"END_OF_TEST\"", out _); Assert.Equal(2, l.Count(q => q.Good == true)); Assert.Single(l, q => q.Good == false);
        l = Cmu.Lines("\"RxTx Board 2 is not available\",\"END_OF_TEST\"", out string say); Assert.Empty(l); Assert.Contains("not available", say);
    }

    // ------------------------------------------------------------ the tests with the simulator
    [Fact] public void Tests_that_write_in_the_unit_are_never_offered()
    {
        var (sim, m) = Open(); var l = m.Unit.Tests(); Assert.True(l.Length > 12); Assert.All(l, t => Assert.False(t.Number is 1 or 2 or 3 or >= 11 and <= 14 or >= 23 and <= 25, $"{t.Number} {t.Name}")); Assert.False(sim.Overwritten);
    }
    [Fact] public void A_test_passes_fails_or_is_not_there()
    {
        var (sim, m) = Open(); var l = m.Unit.Tests(); UnitTestResult Run(string n) => m.Unit.RunTest(l.First(t => t.Name == n), default); var a = Run("FE Selftest"); Assert.Equal(UnitTestState.Passed, a.State); Assert.True(a.Lines.Count > 3); sim.BadBoard = l.First(t => t.Name == "FE Selftest").Name; a = Run("FE Selftest"); Assert.Equal(UnitTestState.Failed, a.State); Assert.Contains(a.Lines, q => q.Good == false); Assert.Equal(UnitTestState.Missing, Run("RXTX 2 Selftest").State);
    }
    [Fact] public void A_calibration_of_the_unit_is_apart_from_the_tests()
    {
        var (sim, m) = Open(); var l = m.Unit.Calibrations(); Assert.Contains(l, c => c.Name == "FM Modulation Calibration" && c.Number == 12); Assert.Contains(l, c => c.Name == "Audio Board Calibration" && c.Number == 11); Assert.Contains(l, c => c.Name == "Settle Time Calibration" && c.Number == 25);
        Assert.DoesNotContain(m.Unit.Tests(), t => t.Name.Contains("Calibration")); Assert.False(sim.Overwritten); /* asking for the list starts nothing */ Assert.True(l.First(c => c.Name.StartsWith("Audio")).Fits(o => o == "B41")); Assert.False(l.First(c => c.Name.StartsWith("L1")).Fits(o => o == "B41"));
        var r = m.Unit.Calibrate(l.First(c => c.Name == "FM Modulation Calibration")); Assert.Equal(UnitTestState.Passed, r.State); Assert.True(sim.Overwritten); sim.NoTests = true; var (_, old) = Open(); Assert.NotEmpty(old.Unit.Calibrations());
    }
    [Fact] public void A_loop_test_gives_both_connectors()
    {
        // the unit takes the other connector each time the same test is started: one run showed only RF 1 to RF 4, and never the errors of the other cable
        var (sim, m) = Open(); sim.Dut = SimDut.Cable; var l = m.Unit.Tests(); foreach (var (name, one, two) in new[] { ("1->4/3->2 RF Loop Path 1", "RF 1 to RF 4", "RF 3 to RF 2"), ("Internal RF Loop Path 1", "RF 1 to RF 1", "RF 2 to RF 2"), ("Internal AuxTx Loop Path 1", "RF 1 to RF 1", "RF 2 to RF 2"), ("Internal AuxTxW LoopPath 1", "RF 1 to RF 1", "RF 2 to RF 2") })
            for (int again = 0; again < 2; again++) { double last = 0; int most = 0; var r = m.Unit.RunTest(l.First(t => t.Name == name), default, (q, p) => { Assert.True(p >= last - 1e-9); last = p; most = Math.Max(most, q.Lines.Count); }); Assert.Equal(UnitTestState.Passed, r.State); int a = r.Lines.Count(x => x.Name.StartsWith(one + ",")), b = r.Lines.Count(x => x.Name.StartsWith(two + ",")); Assert.True(a >= 10 && a == b, $"{name}: {a} and {b}"); Assert.Equal(2, r.Lines.Count(x => x.Name.EndsWith("all levels") && x.Value.EndsWith("good"))); Assert.StartsWith(one, r.Lines[0].Name); Assert.True(most > a); }
        sim.BadBoard = "Internal RF Loop Path 1"; var bad = m.Unit.RunTest(l.First(t => t.Name == sim.BadBoard), default); Assert.Equal(UnitTestState.Failed, bad.State); Assert.Contains(bad.Bad, x => x.Name.StartsWith("RF 1")); Assert.Contains(bad.Bad, x => x.Name.StartsWith("RF 2")); Assert.False(sim.Overwritten);
    }
    [Fact] public void After_a_test_the_receiver_gets_its_signal_again()
    {
        var (sim, m) = Open(); m.Unit.RunTest(m.Unit.Tests().First(t => t.Name == "FE Selftest"), default); Assert.False(sim.Deaf); // the unit itself showed -83 dB for a cable after this test, without any error
    }
    [Fact] public void Levels_of_one_connection_agree_and_of_two_connections_do_not()
    {
        double[] f = [.. Enumerable.Range(0, 201).Select(i => 1e8 + 3.5e6 * i)], low = [.. f.Select(v => v / 100)], thru = [.. Enumerable.Range(0, 201).Select(i => -1.2 - .013 * i)], gap = [.. Enumerable.Range(0, 201).Select(i => -27.3 + .07 * i)], near = [.. thru.Select(v => v + .3)], part = [.. thru.Select((v, i) => i > 150 ? v - 20 : v)], once = [.. thru.Select((v, i) => i == 9 ? v - 5 : v)];
        Assert.Equal(0, ResponseAnalysis.Differ(f, thru, -40, near, -30)); Assert.InRange(ResponseAnalysis.Differ(f, thru, -40, gap, -30), -27, -25); Assert.InRange(ResponseAnalysis.Differ(f, part, -40, thru, -30), 19, 21); Assert.Equal(0, ResponseAnalysis.Differ(f, thru, -40, once, -30)); Assert.InRange(ResponseAnalysis.Differ([1e8], [-1.0], 0, [-4.0], 0, true), -3.1, -2.9);
        Assert.Equal(0, ResponseAnalysis.Differ(low, thru, -40, gap, -30, highest: 2.7e9)); Assert.InRange(ResponseAnalysis.Differ(low, thru, -40, gap, -30), -27, -25); // the part below 10 MHz only counts when there is nothing else
        double[] weak = [.. thru.Select(v => v - 60)], noise = [.. thru.Select((v, i) => v - 60 + 6 * Math.Sin(i * 7.0))]; Assert.Equal(0, ResponseAnalysis.Differ(f, noise, -40, weak, -30)); // too little signal to say anything
        Assert.True(ResponseAnalysis.Differ([1e8, 2e8, 3e8], [-1, -1, -1], -40, [-20, -20, -20], -30) < -15); Assert.True(ResponseAnalysis.Differ([1e8], [-1], -40, [-20], -30) < -15);
    }
    [Fact] public void A_firmware_without_the_tests_gives_an_empty_list() { var (sim, m) = Open(); sim.NoTests = true; Assert.Empty(m.Unit.Tests()); }
    [Fact] public void The_audio_test_finds_a_cable_that_is_missing_and_a_part_out_of_step()
    {
        var (sim, m) = Open(); var t = UnitTest.Audio[1]; Assert.Equal(UnitTestState.Passed, m.AudioTest(t, default).State); sim.AudioCable[1] = false; var r = m.AudioTest(t, default); Assert.Equal(UnitTestState.Failed, r.State); Assert.Contains("cable", r.Remark); (sim.AudioCable[1], sim.AudioOutOfStep) = (true, true); r = m.AudioTest(t, default); Assert.Equal(UnitTestState.Failed, r.State); Assert.Contains("375", r.Remark);
    }

    // ------------------------------------------------------------ audio
    [Fact] public void Without_a_cable_there_are_no_audio_results()
    {
        var (sim, m) = Open(); sim.AudioCable[0] = false; var s = new MeasureSetup(); s.Audio.Mode = AudioMode.Harmonics; var h = m.AudioHarmonics(s); Assert.Equal(ToneState.None, h.State[0]); Assert.Null(h.Db[0]); s.Audio.Mode = AudioMode.Multitone; var t = m.Multitone(s); Assert.Equal(ToneState.None, t.State[0]); Assert.Null(t.Db[0]);
        s.Audio.Mode = AudioMode.Sweep; s.Audio.Sweep.Points = 9; var d = new AudioSweepData { X = s.Audio.Sweep.Grid(), With = s.Audio }; m.AudioSweep(s, d, default, () => { }); Assert.Equal(ToneState.None, AudioAnalysis.State(d, 0)); Assert.Empty(AudioAnalysis.Sweep(d, 0));
    }
    [Fact] public void With_a_cable_the_harmonics_are_real() { var (_, m) = Open(); var s = new MeasureSetup(); s.Audio.Mode = AudioMode.Harmonics; var h = m.AudioHarmonics(s); Assert.Equal(ToneState.Good, h.State[0]); Assert.True(h.Db[0]!.Count(v => !double.IsNaN(v)) >= 7); Assert.InRange(h.Thd[0], -75, -50); }
    [Fact] public void The_level_at_the_output_can_be_the_reference() { var (_, m) = Open(); var s = new MeasureSetup(); s.Audio.Channels = 1; s.Audio.Mode = AudioMode.Multitone; s.Audio.Ch[1].Reference = -1; var t = m.Multitone(s); Assert.InRange(t.Volts[1]![0], .0095, .0105); /* 0.2 V is the sum of 20 tones */ foreach (var q in s.Audio.Ch[1].Tones.Skip(5)) q.On = false; var few = m.Multitone(s); Assert.InRange(few.Volts[1]![0], .038, .042); Assert.InRange(few.Db[1]![0], -.3, .3); Assert.All(t.Db[1]!.Where(v => !double.IsNaN(v)), v => Assert.InRange(v, -.3, .3)); }

    // ------------------------------------------------------------ slope of a filter
    private static (double[] X, double[] Y) Filter(int order, bool low, double floor = -200, int n = 401) { double[] x = [.. Enumerable.Range(0, n).Select(i => 100e6 + i * 2.4e9 / (n - 1))]; double fc = low ? 500e6 : 1.2e9; var rnd = new Random(1); return (x, [.. x.Select(f => 10 * Math.Log10(1 / (1 + Math.Pow(low ? f / fc : fc / f, 2 * order)) + Math.Pow(10, (floor + 2 * rnd.NextDouble()) / 10)))]); }
    [Theory] [InlineData(1, true)] [InlineData(3, true)] [InlineData(5, true)] [InlineData(7, true)] [InlineData(2, false)] [InlineData(4, false)] [InlineData(7, false)]
    public void The_slope_of_a_filter_is_found(int order, bool low) { var (x, y) = Filter(order, low); var r = DeviceAnalysis.Analyze(x, y, new() { Kind = low ? DeviceKind.LowPass : DeviceKind.HighPass })!; Assert.InRange(r.Steepness / (6.0206 * order), order == 1 ? .8 : .88, 1.05); /* order 1 falls only 14 dB in this sweep: near the edge the curve still bends */ Assert.Equal(order, r.Order); Assert.Equal(r.Steepness * 3.32193, r.PerDecade, 6); }
    [Fact] public void The_noise_floor_does_not_make_the_slope_smaller() { var (x, y) = Filter(5, true, -45); var r = DeviceAnalysis.Analyze(x, y, new() { Kind = DeviceKind.LowPass })!; Assert.InRange(r.Steepness, 26, 32); Assert.True(r.SteepTo < 42); }
    [Fact] public void Too_little_of_the_slope_gives_a_reason() { var (x, y) = Filter(3, true); int n = Array.FindIndex(y, v => v < -5); var r = DeviceAnalysis.Analyze(x[..n], y[..n], new() { Kind = DeviceKind.LowPass })!; Assert.True(double.IsNaN(r.Steepness)); Assert.Contains("wider", r.SteepWhy); }

    // ------------------------------------------------------------ notes
    [Theory] [InlineData("one line")] [InlineData("two\nlines: with a colon")] [InlineData("a path C:\\new\\table, and # signs")] [InlineData("")]
    public void Notes_are_saved_with_the_curve(string note)
    {
        var t = new Trace { Name = "Test", X = [1, 2, 3], Y = [4, 5, 6], Note = note }; t.Notes["Input"] = "RF2"; string f = Path.Combine(Path.GetTempPath(), $"cmu_{Guid.NewGuid():N}.csv"); try { File.WriteAllText(f, t.ToCsv()); var r = Trace.Read(f)[0]; Assert.Equal(note, r.Note); Assert.Equal("RF2", r.Notes["Input"]); Assert.False(r.Notes.ContainsKey("Note")); Assert.Equal(3, r.X.Length); } finally { File.Delete(f); }
    }
    [Fact] public void An_output_can_follow_a_frequency() { var o = new AudioOutput { Followed = FollowedLevel.PeakFrequency, FromVolts = 1, ToVolts = 5 }; Assert.True(o.FollowsFrequency && o.WholeSpan); Assert.Equal(3, o.VoltsFor(1e9, .9e9, 1.1e9), 9); Assert.Equal(1, o.VoltsFor(.5e9, .9e9, 1.1e9), 9); Assert.Equal(5, o.VoltsFor(2e9, .9e9, 1.1e9), 9); }
}
