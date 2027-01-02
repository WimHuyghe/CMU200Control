// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using Cmu200.Core.Comm;
using Cmu200.Core.Dsp;

namespace Cmu200.Core.Instrument;

/// <summary>What is connected between the generator output and the input of the simulated unit.</summary>
public enum SimDut { Cable, BandPass, LowPass, Attenuator, Amplifier, Mixer, Crystal, Inductor, Capacitor, NoiseSource, NoiseSourceOff, NoiseThroughFilter, NoiseThroughAmplifier, NoiseOffThroughAmplifier, Antenna, BridgeOpen, BridgeShort, BridgeLoad, BridgeAntenna, Nothing, Oscillator, SenderQpsk, SenderQam, SenderFsk, SenderOok, Radio, Tuner, Clock, AudioAmplifier }

/// <summary>
/// A simulated CMU 200 with its options, driven by the same commands as the real one. It computes spectra, powers and I/Q data from the generator, the simulated device under test and the noise of the receiver,
/// so that all functions of the program can be tried and tested without the unit.
/// </summary>
public sealed partial class SimCmu
{
    /// <summary>One part that is always between the generator and the input in use (tests, and the examples of the wizards).</summary>
    public SimDut Dut { get => _world.Dut; set => _world = new(value, null, null); }
    /// <summary>The cables of the user, each between its own connectors; null = one part (<see cref="Dut"/>).</summary>
    public VirtualCable[]? Cables { get => _world.Cables; set => _world = new(SimDut.Cable, value, null); }
    /// <summary>A step of a wizard, with the device of the user in place of the example.</summary>
    public void Example(SimDut step, VirtualCable device) => _world = new(step, null, device);
    private sealed record World(SimDut Dut, VirtualCable[]? Cables, VirtualCable? Device); private volatile World _world = new(SimDut.Cable, null, null);
    /// <summary>Pauses as long as the real unit measures; off for tests.</summary>
    public bool RealTime { get; set; } = true; /// <summary>For the self test: as if the cable is pulled out.</summary>
    /// <summary>The speed of COM 1 of the simulated unit.</summary>
    public int Baud { get; set; } = SerialAdapter.NormalBaud; /// <summary>For the self test: a unit without the option B17.</summary>
    public bool NoIq { get; set; }
    public bool Broken { get; set; } /// <summary>The screen of the simulated unit; like the real one it stays dark until it is switched on again.</summary>
    public bool ScreenOn { get; set; } = true; /// <summary>How often a running sweep was stopped before its end.</summary>
    public int Aborted { get; private set; } private long _sweepEnd; private bool _sweeping;
    private readonly Dictionary<string, string> _s = new(StringComparer.OrdinalIgnoreCase); private readonly Queue<string> _errors = []; private readonly Random _r = new(20); private bool _tx, _aux, _list, _over; private double _phase;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static readonly (SimDut Dut, string Name)[] Names =
    [
        (SimDut.Cable, "Cable from RF3 OUT to RF2"), (SimDut.BandPass, "Band-pass filter 900 MHz"), (SimDut.LowPass, "Low-pass filter 500 MHz"), (SimDut.Attenuator, "Attenuator 20 dB"), (SimDut.Amplifier, "Amplifier 20 dB"), (SimDut.Mixer, "Mixer with an oscillator of 800 MHz"), (SimDut.Crystal, "Quartz crystal 12 MHz, in series"), (SimDut.Inductor, "Inductor 100 nH, in series"), (SimDut.Capacitor, "Capacitor 10 pF, in series"),
        (SimDut.NoiseSource, "Noise source"), (SimDut.NoiseSourceOff, "Noise source, switched off"), (SimDut.NoiseThroughFilter, "Noise source and band-pass filter"), (SimDut.NoiseThroughAmplifier, "Noise source and amplifier"), (SimDut.NoiseOffThroughAmplifier, "Amplifier, noise source off"), (SimDut.Antenna, "Antenna with radio stations"), (SimDut.BridgeOpen, "Bridge with an open end"), (SimDut.BridgeShort, "Bridge with a short"), (SimDut.BridgeLoad, "Bridge with a 50 Ω load"), (SimDut.BridgeAntenna, "Bridge with an antenna for 868 MHz"), (SimDut.SenderQpsk, "Transmitter with QPSK, 433.92 MHz"), (SimDut.SenderQam, "Transmitter with 16-QAM, 433.92 MHz"), (SimDut.SenderFsk, "Transmitter with FSK, 433.92 MHz"), (SimDut.SenderOok, "Remote control (on-off), 433.92 MHz"), (SimDut.Radio, "FM radio 433.5 MHz behind 30 dB"), (SimDut.Tuner, "Stereo receiver, 98 MHz"), (SimDut.Clock, "Crystal oscillator 10 MHz that warms up"), (SimDut.Oscillator, "Oscillator 1 GHz"), (SimDut.Nothing, "Nothing"),
    ];

    public SimCmu()
    {
        foreach (string p in """
            INP=RF2;OUTP=RF3;OUTP:AUXT=RF2;OUTP:AUXT:OLEV=RF2;PATH:RFAN=PAUT;SOUR:PATH:RFG=PAUT;CONF:IQIF:RXP=BYP;CONF:IQIF:TXP=BYP;CORR:LOSS:INP1=0;CORR:LOSS:INP2=0;CORR:LOSS:INP4=0;CORR:LOSS:OUTP1:TX=0;CORR:LOSS:OUTP2:TX=0;CORR:LOSS:OUTP3:TX=0;CORR:LOSS:OUTP1:AUXT:OLEV=0;CORR:LOSS:OUTP2:AUXT:OLEV=0;CORR:LOSS:OUTP3:AUXT:OLEV=0;LEV:MAX=0;LEV:REF=0;LEV:ATT=NORM;LEV:MODE=AUT;
            RFAN:BAND=1E6;RFAN:FREQ=1E9;NPOW:BWID=3E5;POW:FREQ:BAND=3E5;POW:FREQ:CENT=1E9;POW:LEV:RANG=100;POW:TIME:SPAN=1E-4;POW:TIME:DEL=-1E-5;SPEC:FREQ:CENT=5.5E7;SPEC:FREQ:SPAN=9E7;SPEC:FREQ:BAND=1E4;SPEC:DET=PEAK;SPEC:LEV:RANG=100;SOUR:RFG:MOD=OFF;SOUR:RFG:TX:FREQ=1E9;SOUR:RFG:TX:LEV=-30;
            SOUR:RFG:MOD:SSB:FREQ=1000;SOUR:RFG:MOD:FREQ1=1000;SOUR:RFG:MOD:AM:IND=100;SOUR:RFG:MOD:FM:FREQ=1000;SOUR:RFG:MOD:FM:DEV=1000;SOUR:RFG:MOD:FMST:PIL:DEV=6750;SOUR:RFG:MOD:FMST:AUD:FREQ=1000;SOUR:RFG:MOD:FMST:AUD:DEV=67500;SOUR:RFG:MOD:FMST:AUD:MAPP=MONO;SOUR:RFG:FHOP:FREQ:MODE=REL;SOUR:RFG:FHOP:FREQ=0;
            SOUR:RFG:FHOP:STAT=OFF;SOUR:RFG:PULS:STAT=OFF;SOUR:RFG:LSM:STAT=OFF;SOUR:RFG:BAND=F300;SOUR:RFG:AUXT:PATH=P1;SOUR:RFG:AUXT:LEV:P1=-72;SOUR:RFG:AUXT:LEV:P2=-72;SOUR:RFG:AUXT:FREQ:P1=3.500000E+008;SOUR:RFG:AUXT:FREQ:P2=7.000000E+008;SOUR:RFG:AUXT:OLEV=OFF;SOUR:DM:CLOC:FREQ=13.33333;SOUR:DM:CLOC:STAT=OFF;TRIG:SOUR=IMM;
            TRIG:SOUR:EXT=PIN8;TRIG:THR:RFP=MED;TRIG:THR:IFP=-16;TRIG:SLOP=POS;TRIG:MTG=OFF;CONF:RFAN:CONT:REP=SING,NONE,NONE;CONF:RFAN:POW:RTIM=0.02;CONF:NPOW:CONT=1,SING,NONE,NONE;CONF:WPOW:CONT:REP=SING,NONE,NONE;CONF:POW:CONT=ARRAY,1;CONF:POW:CONT:REP=SING,NONE,NONE;CONF:SPEC:CONT=ARRAY,1;CONF:SPEC:CONT:REP=SING,NONE,NONE;
            CONF:SPEC:CONT:MODE=CUR;CONF:IQR:CONT:FILT=NYQ;CONF:IQR:CONT:RMOD=PLW;CONF:IQR:CONT:LFOR=DBM;CONF:IQR:CONT:CLEN=1024;CONF:IQR:CONT:TDEL=0;CONF:IQR:CONT:GFIL=F1M;CONF:IQR:CONT:NFIL=F1M;CONF:IQR:CONT:CTIM=10
            """.Replace("\r", "").Replace("\n", "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { int i = p.IndexOf('='); _s[p[..i]] = p[(i + 1)..]; }
        _s["*REF"] = "INT"; _s["*REFF"] = "1E7"; AudioDefaults();
    }
    private double V(string k) => double.Parse(_s[k], NumberStyles.Float, Inv);
    private void Pause(int ms) { if (RealTime) Thread.Sleep(ms); }

    /// <summary>One command line for the base system (secondary address 0) or the function group; null = no answer.</summary>
    internal byte[]? Do(int secondary, string line)
    {
        line = line.Trim(); if (line.Length == 0) return null; _w = Wired(); int sp = line.IndexOf(' '); string head = (sp < 0 ? line : line[..sp]).TrimStart(':'), arg = sp < 0 ? "" : line[(sp + 1)..].Trim(); bool ask = head.EndsWith('?'); if (ask) head = head[..^1];
        string? a; try { a = secondary == 0 ? Base(head, ask, arg) : secondary == 2 ? Audio(head, ask, arg) : secondary == 3 ? Amps(head, ask, arg) : Rf(head, ask, arg); } catch (FormatException) { _errors.Enqueue("-120,\"Numeric data error\""); a = null; } if (_bin != null) { var b = _bin; _bin = null; return b; } return a == null ? null : Encoding.ASCII.GetBytes(a + "\n");
    }
    private byte[]? _bin;
    /// <summary>As the real unit: in local all outputs go off.</summary>
    internal void ToLocal() { (_tx, _aux, _list, _live) = (false, false, false, false); (_af[0], _af[1]) = (false, false); }
    private string? Common(string h, bool ask) { switch (h) { case "*CLS": _errors.Clear(); return ""; case "*GTL": ToLocal(); return ""; case "*OPC": return ask ? "1" : ""; case "*IDN": return "Rohde&Schwarz,CMU 200-SIM,000000,V5.21"; case "SYST:ERR": return _errors.Count > 0 ? _errors.Dequeue() : "0,\"No error\""; default: return null; } }
    private string? Base(string h, bool ask, string arg)
    {
        if (Common(h, ask) is { } c) return c.Length == 0 ? null : c; if (h.Contains("DIAG")) return Diag(h, ask, arg); if (h.StartsWith("MMEM:") || h.StartsWith("SYST:TIME:")) return Disk(h, ask, arg);
        switch (h)
        {
            case "SYST:REM:ADDR:SEC": if (ask) return $"\"BASE\",\"RF_NSig\",{_group2},{_group3},NONE"; if (arg.StartsWith("2,")) _group2 = arg[2..]; if (arg.StartsWith("3,")) _group3 = arg[2..]; return null; case "SYST:COMM:SER1:BAUD": if (ask) return $"{Baud}"; Baud = int.Parse(arg); return null; case "SENS:TEMP:SYST": return "4.21E+001"; case "SYNC:FREQ:REF:LOCK": return "ON"; case "DISP:WIND:STAT": if (ask) return ScreenOn ? "ON" : "OFF"; ScreenOn = arg == "ON"; return null;
            case "CONF:SYNC:FREQ:REF:MODE": if (ask) return _s["*REF"]; _s["*REF"] = arg; return null; case "CONF:SYNC:FREQ:REF": if (ask) return _s["*REFF"]; _s["*REFF"] = arg; return null;
            case "SYST:OPT:MEQ": return "\"1100.2600.02\",\"06.02\"";
            case "SYST:OPT": return ("HWO,\"B11/12\",\"B12\",\"B17\",\"available\",\"B21V14\",\"available\",\"B41\",NAN,\"B52V14\",\"available\",\"B95\",NAN,\"B96\",\"available\",\"U65V04\",NAN,\"PCMCIA\",\"available\",\"U99\",NAN,SWO,\"K14\",\"enabled\",\"K20\",\"V5.22 available\",\"K29\",\"V5.20 available\",\"K47\",\"V5.22 available\",\"K53\",NAN,HWE,\"CPU\",\"Simulator\",FWV,\"uP1\",\"V8.50\"").Replace("\"B17\",\"available\"", NoIq ? "\"B17\",NAN" : "\"B17\",\"available\"").Replace("\"K29\",\"V5.20 available\"", NoLive ? "\"K29\",NAN" : "\"K29\",\"V5.20 available\"").Replace("\"B41\",NAN", NoAudio ? "\"B41\",NAN" : "\"B41\",\"available\"").Replace("\"U99\",NAN", Sensitive ? "\"U99\",\"available\"" : "\"U99\",NAN").Replace("\"B96\",\"available\"", NoSecond ? "\"B96\",NAN" : "\"B96\",\"available\"");
            default: if (ask) _errors.Enqueue("-113,\"Undefined header\""); return null;
        }
    }
    private static readonly Dictionary<string, (double Lo, double Hi)> Input = new() { ["RF1"] = (-40, 53), ["RF2"] = (-54, 39), ["RF4"] = (-77, 0) }, Output = new() { ["RF1"] = (-137, -27), ["RF2"] = (-137, -10), ["RF3"] = (-90, 13) };
    private (double, double) AuxLevels { get { var (lo, hi) = Cmu.AuxRange(_s["OUTP:AUXT:OLEV"], false); double less = (_s["SOUR:RFG:MOD"] switch { "SSB" => 2, "AM" => 8, "DSB" => 5, _ => 0 }) + V($"CORR:LOSS:OUTP{_s["OUTP:AUXT:OLEV"][^1]}:AUXT:OLEV"); return (lo - less, hi - less); } }
    /// <summary>As the real unit: no second generator with FM, and not RF 1 and RF 3 OUT for the two generators.</summary>
    private bool Clash => (_s["OUTP"], _s["OUTP:AUXT:OLEV"]) is ("RF1", "RF3") or ("RF3", "RF1"); /// <summary>Tests: no option B96.</summary>
    public bool NoSecond { get; set; } /// <summary>Tests: with the option U99, RF 1 has the ranges of RF 2.</summary>
    public bool Sensitive { get; set; } private string Like(string c) => Sensitive && c == "RF1" ? "RF2" : c; private string? Ignored() { _errors.Enqueue("-213,\"Init ignored\""); return null; }
    /// <summary>As the real unit: the levels count behind the external loss, so the ranges move with it.</summary>
    private (double Lo, double Hi)? Range(string h) => Bare(h) is not { } r ? null : h is "LEV:MAX" or "LEV:REF" ? (r.Lo + InLoss, r.Hi + InLoss) : h == "SOUR:RFG:TX:LEV" ? (r.Lo - OutLoss, r.Hi - OutLoss) : r; private double InLoss => V("CORR:LOSS:INP" + _s["INP"][^1]); private double OutLoss => V($"CORR:LOSS:OUTP{_s["OUTP"][^1]}:TX");
    private (double Lo, double Hi)? Bare(string h) => h switch
    {
        "LEV:MAX" => Input[Like(_s["INP"])], "LEV:REF" => (-100, Input[Like(_s["INP"])].Hi), "SOUR:RFG:TX:LEV" => Output[Like(_s["OUTP"])] is var o && _s["SOUR:RFG:MOD"] is "SSB" ? (o.Lo - 2, o.Hi - 2) : _s["SOUR:RFG:MOD"] is "AM" ? (o.Lo - 8, o.Hi - 8) : _s["SOUR:RFG:MOD"] is "DSB" ? (o.Lo - 5, o.Hi - 5) : o, "SOUR:RFG:TX:FREQ" => (1e5, 2.7e9), "RFAN:FREQ" => (5e4, 2.7e9),
        "SOUR:RFG:MOD:SSB:FREQ" => (-3e5, 3e5), "SOUR:RFG:MOD:FREQ1" => (0, 3e5), "SOUR:RFG:MOD:AM:IND" => (0, 100), "SOUR:RFG:MOD:FM:FREQ" => (1, 5e4), "SOUR:RFG:MOD:FM:DEV" => (0, 538860), "SOUR:RFG:MOD:FMST:PIL:DEV" => (0, 1e5), "SOUR:RFG:MOD:FMST:AUD:DEV" => (0, 1e5), "SOUR:RFG:MOD:FMST:AUD:FREQ" => (1000, 15000), "SOUR:RFG:AUXT:OLEV" => AuxLevels,
        "SPEC:FREQ:CENT" or "SPEC:FREQ:STAR" or "SPEC:FREQ:STOP" => (1e7, 2.7e9), "SPEC:FREQ:SPAN" => (10, 2.69e9), "SPEC:FREQ:BAND" => (Cmu.MinRbw(V("SPEC:FREQ:SPAN")), 1e6), "CONF:IQR:CONT:CLEN" => (1, 32768), "POW:TIME:SPAN" => (1e-5, Longest), "POW:TIME:DEL" => (Math.Min(-1e-5, -Longest * V("POW:TIME:SPAN") / Longest), Math.Max(1e-5, Longest / 64)), _ => null,
    };
    /// <summary>The longest curve of power against time; the memory has a fixed size.</summary>
    private double Longest => V("POW:FREQ:BAND") switch { >= 1e6 => 9.7536e-3, >= 5e5 => 14.63e-3, >= 2e5 => 39.01e-3, >= 1e5 => 65.02e-3, var b => 6177 / b };
    /// <summary>Time in seconds from the start of a measurement to the external trigger of the simulated unit; infinite = nothing is connected. The unit gives up after <see cref="GivesUp"/> seconds.</summary>
    public static double External { get; set; } = .12; public static double GivesUp { get; set; } = 10; private long _armed;
    private double Trigger_() => Math.Min(GivesUp, Comes()); private double Comes() => _s["TRIG:SOUR"] switch { "IMM" => 0, "EXT" => External, _ => (_world.Cables == null ? _tx : Tones().Any(t => t.Dbm > V("LEV:MAX") - 40)) ? .01 : double.PositiveInfinity };
    private readonly Dictionary<int, double> _listF = [], _listL = []; private int _listN = 50; private double _listDwell = .5;
    private string? Rf(string h, bool ask, string arg)
    {
        if (Common(h, ask) is { } c) return c.Length == 0 ? null : c;
        switch (h)
        {
            case "INIT:RFG:TX": if (_aux && Clash) return Ignored(); _tx = true; return null; case "ABOR:RFG:TX": _tx = false; return null; case "INIT:RFG:AUXT": if (_s["SOUR:RFG:MOD"].StartsWith("FM")) return Ignored(); if (_tx && Clash) { _s["SOUR:RFG:AUXT:OLEV"] = "OFF"; return Ignored(); } (_aux, _list) = (true, false); /* as the real unit: a list and the second generator stop each other */ return null; case "ABOR:RFG:AUXT": _aux = false; return null; case "INIT:RFG:GLIS": (_list, _aux) = (true, false); return null; case "ABOR:RFG:GLIS": _list = false; return null;
            case "FETC:RFG:TX:STAT": return _tx ? "RUN" : "OFF"; case "FETC:RFG:AUXT:STAT": return _aux ? "RUN" : "OFF"; case "FETC:RFG:GLIS:STAT": return _list ? "RUN" : "OFF"; case "STAT:OPER:SYMB:EVEN": { bool o = _over; _over = false; return o ? "MINV,RFIO" : "NONE"; }
            case "INIT:POW": _armed = Environment.TickCount64; return null; case "FETC:POW:STAT": return Environment.TickCount64 - _armed >= 1000 * Trigger_() ? "RDY,NONE,1" : "RUN,NONE,0"; case "FETC:ARR:POW:CURR": return PowerTime();
            case "INIT:SPEC": Deaf = false; (_rowFrom, _rowAt) = (System.Diagnostics.Stopwatch.GetTimestamp(), 0); _sweepEnd = Environment.TickCount64 + (RealTime ? (long)(1000 * SweepSeconds) : 0); _sweeping = true; return null; case "ABOR:SPEC": if (_sweeping && Environment.TickCount64 < _sweepEnd) Aborted++; _sweeping = false; return null; case "FETC:SPEC:STAT": return !_sweeping ? "OFF,NONE,0" : _s["CONF:SPEC:CONT:REP"].StartsWith("CONT") ? $"RUN,NONE,{InRow()}" : Environment.TickCount64 < _sweepEnd ? "RUN,NONE,0" : "RDY,NONE,1";
            case "FETC:ARR:SPEC:CURR": if (_sweeping && !_s["CONF:SPEC:CONT:REP"].StartsWith("CONT")) Pause((int)Math.Max(0, _sweepEnd - Environment.TickCount64)); return Sweep(); case "READ:ARR:SPEC:CURR": Pause((int)(1000 * SweepSeconds)); return Sweep(); case "READ:RFAN:POW": if (Deaf) { Pause(20); return N(V("LEV:MAX") - 85); } if (_s["TRIG:SOUR"] != "IMM") { Thread.Sleep((int)(117 * GivesUp)); return "NAN"; } /* as the real unit */ return Power(); case "READ:WPOW": Pause(80); return N(Total()); case "READ:NPOW": return Narrow(); case "READ:ARR:POW:CURR": return PowerTime(); case "READ:BIN:ARR:IQR:IQ": case "READ:ARR:IQR:IQ": /* the I/Q recorder waits about one second and then tells that there was no trigger */ if (Comes() > Math.Min(1, GivesUp)) { Thread.Sleep((int)(1000 * Math.Min(1, GivesUp))); return "NTR,NONE"; } return Iq(h.Contains("BIN"));
        }
        if (h.StartsWith("ABOR") || h.StartsWith("INIT") || h.StartsWith("STAT:OPER") || h.StartsWith("RFG:GLIS") && !ask) return null;
        if (h.StartsWith("SOUR:RFG:GLIS:") && !ask && double.TryParse(arg, NumberStyles.Float, Inv, out double lv)) { string k = h["SOUR:RFG:GLIS:".Length..]; if (k.StartsWith("FREQ")) _listF[int.Parse(k[4..])] = lv; else if (k.StartsWith("PLEV")) _listL[int.Parse(k[4..])] = lv; else if (k == "STEP") _listN = (int)lv; else if (k == "DWEL") _listDwell = lv; return null; }
        if (ask && h == "RFG:GLIS:DEF") return "ON"; if (ask) { if (arg is "MIN" or "MAX") { if (Range(h) is not { } r) { _errors.Enqueue("-222,\"Data out of range\""); return null; } return N(arg == "MIN" ? r.Lo : r.Hi); } if (_s.TryGetValue(h, out var v)) return v; _errors.Enqueue("-113,\"Undefined header\""); return null; }
        if (h is "CONF:IQR:CONT:NFIL" && arg is "F3M" or "F5M") { _errors.Enqueue("-241,\"Hardware missing\""); return null; }
        if (Range(h) is { } g && double.TryParse(arg, NumberStyles.Float, Inv, out double x) && (x < g.Lo - 1e-9 || x > g.Hi + 1e-9 * Math.Abs(g.Hi) + 1e-9)) { _errors.Enqueue("-222,\"Data out of range\""); return null; }
        if (h == "SOUR:RFG:AUXT:FREQ:P1" && double.TryParse(arg, NumberStyles.Float, Inv, out x) && !Cmu.AuxBands.Any(b => x >= b.Lo && x <= b.Hi)) { _errors.Enqueue("-222,\"Data out of range\""); return null; }
        if (!_s.ContainsKey(h)) { _errors.Enqueue("-113,\"Undefined header\""); return null; }
        if (_aux && (h == "OUTP" && _tx || h == "OUTP:AUXT:OLEV") && (h == "OUTP" ? (arg, _s["OUTP:AUXT:OLEV"]) : (_s["OUTP"], arg)) is ("RF1", "RF3") or ("RF3", "RF1")) { _errors.Enqueue("-221,\"Setting conflict;VALUE CURRENTLY NOT CHANGEABLE\""); return null; } if (h == "SOUR:RFG:MOD" && arg.StartsWith("FM")) _aux = false; if (h == "SOUR:RFG:AUXT:OLEV" && double.TryParse(arg, NumberStyles.Float, Inv, out x)) arg = N(Math.Round(x)); if (h.StartsWith("SOUR:RFG:AUXT:FREQ") && double.TryParse(arg, NumberStyles.Float, Inv, out x)) arg = N(Math.Round(x / 2500) * 2500);
        _s[h] = h == "SOUR:RFG:BAND" ? arg.Replace("khz", "").Replace("Khz", "") : arg; if (h == "OUTP" && Range("SOUR:RFG:TX:LEV") is { } l) _s["SOUR:RFG:TX:LEV"] = N(Math.Clamp(V("SOUR:RFG:TX:LEV"), l.Lo, l.Hi)); if (h == "INP") foreach (var k in new[] { "LEV:MAX", "LEV:REF" }) if (Range(k) is { } q) _s[k] = N(Math.Clamp(V(k), q.Lo, q.Hi)); return null;
    }
    private static string N(double v) => double.IsNaN(v) ? "NAN" : v.ToString("0.000000E+000", Inv);

    // ------------------------------------------------------------------ the simulated world
    private static double Loss(double f) => 2.2 + 1.7 * Math.Sqrt(f / 1e9) + .5 * Math.Sin(f / 7.3e7) + .3 * Math.Sin(f / 2.1e8 + 1);   // cable and connectors
    private static double Db(Cx z) => 20 * Math.Log10(Math.Max(1e-9, z.Abs));
    private static double Filter(double f) { double q = Math.Abs(f / 9e8 - 9e8 / Math.Max(1, f)) * 9e8 / 25e6; return -1.6 - 10 * Math.Log10(1 + .05 * Math.Pow(Math.Cos(4 * Math.Acos(Math.Min(1, q))), 2) * (q <= 1 ? 1 : 0) + (q > 1 ? .05 * Math.Pow(Math.Cosh(4 * Math.Acosh(q)), 2) : 0)) is var a && a < -75 ? -75 : a; }
    private static double Reflect(double f) { var z = new Cx(38, 0) + new Cx(0, 2 * Math.PI * 45e-9 * (f - 868e6 * 868e6 / f)); var g = (z - 50) / (z + 50); return g.Abs; }
    /// <summary>The loss of a usual cable with its connectors, in dB.</summary>
    public static double Typical(double f) => Loss(f);
    /// <summary>What is connected to the input that is chosen: where the signal comes from, the part that it goes through, the output of the unit that feeds it, and the loss behind the part.</summary>
    /// <param name="Source">Cable = the generator.</param><param name="Before">The usual cable in front of the part.</param>
    private readonly record struct Wire(SimDut Source, SimDut Part, string From, VirtualCable? Cable, bool Before); private Wire _w;
    /// <summary>A source and a part of the older names with both.</summary>
    public static (SimDut Source, SimDut Part) Split(SimDut d) => d switch { SimDut.NoiseThroughFilter => (SimDut.NoiseSource, SimDut.BandPass), SimDut.NoiseThroughAmplifier => (SimDut.NoiseSource, SimDut.Amplifier), SimDut.NoiseOffThroughAmplifier => (SimDut.NoiseSourceOff, SimDut.Amplifier), SimDut.BandPass or SimDut.LowPass or SimDut.Attenuator or SimDut.Amplifier or SimDut.Mixer or SimDut.Crystal or SimDut.Inductor or SimDut.Capacitor or SimDut.BridgeOpen or SimDut.BridgeShort or SimDut.BridgeLoad or SimDut.BridgeAntenna => (SimDut.Cable, d), _ => (d, SimDut.Cable) };
    private Wire Wired()
    {
        var (dut, cables, device) = _world; string input = _s["INP"], output = _s["OUTP"]; if (cables == null) { var (s, p) = Split(dut); return new(s, device?.Part ?? p, output, device, true); }
        if ((_tx || _list) && output == input || _aux && _s["OUTP:AUXT:OLEV"] == input) return new(SimDut.Cable, SimDut.Cable, input, null, true); /* the same connector for both: that is inside the unit, no cable is needed */
        foreach (var c in cables) if (c.Into(input) is { } from) return new(VirtualCable.IsSource(from) ? Enum.Parse<SimDut>(from) : SimDut.Cable, c.Part, from, c, false); return new(SimDut.Nothing, SimDut.Cable, "", null, false);
    }
    /// <summary>What is between the generator and the input without the usual cable, in dB.</summary>
    public double Through(double f) { var w = Wired(); return Gain(w.Part, f) - (w.Cable?.At(f) ?? 0); }
    private static double Gain(SimDut part, double f) => part switch
    {
        SimDut.BandPass => Filter(f), SimDut.LowPass => -.4 - 10 * Math.Log10(1 + Math.Pow(f / 5e8, 14)) is var a && a < -80 ? -80 : a, SimDut.Attenuator => -20 - f / 5e9, SimDut.Amplifier => 20 - 3 * Math.Pow(f / 2.7e9, 2) - 10 * Math.Log10(1 + Math.Pow(3e7 / f, 4)),
        SimDut.Crystal => Db(new Cx(100, 0) / (new Cx(100, 0) + Crystal(f))), SimDut.Inductor => Db(new Cx(100, 0) / (new Cx(100, 0) + 1 / (1 / new Cx(1.5 * Math.Sqrt(f / 1e8), 2 * Math.PI * f * 100e-9) + new Cx(0, 2 * Math.PI * f * .25e-12)))), SimDut.Capacitor => Db(new Cx(100, 0) / (new Cx(100, 0) + new Cx(.3, 2 * Math.PI * f * 1.1e-9 - 1 / (2 * Math.PI * f * 10e-12)))),
        SimDut.BridgeOpen or SimDut.BridgeShort => -12.5 - f / 1e9 + (part == SimDut.BridgeOpen ? .4 : -.4) * Math.Sin(f / 1.1e8), SimDut.BridgeLoad => -12.5 - f / 1e9 - 34, SimDut.BridgeAntenna => -12.5 - f / 1e9 + 20 * Math.Log10(Math.Max(.02, Reflect(f))), SimDut.Mixer => -45, _ => 0,
    };
    private static Cx Crystal(double f) { double w = 2 * Math.PI * f; var m = new Cx(12, w * 10e-3 - 1 / (w * 17.59e-15)); return 1 / (1 / m + new Cx(0, w * 5e-12)); }
    /// <summary>One line at the input: frequency, level in dBm, and which generator it comes from (for the modulation).</summary>
    private readonly record struct Tone(double F, double Dbm, int Of);
    /// <summary>All lines at the input. Their levels are as the unit tells them, so with its external loss.</summary>
    private List<Tone> Tones()
    {
        var l = new List<Tone>(); var w = _w; if (w.Source is SimDut.NoiseSource or SimDut.NoiseSourceOff or SimDut.Nothing or SimDut.Tuner) return l; if (w.Source == SimDut.Radio) { if (_tx || _aux) return l; double back = RadioLoss - InLoss; l.Add(new(RadioChannel + RadioError, 36.8 - back, 7)); l.Add(new(2 * (RadioChannel + RadioError), -31 - back, 0)); return l; }
        // what goes in
        var g = new List<(double F, double P, int Of)>(); if (Sender(w.Source) is { } sent) { g.Add((sent.F, sent.Dbm, 4)); g.Add((2 * sent.F, sent.Dbm - 44, 0)); }
        else if (w.Source == SimDut.Clock) { g.Add((ClockFrequency, 3.1, 5)); g.Add((2 * ClockFrequency, -31, 0)); } else if (w.Source == SimDut.Oscillator) { g.Add((1e9 + 12345, -6.2, 0)); g.Add((2e9 + 24690, -41, 0)); }
        else if (w.Source == SimDut.Antenna) { foreach (var (f, p) in new[] { (198e3, -71.0), (621e3, -52), (927e3, -58), (1.512e6, -63), (3.985e6, -74), (5.955e6, -66), (6.155e6, -59), (7.345e6, -61), (9.52e6, -57), (11.78e6, -64), (15.4e6, -69), (88.3e6, -62.0), (91.7e6, -48), (94.2e6, -55), (97.5e6, -44), (101.1e6, -66), (105.6e6, -51), (174.93e6, -70), (225.6e6, -72), (433.92e6, -78), (806e6, -58), (947.4e6, -52), (1842.6e6, -61), (2140e6, -63) }) g.Add((f, p + .4 * Math.Sin(_phase += .02), 3)); }
        else
        {
            if (_live) { if (_world.Cables == null || _k29["OUTP:STAT"] == w.From) g.Add((LiveHz, Num(_k29["SOUR:RFG:LEV"]), 6)); }
            else
            {
                bool first = _s["OUTP"] == w.From; if (_tx && first) { double f = V("SOUR:RFG:TX:FREQ"), p = V("SOUR:RFG:TX:LEV") + OutLoss - LowRange.Weak(f); g.Add((f, p, 1)); g.Add((2 * f, p - 38, 0)); g.Add((3 * f, p - 46, 0)); } else if (_list && first) { int k = 1 + (int)(Environment.TickCount64 / Math.Max(1, _listDwell) % _listN); g.Add((_listF.GetValueOrDefault(k, 9e8), _listL.GetValueOrDefault(k, -30) + OutLoss, 1)); }
                if (_aux && _s["OUTP:AUXT:OLEV"] == w.From && double.TryParse(_s["SOUR:RFG:AUXT:OLEV"], NumberStyles.Float, Inv, out double al)) { double fa = V("SOUR:RFG:AUXT:FREQ:" + _s["SOUR:RFG:AUXT:PATH"]); al += V($"CORR:LOSS:OUTP{w.From[^1]}:AUXT:OLEV"); g.Add((_s["SOUR:RFG:MOD"] == "SSB" ? fa + V("SOUR:RFG:MOD:SSB:FREQ") : fa, al, 2)); }
            }
            if (w.Before) for (int i = 0; i < g.Count; i++) g[i] = g[i] with { P = g[i].P - Loss(g[i].F) };
        }
        // what comes out of the part, and what is left of it behind the cable
        void Out(double f, double p, int of) => l.Add(new(f, p - (w.Cable?.At(f) ?? 0) + InLoss, of)); if (w.Part == SimDut.Mixer) { Out(8e8, -28, 0); foreach (var (f, p, of) in g) if (of > 0) foreach (var (q, d) in new[] { (f + 8e8, -6.8), (Math.Abs(f - 8e8), -6.8), (f, -35.0) }) Out(q, p + d - 10 * Math.Log10(1 + Math.Pow(10, (p - 3) / 10)), of); return l; }
        bool amp = w.Part == SimDut.Amplifier; double sum = 0; var main = new List<(double F, double Out, int Of)>(); foreach (var (f, p, of) in g) { double o = p + Gain(w.Part, f); main.Add((f, o, of)); if (of > 0) sum += Math.Pow(10, o / 10); }
        double psat = 14, squeeze = amp ? -10 * Math.Log10(Math.Pow(1 + Math.Pow(sum / Math.Pow(10, psat / 10), 2), .5)) : 0; foreach (var (f, o, of) in main) Out(f, o + squeeze, of);
        if (amp && sum > 0) { var t = main.Where(m => m.Of > 0).ToArray(); foreach (var (f, o, of) in t) { Out(2 * f, 2 * o - 32, 0); Out(3 * f, 3 * o - 48, 0); } if (t.Length == 2) { var (a, b) = (t[0], t[1]); Out(2 * a.F - b.F, 2 * a.Out + b.Out - 48, 0); Out(2 * b.F - a.F, 2 * b.Out + a.Out - 48, 0); } } return l;
    }
    /// <summary>Strength of the simulated noise source above 290 K in dB. 93 dB is a noise generator with an amplifier: +10 dBm in total.</summary>
    public double SourceEnr { get; set; } = 35;
    /// <summary>Total noise power at the input in dBm.</summary>
    private double Wide() { double p = 0; for (int i = 0; i < 27; i++) p += Math.Max(0, Noise(5e7 + i * 1e8, -100) - 1e-14) * 1e8; return 10 * Math.Log10(p + 1e-20); }
    private const double Kt = -173.98;
    /// <summary>Noise at the input in dBm/Hz, with the noise of the receiver for this level setting.</summary>
    private double Noise(double f, double level)
    {
        var w = _w; double back = InLoss, q = _s["INP"] switch { "RF1" => 13, "RF4" => -22, _ => 0 }, l = level - back - q; double floor = -142 + (l <= -20 ? 0 : l < 0 ? (l + 20) * .25 : l < 15 ? 5 + l * .87 : 18 + (l - 15)) + q + (_s["LEV:ATT"] == "LNO" ? 0 : _s["LEV:ATT"] == "LDIS" ? 14 : 9) + f / 2.7e9; double n = Math.Pow(10, floor / 10), hot = w.Source == SimDut.NoiseSource ? Math.Pow(10, (SourceEnr - 2 * f / 2.7e9) / 10) : 0, behind = w.Cable == null ? 1 : Math.Pow(10, -w.Cable.At(f) / 10), through = Math.Pow(10, Gain(w.Part, f) / 10) * behind; bool amp = w.Part == SimDut.Amplifier;
        // the noise of the source above that of a resistor, and that of the amplifier: a noise figure of 3.5 dB
        double ext = Math.Pow(10, Kt / 10) * ((hot + (amp ? Math.Pow(10, .35) : 0)) * through + (amp ? Math.Max(0, 1 - behind) : 1)); return (n + ext) * Math.Pow(10, back / 10);
    }
    private double Gauss() { double u = 1 - _r.NextDouble(); return Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * _r.NextDouble()); }
    /// <summary>The generator signal as lines: carrier and sidebands with their voltage relative to the set level.</summary>
    private List<(double Df, double A)> Lines()
    {
        double f1 = V("SOUR:RFG:MOD:FREQ1"), m = V("SOUR:RFG:MOD:AM:IND") / 100; switch (_s["SOUR:RFG:MOD"])
        {
            case "SSB": return [(V("SOUR:RFG:MOD:SSB:FREQ"), m)]; case "DSB": return [(f1, m / Math.Sqrt(2)), (-f1, m / Math.Sqrt(2))]; case "AM": return [(0, 1), (f1, m / 2), (-f1, m / 2)];
            case "FM": case "FMST": { bool st = _s["SOUR:RFG:MOD"] == "FMST"; double fm = V(st ? "SOUR:RFG:MOD:FMST:AUD:FREQ" : "SOUR:RFG:MOD:FM:FREQ"), dev = V(st ? "SOUR:RFG:MOD:FMST:AUD:DEV" : "SOUR:RFG:MOD:FM:DEV"); return FmLines(fm, dev); }
            default: return [(0, 1)];
        }
    }
    private static List<(double Df, double A)> FmLines(double fm, double dev) { double b = dev / fm; int n = Math.Min(600, (int)(b * 1.2) + 6); var l = new List<(double, double)>(); for (int k = -n; k <= n; k++) { double j = Bessel(Math.Abs(k), b); if (Math.Abs(j) > 1e-4) l.Add((k * fm, j)); } return l; }
    /// <summary>A digital signal in a spectrum: many lines beside each other.</summary>
    private static List<(double Df, double A)> Broad(double rate) { const int n = 41; return [.. Enumerable.Range(0, n).Select(i => ((i - n / 2) * rate / n, 1 / Math.Sqrt(n)))]; }
    private static double Bessel(int n, double x) { int m = 60 + 4 * n + (int)(3 * x); double s = 0; for (int i = 0; i < m; i++) { double t = Math.PI * (i + .5) / m; s += Math.Cos(n * t - x * Math.Sin(t)); } return s / m; }
    private double Total() { double p = 0; foreach (var t in Tones()) p += Math.Pow(10, t.Dbm / 10); p += Noise(1e9, V("LEV:MAX")) * 5e6; double d = 10 * Math.Log10(p); if (_s["INP"] == "RF2" && d - InLoss < -18 || _s["INP"] == "RF1" && d - InLoss < -5) return double.NaN; return d + .02 * Gauss(); }
    /// <summary>What the receiver reads too low below 10 MHz, as in the real unit.</summary>
    private double Low(double f, double tuned) => LowRange.Loss(_s["INP"], f, tuned, V("LEV:MAX") - V("CORR:LOSS:INP" + _s["INP"][^1]));
    private double In(double f, double bw, double level) { double p = Noise(f, level) * bw * 1.06 * (1 + .04 * Gauss()); var lines = Lines(); foreach (var t in Tones()) foreach (var (d, a) in t.Of == 1 ? lines : [(0, 1)]) { double x = Math.Abs(f - t.F - d) / (bw / 2); if (x < 6) p += Math.Pow(10, (t.Dbm - Low(t.F, f)) / 10) * a * a * Math.Pow(10, -.3 * x * x); } return 10 * Math.Log10(p); }
    private string Power()
    {
        double f = V("RFAN:FREQ"); double p = _s["RFAN:BAND"] == "WIDE" ? Total() : In(f, V("RFAN:BAND"), V("LEV:MAX")); if (p > V("LEV:MAX") + 3) { _over = true; p = V("LEV:MAX") + 3; } else if (_s["RFAN:BAND"] != "WIDE") p -= Math.Clamp(Tones().Select(t => t.Dbm).DefaultIfEmpty(-200).Max() - V("LEV:MAX") - 5, 0, 20); Pause(_s["RFAN:BAND"] == "WIDE" ? 40 : (int)(12 + 1000 * V("CONF:RFAN:POW:RTIM") + 1e5 / V("RFAN:BAND"))); return N(p + .01 * Gauss());
    }
    private string Narrow() { /* as the real unit: no value with a trigger setting */ if (_s["TRIG:SOUR"] != "IMM") { Thread.Sleep((int)(250 * GivesUp)); return "NAN,NAN,NAN,NAN,NAN,NAN,NAN"; } double f = V("RFAN:FREQ"), p = In(f, V("NPOW:BWID"), V("LEV:MAX")); var t = Tones().Where(x => Math.Abs(x.F - f) < V("NPOW:BWID")).OrderByDescending(x => x.Dbm).FirstOrDefault(); Pause(40); return string.Join(',', new[] { p, p - .2, p + .2, p, p - .3, p + .3 }.Select(N)) + "," + (t.F > 0 ? t.F + .3 * Gauss() : f).ToString("0.0000000000E+000", Inv); }
    private long _rowFrom; private int _rowAt; /// <summary>The number of finished sweeps when the unit goes on by itself.</summary>
    private int InRow() => RealTime ? (int)(System.Diagnostics.Stopwatch.GetElapsedTime(_rowFrom).TotalSeconds / Cmu.RunTime(V("SPEC:FREQ:SPAN"), V("SPEC:FREQ:BAND"))) : ++_rowAt;
    private double SweepSeconds => Cmu.SweepTime(V("SPEC:FREQ:SPAN"), V("SPEC:FREQ:BAND"));
    private string Sweep()
    {
        double c = V("SPEC:FREQ:CENT"), s = V("SPEC:FREQ:SPAN"), rbw = V("SPEC:FREQ:BAND"), lev = V("LEV:REF"); int n = Cmu.SpectrumPoints; bool rms = _s["SPEC:DET"] == "RMS"; var p = new double[n]; double step = s / (n - 1), f0 = c - s / 2; int looks = rms ? rbw < 5e5 ? 14 : 100 : rbw < 5e4 ? 5 : rbw < 5e5 ? 15 : 200; /* measured on a real unit: a large bandwidth sees the noise many times at every point, so its peaks are lower */ double scale = 4.79 / Enumerable.Range(1, looks).Sum(k => 1.0 / k);
        for (int i = 0; i < n; i++) { double f = f0 + i * step, nf = Noise(f, lev) * rbw * 1.06, e = 0, top = 0; for (int k = 0; k < looks; k++) { double x = -Math.Log(1 - _r.NextDouble()); e += x; top = Math.Max(top, x); } p[i] = nf * (rms ? e / looks : top * scale); }
        double strongest = -200, beside = -200, much = Wide() - lev - 10; if (much > 0) { _over = true; for (int i = 0; i < n; i++) p[i] *= Math.Pow(10, -.5 * much / 10); } var lines = Lines(); var real = Tones(); foreach (var t in real.Concat(Own(real, lev)))
        {
            double pt = Math.Pow(10, t.Dbm / 10); if (t.F < f0 - 2 * rbw || t.F > f0 + s + 2 * rbw) beside = Math.Max(beside, t.Dbm); else strongest = Math.Max(strongest, t.Dbm); if (t.F < f0 - s || t.F > f0 + 2 * s) continue; bool fm = t.Of == 3 && t.F > 3e7; double wob = fm ? 60e3 * Math.Sin(_phase * 40 + t.F) : 0;
            foreach (var (d, a) in t.Of == 1 ? lines : t.Of == 6 ? LiveLines() : t.Of == 3 ? [(wob, 1)] : t.Of == 4 ? Broad(Sender(_w.Source)!.Value.Rate) : [(0.0, 1.0)])
            {
                double ft = t.F + d, w = fm ? Math.Max(rbw, 90e3) : rbw; for (int i = Math.Max(0, (int)((ft - f0 - 6 * w) / step) - 1); i < n && f0 + i * step < ft + 6 * w; i++) { double f = f0 + i * step; if (rms && step > w / 3) { double q = w / 1.6651, u = (f - ft - step / 2) / q, v = (f - ft + step / 2) / q; p[i] += pt * a * a * q * .8862 * (Erf(v) - Erf(u)) / step; } else { double dx = Math.Max(0, Math.Abs(f - ft) - (rms ? 0 : step / 2)) / (w / 2); p[i] += pt * a * a * Math.Pow(10, -.301 * dx * dx); } }
                if (Math.Abs(a) > .7 && t.Of < 3) for (int i = 0; i < n; i++) { double df = Math.Abs(f0 + i * step - ft); if (df > rbw && df < 5e6) p[i] += pt * rbw * L(df) * -Math.Log(1 - _r.NextDouble()); }
            }
        }
        if (beside > lev + 5 && strongest <= lev + 5) { double sq = Math.Pow(10, (lev + 5 - beside) / 10); for (int i = 0; i < n; i++) p[i] *= Math.Max(sq, .01); } /* measured: no message from the unit for a signal beside the sweep */ if (strongest > lev + 5) { _over = true; double sq = Math.Pow(10, (lev + 5 - strongest) / 10); for (int i = 0; i < n; i++) p[i] *= Math.Max(sq, .1); } var sb = new StringBuilder(n * 15); double least = Math.Pow(10, (lev - Cmu.SmallestStep) / 10); /* like the unit: whole numbers of the smallest step, and "nothing" is a value far below */ for (int i = 0; i < n; i++) { if (i > 0) sb.Append(','); double k = Math.Round(p[i] / least); sb.Append(N(k < 1 ? lev - 139.5 : k < 1000 ? lev - Cmu.SmallestStep + 10 * Math.Log10(k) : 10 * Math.Log10(p[i]) + .015 * Gauss())); } return sb.ToString();
    }
    private static double Erf(double x) { double t = 1 / (1 + .3275911 * Math.Abs(x)), y = 1 - ((((1.061405429 * t - 1.453152027) * t + 1.421413741) * t - .284496736) * t + .254829592) * t * Math.Exp(-x * x); return x < 0 ? -y : y; }
    /// <summary>Phase noise of the simulated generator, 1/Hz.</summary>
    private static double L(double f) => Math.Pow(10, -10.8) / (1 + Math.Pow(f / 2e4, 2)) + 1e-14;
    private string PowerTime()
    {
        double f = V("POW:FREQ:CENT"), bw = V("POW:FREQ:BAND"), span = V("POW:TIME:SPAN"), del = V("POW:TIME:DEL"), on = In(f, bw, V("LEV:MAX")) + .003 * Gauss() /* as the real unit repeats it */, off = 10 * Math.Log10(Noise(f, V("LEV:MAX")) * bw); int n = 501; bool own = _w.Source == SimDut.Cable && _s["OUTP"] == _w.From, pulse = _s["SOUR:RFG:PULS:STAT"] == "ON" && _tx && own; double t0 = _s["TRIG:SOUR"] == "IMM" ? _r.NextDouble() * 577e-6 * 8 : 0, tr = Math.Max(.7 / bw, 1e-6); var v = new double[n];
        for (int i = 0; i < n; i++) { double t = del + span * i / (n - 1), a = 1; if (pulse) { double u = ((t + t0) % 1.154e-3 + 1.154e-3) % 1.154e-3; a = u < 577e-6 ? 1 - Math.Exp(-2.2 * u / tr) : Math.Exp(-2.2 * (u - 577e-6) / tr); } double am = 1; if (_s["SOUR:RFG:MOD"] == "AM" && _tx && own) am = 1 + V("SOUR:RFG:MOD:AM:IND") / 100 * Math.Sin(2 * Math.PI * V("SOUR:RFG:MOD:FREQ1") * t); v[i] = 10 * Math.Log10(Math.Pow(10, on / 10) * a * a * am * am + Math.Pow(10, off / 10) * -Math.Log(1 - _r.NextDouble())); }
        Pause((int)(40 + 1000 * span)); return string.Join(',', v.Select(N));
    }
    private string Path(string way) => _s.GetValueOrDefault("CONF:IQIF:" + way + "P", "BYP");
    /// <summary>The phase noise of the receiver, as in the real unit, in rad.</summary>
    private double[] ReceiverPhase(int m, double fs) { double[] re = new double[m], im = new double[m]; for (int k = 1; k < m / 2; k++) { double f = k * fs / m, a = 2 * Math.Sqrt(Math.Pow(10, CarrierNoise.Receiver(f) / 10) * fs / m) * m, p = 2 * Math.PI * _r.NextDouble(); (re[k], im[k]) = (a * Math.Cos(p), a * Math.Sin(p)); } Fft.Run(re, im, true); return re; }
    private (string Filter, double Level, double Center)? _iqWas;
    private string? Iq(bool binary)
    {
        var fl = Cmu.Filters.First(x => x.Kind == (_s["CONF:IQR:CONT:FILT"] == "NYQ" ? "NYQ" : "GAUS") && x.Code.Equals(_s[_s["CONF:IQR:CONT:FILT"] == "NYQ" ? "CONF:IQR:CONT:NFIL" : "CONF:IQR:CONT:GFIL"], StringComparison.OrdinalIgnoreCase)); int n = (int)V("CONF:IQR:CONT:CLEN"), m = Fft.NextPower(Math.Max(256, n)); double fc = V("RFAN:FREQ"), fs = fl.SampleRate; var re = new double[m]; var im = new double[m]; double sn = Math.Sqrt(Noise(fc, V("LEV:MAX")) * 1e-3 * fs * 50 / 2); for (int i = 0; i < m; i++) { re[i] = sn * Gauss(); im[i] = sn * Gauss(); } bool hf = fc < 3e7; /* where the program makes spectra of the records: the filter must be as in the real unit */
        bool outside = Path("RX") == "IOIO" || Path("TX") == "IOIO"; if (outside) for (int i = 0; i < m; i++) { double p = 2 * Math.PI * 1e5 * i / fs, v = Path("RX") == "IOIO" ? .2 : .02; re[i] += v * Math.Cos(p) + .02 * v; im[i] += v * 1.035 * Math.Sin(p + .026) - .01 * v; } string mod = _s["SOUR:RFG:MOD"]; bool pulse = _s["SOUR:RFG:PULS:STAT"] == "ON"; double worst = -200; foreach (var t in outside ? [] : Tones())
        {
            double df = t.F - fc + (t.Of == 5 ? ClockRate(Since) : 0); if (Math.Abs(df) > fs * .6) continue; worst = Math.Max(worst, t.Dbm); double a = Math.Sqrt(Math.Pow(10, (t.Dbm - Low(t.F, fc)) / 10) * 1e-3 * 50), now = Since, turns = t.Of == 5 ? ClockTurns(now) - (fc - ClockFrequency) * now : df * now /* the phase goes on from record to record, as in the real unit */, ph = 2 * Math.PI * (t.Of is 1 or 5 ? turns - Math.Floor(turns) : _r.NextDouble()), t0 = _r.NextDouble() * 1e-2, walk = 0, live = 0, sd = 2 * Math.PI * Math.Sqrt(Math.Pow(10, -10.8) * 4e8 * .5 / fs) * (t.Of is 1 or 5 && n <= 512 ? .1 : 1.4);
            var (di, dq) = t.Of == 4 ? Data(Sender(_w.Source)!.Value.Kind, Sender(_w.Source)!.Value.Rate, fs, m) : ([], []); bool amp = t.Of == 1 && _w.Part == SimDut.Amplifier && mod == "AM"; double raw = amp ? Math.Pow(10, (V("SOUR:RFG:TX:LEV") + OutLoss - (_w.Before ? Loss(t.F) : 0) + Gain(_w.Part, t.F)) / 10) : 0, rest = amp ? Math.Pow(10, (InLoss - (_w.Cable?.At(t.F) ?? 0)) / 20) : 1;
            for (int i = 0; i < m; i++)
            {
                double s = i / fs + t0; if (t.Of is 6 or 7) live += 2 * Math.PI * (t.Of == 6 ? LiveDeviation(s) : RadioDeviation(s)) / fs; double e = a, p = live + ph + 2 * Math.PI * df * i / fs + (walk += sd * Gauss() * .7);
                if (t.Of == 1) { switch (mod) { case "AM": { double h = 1 + V("SOUR:RFG:MOD:AM:IND") / 100 * Math.Sin(2 * Math.PI * V("SOUR:RFG:MOD:FREQ1") * s); if (amp) { var (g, turn) = Squeeze(raw * h * h); e = Math.Sqrt(raw * 1e-3 * 50) * g * rest; p += turn; } e *= h; break; } case "DSB": e *= Math.Sqrt(2) * Math.Sin(2 * Math.PI * V("SOUR:RFG:MOD:FREQ1") * s); break; case "SSB": p += 2 * Math.PI * V("SOUR:RFG:MOD:SSB:FREQ") * s; break; case "FM": { double fm = V("SOUR:RFG:MOD:FM:FREQ"); p += V("SOUR:RFG:MOD:FM:DEV") / fm * Math.Sin(2 * Math.PI * fm * s); break; } case "FMST": { double fa = V("SOUR:RFG:MOD:FMST:AUD:FREQ"); p += V("SOUR:RFG:MOD:FMST:AUD:DEV") / fa * Math.Sin(2 * Math.PI * fa * s) + V("SOUR:RFG:MOD:FMST:PIL:DEV") / 19e3 * Math.Sin(2 * Math.PI * 19e3 * s); break; } } if (pulse && s % 1.154e-3 > 577e-6) e = 0; }
                if (t.Of == 3 && t.F < 3e7) e *= 1 + .5 * Math.Sin(2 * Math.PI * 800 * s) + .3 * Math.Sin(2 * Math.PI * 2700 * s); /* broadcast below 30 MHz has amplitude modulation */ else if (t.Of == 3) p += 45e3 / 1000 * Math.Sin(2 * Math.PI * 1000 * s) + 20e3 / 3300 * Math.Sin(2 * Math.PI * 3300 * s); if (t.Of == 4) { double c = e * Math.Cos(p), u = e * Math.Sin(p); re[i] += c * di[i] - u * dq[i]; im[i] += c * dq[i] + u * di[i]; continue; } re[i] += e * Math.Cos(p); im[i] += e * Math.Sin(p);
            }
        }
        if (n >= 8192 && !outside) { var noise = ReceiverPhase(m, fs); for (int i = 0; i < m; i++) { var (sin, cos) = Math.SinCos(noise[i]); (re[i], im[i]) = (re[i] * cos - im[i] * sin, re[i] * sin + im[i] * cos); } }
        // as in the real unit: the first 10 ms with a narrow filter that was just selected still have the old level, and after the step over 10 MHz the frequency comes a little later
        var was = _iqWas; _iqWas = (fl.Text, V("LEV:MAX"), fc); if (was is { } old && !outside) { if (old.Filter != fl.Text && fl.Bandwidth < 1.5e5 && old.Level != V("LEV:MAX")) { double g = Math.Pow(10, (V("LEV:MAX") - old.Level) / 20); for (int i = 0; i < m && i < .0105 * fs; i++) { re[i] *= g; im[i] *= g; } } if (old.Center < LowRange.Edge && fc >= LowRange.Edge) for (int i = 0; i < m; i++) { var (sin, cos) = Math.SinCos(-25 * Math.Exp(-i / fs / 4e-4)); (re[i], im[i]) = (re[i] * cos - im[i] * sin, re[i] * sin + im[i] * cos); } }
        if (worst > V("LEV:MAX") + 3) _over = true; Fft.Run(re, im); for (int k = 0; k < m; k++) { double f = (k < m / 2 ? k : k - m) * fs / m, x = Math.Abs(f) / (fl.Bandwidth / 2), g = hf ? Math.Pow(10, LowRange.Shape(fl, f, fc) / 20) : fl.Kind == "NYQ" ? x <= 1 ? 1 : Math.Max(0, 1 - (x - 1) * 8) : Math.Pow(10, -.15 * x * x); re[k] *= g; im[k] *= g; } Fft.Run(re, im, true); Pause((int)(25 + n * .03));
        if (binary) { var h = Encoding.ASCII.GetBytes($"OK,#{(n * 8).ToString(Inv).Length}{n * 8}"); var b = new byte[h.Length + n * 8 + 1]; h.CopyTo(b, 0); for (int i = 0; i < n; i++) { BitConverter.TryWriteBytes(b.AsSpan(h.Length + 4 * i), (float)re[i]); BitConverter.TryWriteBytes(b.AsSpan(h.Length + 4 * (n + i)), (float)im[i]); } b[^1] = 10; _bin = b; return null; }
        return $"OK,{n}," + string.Join(',', re.Take(n).Concat(im.Take(n)).Select(N));
    }
}

/// <summary>The GPIB interface of the simulator.</summary>
public sealed class SimAdapter(SimCmu unit) : IGpibAdapter
{
    public string Name => "Simulator"; public bool IsSimulator => true; public void Open() { } public IReadOnlyList<int> FindListeners() => [20]; public string InterfaceClear() => "simulator"; public void Dispose() { }
    public IGpibDevice OpenDevice(int address, int secondary = -1) => new Device(unit, address, secondary);
    private sealed class Device(SimCmu unit, int address, int secondary) : IGpibDevice
    {
        private byte[]? _answer; public int Address => address; public int Secondary => secondary; public int TimeoutMs { get; set; } = 3000;
        public void Write(string data) { if (unit.Broken) throw new GpibException("The simulated unit does not answer."); _answer = null; foreach (string l in data.Split('\n')) if (unit.Do(secondary, l) is { } a) _answer = a; }
        public void WriteBytes(byte[] data) { if (unit.Broken) throw new GpibException("The simulated unit does not answer."); _answer = null; unit.Store(data); }
        public byte[] ReadBytes() { var a = _answer ?? throw new GpibException("Timeout", true); _answer = null; return a; }
        public string Read() => Encoding.Latin1.GetString(ReadBytes()).TrimEnd('\r', '\n');
        public byte ReadStatusByte() => 0; public void DeviceClear() => _answer = null; public void Trigger() { } public void Remote() { } public void GoToLocal() => unit.ToLocal(); public void LocalLockout() { }
    }
}
