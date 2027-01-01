// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Comm;
using Cmu200.Core.Measure;

namespace Cmu200.Core.Instrument;

/// <summary>The audio generator and analyzer (option B41): a function group with its own secondary address, which works beside the function group RF.</summary>
public sealed partial class Cmu
{
    private IGpibDevice? _af; private readonly bool?[] _toneOn = new bool?[2]; private bool _afMeasured;
    private static readonly string[] Circuit = ["PRIM", "SEC"], Channel = ["AF1C", "AF2C"];
    /// <summary>The option is there and its function group has an address.</summary>
    public bool AudioReady => _af != null;
    private void OpenAudio(int address)
    {
        if (!Info.HasAudio) return; try { int sec = Map("AUDIO_NSig"); if (sec < 0) { Info.AudioProblem = "All secondary addresses of the CMU 200 are in use, so the audio part cannot be reached. Free one: MENU SELECT, Setup, Remote, Sec. address."; return; } Info.AudioAddress = sec; _af = _adapter.OpenDevice(address, sec); _af.TimeoutMs = 4000; Ask(_af, "*IDN?", 5000); }
        catch (Exception e) when (e is GpibException or CmuException { Lost: false }) { _af = null; Info.AudioProblem = "The audio part does not answer: " + e.Message; }
    }
    private void WA(string cmd) { Send(_af, cmd); Proof(_af, cmd); } private string QA(string cmd, int timeout = 4000) => Ask(_af, cmd, timeout);
    private bool PutA(string key, string value) { string k = "A:" + key; if (_sent.TryGetValue(k, out var v) && v == value) return false; WA($"{key} {value}"); _sent[k] = value; return true; }
    private bool PutA(string key, double value) => PutA(key, N(value));
    /// <summary>The settings of the audio part that can be put back, in the order in which they must be sent.</summary>
    private static IEnumerable<string> AudioKeys()
    {
        foreach (string p in Circuit) { foreach (string k in new[] { "SMOD", "FREQ", "LEV" }) yield return $"SOUR:AFG:{p}:{k}"; yield return $"SENS:AFL:{p}:MAX"; yield return $"SENS:AFL:{p}:MODE"; foreach (string k in new[] { "CONT:REP", "CONT:DIST", "CONT:COUP", "FILT:VBP:CFR", "FILT:VBP:BWID", "FILT:WEIG", "FILT:BPAS:ACC", "FILT:BPAS:DCC", "MTR" }) yield return $"CONF:AFAN:{p}:{k}"; }
        foreach (string c in Channel) { foreach (string k in new[] { "CONT:REP", "COUP", "AFGL", "RLEV", "RMOD", "TDEF:MODE", "TDEF:TLEV", "FILT:BPAS:ACC", "FILT:BPAS:DCC", "FILT:WEIG" }) yield return $"CONF:MULT:{c}:{k}"; for (int i = 1; i <= 20; i++) yield return $"CONF:MULT:{c}:TDEF:TONE{i}"; foreach (string k in new[] { "CONT:REP", "COUP", "TDEF", "FILT:BPAS:ACC", "FILT:BPAS:DCC", "FILT:WEIG" }) yield return $"CONF:THD:{c}:{k}"; for (int i = 2; i <= 9; i++) yield return $"CONF:THD:{c}:HARM{i}"; }
    }
    private void SnapshotAudio(Dictionary<string, string> r) { if (_af == null) return; foreach (string k in AudioKeys()) try { r["A:" + k] = QA(k + "?", 1500); } catch (CmuException e) when (!e.Lost) { } for (int n = 0; n < 2; n++) r["*AF" + n] = AudioRunning(n) ? "ON" : "OFF"; }
    private void RestoreAudio(Dictionary<string, string> s)
    {
        if (_af == null || !s.ContainsKey("*AF0")) return; AbortAudio(true); foreach (string k in AudioKeys()) if (s.TryGetValue("A:" + k, out var v)) WA($"{k} {v}"); for (int n = 0; n < 2; n++) if (s.GetValueOrDefault("*AF" + n) == "ON") WA("INIT:AFG:" + Circuit[n]); (_toneOn[0], _toneOn[1]) = (null, null);
    }
    /// <summary>Stops the audio measurements. The outputs stay on, unless <paramref name="outputs"/> is given.</summary>
    private void AbortAudio(bool outputs = false)
    {
        if (_af == null) return; if (_afMeasured) for (int n = 0; n < 2; n++) { WA("ABOR:AFAN:" + Circuit[n]); WA("ABOR:MULT:" + Channel[n]); WA("ABOR:THD:" + Channel[n]); } _afMeasured = false; LiveAgain(); if (outputs) for (int n = 0; n < 2; n++) { WA("ABOR:AFG:" + Circuit[n]); _toneOn[n] = false; }
    }
    public bool AudioRunning(int n) => QA($"FETC:AFG:{Circuit[n]}:STAT?").StartsWith("RUN");
    /// <summary>What an output of the unit is set to now.</summary>
    public (bool On, bool Dc, double Frequency, double Volts) AudioNow(int n) { string k = $"SOUR:AFG:{Circuit[n]}:"; bool on = AudioRunning(n); _toneOn[n] = on; return (on, QA(k + "SMOD?").StartsWith("DC"), D(QA(k + "FREQ?")), D(QA(k + "LEV?"))); }

    /// <summary>The highest voltage of an output and its frequency range.</summary>
    public const double AudioMaxVolts = 5, AudioLow = 20, AudioHigh = 21000;
    /// <summary>A tone (volts r.m.s.) or a DC voltage at AF OUT (0) or AUX 2 (1). Before a change between the two the voltage goes to zero.</summary>
    /// <returns>Did the signal change? Then the input needs some time before it is right.</returns>
    public bool AudioOut(int n, bool on, bool dc, double hz, double volts)
    {
        string k = $"SOUR:AFG:{Circuit[n]}:", mode = dc ? "DC" : "AC"; if (!on && _toneOn[n] != false) { WA("ABOR:AFG:" + Circuit[n]); _toneOn[n] = false; } if (_sent.GetValueOrDefault("A:" + k + "SMOD") != mode) { PutA(k + "LEV", 0); PutA(k + "SMOD", mode); }
        bool change = false; if (!dc) change |= PutA(k + "FREQ", Math.Clamp(hz, AudioLow, AudioHigh)); change |= PutA(k + "LEV", Math.Round(Math.Clamp(volts, 0, AudioMaxVolts), 6)); if (change && Error() is { } e) throw new CmuException($"{(n == 0 ? "AF OUT" : "AUX 2")}: {e}"); if (on && _toneOn[n] != true) { WA("INIT:AFG:" + Circuit[n]); _toneOn[n] = change = true; } if (change) LiveAgain(); return on && change;
    }
    private void Filter(string key, AudioInput s) { var f = AudioFilters.Of(s.Filter); if (s.Dc && !f.WithDc) f = AudioFilters.Of(17); PutA(key + (s.Dc ? "BPAS:DCC" : "BPAS:ACC"), $"BP{f.Number:00}"); PutA(key + "WEIG", s.Weighting); }
    /// <summary>The settings of an analyzer. <paramref name="tone"/> is taken away for the distortion.</summary>
    public void AudioIn(int n, AudioInput s, double tone, double center, double width, bool known)
    {
        string k = $"CONF:AFAN:{Circuit[n]}:", l = $"SENS:AFL:{Circuit[n]}:"; if (!s.AutoLevel) PutA(l + "MAX", s.Level); PutA(l + "MODE", s.AutoLevel ? "AUT" : "MAN"); PutA(k + "CONT:REP", "SING,NONE,NONE"); PutA(k + "CONT:COUP", s.Dc ? "DC" : "AC"); Filter(k + "FILT:", s); PutA(k + "CONT:DIST", Math.Clamp(tone, 20, 21000)); PutA(k + "FILT:VBP:CFR", Math.Clamp(center, 20, 21000)); PutA(k + "FILT:VBP:BWID", Math.Clamp(width, 10, 1000)); PutA(k + "MTR", known ? $"EXPF,{N(Math.Clamp(tone, 20, 20000))}" : $"LOWF,{N(Math.Clamp(s.Lowest, 10, 20000))}" /* the unit refuses more than 20 kHz here */);
    }
    /// <summary>AUX 1 modulates the generator: a measurement there would take the sound away from it.</summary>
    private static AudioValues Taken => new(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN); private void NotTaken(int n) { if (n == 1 && LiveOn) throw new CmuException("AUX 1 modulates the generator now (FM from AUX 1). Stop generator 1 to measure here."); }
    /// <summary>One reading. Firmware 5.21 gives eight values, without the total harmonic distortion that the manual names as the ninth; without a signal its frequency makes no sense.</summary>
    public AudioValues ReadAudio(int n)
    {
        if (n == 1 && LiveOn) return Taken; _afMeasured = true; var v = Numbers(QA($"READ:AFAN:{Circuit[n]}?", 12000)); if (v.Length < 8) { Check("Audio analyzer"); throw new CmuException("The audio analyzer gave no values."); } return new(v[0], v[1], v[2], v[3], v[4], v[5], v[6] >= 8 ? v[6] : double.NaN, v[7], v.Length > 8 ? v[8] : double.NaN);
    }
    /// <summary>Up to 20 tones at the same time: the levels in dB from 1 V, so that it is known whether anything arrives. The single tone of this output is switched off by it.</summary>
    public double[] ReadTones(int n, AudioChannel c)
    {
        NotTaken(n); string k = $"CONF:MULT:{Channel[n]}:"; bool change = false; PutA(k + "CONT:REP", "SING,NONE,NONE"); PutA(k + "COUP", c.In.Dc ? "DC" : "AC"); Filter(k + "FILT:", c.In); change |= PutA(k + "AFGL", c.Lead); change |= PutA(k + "RLEV", 1); change |= PutA(k + "RMOD", "RLEV"); change |= PutA(k + "TDEF:MODE", c.SameLevel ? "TLEV" : "SEP"); if (c.SameLevel) change |= PutA(k + "TDEF:TLEV", c.TotalLevel);
        for (int i = 0; i < 20; i++) { var t = c.Tones[i]; change |= PutA($"{k}TDEF:TONE{i + 1}", $"{N(t.Frequency)},{N(t.Level)},{(t.On ? "ON" : "OFF")}"); } if (change && Error() is { } e) throw new CmuException("Multitone: " + e); _afMeasured = true; _toneOn[n] = false; var v = Numbers(QA($"READ:ARR:MULT:{Channel[n]}?", 12000)); if (v.Length < 20) { Check("Multitone"); throw new CmuException("The multitone measurement gave no values."); } for (int i = 0; i < 20; i++) if (!c.Tones[i].On) v[i] = double.NaN; return v;
    }
    /// <summary>The harmonics 2 to 9 of a tone in dB from the tone, and the total distortion in dB. The unit only gives these ratios, also when no tone arrives: measure the tone first.</summary>
    public (double[] Db, double Thd) ReadHarmonics(int n, AudioChannel c)
    {
        NotTaken(n); string k = $"CONF:THD:{Channel[n]}:"; bool change = false; PutA(k + "CONT:REP", "SING,NONE,NONE"); PutA(k + "COUP", c.In.Dc ? "DC" : "AC"); Filter(k + "FILT:", c.In); change |= PutA(k + "TDEF", $"{N(c.HarmonicFrequency)},{N(c.HarmonicLevel)}"); for (int i = 0; i < 8; i++) change |= PutA($"{k}HARM{i + 2}", c.Harmonics[i] ? "ON" : "OFF"); if (change && Error() is { } e) throw new CmuException("Harmonics: " + e);
        _afMeasured = true; _toneOn[n] = false; var v = Numbers(QA($"READ:ARR:THD:{Channel[n]}?", 12000)); if (v.Length < 8) { Check("Harmonics"); throw new CmuException("The distortion measurement gave no values."); } for (int i = 0; i < 8; i++) if (!c.Harmonics[i]) v[i] = double.NaN; return (v[..8], D(QA($"FETC:THD:{Channel[n]}:THD?").Split(',')[0]));
    }
}
