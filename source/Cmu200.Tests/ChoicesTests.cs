// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Xunit;

namespace Cmu200.Tests;

/// <summary>No combination of choices may be left that gives a wrong result.</summary>
public class ChoicesTests
{
    private static List<string> Fit(MeasureSetup s, bool burst = false, CmuInfo? i = null) => Choices.Fit(s.Input, s.Sweep, s.Power, burst, s.Signal, s.Response, s.Generator, i);
    private static MeasureSetup New() => new() { Input = new(), Sweep = new(), Power = new(), Signal = new(), Response = new(), Generator = new(), Audio = new() };

    [Fact]
    public void The_usual_settings_stay_as_they_are() { var s = New(); Assert.Empty(Fit(s)); Assert.Equal(1e6, s.Power.Bandwidth); Assert.Equal("NYQ F2M", s.Signal.Filter); Assert.Equal(0, s.Generator.ModFilter); }

    [Fact]
    public void After_a_correction_everything_fits()
    {
        int n = 0; foreach (string input in new[] { "RF1", "RF2", "RF4" }) foreach (var mode in Enum.GetValues<PowerMode>()) foreach (bool burst in new[] { false, true }) foreach (var source in Enum.GetValues<TriggerKind>()) foreach (double f in new[] { 50e3, 3e5, 1e6, 1.5e6, 1e9 }) foreach (double b in Choices.PowerBandwidths)
        {
            var s = New(); s.Input.Connector = input; (s.Power.Mode, s.Power.Frequency, s.Power.Bandwidth, s.Power.PulseBandwidth) = (mode, f, b, Math.Max(1e3, b)); s.Sweep.Trigger.Source = s.Power.Trigger.Source = s.Signal.Trigger.Source = source; s.Signal.Center = f; Fit(s, burst); Assert.Empty(Fit(s, burst)); n++;
            Assert.False(input == "RF4" && (s.Power.Mode == PowerMode.Wideband || s.Power.Trigger.Source == TriggerKind.RfPower || s.Sweep.Trigger.Source == TriggerKind.RfPower || s.Signal.Trigger.Source == TriggerKind.RfPower)); Assert.True(input == "RF4" || s.Power.Mode == mode && s.Power.Trigger.Source == source);
            Assert.Contains(s.Power.Bandwidth, Choices.Powers(f, s.Power.Mode == PowerMode.Tracking, false)); Assert.Contains(s.Power.PulseBandwidth, Choices.Powers(f, false, true)); Assert.Contains(s.Signal.IqFilter, Choices.Records(f, true)); Assert.True(s.Power.Bandwidth <= Math.Max(5e4, f) && s.Signal.IqFilter.Bandwidth <= 2 * f * 1.001);
        }
        Assert.True(n > 5000);
    }

    [Fact]
    public void The_filter_of_the_generator_is_never_narrower_than_the_modulation()
    {
        double[] widths = [300e3, 30e3, double.PositiveInfinity]; foreach (var m in Enum.GetValues<Modulation>()) foreach (double f in new[] { 0.0, 1e3, 15e3, 16e3, 50e3, 150e3, 151e3, 300e3 }) foreach (double d in new[] { 0.0, 5e3, 75e3, 149e3, 5e5 }) for (int filter = 0; filter < 3; filter++)
        {
            var s = New(); var g = s.Generator; (g.Modulation, g.ModFrequency, g.FmFrequency, g.FmDeviation, g.ModFilter) = (m, m == Modulation.Ssb ? -f : f, Math.Clamp(f, 1, 50e3), d, filter); bool was = widths[filter] >= Choices.Width(g); var said = Fit(s); Assert.True(widths[g.ModFilter] >= Choices.Width(g)); Assert.Equal(was, said.Count == 0); Assert.Equal(was, g.ModFilter == filter); Assert.Contains(g.ModFilter, Choices.ModFilters(g));
        }
    }

    [Fact]
    public void A_reflection_is_measured_at_the_frequency_of_the_generator()
    {
        foreach (var job in Enum.GetValues<ResponseJob>()) foreach (var (k, o) in new[] { (1.0, 0.0), (2, 0), (3, 0), (1, 1e7), (-1, 1e9) }) { var s = New(); (s.Response.Job, s.Response.Factor, s.Response.Offset) = (job, k, o); Fit(s); if (job == ResponseJob.Reflection) Assert.True(Choices.Same(s.Response)); else Assert.Equal((k, o), (s.Response.Factor, s.Response.Offset)); Assert.Equal(job != ResponseJob.Reflection && o == 0 && k > 1 ? (int)k : 0, Choices.Harmonic(s.Response)); }
    }

    [Fact]
    public void Modulations_of_a_missing_option_are_switched_off()
    {
        Assert.True(Choices.Has(null, Modulation.FmStereo)); foreach (var (option, m) in new[] { ("K14", Modulation.FmStereo), ("K29", Modulation.FmLive) })
        {
            var i = new CmuInfo(); var s = New(); s.Generator.Modulation = m; Assert.Single(Fit(s, false, i)); Assert.Equal(Modulation.Off, s.Generator.Modulation); i.Options.Add(new(option, "V1", "", "", true)); s.Generator.Modulation = m; Assert.Empty(Fit(s, false, i)); Assert.Equal(m, s.Generator.Modulation);
        }
    }

    [Fact]
    public void One_connector_cannot_be_both_ends_of_a_device()
    {
        foreach (string a in new[] { "RF1", "RF2", "RF3" }) foreach (string b in new[] { "RF1", "RF2", "RF4" }) { var s = New(); (s.Generator.Output, s.Input.Connector) = (a, b); Assert.Equal(a == b, Choices.OneConnector(s)); s.Input.RxPath = IqPath.IqInOut; Assert.False(Choices.OneConnector(s)); }
    }

    [Fact]
    public void The_audio_filter_lets_every_tone_through_when_it_is_compared_with_the_output()
    {
        foreach (var mode in Enum.GetValues<AudioMode>()) foreach (var kind in Enum.GetValues<AudioSweepKind>()) foreach (bool dc in new[] { false, true }) foreach (bool same in new[] { false, true }) foreach (int channels in new[] { 0, 1, 2 }) foreach (var filter in AudioFilters.All) foreach (double tone in new[] { 30.0, 1000, 3000 })
        {
            var a = new AudioSettings { Mode = mode, Channels = channels, SameForBoth = same }; a.Check(); a.Sweep.Kind = kind; a.Sweep.Frequency = tone; foreach (var c in a.Ch) { (c.In.Dc, c.In.Filter, c.In.Weighting, c.HarmonicFrequency) = (dc, filter.Number, "A", Math.Max(500, tone)); } bool compares = mode != AudioMode.Values && !(mode == AudioMode.Sweep && kind == AudioSweepKind.RfLevel); Assert.Equal(compares, a.Compares);
            for (int n = 0; n < 2; n++) { var (lo, hi) = a.Needs(n); var bands = a.Bands(n); Assert.NotEmpty(bands); Assert.Contains(bands, b => b.Number == a.UsedFilter(n)); if (bands.Any(b => b.Number == filter.Number)) Assert.Equal(filter.Number, a.UsedFilter(n)); if (compares) Assert.All(bands, b => Assert.True(b.Lo <= lo && b.Hi >= hi)); }
            var used = a.Copy().AsUsed(); for (int n = 0; n < 2; n++) { Assert.Equal(compares ? "OFF" : "A", used.Ch[n].In.Weighting); Assert.Equal(compares ? a.UsedFilter(n) : filter.Number, used.Ch[n].In.Filter); Assert.Equal(("A", filter.Number), (a.Ch[n].In.Weighting, a.Ch[n].In.Filter)); }
        }
    }
}
