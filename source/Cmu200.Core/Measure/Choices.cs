// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>
/// Which settings make sense together. The lists of the program only show what is possible here, and <see cref="Fit"/> corrects a setting that does not fit any more because another one was changed.
/// So no combination can give a result that looks right and is not.
/// </summary>
public static class Choices
{
    // ------------------------------------------------------------------ response
    /// <summary>The receiver measures at the frequency of the generator.</summary>
    public static bool Same(ResponseSettings r) => r.Factor == 1 && r.Offset == 0;
    /// <summary>2 or 3 when the receiver measures this harmonic of the generator, otherwise 0.</summary>
    public static int Harmonic(ResponseSettings r) => r.Offset == 0 && r.Factor is 2 or 3 ? (int)r.Factor : 0;
    /// <summary>Generator and receiver at one connector measure the unit itself, not what is connected to it.</summary>
    public static bool OneConnector(MeasureSetup s) => s.Input.RxPath is IqPath.Bypass or IqPath.BypassWithOutput && s.Generator.TxPath is IqPath.Bypass or IqPath.BypassWithOutput && s.Generator.Output == s.Input.Connector;

    // ------------------------------------------------------------------ input, power meter, records
    /// <summary>The detector for the power of all signals together is behind RF 1 and RF 2; RF 4 IN has none.</summary>
    public static bool HasDetector(string connector) => connector != "RF4";
    public static readonly double[] PowerBandwidths = [10, 20, 50, 100, 200, 500, 1e3, 2e3, 5e3, 1e4, 2e4, 5e4, 1e5, 2e5, 5e5, 1e6, 2e6];
    /// <summary>The bandwidths of the power meter. With the frequency counter at most 1 MHz. Never more than the frequency itself: a wider filter also takes the carrier of the receiver, at 0 Hz.</summary>
    public static double[] Powers(double frequency, bool counter, bool burst) => [.. PowerBandwidths.Where(b => b <= Math.Max(5e4, frequency) && (!counter || b <= 1e6) && (!burst || b >= 1e3))];
    /// <summary>The filters of the I/Q recorder: above 2 MHz only with the option U65, and never so wide that the record goes past 0 Hz, where the mirror image of the signal is.</summary>
    public static IqFilter[] Records(double center, bool wide) => [.. Cmu.Filters.Where(f => (wide || f.Bandwidth < 2.5e6) && f.Bandwidth <= 2 * center * 1.0001)];

    // ------------------------------------------------------------------ generator
    /// <summary>The bandwidth in Hz that the modulation needs (FM: Carson). 0 = the filter of the modulator has no part in it.</summary>
    public static double Width(GeneratorSettings g) => g.Modulation switch
    {
        Modulation.Am or Modulation.Dsb or Modulation.Ssb => 2 * Math.Abs(g.ModFrequency), Modulation.Fm => 2 * (g.FmDeviation + g.FmFrequency),
        Modulation.FmStereo => 2 * (g.PilotDeviation + g.AudioDeviation + (g.AudioMapping == "MONO" ? 19e3 : 38e3 + g.AudioFrequency)), _ => 0
    };
    /// <summary>The filters of the modulator that let the whole modulation through: 0 = 300 kHz, 1 = 30 kHz, 2 = off.</summary>
    public static int[] ModFilters(GeneratorSettings g) => Width(g) switch { <= 30e3 => [0, 1, 2], <= 300e3 => [0, 2], _ => [2] };
    /// <summary>The modulations of this unit; all of them as long as no unit is connected.</summary>
    public static bool Has(CmuInfo? i, Modulation m) => i == null || (m != Modulation.FmStereo || i.HasStereo) && (m != Modulation.FmLive || i.HasLiveFm);

    /// <summary>Corrects everything that does not fit together. Returns what was changed, for the user; empty = nothing.</summary>
    /// <param name="burst">The power meter shows the power against time.</param><param name="g">Null = leave the generator as it is.</param><param name="i">The unit, null = not connected.</param>
    public static List<string> Fit(InputSettings input, SweepSettings sweep, PowerSettings power, bool burst, SignalSettings signal, ResponseSettings response, GeneratorSettings? g, CmuInfo? i)
    {
        var l = new List<string>(); string Hz(double f) => f >= 1e6 ? FormattableString.Invariant($"{f / 1e6:0.###} MHz") : f >= 1e3 ? FormattableString.Invariant($"{f / 1e3:0.###} kHz") : FormattableString.Invariant($"{f:0} Hz");
        if (response.Job == ResponseJob.Reflection && !Same(response)) { (response.Factor, response.Offset) = (1, 0); l.Add("The receiver measures a reflection at the frequency of the generator."); }
        if (!HasDetector(input.Connector) && input.RxPath is IqPath.Bypass or IqPath.BypassWithOutput)
        {
            if (power.Mode == PowerMode.Wideband) { power.Mode = PowerMode.Selective; if (!burst) l.Add("RF 4 IN has no wideband detector: the power meter now measures Selective."); }
            bool trigger = false; foreach (var t in new[] { sweep.Trigger, power.Trigger, signal.Trigger }) if (t.Source == TriggerKind.RfPower) { t.Source = TriggerKind.IfPower; trigger = true; } if (trigger) l.Add("RF 4 IN has no wideband detector: the trigger is now the power at the frequency.");
        }
        double[] p = Powers(power.Frequency, power.Mode == PowerMode.Tracking, false), b = Powers(power.Frequency, false, true);
        if (power.Bandwidth > p[^1]) { power.Bandwidth = p[^1]; if (!burst && power.Mode != PowerMode.Wideband) l.Add($"The bandwidth of the power meter is now {Hz(p[^1])}: {(power.Mode == PowerMode.Tracking && p[^1] == 1e6 ? "the widest one with the frequency" : "wider than the frequency is not possible")}."); }
        if (power.PulseBandwidth > b[^1]) { power.PulseBandwidth = b[^1]; if (burst) l.Add($"The bandwidth of the power meter is now {Hz(b[^1])}: wider than the frequency is not possible."); }
        var f = signal.IqFilter; var can = Records(signal.Center, i == null || i.Has("U65")); if (can.Length > 0 && !can.Contains(f)) { var now = can.Where(q => q.Kind == f.Kind).DefaultIfEmpty(can[0]).MaxBy(q => q.Bandwidth)!; signal.Filter = $"{now.Kind} {now.Code}"; l.Add($"The bandwidth of the record is now {Hz(now.Bandwidth)}{(f.Bandwidth > 2 * signal.Center ? ": a wider record goes past 0 Hz and has the mirror image of the signal in it" : ", the widest one of this unit")}."); }
        if (g == null) return l; if (!Has(i, g.Modulation)) { l.Add($"This unit cannot make {(g.Modulation == Modulation.FmStereo ? "FM stereo (option K14)" : "FM from AUX 1 (option K29)")}: the modulation is off."); g.Modulation = Modulation.Off; }
        var m = ModFilters(g); if (!m.Contains(g.ModFilter)) { g.ModFilter = m[0]; l.Add($"The modulation is {Hz(Width(g))} wide: the modulation filter of the generator is now {(m[0] == 2 ? "off" : "300 kHz")}."); }
        return l;
    }
}
