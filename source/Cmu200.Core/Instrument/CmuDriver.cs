// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>The CMU 200 refused something or does not answer; the message is meant for the user.</summary>
public sealed class CmuException(string message, bool lost = false, Exception? inner = null) : Exception(message, inner) { /// <summary>The connection does not work any more.</summary>
    public bool Lost { get; } = lost; }

public enum RxAttenuation { Normal, LowNoise, LowDistortion }
public enum Detector { Peak, Rms }
/// <summary>What the unit said about its input during the last measurement.</summary>
[Flags] public enum InputState { Ok = 0, Overload = 1, Underflow = 2, Invalid = 4 }

/// <summary>One record of the I/Q recorder: volts (r.m.s. in 50 Ω), the sampling rate and the bandwidth of the filter.</summary>
public sealed record IqRecord(double[] I, double[] Q, double SampleRate, double Bandwidth, double Center, DateTime Time) { public int Length => I.Length; public double Duration => I.Length / SampleRate; }
/// <summary>Selective power of the function group with statistics and frequency.</summary>
public sealed record NarrowPower(double Average, double Min, double Max, double Frequency);
/// <summary>A filter of the I/Q recorder.</summary>
public sealed record IqFilter(string Kind, string Code, double Bandwidth, double SampleRate) { public string Text => $"{(Kind == "NYQ" ? "Nyquist" : "Gauss")} {Bandwidth / 1e3:0.##} kHz, {SampleRate / 1e6:0.##} MS/s"; }

/// <summary>
/// The remote control of the CMU 200: the base system at secondary address 0 and the function group RF at its own secondary address. Every command that sets a value goes through <see cref="Put"/>, which
/// leaves out what the unit already has, because each command costs 1 to 17 ms. All calls come from one thread (see <see cref="Engine"/>).
/// </summary>
public sealed partial class Cmu : IDisposable
{
    private readonly IGpibAdapter _adapter; private IGpibDevice? _base, _rf; private readonly Dictionary<string, string> _sent = [];
    /// <summary>Every command and answer (for the log).</summary>
    public static Action<string>? BusLog;
    public CmuInfo Info { get; private set; } = new();
    public bool IsSimulator => _adapter.IsSimulator; /// <summary>The line is slow (RS-232): a spectrum takes seconds to arrive.</summary>
    public bool Slow => _adapter.Slow;
    public GpibConnection Connection { get; }
    public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public Cmu(GpibConnection c, IGpibAdapter? adapter = null) { Connection = c; _adapter = adapter ?? GpibFactory.Create(c); }

    // ------------------------------------------------------------------ text level
    private static string Short(string s) => s.Length > 110 ? s[..107] + "…" : s;
    private bool _quiet; private void Log(string s) { if (!_quiet) BusLog?.Invoke(s); }
    /// <summary>For the self test with a cable to a sensitive input: a higher output level is not sent to the unit, whatever part of the program asks for it.</summary>
    public static double OutputLimit { get; set; } = double.PositiveInfinity; public double HighestOutput { get; set; } = OutputLimit; private double _outLoss;
    private void Guard(string cmd)
    {
        if (double.IsPositiveInfinity(HighestOutput) || cmd.Contains('?') || cmd.LastIndexOf(' ') is var at && at < 0) return; bool loss = cmd.StartsWith("CORR:LOSS:OUTP"); if (!loss && !cmd.StartsWith("SOUR:RFG:TX:LEV ") && !cmd.StartsWith("SOUR:RFG:AUXT:OLEV ") && !cmd.StartsWith("SOUR:RFG:GLIS:PLEV")) return;
        if (!double.TryParse(cmd[(at + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double x)) return; if (loss) { _outLoss = Math.Max(_outLoss, x); return; }
        if (x + _outLoss > HighestOutput) throw new CmuException($"{x:0.##} dBm is not sent: the self test allows at most {HighestOutput:0.##} dBm at the output, because the cable goes to a sensitive input.");
    }
    private void Send(IGpibDevice? d, string cmd)
    {
        if (d == null) throw new CmuException("The CMU 200 is not connected.", true); if (d == _rf) Guard(cmd); BeforeCommand(d, cmd);
        if (cmd != "SYST:ERR?") { _last.Enqueue(cmd); while (_last.Count > 8) _last.Dequeue(); } Log("→ " + (d == _base ? "0;" : d == _af ? "2;" : "1;") + cmd); try { d.Write(cmd + "\n"); } catch (GpibException e) { throw new CmuException($"The CMU 200 does not accept commands: {e.Message}", true, e); }
    }
    private string Ask(IGpibDevice? d, string cmd, int timeout)
    {
        if (d != null) d.TimeoutMs = timeout; Send(d, cmd); string a;
        try { a = d!.Read(); }
        catch (GpibException e)
        {
            if (!e.IsTimeout) throw new CmuException("The connection with the CMU 200 is broken: " + e.Message, true, e);
            // no answer: the unit refused the question (hardware or option missing) or it hangs. Its error queue tells which.
            string why = ""; try { d!.DeviceClear(); d.TimeoutMs = 1500; d.Write("SYST:ERR?\n"); why = d.Read(); } catch (GpibException) { throw new CmuException("The CMU 200 does not answer any more. Check that it is on and that its cable is connected.", true, e); }
            throw new CmuException(why.StartsWith('0') || why.Length == 0 ? $"The CMU 200 did not answer {Short(cmd)} in time." : $"The CMU 200 refused {Short(cmd)}: {Explain(why)}", false, e);
        }
        Log("← " + Short(a)); return a;
    }
    /// <summary>Command to the function group RF.</summary>
    public void W(string cmd) { Send(_rf, cmd); Proof(_rf, cmd); }
    /// <summary>For tests: gets every command that the unit refuses, directly after it was sent. Without it the error is only seen at the next check, perhaps by another part of the program.</summary>
    public static Action<string, string>? Refused { get; set; }
    private void Proof(IGpibDevice? d, string cmd) { if (Refused is { } r && !cmd.Contains('?')) { string e = Ask(d, "SYST:ERR?", 45000); if (!e.StartsWith('0')) r(cmd, e); } }
    /// <summary>Question to the function group RF.</summary>
    public string Q(string cmd, int timeout = 4000) => Ask(_rf, cmd, timeout);
    /// <summary>Command to the base system.</summary>
    public void WB(string cmd) { Send(_base, cmd); Proof(_base, cmd); }
    public string QB(string cmd, int timeout = 4000) => Ask(_base, cmd, timeout);
    /// <summary>A setting of the unit; it is only sent when the unit does not have this value yet. True = sent.</summary>
    public bool Put(string key, string value) { if (_sent.TryGetValue(key, out var v) && v == value) return false; W($"{key} {value}"); _sent[key] = value; return true; }
    public bool Put(string key, double value) => Put(key, N(value));
    /// <summary>These settings may have been changed by the unit itself, because they depend on another one.</summary>
    public void Forget(params string[] begins) { foreach (var k in _sent.Keys.Where(k => begins.Length == 0 || begins.Any(b => k.StartsWith(b, StringComparison.Ordinal))).ToArray()) _sent.Remove(k); }
    public static string N(double v) => v.ToString("0.############", Inv);
    /// <summary>A number of an answer; NAN and ±INF of the unit (9.91E37, ±9.9E37) become NaN and infinity.</summary>
    public static double D(string s)
    {
        s = s.Trim(); if (s.StartsWith("NAN", StringComparison.OrdinalIgnoreCase)) return double.NaN; if (s.StartsWith("INF", StringComparison.OrdinalIgnoreCase)) return double.PositiveInfinity; if (s.StartsWith("NINF", StringComparison.OrdinalIgnoreCase) || s.StartsWith("-INF", StringComparison.OrdinalIgnoreCase)) return double.NegativeInfinity;
        if (!double.TryParse(s, NumberStyles.Float, Inv, out double v)) return double.NaN; return v > 9.905e37 && v < 9.915e37 ? double.NaN : v >= 9.89e37 ? double.PositiveInfinity : v <= -9.89e37 ? double.NegativeInfinity : v;
    }
    public static double[] Numbers(string s) { var p = s.Split(','); var r = new double[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = D(p[i]); return r; }
    public double Num(string q, int timeout = 4000) => D(Q(q, timeout));
    /// <summary>The range of a setting, as the unit gives it at this moment (it depends on the connector, the modulation and the options).</summary>
    public (double Lo, double Hi) Range(string key) => (Num(key + "? MIN"), Num(key + "? MAX"));

    /// <summary>The first error in the queue since the last call, or null. The queue is empty afterwards.</summary>
    public string? Error()
    {
        string? first = null; for (int i = 0; i < 20; i++) { string e = Q("SYST:ERR?"); if (e.StartsWith("0,") || e == "0") break; first ??= Explain(e); }
        if (first != null) Forget(); return first;
    }
    private readonly Queue<string> _last = new();
    /// <summary>Gets an error that an earlier command left behind, with the last commands before it.</summary>
    public static Action<string>? OldError { get; set; }
    /// <summary>The unit has one list of errors for all its function groups. An old error in it must not be blamed on the next measurement, so the list is made empty first.</summary>
    public void Clean() { string last = string.Join(" | ", _last); if (Error() is { } e) OldError?.Invoke($"{e} (after {last})"); }
    /// <summary>Throws when the unit refused one of the last settings.</summary>
    public void Check(string what) { if (Error() is { } e) throw new CmuException($"{what}: {e}"); }
    private static string Explain(string e) => e.StartsWith("-241") ? "an option or a part that this needs is not installed" : e.StartsWith("-222") ? "the value is out of range" : e.StartsWith("-221") ? "this is not possible together with another setting" : e.StartsWith("-113") || e.StartsWith("-114") ? "this firmware does not know the command" : e.StartsWith("-120") ? "the value is not allowed" : e;

    // ------------------------------------------------------------------ connection
    public void Connect()
    {
        _adapter.Open(); int a = Connection.Address;
        try
        {
            if (_adapter is IGpibController c && c.ControllerAddress == a) throw new CmuException($"GPIB address {a} is the address of the interface itself. Give the CMU 200 another one: MENU SELECT, Setup, Remote.", true);
            _base = _adapter.OpenDevice(a, 0); _base.TimeoutMs = 3000; string id;
            string Ask1(int ms) { _base.Write("*CLS\n"); return QB("*IDN?", ms); }
            try { try { id = Ask1(1500); } catch (Exception e) when (e is GpibException or CmuException) { _base.DeviceClear(); Thread.Sleep(400); id = Ask1(3000); } } catch (Exception e) when (e is GpibException or CmuException) { throw new CmuException($"There is no answer from a CMU 200 at {Connection.Where}. Check that it is switched on and has finished its start (about 2 minutes), and look at its address: MENU SELECT, Setup, Remote.", true, e); }
            if (!id.Contains("CMU", StringComparison.OrdinalIgnoreCase)) throw new CmuException($"The instrument at {Connection.Where} is not a CMU 200: {id}", true);
            Info = new CmuInfo { Identity = id, Interface = Connection.Describe() }; var p = id.Split(','); if (p.Length > 3) (Info.Model, Info.Serial, Info.Firmware) = (p[1].Trim(), p[2].Trim(), p[3].Trim());
            int sec = Map("RF_NSig"); if (sec < 0) throw new CmuException("All secondary addresses of the CMU 200 are in use. Free one for RF (non signalling): MENU SELECT, Setup, Remote, Sec. address."); Info.RfAddress = sec; _rf = _adapter.OpenDevice(a, sec); _rf.TimeoutMs = 4000; Q("*IDN?", 5000);
            Info.Options = OptionCatalog.Parse(QB("SYST:OPT?", 5000)); try { Info.Modules = [.. QB("SYST:OPT:MEQ?", 5000).Split(',').Select(x => x.Trim('"', ' '))]; } catch (CmuException) { }
            OpenAudio(a); W("*CLS"); W("STAT:OPER:SYMB:ENAB IOV,MINV,RFIO,RFIU"); Status(); Q("STAT:OPER:SYMB:EVEN?"); Error();
        }
        catch { Dispose(); throw; }
    }
    /// <summary>The secondary address of a function group; it gets the first free address when it does not have one. -1 = there is none left.</summary>
    private int Map(string group)
    {
        var l = QB("SYST:REM:ADDR:SEC?", 4000).Split(',').Select(s => s.Trim('"', ' ')).ToArray(); int i = Array.FindIndex(l, s => s.Equals(group, StringComparison.OrdinalIgnoreCase)); if (i >= 0) return i;
        i = Array.FindIndex(l, 1, s => s.Equals("NONE", StringComparison.OrdinalIgnoreCase)); if (i < 0) return -1; WB($"SYST:REM:ADDR:SEC {i},\"{group}\""); QB("*OPC?", 8000); Info.Mapped.Add(group); return i;
    }
    /// <summary>Temperature and reference frequency.</summary>
    public void Status()
    {
        try { Info.Temperature = D(QB("SENS:TEMP:SYST?")); Info.ReferenceExternal = QB("CONF:SYNC:FREQ:REF:MODE?").StartsWith("EXT"); Info.ReferenceFrequency = D(QB("CONF:SYNC:FREQ:REF?")); Info.ReferenceLocked = QB("SYNC:FREQ:REF:LOCK?").StartsWith("ON"); } catch (CmuException e) when (!e.Lost) { }
    }
    public void SetReference(bool external, double hz) { WB("CONF:SYNC:FREQ:REF:MODE " + (external ? "EXT" : "INT")); if (external) WB("CONF:SYNC:FREQ:REF " + N(hz)); string e = QB("SYST:ERR?"); QB("*OPC?", 8000); Status(); if (!e.StartsWith("0")) throw new CmuException("Reference frequency: " + Explain(e)); }
    /// <summary>The screen of the unit. It stays dark after local control is given back, so it must be switched on again at the end.</summary>
    public void ShowDisplay(bool on) => WB("DISP:WIND:STAT " + (on ? "ON" : "OFF"));
    public bool DisplayIsOn => QB("DISP:WIND:STAT?").StartsWith("ON");
    /// <summary>Stops all measurements and gives the front panel back to the user.</summary>
    public void Local() { try { foreach (var m in Measurements) W("ABOR:" + m); AbortAudio(); foreach (var d in new[] { _af, _rf, _base }) d?.Write("*GTL\n"); foreach (var d in new[] { _af, _rf, _base }) d?.GoToLocal(); if (!IsSimulator) Thread.Sleep(350); /* the unit carries out *GTL a little later; a program that connects at once would be refused ("Execution in local mode not allowed") */ } catch (Exception e) when (e is GpibException or CmuException) { } }
    /// <summary>True when a generator or an audio output is on.</summary>
    public bool OutputsOn => Running("RFG:TX") || Info.HasAux && Running("RFG:AUXT") || Info.HasList && Running("RFG:GLIS") || _af != null && (AudioRunning(0) || AudioRunning(1));
    /// <summary>The end of a connection: stops the measurements and leaves the rest as it is. As soon as the unit goes to local, its firmware switches off all generators and audio outputs (measured). So the front panel only gets free when all outputs are off; otherwise the unit stays in remote, also after the program has ended.</summary>
    public void Leave() { try { StopLive(); Abort(); if (OutputsOn) return; } catch (Exception e) when (e is GpibException or CmuException) { } Local(); }
    public static readonly string[] Measurements = ["RFAN", "NPOW", "WPOW", "POW", "SPEC", "IQR"];
    public void Abort() { foreach (var m in Measurements) W("ABOR:" + m); AbortAudio(); }
    public void Dispose() { (_base, _rf, _af, _fm) = (null, null, null, null); _adapter.Dispose(); }

    // ------------------------------------------------------------------ settings of the whole function group
    /// <summary>All settings of the function group that can be put back, in the order in which they must be sent.</summary>
    private static readonly string[] Keys =
    [
        "INP", "OUTP", "OUTP:AUXT", "OUTP:AUXT:OLEV", "PATH:RFAN", "SOUR:PATH:RFG", "CONF:IQIF:RXP", "CONF:IQIF:TXP", "CORR:LOSS:INP1", "CORR:LOSS:INP2", "CORR:LOSS:INP4", "CORR:LOSS:OUTP1:TX", "CORR:LOSS:OUTP2:TX", "CORR:LOSS:OUTP3:TX", "CORR:LOSS:OUTP1:AUXT:OLEV", "CORR:LOSS:OUTP2:AUXT:OLEV", "CORR:LOSS:OUTP3:AUXT:OLEV",
        "LEV:MAX", "LEV:REF", "LEV:ATT", "LEV:MODE", "RFAN:BAND", "RFAN:FREQ", "NPOW:BWID", "POW:FREQ:BAND", "POW:FREQ:CENT", "POW:LEV:RANG", "POW:TIME:SPAN", "POW:TIME:DEL", "SPEC:FREQ:CENT", "SPEC:FREQ:SPAN", "SPEC:FREQ:BAND", "SPEC:DET", "SPEC:LEV:RANG",
        "SOUR:RFG:MOD", "SOUR:RFG:TX:FREQ", "SOUR:RFG:TX:LEV", "SOUR:RFG:MOD:SSB:FREQ", "SOUR:RFG:MOD:AM:IND", "SOUR:RFG:MOD:FM:FREQ", "SOUR:RFG:MOD:FM:DEV", "SOUR:RFG:MOD:FMST:PIL:DEV", "SOUR:RFG:MOD:FMST:AUD:FREQ", "SOUR:RFG:MOD:FMST:AUD:DEV", "SOUR:RFG:MOD:FMST:AUD:MAPP",
        "SOUR:RFG:FHOP:FREQ:MODE", "SOUR:RFG:FHOP:FREQ", "SOUR:RFG:FHOP:STAT", "SOUR:RFG:PULS:STAT", "SOUR:RFG:LSM:STAT", "SOUR:RFG:BAND", "SOUR:RFG:AUXT:PATH", "SOUR:RFG:AUXT:LEV:P1", "SOUR:RFG:AUXT:LEV:P2", "SOUR:RFG:AUXT:FREQ:P1", "SOUR:RFG:AUXT:FREQ:P2", "SOUR:RFG:AUXT:OLEV", "SOUR:DM:CLOC:FREQ", "SOUR:DM:CLOC:STAT",
        "TRIG:SOUR", "TRIG:SOUR:EXT", "TRIG:THR:RFP", "TRIG:THR:IFP", "TRIG:SLOP", "TRIG:MTG", "CONF:RFAN:CONT:REP", "CONF:RFAN:POW:RTIM", "CONF:NPOW:CONT", "CONF:WPOW:CONT:REP", "CONF:POW:CONT", "CONF:POW:CONT:REP", "CONF:SPEC:CONT", "CONF:SPEC:CONT:REP", "CONF:SPEC:CONT:MODE",
        "CONF:IQR:CONT:FILT", "CONF:IQR:CONT:RMOD", "CONF:IQR:CONT:LFOR", "CONF:IQR:CONT:CLEN", "CONF:IQR:CONT:TDEL", "CONF:IQR:CONT:GFIL", "CONF:IQR:CONT:NFIL", "CONF:IQR:CONT:CTIM",
    ];
    /// <summary>Reads all settings, so that they can be put back later.</summary>
    public Dictionary<string, string> Snapshot()
    {
        var r = new Dictionary<string, string>(); foreach (string k in Keys) { if ((k.Contains("IQIF") && !Info.Has("B17")) || (k.Contains("AUXT") && !Info.HasAux) || (k.Contains("FMST") && !Info.Has("K14")) || (k.Contains("CORR:LOSS") && k.EndsWith("4") && Info.Has("U65"))) continue; try { r[k] = Q(k + "?", 1500); } catch (CmuException e) when (!e.Lost) { } }
        if (Info.HasList) r["*LIST"] = Q("RFG:GLIS:DEF?"); r["*TX"] = Running("RFG:TX") ? "ON" : "OFF"; if (Info.HasAux) r["*AUX"] = Running("RFG:AUXT") ? "ON" : "OFF"; SnapshotAudio(r); Error(); return r;
    }
    public bool Running(string generator) => Q($"FETC:{generator}:STAT?").StartsWith("RUN");
    public void Restore(Dictionary<string, string> s)
    {
        StopLive(); Abort(); W("ABOR:RFG:GLIS"); W("ABOR:RFG:TX"); if (Info.HasAux) W("ABOR:RFG:AUXT"); foreach (string k in Keys) if (s.TryGetValue(k, out var v)) W($"{k} {(k == "SOUR:RFG:BAND" && v == "F300" ? "F300khz" : k == "SOUR:RFG:BAND" && v == "F30" ? "F30Khz" : v)}");
        if (s.GetValueOrDefault("*LIST") == "ON") W("RFG:GLIS:DEF ON"); if (s.GetValueOrDefault("*TX") == "ON") W("INIT:RFG:TX"); if (s.GetValueOrDefault("*AUX") == "ON") W("INIT:RFG:AUXT"); RestoreAudio(s); Forget(); Error();
    }

    // ------------------------------------------------------------------ input
    /// <summary>The level range of the input was exceeded or not reached since the last question.</summary>
    public InputState Input() { string s = Q("STAT:OPER:SYMB:EVEN?"); return (s.Contains("IOV") || s.Contains("RFIO") ? InputState.Overload : 0) | (s.Contains("RFIU") ? InputState.Underflow : 0) | (s.Contains("MINV") ? InputState.Invalid : 0); }
    private static string Att(RxAttenuation a) => a switch { RxAttenuation.LowNoise => "LNO", RxAttenuation.LowDistortion => "LDIS", _ => "NORM" };
    public void SetInput(string connector, double loss, RxAttenuation a)
    {
        if (Put("INP", connector)) Forget("LEV"); if (Put("CORR:LOSS:INP" + connector[^1], loss)) Forget("LEV"); Put("LEV:MODE", "MAN"); Put("LEV:ATT", Att(a));
    }
    /// <summary>The highest level that is expected: "Max. level" for the power meters and the I/Q recorder, "Ref. level" for the spectrum.</summary>
    public void SetLevel(double dbm, bool spectrum) => Put(spectrum ? "LEV:REF" : "LEV:MAX", dbm);

    // ------------------------------------------------------------------ spectrum: 560 points
    public const int SpectrumPoints = 560;
    /// <summary>The smallest resolution bandwidth for a span (the unit refuses less than span / 9000).</summary>
    public static double MinRbw(double span) { foreach (double r in Rbws) if (r * 9000 >= span * .999999) return r; return 1e6; }
    public static readonly double[] Rbws = [10, 20, 30, 50, 100, 200, 300, 500, 1e3, 2e3, 3e3, 5e3, 1e4, 2e4, 3e4, 5e4, 1e5, 2e5, 3e5, 5e5, 1e6];
    /// <summary>The highest number of sweeps in one spectrum, which is 28000 points.</summary>
    public const int MaxParts = 50, MaxPoints = MaxParts * SpectrumPoints;
    /// <summary>The smallest resolution bandwidth for a span with at most 28000 points: 10 Hz up to 280 kHz, 100 Hz up to 2.8 MHz and so on.</summary>
    public static double SmallestRbw(double span) { foreach (double r in Rbws) if (r * MaxPoints >= span * .999999) return r; return 1e6; }
    /// <summary>Span / resolution bandwidth = number of points; a sweep of the unit has 560.</summary>
    public static int PartsFor(double span, double rbw) => Math.Clamp((int)Math.Ceiling(span / rbw / SpectrumPoints - 1e-6), 1, MaxParts);
    /// <summary>Duration of one sweep in seconds, measured on a real unit from 10 Hz to 1 MHz.</summary>
    public static double SweepTime(double span, double rbw) => .1 + 3 / rbw + 3.05 * span / (rbw * rbw);
    /// <summary>Duration of a spectrum of several sweeps: every other center frequency costs 0.1 s more.</summary>
    public static double SpectrumTime(double span, double rbw, int parts) => parts * (SweepTime(span / parts, rbw) + (parts > 1 ? .1 : 0));
    /// <summary>The resolution bandwidth that belongs to a span: about 1/180, so a line is drawn with several points, but wide enough for a sweep within 1.5 s.</summary>
    public static double AutoRbw(double span) { double w = Math.Max(Math.Max(MinRbw(span), span / 180), Math.Sqrt(3.05 * span / 1.5)); return Rbws.Where(r => r >= w * .999).DefaultIfEmpty(1e6).First(); }

    /// <summary>The frequency range, the bandwidth and the detector; only what the unit does not have yet. Gives the span that is used.</summary>
    private double Tune(double start, double stop, double rbw, Detector d)
    {
        double c = Math.Round((start + stop) / 2), s = Math.Max(10, Math.Round(stop - start)); string key = $"{N(c)}/{N(s)}"; if (!_sent.TryGetValue("*SPAN", out var old) || old != key) { W("SPEC:FREQ:BAND 1E6"); W("SPEC:FREQ:SPAN 1E4"); W("SPEC:FREQ:CENT " + N(c)); W("SPEC:FREQ:SPAN " + N(s)); _sent["*SPAN"] = key; Forget("SPEC:FREQ:BAND"); }
        Put("SPEC:FREQ:BAND", rbw); Put("SPEC:DET", d == Detector.Rms ? "RMS" : "PEAK"); return s;
    }
    /// <summary>One sweep. A long one is watched: <paramref name="busy"/> gets the seconds since the start about ten times per second, and stops the unit at once when it throws.</summary>
    public double[] Sweep(double start, double stop, double rbw, Detector d, Action<double>? busy = null)
    {
        double time = SweepTime(Tune(start, stop, rbw, d), rbw); Put("CONF:SPEC:CONT:REP", "SING,NONE,NONE"); Put("CONF:SPEC:CONT", "ARR,1"); if (busy != null && time > .4) Watch(time, busy); var y = Numbers(Q((busy != null && time > .4 ? "FETC" : "READ") + ":ARR:SPEC:CURR?", (int)(5000 + 2500 * time))); if (y.Length < 100) { Check("Spectrum"); throw new CmuException("The unit gave no spectrum."); } return y;
    }
    private void Watch(double time, Action<double> busy)
    {
        W("INIT:SPEC"); var clock = System.Diagnostics.Stopwatch.StartNew(); bool ready = false; _quiet = true; try
        {
            while (true) { string s = Q("FETC:SPEC:STAT?"); if (s.StartsWith("RDY")) break; if (!s.StartsWith("RUN")) { _quiet = false; Check("Spectrum"); throw new CmuException("The unit stopped the sweep: " + s); } double t = clock.Elapsed.TotalSeconds; if (t > 20 + 3 * time) throw new CmuException($"The sweep did not end after {t:0} s."); busy(t); Thread.Sleep(Math.Clamp((int)(1000 * (time - t)), 10, 100)); } ready = true;
        }
        finally { _quiet = false; if (!ready && _rf != null) try { W("ABOR:SPEC"); } catch (CmuException) { } }
    }
    /// <summary>The smallest power that the unit can tell is this much below the level setting. Everything weaker comes as "nothing": about 139 dB below the setting.</summary>
    public const double SmallestStep = 100.4;
    /// <summary>Replaces "nothing" by half of the smallest step; gives the number of these points.</summary>
    public static int Lift(double[] y, double level) { double lim = level - SmallestStep; int n = 0; for (int i = 0; i < y.Length; i++) if (y[i] < lim - 1) { y[i] = lim - 3; n++; } return n; }
    /// <summary>Frequency of a point of a sweep.</summary>
    public static double[] Axis(double start, double stop, int n) { var x = new double[n]; for (int i = 0; i < n; i++) x[i] = start + (stop - start) * i / (n - 1); return x; }

    // ------------------------------------------------------------------ power
    /// <summary>Selective power meter (10 Hz to 1 MHz) or wideband; <paramref name="bandwidth"/> 0 = wideband.</summary>
    public double Power(double frequency, double bandwidth, double time = 0.02)
    {
        Put("RFAN:FREQ", frequency); if (_sent.GetValueOrDefault("RFAN:BAND") != (bandwidth <= 0 ? "WIDE" : N(bandwidth))) { if (bandwidth <= 0) Put("RFAN:BAND", "WIDE"); else Put("RFAN:BAND", bandwidth); } Put("CONF:RFAN:CONT:REP", "SING,NONE,NONE"); Put("CONF:RFAN:POW:RTIM", time); return Num("READ:RFAN:POW?", 20000);
    }
    /// <summary>Power at a connector over the whole frequency range (RF1 and RF2).</summary>
    public double WidebandPower() { Put("CONF:WPOW:CONT:REP", "SING,NONE,NONE"); return Num("READ:WPOW?", 10000); }
    /// <summary>Power in a bandwidth around the analyzer frequency, with the highest and lowest value and the frequency of the signal.</summary>
    /// <summary>The unit does not wait longer than this for a trigger, in seconds: then it measures without one and does not tell it (measured: 10.1 s).</summary>
    public static double TriggerPatience { get; set; } = 9.5;
    /// <summary>
    /// Starts a measurement that knows the trigger (POW) and waits until it is ready. When the unit gave up waiting it is started again, so the result always belongs to a trigger. <paramref name="busy"/> gets the seconds since
    /// the start; it ends the waiting when it throws.
    /// </summary>
    public void WaitForTrigger(string what, Action<double> busy)
    {
        var all = System.Diagnostics.Stopwatch.StartNew(); bool ready = false; try
        {
            while (true)
            {
                W("INIT:" + what); var clock = System.Diagnostics.Stopwatch.StartNew(); _quiet = true; try { while (true) { string s = Q($"FETC:{what}:STAT?"); if (s.StartsWith("RDY")) break; if (!s.StartsWith("RUN")) { _quiet = false; Check("Trigger"); throw new CmuException("The unit stopped waiting for the trigger: " + s); } busy(all.Elapsed.TotalSeconds); if (all.ElapsedMilliseconds > 200) Thread.Sleep(2); } } finally { _quiet = false; }
                if (clock.Elapsed.TotalSeconds < TriggerPatience) { ready = true; return; } busy(all.Elapsed.TotalSeconds);
            }
        }
        finally { if (!ready && _rf != null) try { W("ABOR:" + what); } catch (CmuException) { } }
    }
    /// <summary>
    /// Waits for a trigger with the shortest measurement of the power against time, the only one of the function group RF that really waits (with the I/Q recorder); it is ready 10 to 40 ms after the trigger. For measurements that do not know a
    /// trigger themselves. The power with its frequency (NPOW) also belongs to them: with a trigger setting it gives up after 2.5 s without a value, also when there are pulses.
    /// </summary>
    public void Await(double frequency, Action<double> busy) { SetPulse(Math.Clamp(frequency, LowRange.Lowest, LowRange.Highest), 1e6, 1e-4, 0); WaitForTrigger("POW", busy); }
    public NarrowPower Narrow(double frequency, double bandwidth, int count = 1)
    {
        Put("RFAN:FREQ", frequency); Put("NPOW:BWID", bandwidth); Put("CONF:NPOW:CONT", $"{count},SING,NONE,NONE"); var v = Numbers(Q("READ:NPOW?", 20000)); if (v.Length < 7) throw new CmuException("The unit gave no power reading."); return new(v[3], v[4], v[5], v[6]);
    }
    private readonly Dictionary<string, (double Lo, double Hi)> _times = [];
    private (double Lo, double Hi) Times(string key, string command) => _times.TryGetValue(key, out var r) ? r : _times[key] = Range(command);
    /// <summary>
    /// Power against time; the first value of the result is the time of the first point. The unit has a memory of fixed size, so the longest curve depends on the bandwidth (9.75 ms at 1 MHz, 65 ms at 100 kHz)
    /// and the range of the delay on both. Values that are not possible are replaced by the nearest possible ones: the result shows what was used.
    /// </summary>
    public (double[] T, double[] P) PowerVersusTime(double frequency, double bandwidth, double span, double delay, Action<double>? busy = null)
    {
        (span, delay) = SetPulse(frequency, bandwidth, span, delay); if (busy != null) WaitForTrigger("POW", busy); var p = Numbers(Q(busy != null ? "FETC:ARR:POW:CURR?" : "READ:ARR:POW:CURR?", 15000)); var t = new double[p.Length]; for (int i = 0; i < p.Length; i++) t[i] = delay + span * i / Math.Max(1, p.Length - 1); return (t, p);
    }
    private (double Span, double Delay) SetPulse(double frequency, double bandwidth, double span, double delay)
    {
        Put("POW:FREQ:CENT", frequency); if (!_sent.TryGetValue("POW:FREQ:BAND", out var old) || old != N(bandwidth)) { Put("POW:TIME:DEL", 0); Forget("POW:TIME:SPAN"); W("POW:TIME:SPAN 0.0001"); Put("POW:FREQ:BAND", bandwidth); } var (lo, hi) = Times("S" + bandwidth, "POW:TIME:SPAN"); span = Math.Clamp(span, lo, hi); if (!_sent.TryGetValue("POW:TIME:SPAN", out old) || old != N(span)) { Put("POW:TIME:DEL", 0); Put("POW:TIME:SPAN", span); }
        (lo, hi) = Times($"D{bandwidth} {span}", "POW:TIME:DEL"); delay = Math.Clamp(delay, Math.Min(lo, 0), Math.Max(hi, 0)); Put("POW:TIME:DEL", delay); Put("CONF:POW:CONT", "ARR,1"); Put("CONF:POW:CONT:REP", "SING,NONE,NONE");
        return (span, delay);
    }
    public void SetTrigger(TriggerSettings t)
    {
        Put("TRIG:SOUR", t.Source switch { TriggerKind.RfPower => "RFP", TriggerKind.IfPower => "IFP", TriggerKind.External => "EXT", _ => "IMM" }); if (t.Source == TriggerKind.Free) return; Put("TRIG:SLOP", t.Falling ? "NEG" : "POS"); Put("TRIG:MTG", t.Quiet < 1e-6 ? "OFF" : N(Math.Round(Math.Min(t.Quiet, 1e-3) * 1e6)));
        if (t.Source == TriggerKind.RfPower) Put("TRIG:THR:RFP", t.RfThreshold); if (t.Source == TriggerKind.IfPower) Put("TRIG:THR:IFP", t.IfThreshold); if (t.Source == TriggerKind.External) Put("TRIG:SOUR:EXT", "PIN" + t.Pin);
    }

    // ------------------------------------------------------------------ I/Q recorder
    /// <summary>The filters of the I/Q recorder. A record without samples means that the converter was overloaded. The three widest need the option U65 (new measurement DSP module) or a unit where they work anyway; 2 MHz works without it.</summary>
    public static readonly IqFilter[] Filters = [new("NYQ", "F50K", 50e3, 200e3), new("NYQ", "F100k", 100e3, 400e3), new("NYQ", "F200k", 200e3, 1e6), new("NYQ", "F300k", 285.714e3, 2e6), new("NYQ", "F500k", 500e3, 2e6), new("NYQ", "F1M", 1e6, 2e6), new("NYQ", "F2M", 2e6, 4e6), new("NYQ", "F3M", 3e6, 10e6), new("NYQ", "F5M", 5e6, 10e6),
        new("GAUS", "F50K", 50e3, 400e3), new("GAUS", "F100k", 100e3, 800e3), new("GAUS", "F200k", 200e3, 2e6), new("GAUS", "F300k", 300e3, 4e6), new("GAUS", "F500k", 500e3, 4e6), new("GAUS", "F1M", 1e6, 4e6)];
    public IEnumerable<IqFilter> UsableFilters => Filters.Where(f => f.Bandwidth < 2.5e6 || Info.Has("U65"));
    private (double Center, string Filter, string Level) _lastIq;
    /// <summary>
    /// The unit applies new settings when a record starts, and does not always wait until they are there (measured on 2026-12-31): with a narrow filter that was just selected, the first 10 ms still have the old level or
    /// frequency, and after the step from below 10 MHz to above it the first record has an error of some kHz. Waiting before the record does not help; a short record that is thrown away does.
    /// </summary>
    private bool Unsettled(double center, IqFilter f)
    {
        var now = (center, f.Text, string.Join(' ', new[] { "LEV:MAX", "LEV:ATT", "INP" }.Select(k => _sent.GetValueOrDefault(k)))); var was = _lastIq; _lastIq = now; if (was.Filter == null) return true; bool filter = was.Filter != now.Text;
        return filter && f.Bandwidth < 1.5e5 && (was.Level != now.Item3 || was.Center != center) || was.Center < LowRange.Edge && center >= LowRange.Edge;
    }
    /// <returns>null = there was no trigger within about one second.</returns>
    public IqRecord? Record(double center, IqFilter f, int samples, int delay)
    {
        if (Unsettled(center, f)) { string? trigger = _sent.GetValueOrDefault("TRIG:SOUR"); if (trigger != null) Put("TRIG:SOUR", "IMM"); try { One(center, f, 64, 0); } finally { if (trigger != null) Put("TRIG:SOUR", trigger); } }
        return One(center, f, samples, delay);
    }
    private IqRecord? One(double center, IqFilter f, int samples, int delay)
    {
        Put("RFAN:FREQ", center); Put("CONF:IQR:CONT:RMOD", "IQ"); Put("CONF:IQR:CONT:LFOR", "VOLT"); Put("CONF:IQR:CONT:FILT", f.Kind); Put(f.Kind == "NYQ" ? "CONF:IQR:CONT:NFIL" : "CONF:IQR:CONT:GFIL", f.Code); if (_sent.GetValueOrDefault("*IQF") != f.Text) { _sent["*IQF"] = f.Text; Check("I/Q recorder"); } Put("CONF:IQR:CONT:CLEN", samples); Put("CONF:IQR:CONT:TDEL", delay); int time = 12000 + samples / 8; double[] i = new double[samples], q = new double[samples];
        if (_adapter.Binary)
        {
            Send(_rf, "READ:BIN:ARR:IQR:IQ? NORM"); _rf!.TimeoutMs = time; byte[] b; try { b = _rf.ReadBytes(); } catch (GpibException e) { if (!e.IsTimeout) throw new CmuException("The connection with the CMU 200 is broken: " + e.Message, true, e); try { _rf.DeviceClear(); } catch (GpibException x) { throw new CmuException("The CMU 200 does not answer any more.", true, x); } Check("I/Q recorder"); throw new CmuException("The I/Q recorder gave no data: the trigger did not come."); }
            Log($"← {b.Length} bytes"); int p = Array.IndexOf(b, (byte)'#'); if (p < 0 && b.AsSpan().IndexOf("OFLW"u8) >= 0) return new([], [], f.SampleRate, f.Bandwidth, center, DateTime.Now); if (p < 0 && b.AsSpan().IndexOf("NTR"u8) >= 0) return null; if (p < 0) throw new CmuException("The I/Q recorder gave no data: " + System.Text.Encoding.ASCII.GetString(b, 0, Math.Min(40, b.Length)).Trim()); int nd = b[p + 1] - '0', len = int.Parse(System.Text.Encoding.ASCII.GetString(b, p + 2, nd)), at = p + 2 + nd, n = Math.Min(len, b.Length - at) / 8; if (n < samples) { Array.Resize(ref i, n); Array.Resize(ref q, n); } n = Math.Min(n, samples);
            for (int k = 0; k < n; k++) { i[k] = BitConverter.ToSingle(b, at + 4 * k); q[k] = BitConverter.ToSingle(b, at + 4 * (len / 8 + k)); }
        }
        else { var s = Q("READ:ARR:IQR:IQ?", 5 * time).Split(','); if (s[0].Contains("NTR")) return null; if (s.Length < 4 && s[0].Contains("OFLW")) return new([], [], f.SampleRate, f.Bandwidth, center, DateTime.Now); int n = Math.Min(samples, (s.Length - 2) / 2); if (n < 2) throw new CmuException("The I/Q recorder gave no data."); Array.Resize(ref i, n); Array.Resize(ref q, n); int all = (s.Length - 2) / 2; for (int k = 0; k < n; k++) { i[k] = D(s[2 + k]); q[k] = D(s[2 + all + k]); } }
        return new(i, q, f.SampleRate, f.Bandwidth, center, DateTime.Now);
    }

    // ------------------------------------------------------------------ signal path of the option B17
    public void SetPath(IqPath rx, IqPath tx) { if (!Info.Has("B17")) return; bool a = Put("CONF:IQIF:RXP", Code(rx)), b = Put("CONF:IQIF:TXP", Code(tx)); if (a || b) { Check("I/Q-IF interface"); Q("*OPC?"); } }
    /// <summary>The way of the generator signal through the connectors at the rear, as it is in the unit.</summary>
    public IqPath TxPath() { if (!Info.Has("B17")) return IqPath.Bypass; string s = Q("CONF:IQIF:TXP?"); return Array.Find(Enum.GetValues<IqPath>(), p => Code(p) == s); }
    private static string Code(IqPath p) => p switch { IqPath.BypassWithOutput => "BYIQ", IqPath.IfInIqInOut => "XOIO", IqPath.IqInOut => "IOIO", IqPath.IfInOut => "IOXO", _ => "BYP" };

    // ------------------------------------------------------------------ generator
    public void SetOutput(string connector, double loss) { if (Put("OUTP", connector)) Forget("SOUR:RFG:TX:LEV"); if (Put($"CORR:LOSS:OUTP{connector[^1]}:TX", loss)) Forget("SOUR:RFG:TX:LEV"); }
    public void Generator(double frequency, double level) { Put("SOUR:RFG:TX:FREQ", frequency); Put("SOUR:RFG:TX:LEV", level); }
    /// <summary>The generator needs about 0.25 s after a change of the modulation before the signal is right.</summary>
    public void Modulate(GeneratorSettings g)
    {
        string m = g.Modulation switch { Modulation.Ssb => "SSB", Modulation.Am => "AM", Modulation.Dsb => "DSB", Modulation.Fm => "FM", Modulation.FmStereo => "FMST", _ => "OFF" }; bool change = Put("SOUR:RFG:MOD", m); /* with live FM another function group makes the signal */ if (change) Forget("SOUR:RFG:TX:LEV", "SOUR:RFG:MOD:");
        switch (g.Modulation)
        {
            case Modulation.Ssb: change |= Put("SOUR:RFG:MOD:AM:IND", 100); change |= Put("SOUR:RFG:MOD:SSB:FREQ", g.ModFrequency); break;
            case Modulation.Am or Modulation.Dsb: change |= Put("SOUR:RFG:MOD:FREQ1", Math.Abs(g.ModFrequency)); change |= Put("SOUR:RFG:MOD:AM:IND", g.Modulation == Modulation.Am ? g.AmDepth : 100); break;
            case Modulation.Fm: change |= Put("SOUR:RFG:MOD:FM:FREQ", g.FmFrequency); change |= Put("SOUR:RFG:MOD:FM:DEV", g.FmDeviation); break;
            case Modulation.FmStereo: change |= Put("SOUR:RFG:MOD:FMST:PIL:DEV", g.PilotDeviation); change |= Put("SOUR:RFG:MOD:FMST:AUD:FREQ", g.AudioFrequency); change |= Put("SOUR:RFG:MOD:FMST:AUD:DEV", g.AudioDeviation); change |= Put("SOUR:RFG:MOD:FMST:AUD:MAPP", g.AudioMapping); break;
        }
        if (g.Hopping) { change |= Put("SOUR:RFG:FHOP:FREQ:MODE", "REL"); change |= Put("SOUR:RFG:FHOP:FREQ", g.HopOffset); } /* without hopping it is not sent: near 2.7 GHz the unit refuses the distance */ change |= Put("SOUR:RFG:FHOP:STAT", g.Hopping ? "ON" : "OFF"); change |= Put("SOUR:RFG:PULS:STAT", g.Pulses ? "ON" : "OFF"); change |= Put("SOUR:RFG:LSM:STAT", g.LowSpurious ? "ON" : "OFF"); change |= Put("SOUR:RFG:BAND", g.ModFilter switch { 1 => "F30Khz", 2 => "OFF", _ => "F300khz" }); if (change) { Check("Generator"); Thread.Sleep(IsSimulator ? 0 : 250); }
    }
    public void Output(bool on) { W((on ? "INIT" : "ABOR") + ":RFG:TX"); }
    /// <summary>
    /// The second generator (option B96) with its strong output, on the connector of the main generator or another one. While it runs the unit does not always let it go to another connector, so it is stopped for that. When the unit refuses
    /// a start it also switches the level off without a message; therefore the level is read back.
    /// </summary>
    public void Auxiliary(bool on, string connector, double frequency, double level, double loss = 0)
    {
        if (!Info.HasAux) { if (on) throw new CmuException("The second generator needs the option B96."); return; } if (!on) { W("ABOR:RFG:AUXT"); return; }
        AuxiliaryLeaves(true, connector); if (Put("OUTP:AUXT:OLEV", connector) | Put($"CORR:LOSS:OUTP{connector[^1]}:AUXT:OLEV", loss)) Forget("SOUR:RFG:AUXT:OLEV"); string p = frequency >= 700e6 ? "P2" : "P1"; Put("SOUR:RFG:AUXT:PATH", p); Put("SOUR:RFG:AUXT:FREQ:" + p, frequency); Put("SOUR:RFG:AUXT:OLEV", level); Check("Generator 2"); if (Running("RFG:AUXT")) return;
        W("INIT:RFG:AUXT"); Forget("SOUR:RFG:AUXT:OLEV"); Check("Generator 2"); if (double.IsNaN(Num("SOUR:RFG:AUXT:OLEV?"))) { Put("SOUR:RFG:AUXT:OLEV", level); Check("Generator 2"); }
    }
    /// <summary>Stops the second generator when it must be off or goes to another connector; to be called before the main generator is set, because the two can be in each other's way.</summary>
    public void AuxiliaryLeaves(bool on, string connector) { if (!Info.HasAux) return; const string key = "OUTP:AUXT:OLEV"; if (!on || (_sent.GetValueOrDefault(key) ?? Q(key + "?")) != connector) W("ABOR:RFG:AUXT"); }
    public static readonly (double Lo, double Hi)[] AuxBands = [(350e6, 550e6), (700e6, 1100e6), (1400e6, 2200e6)];
    /// <summary>The levels of the second generator at a connector, without modulation and external loss (measured at V5.21).</summary>
    public (double Lo, double Hi) AuxRange(string connector) => AuxRange(connector, RfLimits.Sensitive(Info)); public static (double Lo, double Hi) AuxRange(string connector, bool u99) => connector switch { "RF3" => (-70, 9), "RF1" when !u99 => (-110, -28), _ => (-90, -14) };
    /// <summary>Steps through a table by itself and starts again at the end (option K47): up to 500 frequencies with their levels, 0.5 to 100 ms each. The short command LIST is refused by firmware 5.21, one command per entry works.</summary>
    public void StartList(IReadOnlyList<(double F, double L)> table, double dwellMs)
    {
        int n = Math.Min(500, table.Count); if (n < 1) throw new CmuException("The list of the generator is empty."); W("ABOR:RFG:GLIS"); W("ABOR:RFG:TX"); W("RFG:GLIS:DEF ON"); for (int i = 0; i < n; i++) { W($"SOUR:RFG:GLIS:FREQ{i + 1} {N(table[i].F)}"); W($"SOUR:RFG:GLIS:PLEV{i + 1} {N(table[i].L)}"); } W("SOUR:RFG:GLIS:STEP " + n); W("SOUR:RFG:GLIS:DWEL " + N(Math.Clamp(dwellMs, .5, 100))); Check("List"); W("INIT:RFG:GLIS"); Check("List"); if (!Running("RFG:GLIS")) throw new CmuException("The unit did not start the list.");
    }
    public void StopList() { W("ABOR:RFG:GLIS"); W("RFG:GLIS:DEF ON"); }
    /// <summary>The digital clock at REF OUT 2: 40 MHz divided by n.</summary>
    public void Clock(bool on, int divider) { W("SOUR:DM:CLOC:FREQ " + N(40.0 / Math.Clamp(divider, 1, 32))); W("SOUR:DM:CLOC:STAT " + (on ? "ON" : "OFF")); Check("REF OUT 2"); }
}
