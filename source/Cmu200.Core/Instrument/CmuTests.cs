// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.RegularExpressions;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>A calibration of the maintenance menu: the unit measures itself and overwrites the data that it stored for this before. It is only started when the user asks for it, after a clear warning.</summary>
/// <param name="Options">At least one of these options must be in the unit; empty = always useful.</param><param name="Extra">What the user must know besides that.</param>
public sealed record UnitCalibration(string Name, string Title, string What, double Seconds, string[] Options, string Extra = "")
{
    /// <summary>Its number in this unit; 0 = the firmware does not have it.</summary>
    public int Number { get; init; }
    public static readonly UnitCalibration[] All =
    [
        new("Audio Board Calibration", "Audio board (B41)", "Makes the audio measurements and the audio generators more exact", 60, ["B41"]),
        new("FM Modulation Calibration", "FM modulation", "Makes the measurement of FM signals and the deviation of the FM of the generator more exact. The manual asks for it once after new RF software was installed", 60, []),
        new("Settle Time Calibration", "Settling time", "Measures how long the levels need to settle after a change to a frequency above 1.2 GHz", 60, [], "Only of use with an RXTX board of version 10."),
        new("L1CoPro Level Calibration", "WCDMA generator level (K66)", "Makes the level of the WCDMA downlink generator more exact", 60, ["K66"]),
        new("Correction Filter Calibration", "WCDMA correction filter (K65 to K69)", "Makes the measurement of WCDMA modulation more exact", 60, ["K65", "K66", "K67", "K68", "K69"], "The unit needs the accessory CMU-Z6 for it: connect that as its own manual says."),
        new("B83 Calibration", "CDMA2000 signalling unit (B83)", "Calibrates the signalling unit for CDMA2000", 60, ["B83"]),
    ];
    /// <summary>The unit has the options for it.</summary>
    public bool Fits(Func<string, bool> has) => Options.Length == 0 || Options.Any(has);
}

/// <summary>A test of the maintenance menu of the unit. Only tests that look at the hardware are here: the calibrations of that menu overwrite stored data of the unit and are apart, in <see cref="UnitCalibration"/>.</summary>
/// <param name="Name">The name in the maintenance menu.</param>
/// <param name="Seconds">How long it takes, for the progress.</param>
/// <param name="Cables">Needs cables at the connectors.</param>
/// <param name="Suspect">Where to look when it fails (from the service manual).</param>
public sealed record UnitTest(string Name, string Title, string What, double Seconds, bool Cables, string Suspect)
{
    /// <summary>Its number in this unit; 0 = the firmware does not have it.</summary>
    public int Number { get; init; }
    /// <summary>A loop test of the unit looks at one connector each time: when the same test is started once more it takes the other one. Both are needed for the whole result.</summary>
    public bool BothWays => Name.Contains("Loop") && !Name.StartsWith("Audio", StringComparison.Ordinal);
    /// <summary>What must be connected before the test: from, to. Empty = nothing.</summary>
    public (string From, string To)[] Wires => !Cables ? [] : Name.StartsWith("1->4", StringComparison.Ordinal) ? [("RF 1", "RF 4 IN"), ("RF 3 OUT", "RF 2")] : Name == "Audio loop 1" ? [("AF OUT", "AF IN")] : [("AUX 2", "AUX 1")];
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
        new("Internal RF Loop Path 1", "RF loop inside", "The generator feeds the receiver inside the unit, first at RF 1 and then at RF 2: levels from 10 MHz to 2.7 GHz", 8.2, false, "the RF front end, the RXTX board or the cables between them (W13, W14, W17, W19)"),
        new("Internal RF Loop Path 2", "RF loop inside, second path", "The same for a second RXTX board", 1, false, "the second RXTX board"),
        new("Internal AuxTx Loop Path 1", "Loop of the second generator, path 1", "Levels from 350 MHz to 2.2 GHz, at RF 1 and at RF 2", 3, false, "the auxiliary generator board (B95 or B96) or the RF front end"),
        new("Internal AuxTx Loop Path 2", "Loop of the second generator, path 2", "The same for path 2 (B96)", 3, false, "the auxiliary generator board (B96) or the RF front end"),
        new("Internal AuxTxW LoopPath 1", "Loop of the second generator, path 1, high level", "Levels of the strong output with overrange (B96), 350 MHz to 2.2 GHz, at RF 1 and at RF 2", 8, false, "the overrange output of the auxiliary generator board (B96) or the RF front end. The signal for two tones at RF 3 OUT then has another level than the one that is set"),
        new("Internal AuxTxW LoopPath 2", "Loop of the second generator, path 2, high level", "The same for path 2 (B96)", 6, false, "the overrange output of the auxiliary generator board (B96) or the RF front end. The signal for two tones at RF 3 OUT then has another level than the one that is set"),
        new("System Selftest", "All boards together", "All boards one after another, and the signalling unit; without the measured values", 75, false, "the board that is named: run its own test for the measured values"),
        new("1->4/3->2 RF Loop Path 1", "RF connectors with two cables", "Connect RF 1 to RF 4 IN and RF 3 OUT to RF 2 with two N cables. Levels from 10 MHz to 2.7 GHz through both cables, one after the other", 26, true, "the cables; if the RF loop inside is good: the connectors or their attenuators"),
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
    /// <summary>The calibrations that the firmware of this unit has; empty = it has no remote control for them.</summary>
    public UnitCalibration[] Calibrations()
    {
        if (Tests().Length == 0) return []; string[] names = [.. Parts(QB("DIAG:DYN:TEST:LIST?", 5000)).Select(UnitTest.Key)]; return [.. UnitCalibration.All.Select(c => c with { Number = Array.IndexOf(names, UnitTest.Key(c.Name)) + 1 }).Where(c => c.Number > 0)];
    }
    /// <summary>Starts a calibration of the unit: this OVERWRITES the data that the unit stored before. It is never stopped halfway, because the unit writes its data at the end.</summary>
    public UnitTestResult Calibrate(UnitCalibration c, Action<UnitTestResult, double>? part = null) => RunOnce(new(c.Name, c.Title, c.What, c.Seconds, false, "") { Number = c.Number }, c.Seconds, CancellationToken.None, part, 1200);
    /// <summary>Runs one test. <paramref name="part"/> gets the progress from 0 to 1, estimated from the usual time; the values come at the end.</summary>
    public UnitTestResult RunTest(UnitTest t, CancellationToken stop, Action<UnitTestResult, double>? part = null)
    {
        if (!t.BothWays) return RunOnce(t, t.Seconds, stop, part);
        // the unit gives the levels of one connector, and those of the other one when the same test is started again
        var a = RunOnce(t, t.Seconds / 2, stop, part == null ? null : (r, p) => part(r, p / 2)); string way = WayOf(a); if (way.Length == 0 || a.State is UnitTestState.Stopped or UnitTestState.Missing) return a;
        var sofar = new UnitTestResult(t) { State = UnitTestState.Running, Lines = [Whole(a), .. a.Lines] }; var b = RunOnce(t, t.Seconds / 2, stop, part == null ? null : (r, p) => { sofar.Seconds = a.Seconds + r.Seconds; part(sofar, .5 + p / 2); }); string other = WayOf(b);
        var l = other.Length > 0 && other != way ? new[] { a, b }.OrderBy(WayOf, StringComparer.Ordinal).ToArray() : [a]; bool stopped = b.State == UnitTestState.Stopped;
        return new(t) { State = stopped ? UnitTestState.Stopped : a.State == UnitTestState.Failed || b.State == UnitTestState.Failed ? UnitTestState.Failed : UnitTestState.Passed, Seconds = a.Seconds + b.Seconds, Lines = [.. l.SelectMany(r => r.Lines.Prepend(Whole(r)))], Remark = string.Join(". ", new[] { a.Remark, b.Remark }.Where(s => s.Length > 0).Distinct()) };
    }
    /// <summary>The connectors of a loop test: "RF 1 to RF 4".</summary>
    private static string WayOf(UnitTestResult r) => r.Lines.Select(l => l.Name).FirstOrDefault(n => n.StartsWith("RF ") && n.Contains(" to RF ") && n.Contains(',')) is { } s ? s[..s.IndexOf(',')] : "";
    /// <summary>All levels of a loop in one line: how many are outside the limits, and how far they are from the expected level.</summary>
    private static UnitTestLine Whole(UnitTestResult r)
    {
        string way = WayOf(r); var l = r.Lines.Where(x => x.Name.StartsWith(way + ",")).ToArray(); static double N(string s) => double.TryParse(s.Replace("about ", "").Split(' ')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : double.NaN; double[] off = [.. l.Select(x => N(x.Value) - N(x.Allowed)).Where(v => !double.IsNaN(v))]; int bad = l.Count(x => x.Good == false);
        return new($"{way}: all levels", bad == 0 ? $"{l.Length} good" : $"{bad} of {l.Length} bad", off.Length == 0 ? "" : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"difference {off.Min():0.0} to {off.Max():+0.0;-0.0;0.0} dB"), null);
    }
    private UnitTestResult RunOnce(UnitTest t, double usual, CancellationToken stop, Action<UnitTestResult, double>? part, double most = 300)
    {
        var r = new UnitTestResult(t) { State = UnitTestState.Running }; if (t.Number <= 0) throw new CmuException($"This unit does not have the test {t.Title}."); part?.Invoke(r, 0); WB("CONF:DIAG:CONT:REP SING,NONE,NONE"); WB($"CONF:DIAG:TEST T{t.Number}"); string e = QB("SYST:ERR?"); if (!e.StartsWith('0')) throw new CmuException($"{t.Title}: {Explain(e)}"); var clock = Stopwatch.StartNew(); bool first = true; WB("INIT:DIAG");
        try
        {
            while (true)
            {
                if (stop.IsCancellationRequested) { AskLong("ABOR:DIAG;*OPC?"); r.State = UnitTestState.Stopped; for (int i = 0; i < 10 && !QB("SYST:ERR?").StartsWith('0'); i++) { } break; } string s = AskLong("FETC:DIAG:STAT?"); r.Seconds = clock.Elapsed.TotalSeconds; if (!s.StartsWith("RUN")) { if (s.StartsWith("OFF") && first && r.Seconds < 2) { Thread.Sleep(100); continue; } break; }
                first = false; /* only the state: a request for the values during a test is not answered before the test ends, and Stop would have to wait for that */ part?.Invoke(r, Math.Min(.97, r.Seconds / Math.Max(.5, usual))); if (r.Seconds > most) { if (most <= 300) AskLong("ABOR:DIAG;*OPC?"); r.Remark = $"No end after {most / 60:0} minutes{(most > 300 ? ": look at the screen of the unit" : "")}"; r.State = UnitTestState.Failed; return r; } stop.WaitHandle.WaitOne(IsSimulator ? 25 : 250);
            }
            if (r.State != UnitTestState.Stopped) { string a = AskLong("FETC:DIAG?").Trim(); r.Lines = Lines(AskLong("FETC:ARR:DIAG?"), out string say); r.State = a.StartsWith("PASS") ? UnitTestState.Passed : a.StartsWith("NPOS") ? UnitTestState.Missing : UnitTestState.Failed; if (r.State != UnitTestState.Passed) r.Remark = say; }
        }
        finally { r.Seconds = clock.Elapsed.TotalSeconds; _base!.TimeoutMs = 4000; Forget(); (_toneOn[0], _toneOn[1]) = (null, null); WakeReceiver(); try { Clean(); } catch (CmuException) { } /* an error that a test left behind must not be blamed on the next setting, for example of the audio outputs */ }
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
