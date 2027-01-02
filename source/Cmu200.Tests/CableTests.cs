// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text.Json;
using Cmu200.Core.Comm;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

/// <summary>The virtual cables of the simulator: every cable between its own connectors, with its part and its loss.</summary>
[Collection(TimeTests.Name)] public class CableTests
{
    private static (SimCmu Sim, Meters M) Open(params VirtualCable[] l) { var sim = new SimCmu { RealTime = false, Cables = l }; var c = new Cmu(new GpibConnection { Backend = GpibBackend.Simulator }, new SimAdapter(sim)); c.Connect(); var m = new Meters(c); m.ReadRanges(); return (sim, m); }
    private static VirtualCable Cable(string from, string to, double loss = 0, SimDut part = SimDut.Cable) => new() { From = from, To = to, Loss = loss, Part = part };
    private static MeasureSetup Setup(double level = -10, string output = "RF3", string input = "RF2", double f = 1e9) { var s = new MeasureSetup(); (s.Generator.On, s.Generator.Frequency, s.Generator.Level, s.Generator.Output, s.Input.Connector) = (true, f, level, output, input); s.Power = new() { Mode = PowerMode.Selective, Frequency = f, Bandwidth = 1e4 }; return s; }
    private static double Read(Meters m, MeasureSetup s) { m.Generate(s); return m.Power(s).Dbm; }

    [Fact] public void The_loss_is_exactly_what_was_chosen()
    {
        foreach (double loss in new[] { 0.0, 3, 20, 47.5, -6 }) { var (_, m) = Open(Cable("RF3", "RF2", loss)); Assert.Equal(-10 - loss, Read(m, Setup()), .1); } var (_, usual) = Open(new VirtualCable { Kind = CableLoss.Typical }); Assert.Equal(-10 - SimCmu.Typical(1e9), Read(usual, Setup()), .1);
    }
    [Fact] public void A_cable_works_only_at_its_own_connectors()
    {
        var (sim, m) = Open(Cable("RF3", "RF2", 10)); Assert.Equal(-20, Read(m, Setup()), .1); Assert.True(Read(m, Setup(-10, "RF3", "RF4")) < -90); Assert.True(Read(m, Setup(-20, "RF2", "RF4")) < -90); sim.Cables = [Cable("RF2", "RF4", 10)]; Assert.Equal(-30, Read(m, Setup(-20, "RF2", "RF4")), .1); Assert.True(Read(m, Setup()) < -70); sim.Cables = []; Assert.True(Read(m, Setup()) < -70);
        var c = Cable("RF3", "RF2"); c.On = false; sim.Cables = [c]; Assert.True(Read(m, Setup()) < -70);
    }
    [Fact] public void Between_RF_1_and_RF_2_it_works_in_both_directions()
    {
        var (sim, m) = Open(Cable("RF1", "RF2", 5)); Assert.Equal(-35, Read(m, Setup(-30, "RF1", "RF2")), .15); Assert.Equal(-35, Read(m, Setup(-30, "RF2", "RF1")), .15); sim.Cables = [Cable("RF1", "RF2", 0, SimDut.Amplifier)]; Assert.InRange(Read(m, Setup(-40, "RF1", "RF2")), -21, -19); Assert.True(Read(m, Setup(-30, "RF2", "RF1")) < -60); Assert.True(Cable("RF1", "RF2").Both && !Cable("RF1", "RF2", 0, SimDut.Amplifier).Both && !Cable("RF3", "RF2").Both);
    }
    [Fact] public void A_table_is_a_device_of_its_own()
    {
        var c = new VirtualCable { Kind = CableLoss.Table, F = [800e6, 880e6, 900e6, 920e6, 1000e6], Db = [50, 3, 1, 3, 50] }; Assert.Equal(50, c.At(1e8)); Assert.Equal(50, c.At(2e9)); Assert.Equal(2, c.At(890e6), 9); Assert.True(c.IsDevice);
        var (_, m) = Open(c); var s = Setup(0); s.Response = new() { Start = 800e6, Stop = 1000e6, Points = 101, Level = 0, Bandwidth = 1e4 }; double[] x = s.Response.Grid(); var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = 0 }; m.Response(s, d, default, () => { }); for (int i = 0; i < x.Length; i++) Assert.Equal(-c.At(x[i]), d.Dbm[i], .3); var f = ResponseAnalysis.Filter(x, d.Dbm); Assert.Equal(FilterShape.BandPass, f.Shape); Assert.Equal(900e6, f.Center, 1e6); Assert.Equal(-1, f.Best, .2);
    }
    /// <summary>An external loss in the settings takes the loss of the virtual cable away again, at the input and at the generator: as with the real unit.</summary>
    [Fact] public void The_external_loss_of_the_unit_corrects_the_cable()
    {
        var (_, m) = Open(Cable("RF3", "RF2", 20)); var s = Setup(); s.Input.Loss = 20; Assert.Equal(-10, Read(m, s), .1); s.Sweep.Set(990e6, 1010e6); Assert.Equal(-10, m.Spectrum(s).Y.Max(), .5); s.Signal.Center = 1e9; Assert.Equal(-10, IqAnalysis.Average(m.Signal(s).Record), .3); s.Input.Loss = 0; s.Generator.Loss = 20; s.Generator.Level = -15; Assert.Equal(-15, Read(m, s), .1);
        // the noise of the receiver goes up with it
        (s.Generator.On, s.Generator.Loss) = (false, 0); (s.Sweep.AutoDetector, s.Sweep.Detector, s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, Detector.Rms, false, 1e5); m.Generate(s); double low = m.Spectrum(s).Y.Average(); s.Input.Loss = 20; Assert.Equal(low + 20, m.Spectrum(s).Y.Average(), .6);
    }
    [Fact] public void The_loss_comes_behind_an_amplifier()
    {
        var (_, m) = Open(Cable("RF3", "RF2", 30, SimDut.Amplifier)); double small = Read(m, Setup(-40)) + 40, large = Read(m, Setup(0)); Assert.InRange(small, -11, -9); Assert.InRange(large, 14 - 30 - 1, 14 - 30 + .3); /* the output stays at the saturation of the amplifier */
        var s = Setup(0); m.Generate(s); s.Power.Frequency = 2e9; Assert.InRange(m.Power(s).Dbm, 2 * 19.4 - 32 - 30 - 2, 2 * 19.4 - 32 - 30 + 2); // its own harmonic
    }
    [Fact] public void Signals_from_outside_go_through_a_part_too()
    {
        var (sim, m) = Open(Cable("Oscillator", "RF2")); var s = Setup(); s.Generator.On = false; (s.Power.Frequency, s.Power.Bandwidth) = (1e9, 1e5); Assert.Equal(-6.2, Read(m, s), .2); sim.Cables = [Cable("Oscillator", "RF2", 4)]; Assert.Equal(-10.2, Read(m, s), .2); sim.Cables = [Cable("Oscillator", "RF2", 0, SimDut.LowPass)]; Assert.InRange(Read(m, s), -50, -46); sim.Cables = [Cable("Oscillator", "RF2", 40, SimDut.Amplifier)]; Assert.InRange(Read(m, s), -28, -26);
        s = Setup(); s.Input.Connector = "RF4"; s.Input.Attenuation = RxAttenuation.LowNoise; (s.Generator.On, s.Sweep.AutoDetector, s.Sweep.Detector, s.Sweep.AutoRbw, s.Sweep.Rbw) = (false, false, Detector.Rms, false, 1e6); s.Sweep.Set(990e6, 1010e6); double Noise(params VirtualCable[] l) { sim.Cables = l; m.Generate(s); return m.Spectrum(s).Y.Average(); } double none = Noise(), off = Noise(Cable("NoiseSourceOff", "RF4", 0, SimDut.Amplifier)), on = Noise(Cable("NoiseSource", "RF4", 0, SimDut.Amplifier)), behind = Noise(Cable("NoiseSource", "RF4", 20, SimDut.Amplifier)); Assert.True(on > off + 15 && off > none + .3, $"{none} {off} {on}"); Assert.Equal(on - 20, behind, 1.5);
        foreach (var (key, _) in VirtualCable.Sources) { sim.Cables = [Cable(key, "RF2")]; m.Spectrum(Setup()); Assert.Null(m.Unit.Error()); }
    }
    [Fact] public void Each_generator_goes_through_its_own_cable()
    {
        var (sim, m) = Open(Cable("RF3", "RF2", 10), Cable("RF2", "RF4", 0)); var s = Setup(-10); (s.Generator.AuxOn, s.Generator.AuxOutput, s.Generator.AuxFrequency, s.Generator.AuxLevel) = (true, "RF3", 1.1e9, -20); m.Generate(s); Assert.Equal(-20, m.Power(s).Dbm, .2); s.Power.Frequency = 1.1e9; Assert.Equal(-30, m.Power(s).Dbm, .6); sim.Cables = [Cable("RF3", "RF4", 20)]; s.Input.Connector = "RF4"; Assert.Equal(-40, m.Power(s).Dbm, .6); s.Generator.AuxOutput = "RF2"; m.Generate(s); Assert.True(m.Power(s).Dbm < -60); sim.Cables = [Cable("RF2", "RF4", 20)]; Assert.Equal(-40, m.Power(s).Dbm, .6);
        // both directions of the unit at one connector: that is measured inside the unit, without a cable
        sim.Cables = []; Assert.Equal(-30 - SimCmu.Typical(1e9), Read(m, Setup(-30, "RF2", "RF2")), .3);
    }
    [Fact] public void Audio_cables()
    {
        var (sim, m) = Open(Cable("AFOUT", "AFIN", 6.0206)); var u = m.Unit; u.AudioOut(0, true, false, 1000, .2); Assert.Equal(.1, u.ReadAudio(0).Rms, .001); Assert.True(u.ReadAudio(1).Rms < 1e-3); sim.Cables = [Cable("AFOUT", "AUX1")]; Assert.Equal(.2, u.ReadAudio(1).Rms, .002); Assert.True(u.ReadAudio(0).Rms < 1e-3); u.AudioOut(1, true, false, 2000, .1); Assert.Equal(1000, u.ReadAudio(1).Frequency, .5);
        sim.Cables = [Cable("AFOUT", "AFIN", -20, SimDut.AudioAmplifier)]; Assert.InRange(u.ReadAudio(0).Rms, 1.8, 2.1); var t = new VirtualCable { From = "AFOUT", To = "AFIN", Kind = CableLoss.Table, F = [100, 1000, 10000], Db = [0, 0, 40] }; sim.Cables = [t]; Assert.Equal(.2, u.ReadAudio(0).Rms, .002); u.AudioOut(0, true, false, 10000, .2); Assert.InRange(u.ReadAudio(0).Rms, .0019, .0021);
        sim.Cables = [Cable("AFOUT", "AFIN", 6.0206)]; var s = new MeasureSetup(); s.Audio.Mode = AudioMode.Multitone; Assert.DoesNotContain(ToneState.None, m.Multitone(s).State); sim.Cables = [Cable("AUX2", "AFIN")]; s.Audio.Mode = AudioMode.Harmonics; Assert.Equal(ToneState.None, m.AudioHarmonics(s).State[0]);
    }
    [Fact] public void Sound_from_outside_needs_its_cable()
    {
        var (sim, m) = Open(Cable("RF3", "RF2"), Cable("AUX2", "AUX1", 6.0206)); var s = Setup(-30, f: 145.5125e6); s.Generator.Modulation = Modulation.FmLive; m.Generate(s); m.Unit.AudioOut(1, true, false, 1000, .2); double Peak() => m.Fm(s, 145.5125e6, FmFilter.Wide, 0, 1000, 1, default).Peak; Assert.Equal(2830, Peak(), 70.0); sim.Cables = [Cable("RF3", "RF2")]; Assert.True(Peak() < 100); s.Generator.On = false; s.Generator.Modulation = Modulation.Off; m.Generate(s);
    }
    [Fact] public void The_self_test_of_the_unit_sees_the_cables()
    {
        var (sim, m) = Open(Cable("RF1", "RF4"), Cable("RF3", "RF2", 2)); var t = m.Unit.Tests().First(q => q.Name == "1->4/3->2 RF Loop Path 1"); Assert.Equal(UnitTestState.Passed, m.Unit.RunTest(t, default).State); sim.Cables = [Cable("RF3", "RF2")]; var r = m.Unit.RunTest(t, default); Assert.Equal(UnitTestState.Failed, r.State); Assert.All(r.Bad, q => Assert.StartsWith("RF 1", q.Name)); sim.Cables = [Cable("RF1", "RF4"), Cable("RF3", "RF2", 30)]; r = m.Unit.RunTest(t, default); Assert.Contains(r.Bad, q => q.Name.StartsWith("RF 3"));
    }

    // ------------------------------------------------------------------ the list
    [Fact] public void A_connector_has_one_cable()
    {
        VirtualCable a = Cable("RF3", "RF2"), b = Cable("RF2", "RF4"), c = Cable("RF1", "RF4"); a.On = true; b.On = false; Assert.Empty(VirtualCable.Plug([a, b, c], c)); b.On = true; Assert.Equal([a, c], VirtualCable.Plug([a, b, c], b)); Assert.True(b.On && !a.On && !c.On); var s = Cable("Antenna", "RF4"); Assert.Equal([b], VirtualCable.Plug([a, b, c, s], s)); var t = Cable("Antenna", "RF2"); Assert.Empty(VirtualCable.Plug([s, t], t)); /* two antennas are possible */
        var l = new List<VirtualCable>(); for (int i = 0; i < 12; i++) { var n = VirtualCable.Next(l); l.Add(n); Assert.Empty(VirtualCable.Plug(l, n)); } Assert.Equal(4, l.Count(q => q.On)); Assert.True(l.Where(q => q.On).SelectMany(q => new[] { q.From, q.To }).GroupBy(q => q).All(g => g.Count() == 1));
    }
    [Fact] public void Only_ends_and_parts_that_fit()
    {
        string[] starts = [.. VirtualCable.RfOut, .. VirtualCable.AfOut, .. VirtualCable.Sources.Select(s => s.Key)]; foreach (string from in starts) foreach (string was in VirtualCable.RfIn.Concat(VirtualCable.AfIn)) foreach (var part in Enum.GetValues<SimDut>()) foreach (var kind in Enum.GetValues<CableLoss>())
        {
            var c = new VirtualCable { From = from, To = was, Part = part, Kind = kind }; c.Fit(); Assert.Equal(from, c.From); Assert.NotEqual(c.From, c.To); Assert.Equal(VirtualCable.IsAudio(from), VirtualCable.IsAudio(c.To)); Assert.Contains(c.To, VirtualCable.Inputs(from)); Assert.Contains(c.Part, VirtualCable.Parts(from)); Assert.Contains(c.Kind, VirtualCable.Losses(from)); if (VirtualCable.Inputs(from).Contains(was)) Assert.Equal(was, c.To);
        }
        Assert.DoesNotContain("RF1", VirtualCable.Inputs("RF1")); Assert.DoesNotContain(SimDut.Mixer, VirtualCable.Parts("Antenna")); Assert.DoesNotContain(CableLoss.Typical, VirtualCable.Losses("AFOUT")); foreach (string c in starts.Where(c => c != "Antenna")) Assert.NotEqual(c, VirtualCable.Label(c)); foreach (string from in starts) foreach (var p in VirtualCable.Parts(from)) Assert.DoesNotContain(VirtualCable.PartName(p), Enum.GetNames<SimDut>().Except(["Mixer", "Antenna"]));
    }
    [Fact] public void A_wrong_file_is_repaired()
    {
        var l = JsonSerializer.Deserialize<List<VirtualCable>>("""[null, {"From":"RF9","To":null}, {"From":"AFOUT","To":"RF2","Loss":9999}, {"F":[2,1],"Db":[1,1]}, {"F":[1,2],"Db":[1]}, {"From":null}]"""); l = VirtualCable.Check(l); Assert.Equal(5, l.Count); Assert.Equal("RF3", l[0].From); Assert.Equal("AFIN", l[1].To); Assert.Equal(VirtualCable.Most, l[1].Loss); Assert.Empty(l[2].F); Assert.Empty(l[3].F); Assert.Equal(1, l.Count(c => c.On && c.To == "RF2")); Assert.Equal(3, VirtualCable.Check(null).Count);
        string text = JsonSerializer.Serialize(VirtualCable.Start()); Assert.DoesNotContain("Describe", text); Assert.DoesNotContain("IsDevice", text);
    }
    /// <summary>The choice "Simulated part" of older settings becomes a cable between the same connectors, with the same result.</summary>
    [Fact] public void The_simulated_part_of_older_versions_becomes_a_cable()
    {
        foreach (var part in Enum.GetValues<SimDut>().Where(p => p is not (SimDut.AudioAmplifier or SimDut.Radio or SimDut.Tuner)))
        {
            var (l, device) = VirtualCable.Before(part, "RF2", "RF4"); Assert.Equal(SimDut.Cable, device); var s = Setup(-20, "RF2", "RF4"); s.Power.Bandwidth = 1e6; var (sim, m) = Open([.. l]); double now = Read(m, s); sim.Dut = part; m.Generate(s); double old = m.Power(s).Dbm; Assert.True(Math.Abs(now - old) < (now < -80 ? 4 : part == SimDut.Attenuator ? 5 : .7) /* an attenuator of 20 dB is exactly that now, without the loss of the cable */, $"{part}: {old} dBm before, {now} dBm as a cable");
        }
        Assert.Equal(SimDut.Radio, VirtualCable.Before(SimDut.Radio, "RF3", "RF2").Device); Assert.Equal(("RF3", "RF2"), VirtualCable.Before(SimDut.BandPass, "RF2", "RF2").Cables[0] is var c ? (c.From, c.To) : default);
    }
    [Fact] public void A_wizard_takes_the_device_of_the_user()
    {
        VirtualCable[] mine = [Cable("RF3", "RF2", 12)], plain = [new() { Kind = CableLoss.Typical }], filter = [Cable("RF3", "RF2", 0, SimDut.LowPass)], mixer = [Cable("RF3", "RF2", 3, SimDut.Mixer)], antenna = [Cable("Antenna", "RF2")], coil = [Cable("RF3", "RF2", 0, SimDut.Inductor)];
        VirtualCable? Of(SimDut step, VirtualCable[] l, string output = "RF3", string input = "RF2") => VirtualCable.ForStep(step, l, output, input); Assert.Same(mine[0], Of(SimDut.BandPass, mine)); Assert.Same(mine[0], Of(SimDut.Amplifier, mine)); Assert.Same(mine[0], Of(SimDut.NoiseThroughAmplifier, mine)); Assert.Same(filter[0], Of(SimDut.NoiseThroughFilter, filter)); Assert.Same(mixer[0], Of(SimDut.Mixer, mixer)); Assert.Same(antenna[0], Of(SimDut.Antenna, antenna)); Assert.Same(coil[0], Of(SimDut.Crystal, coil));
        Assert.Null(Of(SimDut.Cable, mine)); Assert.Null(Of(SimDut.BandPass, plain)); Assert.Null(Of(SimDut.BandPass, mixer)); Assert.Null(Of(SimDut.Mixer, mine)); Assert.Null(Of(SimDut.Crystal, mine)); Assert.Null(Of(SimDut.BandPass, antenna)); Assert.Null(Of(SimDut.Antenna, mine)); Assert.Null(Of(SimDut.BandPass, mine, "RF1")); Assert.Null(Of(SimDut.BandPass, mine, "RF3", "RF4")); Assert.Null(Of(SimDut.BridgeAntenna, mine)); Assert.Null(Of(SimDut.NoiseSource, mine));
        // the cables of the wizard are still there: the reference takes their loss away, and the device of the user is left
        var (sim, m) = Open(); sim.Dut = SimDut.Cable; double zero = Read(m, Setup()); sim.Example(SimDut.BandPass, mine[0]); Assert.Equal(-12, Read(m, Setup()) - zero, .1);
    }
}
