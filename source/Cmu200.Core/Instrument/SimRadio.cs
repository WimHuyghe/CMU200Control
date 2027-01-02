// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;

namespace Cmu200.Core.Instrument;

/// <summary>
/// Radios for the simulated unit: a handheld for 433.5 MHz behind an attenuator of 30 dB (it transmits while the generators are off; AF OUT is its microphone, AF IN its loudspeaker), a stereo receiver for 98 MHz
/// (left at AF IN, right at AUX 1), a crystal oscillator of 10 MHz that warms up, and the function group AMPS for FM with sound from AUX 1.
/// </summary>
public sealed partial class SimCmu
{
    public const double RadioChannel = 433.5e6, TunerChannel = 98e6, RadioLoss = 30, RadioImage = -42.8e6, ClockFrequency = 10e6; private const double RadioError = 214, RadioFloor = -131; private static readonly long Born = Stopwatch.GetTimestamp(); private static double Since => Stopwatch.GetElapsedTime(Born).TotalSeconds;
    /// <summary>For the self test: a unit without the option K29. The squelch of the simulated radio, in dBm; −200 = open.</summary>
    public bool NoLive { get; set; } public double Squelch { get; set; } = -200; private bool _squelched = true; private string _group3 = "NONE"; private bool _live, _liveMod, _silent /* AF OUT, after the modulator was started */; private readonly Dictionary<string, string> _k29 = new(StringComparer.OrdinalIgnoreCase) { ["SENS:AFC:MSO"] = "GEN", ["OUTP:STAT"] = "RF2", ["SOUR:RFG:FREQ"] = "8.8002E+008", ["SOUR:RFG:FREQ:OFFS"] = "0", ["SOUR:RFG:LEV"] = "-60" };
    /// <summary>The function group AMPS: only the generator with FM from outside.</summary>
    private string? Amps(string h, bool ask, string arg)
    {
        if (Common(h, ask) is { } z) return z.Length == 0 ? null : z; switch (h) { case "INIT:RFG": _live = true; (_tx, _aux, _list) = (false, false, false); return null; case "ABOR:RFG": _live = false; return null; case "INIT:MODG": _liveMod = _silent = true; return null; case "ABOR:MODG": _liveMod = false; return null; }
        if (!_k29.ContainsKey(h)) { _errors.Enqueue("-113,\"Undefined header\""); return null; } if (ask) return _k29[h]; if (h == "SOUR:RFG:FREQ" && Math.Abs(Num(arg) / 30000 - Math.Round(Num(arg) / 30000)) > 1e-6 || h == "SOUR:RFG:FREQ:OFFS" && Math.Abs(Num(arg)) > 15000) { _errors.Enqueue("-222,\"Data out of range\""); return null; } _k29[h] = arg; return null;
    }
    private double LiveHz => Num(_k29["SOUR:RFG:FREQ"]) + Num(_k29["SOUR:RFG:FREQ:OFFS"]);
    private List<(double Df, double A)> LiveLines() { var (f, d) = LiveSound(); return d < 1 ? [(0, 1)] : FmLines(f, d); }
    /// <summary>The sound at AUX 1 comes from AUX 2 (or AF OUT) through the cable: its frequency and the deviation that it makes.</summary>
    private (double F, double Deviation) LiveSound() { if (!_liveMod || _k29["SENS:AFC:MSO"] != "EXT" || At(1) is not { } s || !_af[s.From] || s.From == 0 && _silent) return (1000, 0); string p = Circuit[s.From]; double f = V($"SOUR:AFG:{p}:FREQ"); return (f, f > 4000 ? 0 : Math.Clamp(Cmu.LivePerVolt * V($"SOUR:AFG:{p}:LEV") * (s.Cable == null ? 1 : Passes(s, f)), 0, 28000)); }
    private double LiveDeviation(double t) { var (f, d) = LiveSound(); return d * Math.Sin(2 * Math.PI * f * t); }

    // ------------------------------------------------------------------ the transmitter of the handheld
    /// <summary>The frequency of the transmitter against time: tone from AF OUT with 6 dB per octave, limiter, hum and some noise.</summary>
    private double RadioDeviation(double t) { double d = 9 * Math.Sin(2 * Math.PI * 100 * t); if (_af[0] && !_silent) { double f = V("SOUR:AFG:PRIM:FREQ"), a = 3000 * V("SOUR:AFG:PRIM:LEV") / .01 * (f / 1000) / Math.Sqrt(1 + Math.Pow(f / 3400, 6)) / Math.Sqrt(1 + Math.Pow(220 / f, 4)), y = a * Math.Sin(2 * Math.PI * f * t); y += .006 * a * Math.Sin(4 * Math.PI * f * t); d += 4500 * y / (4500 * Math.Pow(1 + Math.Pow(y / 4500, 6), 1 / 6.0)); } return d + 14 * Gauss(); }
    // ------------------------------------------------------------------ the receiver of the handheld
    /// <summary>How much weaker the receiver hears a signal at this distance from its channel, in dB.</summary>
    public static double RadioSkirt(double off) { double a = Math.Abs(off), s = a < 7500 ? 0 : a < 12500 ? (a - 7500) / 5000 * 34 : a < 25000 ? 34 + (a - 12500) / 12500 * 36 : a < 1e6 ? 70 + 15 * Math.Log10(a / 25000) / Math.Log10(40) : 85; return Math.Abs(off - RadioImage) < 12000 ? 66 : s; }
    /// <summary>What comes out of the loudspeaker: the tone and the noise, in volts (r.m.s.).</summary>
    private (double Tone, double Hz, double Noise) Loudspeaker()
    {
        const double full = .3; double at = -200, un = 0, tone = 0, hz = 1000; bool here = _s["OUTP"] is "RF1" or "RF2" or "RF3"; if (_tx && here) { double off = V("SOUR:RFG:TX:FREQ") - RadioChannel, back = Math.Abs(off) < 7500 ? 0 : Math.Pow(10, (Measure.Meters.OwnNoise(false, off) + 40.8) / 10), l = V("SOUR:RFG:TX:LEV") + OutLoss - RadioLoss - RadioSkirt(off); un = Math.Pow(10, (l + RadioSkirt(off) - RadioFloor) / 10) * back; at = l; /* the level of the unit counts behind the external loss */ if (_s["SOUR:RFG:MOD"] == "FM") { hz = V("SOUR:RFG:MOD:FM:FREQ"); tone = full * V("SOUR:RFG:MOD:FM:DEV") / 3000 * 1000 / Math.Max(hz, 250); if (hz > 3000) tone *= Math.Pow(3000 / hz, 2); } }
        if (_aux && double.TryParse(_s["SOUR:RFG:AUXT:OLEV"], NumberStyles.Float, Inv, out double al)) { double off = V("SOUR:RFG:AUXT:FREQ:" + _s["SOUR:RFG:AUXT:PATH"]) - RadioChannel; double p = Math.Pow(10, (al + V($"CORR:LOSS:OUTP{_s["OUTP:AUXT:OLEV"][^1]}:AUXT:OLEV") - RadioLoss - RadioFloor) / 10); un += p * (Math.Pow(10, -RadioSkirt(off) / 10) + Math.Pow(10, (Measure.Meters.OwnNoise(true, off) + 40.8) / 10)); /* the noise of the generator itself is in the channel too */ }
        double real = at - RadioFloor - 10 * Math.Log10(1 + un); if (_squelched ? at < Squelch : at < Squelch - 2.5) { _squelched = true; return (0, hz, 2e-5); } _squelched = false; double noise = full * Math.Pow(10, -Math.Max(real, -3) / 20) * (real < 8 ? 1 + (8 - Math.Max(real, -3)) * .08 : 1); tone *= Math.Min(1, Math.Pow(10, (real - 6) / 20)); return (tone, hz, Math.Clamp(noise, 6e-4, .85));
    }
    // ------------------------------------------------------------------ the stereo receiver
    /// <summary>One output of the stereo receiver: tone, 19 kHz, noise. Channel 0 = left.</summary>
    private (double Tone, double Hz, double Pilot, double Noise) Tuner(int n)
    {
        if (!_tx || Math.Abs(V("SOUR:RFG:TX:FREQ") - TunerChannel) > 60e3 || _s["SOUR:RFG:MOD"] is not ("FMST" or "FM")) return (0, 1000, 0, .2); double l = V("SOUR:RFG:TX:LEV"); bool fm = _s["SOUR:RFG:MOD"] == "FM"; double pil = fm ? 0 : V("SOUR:RFG:MOD:FMST:PIL:DEV"), hz = V(fm ? "SOUR:RFG:MOD:FM:FREQ" : "SOUR:RFG:MOD:FMST:AUD:FREQ"), dev = V(fm ? "SOUR:RFG:MOD:FM:DEV" : "SOUR:RFG:MOD:FMST:AUD:DEV"); string map = fm ? "MONO" : _s["SOUR:RFG:MOD:FMST:AUD:MAPP"].ToUpperInvariant(); bool stereo = pil > 3000 && l > -88;
        double full = .775 * dev / 67500 / Math.Sqrt(1 + Math.Pow(2 * Math.PI * hz * 50e-6, 2)) / Math.Sqrt(1 + Math.Pow(12 / hz, 2)) / Math.Sqrt(1 + Math.Pow(hz / (n == 0 ? 34e3 : 31e3), 4)), cross = Math.Pow(10, -(41 - 9 * Math.Abs(Math.Log10(hz / 1000))) / 20), part = map == "MONO" ? 1 : !stereo ? .5 : map.StartsWith("LEFT") == (n == 0) ? 1 : cross; double noise = .775 * Math.Pow(10, -Math.Min(74, l + 112 + (stereo ? -21 : 0)) / 20); return (full * part * (n == 0 ? 1 : .97), hz, stereo ? .775 * Math.Pow(10, -52 / 20.0) : 0, Math.Clamp(noise, 1e-4, .3));
    }
    // ------------------------------------------------------------------ the oscillator
    /// <summary>Phase of the simulated oscillator from its nominal frequency, in turns: 1.1e-6 too low after switching on, with a time constant of 40 s, and 8e-9 too high in the end.</summary>
    private static double ClockTurns(double t) => ClockFrequency * (8e-9 * t - 1.1e-6 * 40 * (1 - Math.Exp(-t / 40)) + 2e-10 * 30 / (2 * Math.PI) * Math.Sin(2 * Math.PI * t / 30)); /// <summary>Its frequency from the nominal one, in Hz.</summary>
    private static double ClockRate(double t) => ClockFrequency * (8e-9 - 1.1e-6 * Math.Exp(-t / 40) + 2e-10 * Math.Cos(2 * Math.PI * t / 30));
}
