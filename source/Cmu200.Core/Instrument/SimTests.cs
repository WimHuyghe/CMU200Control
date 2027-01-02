// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Globalization;

namespace Cmu200.Core.Instrument;

/// <summary>The self-tests of the simulated unit: the same names, forms and times as those of a real one.</summary>
public sealed partial class SimCmu
{
    /// <summary>For the self test: a board that fails its test (the name of the test), and a unit whose firmware has no remote control for the tests.</summary>
    public string BadBoard { get; set; } = ""; public bool NoTests { get; set; } private readonly Stopwatch _testTime = new(); private bool _testing; private int _test = 1, _loop, _started; /* a loop test takes the other connector when it is started again */
    private static readonly string[] TestNames = ["System Info", "System Identity", "Continuous Selftest", "System Selftest", "Internal RF Loop Path 1", "1->4/3->2 RF Loop Path 1", "FE Selftest", "REF Selftest", "DIG Selftest", "RXTX 1 Selftest", "Audio Board Calibration", "FM Modulation Calibration", "Correction Filter Calibration", "L1CoPro Level Calibration", "IQIF Selftest", "AUXTX Selftest", "Internal AuxTx Loop Path 1", "Linkhandler Selftest", "Internal RF Loop Path 2", "Internal AuxTx Loop Path 2", "IF3 Selftest", "Hardware data verification", "B83 Selftest", "B83 Calibration", "Settle Time Calibration", "Internal AuxTxW LoopPath 1", "Internal AuxTxW LoopPath 2", "RXTX 2 Selftest"];
    /// <summary>Tests that change stored data of a unit were started: this may only happen after the question of the page for it.</summary>
    public bool Overwritten { get; set; }
    /// <summary>Like the unit: after some tests the power meter gets no signal until a spectrum was started.</summary>
    public bool Deaf { get; private set; }
    private bool Broken_ => BadBoard.Length > 0 && UnitTest.Key(BadBoard) == UnitTest.Key(TestNames[_test - 1]);
    private double TestSeconds => RealTime ? _test switch { 4 => 6, 8 or 9 => 3, 5 or 6 or 10 => 2, _ => .8 } : .02;
    private string? Diag(string h, bool ask, string arg)
    {
        if (NoTests) { _errors.Enqueue("-113,\"Undefined header\""); return null; } bool run = _testing && _testTime.Elapsed.TotalSeconds < TestSeconds; double part = Math.Min(1, _testTime.Elapsed.TotalSeconds / TestSeconds); switch (h)
        {
            case "DIAG:DYN:TEST:LIST": return string.Join(',', TestNames.Select(n => $"\"{n}\"")); case "CONF:DIAG:CONT:REP": return ask ? "SING,NONE,NONE" : null; case "CONF:DIAG:TEST": if (ask) return "T" + _test; if (int.TryParse(arg.TrimStart('T'), out int t) && t >= 1 && t <= TestNames.Length) _test = t; else _errors.Enqueue("-120,\"Numeric data error\""); return null;
            case "INIT:DIAG": if (_test is 2 or >= 11 and <= 14 or 23 or 24 or 25) Overwritten = true; if (_test is 7 or 10 or 15 or 16) Deaf = true; _loop = _started == _test ? 1 - _loop : 0; _started = _test; _testing = true; _testTime.Restart(); return null; case "ABOR:DIAG;*OPC": _testing = false; return "1"; case "ABOR:DIAG": _testing = false; return null; case "FETC:DIAG:STAT": return run ? "RUN,NONE" : _testing ? "RDY,NONE" : "OFF,NONE"; case "FETC:DIAG": return _test is 19 or 21 or 28 ? "NPOS" : Broken_ || _test == 6 && (Between() is not { } way || Math.Abs(way(2e9)) > 8) ? "FAIL" : "PASS";
            case "FETC:ARR:DIAG": if (run) Thread.Sleep(TimeSpan.FromSeconds((1 - part) * TestSeconds)); /* like the unit: no answer before the end of the test */ var l = TestLines(); l.Add("END_OF_TEST"); return l.Count == 0 ? "\"\"" : string.Join(',', l.Select(q => $"\"{q}\"")); default: return null;
        }
    }
    /// <summary>The cable of the test with two cables: RF 1 to RF 4, or RF 3 to RF 2; null = there is none, or something is in it. Its loss counts when the user has chosen one.</summary>
    private Func<double, double>? Between() { if (_world.Cables is not { } l) return Dut == SimDut.Cable ? _ => 0 : null; var (a, b) = _loop == 0 ? ("RF1", "RF4") : ("RF3", "RF2"); return Array.Find(l, c => c.Into(b) == a && c.Part == SimDut.Cable) is { } q ? q.Kind == CableLoss.Typical ? _ => 0 : q.At : null; }
    private string Same => _loop == 0 ? "1->1" : "2->2";
    private List<string> TestLines()
    {
        var l = new List<string>(); bool bad = Broken_; void V(params (int No, string Name, double Lo, double Hi, string Unit)[] v) { int k = 0; foreach (var (no, name, lo, hi, u) in v) { double x = lo + (hi - lo) * (.35 + .3 * _r.NextDouble()); if (bad && k++ == 1) x = lo - .4 * (hi - lo); l.Add(string.Create(CultureInfo.InvariantCulture, $"{no} {name} [ {lo:0.000} .. {hi:0.000}] : {x:0.000} {u}")); } } void Memory(string b) => l.Add(b + " eeprom access tested --- OK !");
        void Loop(string way, double level, double off, bool lost, params double[] mhz) { foreach (double f in mhz) { int band = f < 635 ? 1 : f <= 1200 ? 2 : f <= 1605 ? 3 : f <= 2200 ? 4 : 5; double less = _test == 6 ? Between()?.Invoke(f * 1e6) ?? 0 : 0, m = level + off - less + .5 * Gauss(); bool err = lost || bad && band == 3; if (err) m -= 12; err |= Math.Abs(less) > 8; l.Add(string.Create(CultureInfo.InvariantCulture, $"{way} {(err ? "Err." : "Ok ")}:{f,8:0.000} M, Bd.{band}, Exp. {level:0.0} dBm, Meas. {(lost ? "---" : $"{m:0.0} dBm")}")); } }
        double[] wide = [10, 20, 50, 100, 200, 500, 630, 635, 835, 1100, 1200, 1205, 1350, 1510, 1605, 1610, 1820, 2070, 2200, 2205, 2450, 2700], narrow = [350, 450, 500, 700, 800, 1000, 1400, 1700, 1900, 2200]; switch (_test)
        {
            case 4: foreach (string b in new[] { "FE", "REF", "DIG", "IQIF", "AUXTX" }) Memory(b); foreach (string b in new[] { "RXTX Board 1", "RF Front End", "Reference Board", "Digital Board", "IQIF Board", "AuxTx Board" }) l.AddRange([b, bad && b[..2] == "RF" ? "failed" : "passed"]); l.AddRange(["Reset", "CMU-B54Var14", ":", "passed", "Download", "CMU-B54Var14", "GSM standard", ":", "passed", "GSM multislot", ":", "passed", "reset", ":", "passed", "Diagnostic", "CMU-B54Var14", "passed"]); if (!bad) l.Add("All tests passed"); break;
            case 5: Loop(Same, -33, -.8, false, wide); l.AddRange([Same + " RF Loop Test:", bad ? "failed" : "passed"]); break; case 6: Loop(_loop == 0 ? "1->4" : "3->2", -35, 0, Between() == null, wide); break; case 17 or 20: Loop(Same, -72, -1, false, _test == 17 ? narrow : narrow[3..]); l.AddRange([$"{Same} AuxTx-Path {(_test == 17 ? 1 : 2)} Loop Test:", bad ? "failed" : "passed"]); break; case 26 or 27: l.Add("Using TX-DSP"); Loop(Same, -62, -1, false, _test == 26 ? narrow : narrow[3..]); l.AddRange([$"{Same} AuxTx-Path {_test - 25} Loop Test:", bad ? "failed" : "passed"]); break;
            case 7: Memory("FE"); V((1, "M 10V HF Switch", -12.155, -9.282, "V"), (3, "M 5V AD Converter", -5.2, -4.7, "V"), (4, "+3.3V Logic Voltage", 3, 3.6, "V"), (6, "+5.0V Reference", 4.85, 5.05, "V"), (9, "Temperature Fan", 0, 80, "Deg C"), (14, "Peak Detector", -5.1, -4.68, "V"), (19, "Power Adc", -1.23, -1.18, "V"), (21, "Threshold", .6, .69, "V")); break;
            case 8: Memory("REF"); V((1, "+12VSUPPLY", 11.4, 12.6, "V"), (8, "3.3VSUPPLY", 3.13, 3.47, "V"), (10, "TEMPERATURE", 0, 70, "Deg C"), (12, "OCXO TUNE", .5, 4.5, "V")); break; case 9: Memory("DIG"); V((1, "NETCLK1", .276, .782, "V"), (3, "NETCLK2", .288, .816, "V"), (5, "REFERENCE CLOCK", 1.32, 2.07, "V"), (6, "TEMPERATURE", 0, 70, "Deg C"), (7, "REGULATED VOLTAGE", -.35, -.2, "V")); break;
            case 10: V((1, "DIAG+28V", 25.024, 28.84, "V"), (2, "DIAG+12V", 10.9, 12.2, "V"), (3, "DIAG-8V", -5.5, -4.5, "V"), (5, "DIAG+3.3V", 3.2, 3.465, "V"), (9, "VTEMP_BM (TX-RF)", 0, 70, "Deg C"), (30, "VTEMP_AM (RX-RF)", 0, 70, "Deg C"), (29, "LO0TUNEDIAG", 3, 20, "V"), (20, "LO2TUNEDIAG", .5, 24, "V"), (17, "TXLO1TUNEDIAG", 3.8, 7.8, "V")); break; case 15: Memory("IQIF"); V((1, "+28V", 24.3, 29.5, "V"), (3, "-5V", -5.6, -4.3, "V"), (9, "TX1 OUT PH", 4, 10, "V"), (17, "RX1 REG LEV", .9, 3, "V")); break;
            case 16: Memory("AUXTX"); V((91, "Boardtemp", 0, 80, "Deg C"), (93, "Chan. A lowest freq", 1, 2.5, "V"), (95, "Chan. A max freq", 19, 24, "V")); break; case 18: l.AddRange(["Reset", "CMU-B54Var14", ":", "passed", "Diagnostic", "CMU-B54Var14"]); V((8, "Temperature DC/DC", 0, 75, "Deg C"), (37, "+5V Ref", 4.98, 5.02, "V")); l.Add(bad ? "failed" : "passed"); break;
            case 19: l.Add("Tx Board Path 2 is not available"); break; case 21: l.AddRange(["RxTx-Board Version: 11", "If3-Test is not able to run with RxTx-Board Version < 12"]); break; case 22: foreach (string b in new[] { "REF", "FE", "DIG", "RXTX_1", "AUX_TX", "IQIF", "AUDIO" }) l.AddRange([b, ":", bad && b == "FE" ? "failed" : "passed"]); break; case 28: l.Add("RxTx Board 2 is not available"); break; default: l.Add("No lines"); break;
        }
        return l;
    }
}
