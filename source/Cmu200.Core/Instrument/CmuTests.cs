// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.RegularExpressions;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>A test of the maintenance menu of the unit. Only tests that look at the hardware are here: the calibrations of that menu overwrite stored data of the unit, so the program does not offer them.</summary>
/// <param name="Name">The name in the maintenance menu.</param>
/// <param name="Seconds">How long it takes, for the progress.</param>
/// <param name="Cables">Needs cables at the connectors.</param>
/// <param name="Suspect">Where to look when it fails (from the service manual).</param>
public sealed record UnitTest(string Name, string Title, string What, double Seconds, bool Cables, string Suspect)
{
    /// <summary>Its number in this unit; 0 = the firmware does not have it.</summary>
    public int Number { get; init; }
    public static readonly UnitTest[] All =
    [
        new("Hardware data verification", "Stored data", "Is the calibration data in the memory of every board present and plausible?", 2.7, false, "the board that is named; its data must be written again by a service laboratory"),
        new("REF Selftest", "Reference board", "Supply voltages, clocks and temperature", 14.4, false, "the reference board, its reference oscillator, or a missing external reference"),
        new("DIG Selftest", "Digital board", "Clocks from the reference board, supply voltage and temperature", 12.6, false, "the digital board, the reference board, or the clock cables between them (W31, W32, W33)"),
        new("FE Selftest", "RF front end", "Supply voltages, detectors and converters of the power meter, temperature of the fan", 1, false, "the RF front end"),
        new("RXTX 1 Selftest", "Transmitter and receiver", "Supply voltages, oscillators and filters of the RXTX board", 5, false, "the RXTX board or the clock cable from the reference board (W12)"),
        new("RXTX 2 Selftest", "Second transmitter and receiver", "The same for a second RXTX board", .5, false, "the second RXTX board"),
        new("IQIF Selftest", "I/Q and IF board (B17)", "Supply voltages, oscillators and levels", 2, false, "the I/Q-IF board (B17)"),
        new("AUXTX Selftest", "Second generator board (B95, B96)", "Oscillators and temperature", .5, false, "the auxiliary generator board (B95 or B96)"),
        new("IF3 Selftest", "Level of the third IF", "Only for RXTX boards of version 12 and higher", .5, false, "the RXTX board"),
        new("Linkhandler Selftest", "Signalling unit (B21)", "Processors and memory of the signalling unit", 41, false, "the signalling unit (B21)"),
        new("Internal RF Loop Path 1", "RF loop inside", "The generator feeds the receiver inside the unit: levels from 10 MHz to 2.7 GHz", 4.1, false, "the RF front end, the RXTX board or the cables between them (W13, W14, W17, W19)"),
        new("Internal RF Loop Path 2", "RF loop inside, second path", "The same for a second RXTX board", 1, false, "the second RXTX board"),
        new("Internal AuxTx Loop Path 1", "Loop of the second generator, path 1", "Levels from 350 MHz to 2.2 GHz", 1.5, false, "the auxiliary generator board (B95 or B96) or the RF front end"),
        new("Internal AuxTx Loop Path 2", "Loop of the second generator, path 2", "The same for path 2 (B96)", 1.5, false, "the auxiliary generator board (B96) or the RF front end"),
        new("Internal AuxTxW LoopPath 1", "Loop of the second generator, path 1, high level", "Levels of the strong output with overrange (B96), 350 MHz to 2.2 GHz", 4, false, "the overrange output of the auxiliary generator board (B96) or the RF front end. The signal for two tones at RF 3 OUT then has another level than the one that is set"),
        new("Internal AuxTxW LoopPath 2", "Loop of the second generator, path 2, high level", "The same for path 2 (B96)", 3, false, "the overrange output of the auxiliary generator board (B96) or the RF front end. The signal for two tones at RF 3 OUT then has another level than the one that is set"),
        new("System Selftest", "All boards together", "All boards one after another, and the signalling unit; without the measured values", 75, false, "the board that is named: run its own test for the measured values"),
        new("1->4/3->2 RF Loop Path 1", "RF connectors with two cables", "Connect RF 1 to RF 4 IN and RF 3 OUT to RF 2 with two N cables. Levels from 10 MHz to 2.7 GHz", 30, true, "the cables; if the RF loop inside is good: the connectors or their attenuators"),
    ];
    /// <summary>Tests of this program for the audio part (option B41): the unit has none that measures its signals.</summary>
    public static readonly UnitTest[] Audio =
    [
        new("Audio loop 1", "Audio part, AF OUT to AF IN with a cable", "Connect AF OUT to AF IN with a cable. Level and distortion of tones of 0.5 V from 100 Hz to 20 kHz", 7, true, "the cable, or the audio board (B41)"),
        new("Audio loop 2", "Audio part, AUX 2 to AUX 1 with a cable", "Connect AUX 2 to AUX 1 with a cable. Level and distortion of tones of 0.5 V from 100 Hz to 20 kHz", 7, true, "the cable, or the audio board (B41)"),
    ];
    internal static string Key(string s) => Regex.Replace(s.ToUpperInvariant(), "[^A-Z0-9>/]", "");
}

/// <summary>One line of a test. <see cref="Good"/>: null = only information.</summary>
public sealed record UnitTestLine(string Name, string Value, string Allowed, bool? Good);
public enum UnitTestState { Waiting, Running, Passed, Failed, /// <summary>The unit does not have this board, or an older version of it.</summary>
    Missing, Stopped }
public sealed class UnitTestResult(UnitTest test)
{
    public UnitTest Test { get; } = test; public UnitTestState State { get; set; } public List<UnitTestLine> Lines { get; set; } = []; public double Seconds { get; set; } public DateTime Time { get; set; } = DateTime.Now; /// <summary>What the unit says instead of a result.</summary>
    public string Remark { get; set; } = ""; public UnitTestResult Copy() => (UnitTestResult)MemberwiseClone(); public IEnumerable<UnitTestLine> Bad => Lines.Where(l => l.Good == false);
}

/// <summary>The self-tests of the maintenance menu by remote control. The manuals do not describe these commands; they are in the command list of firmware 5.21 and were tried on a real unit.</summary>
public sealed partial class Cmu
{
    private UnitTest[]? _tests;
    /// <summary>During a test the base system does not answer for up to 15 s, because its processor is busy with the boards.</summary>
    private const int Patience = 45000;
    /// <summary>The tests that this unit has; empty = its firmware has no remote control for them.</summary>
    public UnitTest[] Tests()
    {
        if (_tests != null) return _tests; string[] names; try { names = [.. Parts(QB("DIAG:DYN:TEST:LIST?", 5000)).Select(UnitTest.Key)]; } catch (CmuException e) when (!e.Lost) { return _tests = []; } if (QB("SYST:ERR?") is { } err && !err.StartsWith('0')) return _tests = [];
        return _tests = [.. UnitTest.All.Select(t => t with { Number = Array.IndexOf(names, UnitTest.Key(t.Name)) + 1 }).Where(t => t.Number > 0)];
    }
    /// <summary>Runs one test. <paramref name="part"/> gets the progress from 0 to 1, estimated from the usual time; the values come at the end.</summary>
    public UnitTestResult RunTest(UnitTest t, CancellationToken stop, Action<UnitTestResult, double>? part = null)
    {
        var r = new UnitTestResult(t) { State = UnitTestState.Running }; if (t.Number <= 0) throw new CmuException($"This unit does not have the test {t.Title}."); part?.Invoke(r, 0); WB("CONF:DIAG:CONT:REP SING,NONE,NONE"); WB($"CONF:DIAG:TEST T{t.Number}"); string e = QB("SYST:ERR?"); if (!e.StartsWith('0')) throw new CmuException($"{t.Title}: {Explain(e)}"); var clock = Stopwatch.StartNew(); bool first = true; WB("INIT:DIAG");
        try
        {
            while (true)
            {
                if (stop.IsCancellationRequested) { AskLong("ABOR:DIAG;*OPC?"); r.State = UnitTestState.Stopped; for (int i = 0; i < 10 && !QB("SYST:ERR?").StartsWith('0'); i++) { } break; } string s = AskLong("FETC:DIAG:STAT?"); r.Seconds = clock.Elapsed.TotalSeconds; if (!s.StartsWith("RUN")) { if (s.StartsWith("OFF") && first && r.Seconds < 2) { Thread.Sleep(100); continue; } break; }
                first = false; /* only the state: a request for the values during a test is not answered before the test ends, and Stop would have to wait for that */ part?.Invoke(r, Math.Min(.97, r.Seconds / Math.Max(.5, t.Seconds))); if (r.Seconds > 300) { AskLong("ABOR:DIAG;*OPC?"); r.Remark = "No end after 5 minutes"; r.State = UnitTestState.Failed; return r; } stop.WaitHandle.WaitOne(IsSimulator ? 25 : 250);
            }
            if (r.State != UnitTestState.Stopped) { string a = AskLong("FETC:DIAG?").Trim(); r.Lines = Lines(AskLong("FETC:ARR:DIAG?"), out string say); r.State = a.StartsWith("PASS") ? UnitTestState.Passed : a.StartsWith("NPOS") ? UnitTestState.Missing : UnitTestState.Failed; if (r.State != UnitTestState.Passed) r.Remark = say; }
        }
        finally { r.Seconds = clock.Elapsed.TotalSeconds; _base!.TimeoutMs = 4000; Forget(); (_toneOn[0], _toneOn[1]) = (null, null); WakeReceiver(); }
        return r;
    }
    /// <summary>Some tests (the RF front end, the loops, the receivers) leave the switches of the receiver open: the power meter then gives about -83 dB without any error. The start of a spectrum closes them again.</summary>
    private void WakeReceiver() { try { W("INIT:SPEC"); Q("*OPC?", 8000); W("ABOR:SPEC"); } catch (CmuException) { } }
    private string AskLong(string cmd) { _base!.TimeoutMs = Patience; return QB(cmd, Patience); }

    /// <summary>The texts of an answer that consists of texts in quotation marks.</summary>
    internal static List<string> Parts(string a) => [.. Regex.Matches(a, "\"([^\"]*)\"").Select(m => m.Groups[1].Value.Trim())];
    private static readonly Regex Volt = new(@"^(\d+)\s+(.+?)\s*\[\s*(-?[\d.]+)\s*\.\.\s*(-?[\d.]+)\s*\]\s*:\s*(\S+)\s*(.*)$"), Loop = new(@"^(\d)->(\d)\s*(Ok|Err)\S*\s*:\s*([\d.]+)\s*M,\s*Bd\.\s*(\d+),\s*Exp\.\s*(-?[\d.]+)\s*dBm,\s*Meas\.\s*(\S+)"), Eeprom = new(@"^(\S+) eeprom access tested\s*-+\s*(.*)$", RegexOptions.IgnoreCase);
    /// <summary>The lines of a test. The unit gives them in three forms: a value with its limits, a level of a loop, or words that end with "passed" or "failed".</summary>
    public static List<UnitTestLine> Lines(string answer, out string remark)
    {
        var l = new List<UnitTestLine>(); var words = new List<string>(); var say = new List<string>(); string group = ""; bool Head() => words.Count >= 2 && words[0] is "Download" or "Reset" or "Diagnostic"; void Rest() { if (Head()) group = words[0] + " " + words[1]; else if (words.Count > 0 && !words[0].StartsWith("Using")) say.Add(string.Join(" ", words)); words.Clear(); } static string Unit(string u) => u.Replace("Deg C", "°C").Trim();
        foreach (string p in Parts(answer))
        {
            if (p.Length == 0 || p == ":") continue; if (p == "END_OF_TEST") break; if (Volt.Match(p) is { Success: true } v) { Rest(); string u = Unit(v.Groups[6].Value); double a = D(v.Groups[3].Value), b = D(v.Groups[4].Value), x = D(v.Groups[5].Value); l.Add(new($"{v.Groups[1].Value}  {v.Groups[2].Value}", $"{v.Groups[5].Value} {u}".Trim(), $"{v.Groups[3].Value} to {v.Groups[4].Value} {u}".Trim(), x >= a && x <= b)); continue; }
            if (Loop.Match(p) is { Success: true } q) { Rest(); string m = q.Groups[7].Value; l.Add(new($"RF {q.Groups[1].Value} to RF {q.Groups[2].Value}, {D(q.Groups[4].Value):0.###} MHz", m.StartsWith("--") ? "no signal" : m + " dBm", $"about {q.Groups[6].Value} dBm", q.Groups[3].Value == "Ok")); continue; }
            if (Eeprom.Match(p) is { Success: true } o) { Rest(); bool ok = o.Groups[2].Value.StartsWith("OK", StringComparison.OrdinalIgnoreCase); l.Add(new($"{o.Groups[1].Value}: memory of the board", ok ? "good" : o.Groups[2].Value, "", ok)); continue; }
            bool pass = p.Equals("passed", StringComparison.OrdinalIgnoreCase), fail = p.Contains("failed", StringComparison.OrdinalIgnoreCase) || p.Contains("error", StringComparison.OrdinalIgnoreCase); if (p.StartsWith("All tests", StringComparison.OrdinalIgnoreCase)) { Rest(); continue; }
            if (!pass && !(fail && words.Count > 0 && p.Length < 16)) { if (fail) { Rest(); l.Add(new(p, "failed", "", false)); } else words.Add(p); continue; } // "Reset", "CMU-B54Var14", ":", "passed", or a heading with several results: "Download", "CMU-B54Var14", "GSM standard", ":", "passed", "GSM multislot", ":", "passed"
            string name = string.Join(" ", words); if (Head()) { group = words[0] + " " + words[1]; if (words.Count > 2) name = group + ", " + string.Join(" ", words.Skip(2)); } else if (words.Count == 0) name = group; else if (words.Count == 1 && group.StartsWith("Download")) name = group + ", " + words[0]; else group = ""; l.Add(new(name.TrimEnd(':').Trim(), pass ? "good" : p, "", pass)); words.Clear();
        }
        Rest(); remark = string.Join(". ", say); return l;
    }
}
