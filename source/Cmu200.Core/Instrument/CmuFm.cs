// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>
/// FM with sound from outside (option K29). Only the function group AMPS can do that: its generator takes the modulation from the connector AUX 1. The group gets a secondary address when it is needed, and gives it back afterwards.
/// </summary>
public sealed partial class Cmu
{
    /// <summary>Measured on a unit with firmware 5.21: peak deviation in Hz per volt (r.m.s.) at AUX 1, the voltage above which the deviation is limited, and the range of the sound.</summary>
    public const double LivePerVolt = 28300, LiveMaxVolts = .7, LiveLow = 100, LiveHigh = 4000; private const double Raster = 30000; private const string LiveGroup = "AMPSMS_NSig";
    private IGpibDevice? _fm; private int _fmAt = -1; private bool _fmMine; private readonly Dictionary<string, string> _fmWas = []; private static readonly string[] LiveKeys = ["SENS:AFC:MSO", "OUTP:STAT", "SOUR:RFG:FREQ", "SOUR:RFG:FREQ:OFFS", "SOUR:RFG:LEV"];
    /// <summary>The generator sends FM with the sound from AUX 1.</summary>
    public bool LiveOn { get; private set; }
    private void WF(string cmd) { Send(_fm, cmd); Proof(_fm, cmd); } private string QF(string cmd, int timeout = 4000) => Ask(_fm, cmd, timeout);
    private void OpenLive()
    {
        if (_fm != null) return; if (!Info.HasLiveFm) throw new CmuException("FM with sound from AUX 1 needs the option K29 (AMPS)."); int before = Info.Mapped.Count, sec = Map(LiveGroup); if (sec < 0) throw new CmuException("All secondary addresses of the CMU 200 are in use. Free one for FM from AUX 1: MENU SELECT, Setup, Remote, Sec. address.");
        _fmMine = Info.Mapped.Count > before; _fmAt = sec; try { _fm = _adapter.OpenDevice(Connection.Address, sec); _fm.TimeoutMs = 4000; QF("*IDN?", 5000); } catch (GpibException e) { _fm = null; throw new CmuException("The FM part (K29) does not answer: " + e.Message, false, e); } foreach (string k in LiveKeys) _fmWas[k] = QF(k + "?");
    }
    /// <summary>Starts the generator with FM from AUX 1, or changes it while it runs. The generator of this group works in a raster of 30 kHz with an offset, so every frequency is possible.</summary>
    public void Live(string output, double frequency, double level)
    {
        OpenLive(); double grid = Math.Round(frequency / Raster) * Raster, off = Math.Round(frequency - grid); bool route = !LiveOn || _sent.GetValueOrDefault("F:OUTP:STAT") != output;
        if (route) { W("ABOR:RFG:TX"); if (Info.HasAux) W("ABOR:RFG:AUXT"); WF("ABOR:MODG"); WF("ABOR:RFG"); PutF("OUTP:STAT", output); PutF("SENS:AFC:MSO", "EXT"); } PutF("SOUR:RFG:FREQ", N(grid)); PutF("SOUR:RFG:FREQ:OFFS", N(off)); PutF("SOUR:RFG:LEV", N(level));
        if (route) { WF("INIT:RFG"); WF("INIT:MODG"); } string e = QF("SYST:ERR?"); if (!e.StartsWith("0")) { StopLive(); throw new CmuException("FM from AUX 1: " + Explain(e)); } LiveOn = true;
    }
    private void PutF(string key, string value) { string k = "F:" + key; if (_sent.TryGetValue(k, out var v) && v == value) return; WF($"{key} {value}"); _sent[k] = value; }
    /// <summary>The audio part was used: its new routing takes the sound from the modulator until the modulator is started again.</summary>
    public void LiveAgain() { if (!LiveOn || _fm == null) return; WF("ABOR:MODG"); WF("INIT:MODG"); }
    /// <summary>Stops the generator with the live sound; the function group gets its own settings back and gives its address free.</summary>
    public void StopLive()
    {
        if (_fm == null) return; bool af = LiveOn && _af != null; try { WF("ABOR:MODG"); WF("ABOR:RFG"); foreach (string k in LiveKeys) if (_fmWas.TryGetValue(k, out var v)) WF($"{k} {v}"); QF("*OPC?"); } finally { LiveOn = false; Forget("F:"); _fmWas.Clear(); _fm = null; }
        // the modulator takes the sound of AF OUT away; it comes back only when the audio generator starts again
        if (af && (_toneOn[0] ?? AudioRunning(0))) { WA("ABOR:AFG:" + Circuit[0]); WA("INIT:AFG:" + Circuit[0]); }
        if (_fmMine) { WB($"SYST:REM:ADDR:SEC {_fmAt},NONE"); QB("*OPC?"); Info.Mapped.Remove(LiveGroup); } (_fmAt, _fmMine) = (-1, false);
    }
}
