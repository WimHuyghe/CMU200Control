// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Instrument;

/// <summary>An option in the list of the unit; <see cref="State"/>: "available", "enabled", a version, or empty when it is not installed.</summary>
public sealed record CmuOption(string Code, string State, string Name, string Meaning, bool ForRf) { public bool Installed => State.Length > 0; }

/// <summary>What a connector can do on this unit, read from the unit where it can tell it.</summary>
public sealed class ConnectorRange { public string Name { get; init; } = ""; public bool IsInput { get; init; } public double Lo { get; set; } = double.NaN; public double Hi { get; set; } = double.NaN; /// <summary>The highest power that it can stand; for an output what may come in from outside.</summary>
    public string Limit { get; init; } = ""; public string Note { get; init; } = ""; }

/// <summary>What the connected unit is and what it can do.</summary>
public sealed class CmuInfo
{
    public string Identity = "", Model = "", Serial = "", Firmware = "", Interface = ""; public int RfAddress = 1; /// <summary>Address of the function group of the audio part; 0 = not in use.</summary>
    public int AudioAddress; /// <summary>Why the audio part cannot be used although the option is there; empty = all right.</summary>
    public string AudioProblem = ""; /// <summary>Function groups that got their address from this program.</summary>
    public List<string> Mapped = [];
    public double Temperature = double.NaN, ReferenceFrequency = 10e6; public bool ReferenceExternal, ReferenceLocked = true;
    public List<CmuOption> Options = []; public string[] Modules = [];
    public List<ConnectorRange> Connectors = [];
    public bool Has(string code) => Options.Any(o => o.Installed && (o.Code.Equals(code, StringComparison.OrdinalIgnoreCase) || o.Code.StartsWith(code + "V", StringComparison.OrdinalIgnoreCase)));
    public bool HasAux => Has("B96") || Has("B95"); public bool HasList => Has("K47"); public bool HasStereo => Has("K14"); public bool HasIq => Has("B17"); /// <summary>FM with sound from the connector AUX 1.</summary>
    public bool HasLiveFm => Has("K29"); public bool HasAudio => Has("B41"); /// <summary>The audio part is there and answers.</summary>
    public bool AudioReady => AudioAddress > 0 && AudioProblem.Length == 0;
    public double MinFrequency => 100e3; public double MaxFrequency => 2.7e9;
    public string OvenText => Has("B12") ? "OCXO B12 (high stability)" : Has("B11") ? "OCXO B11" : "TCXO (standard)";
}

/// <summary>The options of the CMU 200 with what they mean for this program.</summary>
public static class OptionCatalog
{
    private static readonly Dictionary<string, (string Name, string Meaning, bool Rf)> All = new(StringComparer.OrdinalIgnoreCase)
    {
        ["B11"] = ("Reference oscillator OCXO, aging 2·10⁻⁷ per year", "More accurate frequencies", true), ["B12"] = ("Reference oscillator OCXO, aging 3.5·10⁻⁸ per year", "Most accurate frequencies: about 35 Hz per year at 1 GHz", true),
        ["B17"] = ("I/Q and IF interface", "Baseband I/Q inputs and outputs and IF connections at the rear: page Connections, wizard for the I/Q interface", true), ["B21"] = ("Universal signalling unit", "Mobile radio tests only", false), ["B41"] = ("Audio generator and analyzer", "Two outputs and two inputs at the front, 20 Hz to 20 kHz: page Audio", true),
        ["B52"] = ("Universal speech coder", "Mobile radio tests only", false), ["B53"] = ("Bluetooth hardware", "Bluetooth tests only", false), ["B54"] = ("Signalling module for CDMA2000 1xEV-DO", "Mobile radio tests only", false), ["B56"] = ("WCDMA signalling module", "Mobile radio tests only", false), ["B66"] = ("Versatile baseband board", "Mobile radio tests only", false), ["B68"] = ("Versatile multimode baseband board for WCDMA", "Mobile radio tests only", false),
        ["B83"] = ("CDMA2000 signalling unit", "Mobile radio tests only", false), ["B95"] = ("Auxiliary generator", "Second RF generator: two-tone measurements. RF 1 can take only 2 W with this option, instead of 50 W", true), ["B96"] = ("Auxiliary generator 350 to 2200 MHz", "Second RF generator: two-tone and mixer measurements. RF 1 can take only 2 W with this option, instead of 50 W", true),
        ["U61"] = ("Upgrade of the display and computer", "", false), ["PCMCIA"] = ("PCMCIA drive", "Memory cards for setups and screenshots", false), ["U65"] = ("Fast measurement DSP module", "I/Q recorder with 3 and 5 MHz bandwidth", true), ["U99"] = ("RF1 with the same level range as RF2", "RF 1 is as sensitive as RF 2 and gives up to −10 dBm. It can take only 2 W, instead of 50 W", true), ["B99"] = ("RF1 with the same level range as RF2", "RF 1 is as sensitive as RF 2 and gives up to −10 dBm. It can take only 2 W, instead of 50 W", true),
        ["K14"] = ("FM stereo transmitter", "Generator with FM stereo multiplex modulation", true), ["K47"] = ("Generator list mode", "The generator steps by itself through up to 500 frequencies and levels", true), ["K53"] = ("Bluetooth", "Bluetooth tests only", false), ["K29"] = ("AMPS", "Mobile radio tests only. It can also measure the deviation of FM, which the page Signal does for every FM signal", false),
    };
    public static List<CmuOption> Parse(string answer)
    {
        var l = new List<CmuOption>(); var t = answer.Split(',').Select(s => s.Trim()).ToArray(); string section = "";
        for (int i = 0; i < t.Length;)
        {
            string s = t[i]; if (s is "HWO" or "SWO" or "HWE" or "FWV") { section = s; i++; continue; } string name = s.Trim('"'), state = i + 1 < t.Length ? t[i + 1].Trim('"') : ""; i += 2; if (state.Equals("NAN", StringComparison.OrdinalIgnoreCase)) state = "";
            if (name == "B11/12") { l.Add(Make(state == "B12" ? "B12" : "B11", state.Length > 0 ? "available" : "")); continue; } if (section is "HWE" or "FWV") l.Add(new(name, state, name, section == "HWE" ? "Equipment" : "Firmware of a module", false)); else l.Add(Make(name, state));
        }
        return l;
    }
    private static CmuOption Make(string code, string state)
    {
        string key = code; if (!All.ContainsKey(key)) { int v = key.IndexOf('V'); if (v > 0) key = key[..v]; } if (!All.ContainsKey(key)) { int v = key.IndexOf('-'); if (v > 0) key = key[..v]; }
        if (All.TryGetValue(key, out var o)) return new(code, state, o.Name, o.Meaning, o.Rf); return code.StartsWith('K') ? new(code, state, "Software for mobile radio tests", "Mobile radio tests only", false) : new(code, state, "Hardware option", "", false);
    }
}

/// <summary>The I/Q-IF interface: how the receiver or transmitter path runs through the connectors at the rear.</summary>
public enum IqPath { Bypass, BypassWithOutput, IfInIqInOut, IqInOut, IfInOut }
public enum TriggerKind { Free, RfPower, IfPower, External }
public sealed class TriggerSettings { /// <summary>Is there a trigger, or is the measurement free running?</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool On => Source != TriggerKind.Free; public TriggerSettings Copy() => (TriggerSettings)MemberwiseClone(); public TriggerKind Source { get; set; } public bool Falling { get; set; } public string RfThreshold { get; set; } = "MED"; public double IfThreshold { get; set; } = -16; public int Pin { get; set; } = 8; /// <summary>So long, in seconds, must the signal be low before a trigger counts; 0 = off.</summary>
    public double Quiet { get; set; } }
/// <summary>FmLive: the sound at the connector AUX 1 modulates the generator (option K29).</summary>
public enum Modulation { Off, Ssb, Am, Dsb, Fm, FmStereo, FmLive }
/// <summary>The settings of the generator.</summary>
public sealed class GeneratorSettings
{
    public bool On { get; set; } public string Output { get; set; } = "RF3"; public double Loss { get; set; } public double Frequency { get; set; } = 1e9; public double Level { get; set; } = -30; public Modulation Modulation { get; set; } public double ModFrequency { get; set; } = 1000; public double AmDepth { get; set; } = 50; public double FmFrequency { get; set; } = 1000; public double FmDeviation { get; set; } = 5000;
    /// <summary>The deviation that the user wants from the sound at AUX 1; it only tells the voltage for it.</summary>
    public double LiveDeviation { get; set; } = 3000; public double PilotDeviation { get; set; } = 6750; public double AudioFrequency { get; set; } = 1000; public double AudioDeviation { get; set; } = 67500; public string AudioMapping { get; set; } = "MONO"; public bool Hopping { get; set; } public double HopOffset { get; set; } = 1e6; public bool Pulses { get; set; } public bool LowSpurious { get; set; } /// <summary>0 = 300 kHz, 1 = 30 kHz, 2 = off.</summary>
    public int ModFilter { get; set; }
    public bool AuxOn { get; set; } public string AuxOutput { get; set; } = "RF3"; public double AuxFrequency { get; set; } = 910e6; public double AuxLevel { get; set; } = -30; /// <summary>Loss of a cable or attenuator behind the output of the second generator.</summary>
    public double AuxLoss { get; set; } public IqPath TxPath { get; set; } public bool ClockOn { get; set; } public int ClockDivider { get; set; } = 4;
    public List<ListStep> List { get; set; } = []; public double DwellMs { get; set; } = 10; public bool ListOn { get; set; }
    public GeneratorSettings Copy() { var g = (GeneratorSettings)MemberwiseClone(); g.List = [.. List.Select(s => new ListStep { Frequency = s.Frequency, Level = s.Level })]; return g; }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsFm => Modulation is Modulation.Fm or Modulation.FmStereo or Modulation.FmLive; [System.Text.Json.Serialization.JsonIgnore] public bool IsLive => Modulation == Modulation.FmLive;
    /// <summary>The highest and lowest level are so much lower with this modulation, in dB. This is so for both generators (measured).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double Lower => Modulation switch { Modulation.Ssb => 2, Modulation.Am => 8, Modulation.Dsb => 5, _ => 0 };
    /// <summary>Why the unit refuses these settings with both generators; null = they are possible. RF 1 and RF 3 OUT share a part of the front end, and the board of the second generator cannot make FM.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? Conflict => !AuxOn ? null : IsLive ? "Generator 2 cannot work while generator 1 makes FM from AUX 1 (a limit of the unit). Stop generator 2, or choose another modulation." : IsFm ? "Generator 2 cannot work while generator 1 makes FM (a limit of the unit). Stop generator 2, or choose another modulation."
        : On && ListOn && List.Count > 0 ? "Generator 2 cannot work while generator 1 steps through its list (a limit of the unit). Stop generator 2, or do not use the list."
        : On && (Output, AuxOutput) is ("RF1", "RF3") or ("RF3", "RF1") ? "The two generators cannot use RF 1 and RF 3 OUT at the same time (a limit of the unit). Stop one of them, or choose another output: every other choice is possible, also the same connector for both." : null;
    /// <summary>The modulation of the second generator: that of the first one, without its pulses and hopping.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string AuxModText => IsFm ? "not possible with FM" : Modulation switch { Modulation.Am => $"AM {AmDepth:0.#} %", Modulation.Ssb => "SSB", Modulation.Dsb => "DSB", _ => "CW" };
    public string ModText => Modulation switch { Modulation.Am => $"AM {AmDepth:0.#} %", Modulation.Fm => $"FM ±{FmDeviation / 1e3:0.###} kHz", Modulation.FmStereo => "FM stereo", Modulation.FmLive => "FM from AUX 1", Modulation.Ssb => "SSB", Modulation.Dsb => "DSB", _ => "CW" } + (Pulses ? ", pulsed" : "") + (Hopping ? ", hopping" : "");
}
public enum ListDirection { Up, Down, UpAndDown }
/// <summary>One step of the list of the generator.</summary>
public sealed class ListStep
{
    public const int Most = 500; public double Frequency { get; set; } = 1e9; public double Level { get; set; } = -30;
    /// <summary>
    /// Steps between two points, each a frequency with its level. Upward starts at the lowest frequency, downward at the highest one, whatever the order of the two points is. Up and down: first upward and then downward. The unit repeats
    /// the list without a pause, so the highest and the lowest frequency are there once: <paramref name="n"/> steps up and n - 2 steps down give an even movement.
    /// </summary>
    public static List<ListStep> Fill((double F, double Level) a, (double F, double Level) b, int n, bool log, ListDirection way)
    {
        if (a.F > b.F) (a, b) = (b, a); n = Math.Max(1, n); var up = Enumerable.Range(0, n).Select(i => { double t = n < 2 ? 0 : (double)i / (n - 1); return new ListStep { Frequency = Math.Round(log ? a.F * Math.Pow(b.F / a.F, t) : a.F + t * (b.F - a.F)), Level = Math.Round(a.Level + t * (b.Level - a.Level), 1) }; }).ToList();
        if (way == ListDirection.Up) return up; if (way == ListDirection.Down) { up.Reverse(); return up; } for (int i = n - 2; i > 0; i--) up.Add(new() { Frequency = up[i].Frequency, Level = up[i].Level }); return up;
    }
    /// <summary>The number of steps that <see cref="Fill"/> makes.</summary>
    public static int Count(int n, ListDirection way) => way == ListDirection.UpAndDown && n > 2 ? 2 * n - 2 : n;
    /// <summary>The largest number of steps that can be asked: the list has room for 500.</summary>
    public static int MostFor(ListDirection way) => way == ListDirection.UpAndDown ? Most / 2 + 1 : Most;
}
/// <summary>The settings of the input.</summary>
public sealed class InputSettings { public string Connector { get; set; } = "RF2"; public double Loss { get; set; } public bool AutoLevel { get; set; } = true; public double Level { get; set; } public RxAttenuation Attenuation { get; set; } = RxAttenuation.LowNoise; public IqPath RxPath { get; set; } public InputSettings Copy() => (InputSettings)MemberwiseClone(); }
