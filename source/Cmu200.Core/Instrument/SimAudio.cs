// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using Cmu200.Core.Measure;

namespace Cmu200.Core.Instrument;

/// <summary>The audio part of the simulated unit. Without cables of the user a small amplifier is connected between AF OUT and AF IN, a cable between AUX 2 and AUX 1, and when AF OUT is off and the RF generator has FM, a radio receiver to AF IN.</summary>
public sealed partial class SimCmu
{
    /// <summary>Is there something connected between the output and the input of each circuit? For the self test.</summary>
    public bool[] AudioCable { get; } = [true, true]; /// <summary>The fault that was found in a real unit: only tones with a multiple of 375 Hz are clean, the others get lines at a distance of 750 Hz.</summary>
    public bool AudioOutOfStep { get; set; }
    /// <summary>For the self test: a unit without the option B41.</summary>
    public bool NoAudio { get; set; } private string _group2 = "NONE"; private readonly bool[] _af = new bool[2];
    private static readonly string[] Circuit = ["PRIM", "SEC"], Channel = ["AF1C", "AF2C"];
    private void AudioDefaults()
    {
        for (int n = 0; n < 2; n++)
        {
            string p = Circuit[n], c = Channel[n]; foreach (var (k, v) in new[] { ($"SENS:AFL:{p}:MODE", "AUT"), ($"SENS:AFL:{p}:MAX", "1"), ($"SOUR:AFG:{p}:SMOD", "AC"), ($"SOUR:AFG:{p}:FREQ", "1000"), ($"SOUR:AFG:{p}:LEV", "1"), ($"CONF:AFAN:{p}:CONT:REP", "SING,NONE,NONE"), ($"CONF:AFAN:{p}:CONT:DIST", "1000"), ($"CONF:AFAN:{p}:CONT:COUP", n == 0 ? "AC" : "DC"), ($"CONF:AFAN:{p}:FILT:VBP:CFR", "1000"), ($"CONF:AFAN:{p}:FILT:VBP:BWID", "200"), ($"CONF:AFAN:{p}:FILT:WEIG", "OFF"), ($"CONF:AFAN:{p}:FILT:BPAS:ACC", "BP16"), ($"CONF:AFAN:{p}:FILT:BPAS:DCC", "BP17"), ($"CONF:AFAN:{p}:MTR", "LOWF,100"),
                ($"CONF:MULT:{c}:AFGL", "0.014"), ($"CONF:MULT:{c}:RLEV", "0.01"), ($"CONF:MULT:{c}:RMOD", "TON4"), ($"CONF:MULT:{c}:TDEF:MODE", "SEP"), ($"CONF:MULT:{c}:TDEF:TLEV", "0.2"), ($"CONF:THD:{c}:TDEF", "1000,0.01") }) _s[k] = v;
            foreach (string m in new[] { "MULT", "THD" }) foreach (var (k, v) in new[] { ("CONT:REP", "SING,NONE,NONE"), ("COUP", n == 0 ? "AC" : "DC"), ("FILT:BPAS:ACC", "BP16"), ("FILT:BPAS:DCC", "BP17"), ("FILT:WEIG", "OFF") }) _s[$"CONF:{m}:{c}:{k}"] = v; for (int i = 1; i <= 20; i++) _s[$"CONF:MULT:{c}:TDEF:TONE{i}"] = $"{(i < 20 ? 160 + 140 * i : 3000)},0.01,ON"; for (int i = 2; i <= 9; i++) _s[$"CONF:THD:{c}:HARM{i}"] = "ON";
        }
    }
    private static double Num(string s) => double.Parse(s, NumberStyles.Float, Inv);
    private string? Audio(string h, bool ask, string arg)
    {
        if (Common(h, ask) is { } z) return z.Length == 0 ? null : z; for (int n = 0; n < 2; n++)
        {
            string p = Circuit[n], c = Channel[n]; if (h == "INIT:AFG:" + p) { _af[n] = true; if (n == 0) _silent = false; return null; } if (h == "ABOR:AFG:" + p) { _af[n] = false; return null; } if (h == $"FETC:AFG:{p}:STAT") return _af[n] ? "RUN" : "OFF"; if (h == "READ:AFAN:" + p) { Pause(180); return Values(n); }
            if (h == "READ:ARR:MULT:" + c) { _af[n] = false; Pause(380); return Tones(n); } if (h == "READ:ARR:THD:" + c) { _af[n] = false; Pause(390); return Harmonics(n); } if (h == $"FETC:THD:{c}:THD") return N(10 * Math.Log10(Enumerable.Range(2, 8).Where(k => _s[$"CONF:THD:{c}:HARM{k}"] == "ON").Sum(k => Math.Pow(Harmonic(Own(n)?.Amp == true, k, Num(_s[$"CONF:THD:{c}:TDEF"].Split(',')[1])), 2)) + 1e-14));
        }
        if (h.StartsWith("ABOR") || h.StartsWith("INIT")) return null; if (!_s.ContainsKey(h)) { _errors.Enqueue("-113,\"Undefined header\""); return null; }
        if (ask) return arg is "MIN" or "MAX" ? N(Limits(h) is var (a, b) ? arg == "MIN" ? a : b : 0) : _s[h]; if (Limits(h) is var (lo, hi) && (Num(arg) < lo - 1e-9 || Num(arg) > hi + 1e-9)) { _errors.Enqueue("-222,\"Data out of range\""); return null; } _s[h] = arg; return null;
    }
    private static (double, double)? Limits(string h) => h.EndsWith(":LEV") || h.EndsWith("TLEV") ? (0, 5) : h.EndsWith(":FREQ") || h.EndsWith("DIST") || h.EndsWith("CFR") ? (20, 21000) : h.EndsWith("BWID") ? (10, 1000) : h.EndsWith("MAX") ? (50e-6, 30) : h.EndsWith("AFGL") ? (0, .1) : h.EndsWith("RLEV") ? (.001, 5) : null;
    /// <summary>What is connected to an input: the output that feeds it, and what is between them.</summary>
    private readonly record struct Sound(int From, bool Amp, VirtualCable? Cable);
    private Sound? At(int n) { if (_world.Cables is not { } l) return AudioCable[n] ? new(n, n == 0, null) : null; return Array.Find(l, c => c.Into(VirtualCable.AfIn[n]) != null) is { } q ? new(Array.IndexOf(VirtualCable.AfOut, q.From), q.Part == SimDut.AudioAmplifier, q) : null; }
    /// <summary>A generator can only measure its own input: the other one stays silent then.</summary>
    private Sound? Own(int n) => At(n) is { } s && s.From == n ? s : null;
    /// <summary>What is between an output and its input: an amplifier with its corner frequencies, or a cable.</summary>
    private static double Passes(Sound s, double f) => Middle(s, f) * (s.Cable == null ? 1 : Math.Pow(10, -s.Cable.At(f) / 20)); private static double Middle(Sound s, double f) => !s.Amp ? s.Cable == null ? .995 : 1 : .97 / Math.Sqrt(1 + Math.Pow(55 / f, 4)) / Math.Sqrt(1 + Math.Pow(f / 15000, 2)) * (1 + .22 * Math.Exp(-Math.Pow(Math.Log(f / 3200) / .45, 2)));
    /// <summary>A harmonic as a part of the tone; it grows with the level.</summary>
    private static double Harmonic(bool amp, int k, double volts) => !amp ? 1.2e-5 / k : Math.Min(.35, k % 2 == 0 ? 8e-4 / k * Math.Sqrt(Math.Max(volts, 1e-6) / .1) : 1.5e-3 / k * Math.Max(volts, 1e-6) / .1);
    /// <summary>The filters of the analyzer: 1 inside the band, almost nothing outside.</summary>
    private double Weight(string key, double f)
    {
        var b = AudioFilters.Of(int.Parse(_s[key + (_s[key.Replace("FILT:", key.Contains("AFAN") ? "CONT:" : "") + "COUP"] == "DC" ? "BPAS:DCC" : "BPAS:ACC")][2..], Inv)); double w = f < b.Lo ? Math.Pow(f / b.Lo, 4) : f > b.Hi ? Math.Pow(b.Hi / f, 8) : 1; if (_s[key + "WEIG"] == "OFF") return w; double q = f * f; return w * 1.2589 * 12194.0 * 12194 * q * q / ((q + 20.6 * 20.6) * Math.Sqrt((q + 107.7 * 107.7) * (q + 737.9 * 737.9)) * (q + 12194.0 * 12194));
    }
    private string Values(int n)
    {
        string p = Circuit[n], k = $"CONF:AFAN:{p}:", fk = k + "FILT:"; var s = At(n); int m = s?.From ?? n; string from = Circuit[m]; double level = V($"SOUR:AFG:{from}:LEV"), f = V($"SOUR:AFG:{from}:FREQ"), dc = 0, tone = 0, noise = 14e-6; bool isDc = _s[$"SOUR:AFG:{from}:SMOD"] == "DC"; var parts = new List<(double F, double A)>();
        if (m == 0 && _silent) { } else if (_af[m] && isDc) dc = s is { Amp: false } q0 ? level * (q0.Cable == null ? 1 : _s[k + "CONT:COUP"] == "DC" ? Passes(q0, 0) : 0) : 0; else if (_af[m] && s == null) parts.Add((f, 5e-6)); else if (_af[m] && s is { } wire) { tone = level * Passes(wire, f); parts.Add((f, tone)); for (int i = 2; i <= 9; i++) parts.Add((i * f, tone * Harmonic(wire.Amp, i, level))); if (AudioOutOfStep && f % 375 != 0) foreach (int i in new[] { -1, 1, 2 }) parts.Add((Math.Abs(f + 750 * i), tone * .6)); }
        else if (Dut == SimDut.Tuner) { (tone, f, double pilot, noise) = Tuner(n); parts.Add((f, tone)); parts.Add((2 * f, .003 * tone)); parts.Add((19000, pilot)); parts.Add((100, 1.2e-4)); if (tone < 2e-3) f = 1000; }
        else if (n == 0 && Dut == SimDut.Radio) { (tone, f, noise) = Loudspeaker(); parts.Add((f, tone)); parts.Add((2 * f, .012 * tone)); }
        else if (n == 0 && _tx && _world.Cables == null && _s["SOUR:RFG:MOD"] == "FM") { f = V("SOUR:RFG:MOD:FM:FREQ"); tone = .1 * V("SOUR:RFG:MOD:FM:DEV") / 1000; parts.Add((f, tone)); parts.Add((2 * f, .008 * tone)); noise = Math.Clamp(tone * Math.Pow(10, -(V("SOUR:RFG:TX:LEV") + 131) / 20), 2e-4, .5); }
        if (n == 0) parts.Add((50, 9e-6)); parts = [.. parts.Select(q => (q.F, q.A * Weight(fk, q.F)))]; noise *= 1 + .06 * Gauss(); double max = _s[$"SENS:AFL:{p}:MODE"] == "MAN" ? V($"SENS:AFL:{p}:MAX") * 1.05 : 30, total = Math.Sqrt(parts.Sum(q => q.A * q.A) + noise * noise); if (total > max) total = max; double notch = V(k + "CONT:DIST"), rest = Math.Sqrt(parts.Where(q => Math.Abs(q.F / notch - 1) > .08).Sum(q => q.A * q.A) + noise * noise), c = V(fk + "VBP:CFR"), w = V(fk + "VBP:BWID"), band = Math.Sqrt(parts.Where(q => Math.Abs(q.F - c) < w / 2).Sum(q => q.A * q.A) + noise * noise * w / 21000), part = Math.Min(1, rest / total);
        total *= 1 + 2e-4 * Gauss(); return string.Join(',', new[] { total * Math.Sqrt(2) + (tone > 1e-3 ? 0 : 2.4 * noise), total, dc + 2e-7 * Gauss() + (_s[k + "CONT:COUP"] == "DC" ? 9e-5 * (1 + .02 * Gauss()) : 0), 100 * part, band * 1.4142, band, tone > 2e-4 ? f + .002 * Gauss() : band, -20 * Math.Log10(part) }.Select(N));
    }
    private string Tones(int n)
    {
        if (Own(n) is not { } s) return string.Join(',', Enumerable.Range(1, 20).Select(_ => N(-120 + 6 * Gauss())));
        string c = Channel[n], k = $"CONF:MULT:{c}:"; var t = Enumerable.Range(1, 20).Select(i => _s[$"{k}TDEF:TONE{i}"].Split(',')).Select(q => (F: Num(q[0]), A: Num(q[1]), On: q[2] == "ON")).ToArray(); bool same = _s[k + "TDEF:MODE"] == "TLEV"; double each = V(k + "TDEF:TLEV") / Math.Max(1, t.Count(q => q.On)) /* like the unit: the sum of the voltages */; if (!same && t.Where(q => q.On).Sum(q => q.A) > 5) { _errors.Enqueue("-222,\"Data out of range\""); return "NAN"; }
        double[] a = [.. t.Select(q => q.On ? (same ? each : q.A) * Passes(s, q.F) * Weight(k + "FILT:", q.F) * (1 + 4e-4 * Gauss()) : double.NaN)]; string r = _s[k + "RMOD"]; double zero = r == "RLEV" ? V(k + "RLEV") : a[int.Parse(r[3..], Inv) - 1]; return string.Join(',', a.Select(v => N(20 * Math.Log10(v / zero))));
    }
    private string Harmonics(int n) { if (Own(n) is not { } s) return string.Join(',', Enumerable.Range(2, 8).Select(i => N(-18 - 5 * i + 3 * Gauss()))); string c = Channel[n]; var q = _s[$"CONF:THD:{c}:TDEF"].Split(','); return string.Join(',', Enumerable.Range(2, 8).Select(i => _s[$"CONF:THD:{c}:HARM{i}"] == "ON" && i * Num(q[0]) < 22000 ? N(20 * Math.Log10(Harmonic(s.Amp, i, Num(q[1])) * Passes(s, i * Num(q[0])) / Passes(s, Num(q[0]))) + .15 * Gauss()) : "NAN")); }
}
