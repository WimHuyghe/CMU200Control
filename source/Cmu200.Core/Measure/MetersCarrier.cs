// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>The noise beside a carrier in one bandwidth: densities of the phase and the amplitude, and the part of the distances that is used.</summary>
public sealed record CarrierBand(double[] F, double[] Phase, double[] Amplitude, double Dbm, double Lo, double Hi);
/// <summary>The noise beside a carrier: its frequency (Hz) and level (dBm), the input with its level setting, and the bands.</summary>
public sealed record CarrierNoiseData(double Frequency, double Dbm, string Input, double Setting, IReadOnlyList<CarrierBand> Bands)
{
    /// <summary>L(f) in dBc/Hz on logarithmic steps.</summary>
    public List<PhaseNoisePoint> Curve(bool hideLines) => [.. Bands.SelectMany(b => IqAnalysis.OffsetCurve(b.F, b.Phase, b.Lo, b.Hi, 12, hideLines))];
    /// <summary>The part of the receiver noise that is added to every signal, seen as phase noise: half of it is in the phase. It counts more when the signal is weaker.</summary>
    public double Added => ReceiverNoise.Density(Input, Setting) - Dbm - 3.01;
    /// <summary>The lowest phase noise that can be seen at a distance: the oscillators of the receiver, its added noise, and a rest that also a strong signal has.</summary>
    public double Limit(double offset, Func<double, double>? receiver = null) => CarrierNoise.Sum((receiver ?? CarrierNoise.Receiver)(offset), Added, -137);
}

public sealed partial class Meters
{
    private static readonly (string Filter, double Lo, double Hi)[] CarrierBands = [("NYQ F50K", 20, 12e3), ("NYQ F200k", 12e3, 60e3), ("NYQ F2M", 60e3, 8e5)];
    private static string Mega(double f) => $"{f / 1e6:0.######} MHz"; private static CmuException Unsteady(double f) => new($"The signal at {Mega(f)} is not steady. It is modulated, or its frequency or level changed during the measurement. Phase noise needs a steady carrier.");
    /// <summary>Tunes the receiver to the strongest signal within 1 MHz of <paramref name="near"/>. It must be there in the narrow bandwidth too: a signal that is changed during the search is looked for again.</summary>
    public (double Frequency, double Dbm) Tune(MeasureSetup s, double near, CancellationToken stop)
    {
        for (int round = 0; round < 4; round++)
        {
            GoOn(stop); s.Signal.Filter = "NYQ F2M"; s.Signal.Samples = 8192; s.Signal.Center = near; var (off, p, clear) = CarrierNoise.Strongest(Signal(s, stop).Record); if (!(clear > 25)) { if (round < 1) continue; throw new CmuException($"There is no clean signal within 1 MHz of {Mega(near)}: check the frequency and the connection."); }
            GoOn(stop); s.Signal.Filter = "NYQ F50K"; s.Signal.Center = Math.Round(near + off); var r = Signal(s, stop).Record; var (o2, p2, _) = CarrierNoise.Strongest(r); if (Math.Abs(p2 - p) > 2 || Math.Abs(o2) > 5e3 || !CarrierNoise.Steady(r)) continue;
            var (o3, _, bad) = Stability.Carrier(r, o2); double f = s.Signal.Center + (bad < .15 ? o3 : o2); s.Signal.Center = Math.Round(f); return (f, p2);
        }
        throw Unsteady(near);
    }
    /// <summary>The lowest level setting for a carrier of this level: the noise of the receiver rises with the setting.</summary>
    private void SetFor(MeasureSetup s, double dbm, CancellationToken stop) { var (lo, hi) = Range(s.Input, false, s.Signal.Center); s.Input.AutoLevel = false; int n = s.Signal.Samples; s.Signal.Samples = 2048; for (double l = Math.Max(Math.Ceiling(dbm + 3), Others(s.Input, lo, hi) - 2); ; l += 5) { s.Input.Level = Math.Clamp(l, lo, hi); try { if (!Signal(s, stop).State.HasFlag(InputState.Overload)) break; } catch (CmuException e) when (!e.Lost && s.Input.Level < hi) { } if (s.Input.Level >= hi) break; } s.Signal.Samples = n; }
    private CarrierBand Beside(MeasureSetup s, (string Filter, double Lo, double Hi) b, int count, Action done, CancellationToken stop)
    {
        s.Signal.Filter = b.Filter; s.Signal.Samples = 32768; double[] x = [], p = [], a = []; int bad = 0; double dbm = 0; for (int i = 0; i < count; i++)
        {
            GoOn(stop); var r = Signal(s, stop).Record; if (!CarrierNoise.Steady(r)) { if (++bad > 2) throw Unsteady(s.Signal.Center); i--; continue; }
            var (u, v, w) = CarrierNoise.Density(r); if (x.Length == 0) (x, p, a) = (u, new double[u.Length], new double[u.Length]); for (int j = 0; j < x.Length; j++) { p[j] += v[j] / count; a[j] += w[j] / count; } dbm += IqAnalysis.Average(r) / count; done();
        }
        return new(x, p, a, dbm, b.Lo, b.Hi);
    }
    /// <summary>The noise beside a carrier from 20 Hz to 800 kHz, from records with three bandwidths.</summary>
    /// <param name="count">Records in each bandwidth.</param>
    public CarrierNoiseData BesideCarrier(MeasureSetup s, double near, int count, Action<double> progress, CancellationToken stop)
    {
        // the short record in SetFor also lets the oscillators of the receiver settle after their jump: the first 50 ms are not quiet yet
        Plain(s); bool auto = s.Input.AutoLevel; int done = 0; try { var (f, dbm) = Tune(s, near, stop); if (auto) SetFor(s, dbm, stop); var l = CarrierBands.Select(b => Beside(s, b, count, () => progress(++done / (3.0 * count)), stop)).ToArray(); return new(f, l[^1].Dbm, s.Input.Connector, s.Input.Level - s.Input.Loss, l); } finally { s.Input.AutoLevel = auto; }
    }
    private static void Plain(MeasureSetup s) { s.Signal.Trigger = new(); s.Signal.Delay = 0; s.Signal.SwapIq = false; s.Input.RxPath = IqPath.Bypass; }
}
