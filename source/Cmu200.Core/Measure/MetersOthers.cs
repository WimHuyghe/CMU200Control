// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>What comes in beside the part that is measured.</summary>
public sealed partial class Meters
{
    private string _allFor = "", _sent = ""; private double _allPower = double.NaN; private long _allUntil, _allNext, _allUsed; private bool _allKnown;
    /// <summary>The level that the input must be able to handle for everything that comes in, at any frequency. Changes after a new look; for the self test and the messages.</summary>
    public double Everything { get; private set; } = double.NegativeInfinity;
    /// <summary>
    /// The lowest level setting for everything that comes in. The unit only reports an overload when the strong signal is inside the part that is measured now (measured on 2026-12-31): beside a signal of +5 dBm, with a setting of −15 dBm, it gives
    /// levels that are several dB too low and signals that do not exist, without any message. So the program looks itself: a sweep over the whole range (0.3 s) when something changed, and in between the wideband power meter, that sees all
    /// frequencies at once, at any setting, in 35 ms. That meter works from about −12 dBm on, at RF 1 and RF 2.
    /// </summary>
    private double Others(InputSettings i, double lo, double hi)
    {
        if (i.RxPath is not (IqPath.Bypass or IqPath.BypassWithOutput)) return lo; long now = Environment.TickCount64; int slow = c.Slow ? 4 : 1; bool goes = now - _allUsed < 2000; _allUsed = now; string key = $"{i.Connector} {i.Loss} {i.Attenuation}"; if (key != _allFor) (_allFor, _allKnown) = (key, false);
        if (!_allKnown || now >= _allNext || now >= _allUntil || !goes && now > _allNext - 4000)
        {
            bool meter = i.Connector != "RF4"; double all = meter ? c.WidebandPower() : double.NaN; bool same = _allKnown && now < _allUntil && (goes || meter && !double.IsNaN(all)) && (double.IsNaN(all) ? double.IsNaN(_allPower) : Math.Abs(all - _allPower) < 1.5); if (!same) { Everything = Look(i, all, hi); _allPower = all; _allUntil = Environment.TickCount64 + 30000 * slow; } _allKnown = true; _allNext = Environment.TickCount64 + 5000 * slow; _allUsed = Environment.TickCount64;
        }
        return Math.Clamp(Everything, lo, hi);
    }
    private double Look(InputSettings i, double all, double hi)
    {
        double level = Math.Min(hi, double.IsNaN(all) ? i.Loss + (i.Connector switch { "RF1" => 10, "RF4" => -20, _ => -10 }) : AutoLevel.Up(all + 2)); const double from = 10e6, to = 2.7e9, rbw = 1e6; double[] y; for (int round = 0; ; round++)
        {
            c.SetLevel(level, true); c.Input(); y = c.Sweep(from, to, rbw, Detector.Peak); if (!c.Input().HasFlag(InputState.Overload) || level >= hi || round == 3) break; level = Math.Min(hi, level + 10);
        }
        return AutoLevel.Up(Together(y, (to - from) / (y.Length - 1), rbw, all) + 1);
    }
    /// <summary>The power that counts for the input: all lines together, or that of noise, which may be stronger than the setting.</summary>
    /// <param name="all">What the wideband power meter says; NaN = too weak for it, or not there.</param>
    public static double Together(double[] y, double step, double rbw, double all)
    {
        double top = y.Max(), noise = SpectrumAnalysis.Broadband(y, step, rbw, true), much = Math.Max(top, noise - Headroom); if (noise < top) { double sum = 0; for (int k = 0; k < y.Length; k++) if (y[k] > top - 20 && (k == 0 || y[k] > y[k - 1]) && (k == y.Length - 1 || y[k] >= y[k + 1])) sum += SpectrumAnalysis.Lin(y[k]); much = Math.Max(much, SpectrumAnalysis.Log(sum)); }
        return !double.IsNaN(all) && noise < all - Headroom ? Math.Max(much, all) : much;
    }
    /// <summary>The generator of the unit can be what comes in: after another setting of it the program looks again soon.</summary>
    private void Sent(GeneratorSettings g) { string now = g.On || g.AuxOn ? $"{g.On} {g.Output} {g.Frequency} {g.Level} {g.AuxOn} {g.AuxOutput} {g.AuxFrequency} {g.AuxLevel} {g.ListOn}" : ""; if (now == _sent) return; _sent = now; _allNext = 0; _allUntil = Math.Min(_allUntil, Environment.TickCount64 + 3000); }
}
