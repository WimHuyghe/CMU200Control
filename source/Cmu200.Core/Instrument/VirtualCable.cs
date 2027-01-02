// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text.Json.Serialization;
using Cmu200.Core.Dsp;

namespace Cmu200.Core.Instrument;

/// <summary>How the loss of a virtual cable is given: one value, the curve of a usual cable, or a table.</summary>
public enum CableLoss { Fixed, Typical, Table }

/// <summary>A cable at the connectors of the simulated unit, from an output (or a signal source) to an input, with what is in it and its loss. So the simulator can have any device under test.</summary>
public sealed class VirtualCable
{
    /// <summary>It is connected. A cable that is not connected stays in the list, for example to change between a device and a direct connection.</summary>
    public bool On { get; set; } = true; /// <summary>An output of the unit, or a signal source (the name of a <see cref="SimDut"/>).</summary>
    public string From { get; set; } = "RF3"; public string To { get; set; } = "RF2"; /// <summary>What is in the cable; <see cref="SimDut.Cable"/> = nothing.</summary>
    public SimDut Part { get; set; } = SimDut.Cable; public CableLoss Kind { get; set; } /// <summary>The loss with one value, in dB; a negative number is a gain. It comes behind the part.</summary>
    public double Loss { get; set; } /// <summary>The table: frequencies, the loss there, and where it comes from.</summary>
    public double[] F { get; set; } = []; public double[] Db { get; set; } = []; public string Table { get; set; } = "";
    public const double Least = -60, Most = 150;

    // ------------------------------------------------------------------ the connectors
    public static readonly string[] RfOut = ["RF1", "RF2", "RF3"], RfIn = ["RF1", "RF2", "RF4"], AfOut = ["AFOUT", "AUX2"], AfIn = ["AFIN", "AUX1"];
    /// <summary>Signals that come from outside, not from the unit.</summary>
    public static readonly (string Key, string Name)[] Sources = [(nameof(SimDut.Antenna), "Antenna"), (nameof(SimDut.Oscillator), "Oscillator 1 GHz"), (nameof(SimDut.Clock), "Crystal oscillator 10 MHz"), (nameof(SimDut.SenderQpsk), "Transmitter, QPSK"), (nameof(SimDut.SenderQam), "Transmitter, 16-QAM"), (nameof(SimDut.SenderFsk), "Transmitter, FSK"), (nameof(SimDut.SenderOok), "Remote control (on-off)"), (nameof(SimDut.NoiseSource), "Noise source"), (nameof(SimDut.NoiseSourceOff), "Noise source, off")];
    public static bool IsAudio(string c) => AfOut.Contains(c) || AfIn.Contains(c);
    public static bool IsSource(string c) => Array.Exists(Sources, s => s.Key == c);
    public static string Label(string c) => c switch { "RF1" => "RF 1", "RF2" => "RF 2", "RF3" => "RF 3 OUT", "RF4" => "RF 4 IN", "AFOUT" => "AF OUT", "AUX2" => "AUX 2", "AFIN" => "AF IN", "AUX1" => "AUX 1", _ => Array.Find(Sources, s => s.Key == c).Name ?? c };
    /// <summary>The inputs that this start of a cable can go to: audio to audio, and never back into the same connector.</summary>
    public static string[] Inputs(string from) => IsAudio(from) ? AfIn : [.. RfIn.Where(c => c != from)];
    private static readonly SimDut[] Passive = [SimDut.Cable, SimDut.BandPass, SimDut.LowPass, SimDut.Crystal, SimDut.Inductor, SimDut.Capacitor], Bridges = [SimDut.BridgeOpen, SimDut.BridgeShort, SimDut.BridgeLoad, SimDut.BridgeAntenna];
    /// <summary>What can be in a cable that starts here. A mixer, a component and a bridge need the generator.</summary>
    public static SimDut[] Parts(string from) => IsAudio(from) ? [SimDut.Cable, SimDut.AudioAmplifier] : IsSource(from) ? [SimDut.Cable, SimDut.BandPass, SimDut.LowPass, SimDut.Amplifier] : [SimDut.Cable, SimDut.BandPass, SimDut.LowPass, SimDut.Amplifier, SimDut.Mixer, SimDut.Crystal, SimDut.Inductor, SimDut.Capacitor, .. Bridges];
    /// <summary>Short names for a picture.</summary>
    public static string ShortPart(SimDut p) => p switch { SimDut.Cable => "cable", SimDut.AudioAmplifier => "amp.", SimDut.BandPass => "band-pass", SimDut.LowPass => "low-pass", SimDut.Attenuator => "attenuator", SimDut.Amplifier => "amplifier", SimDut.Mixer => "mixer", SimDut.Crystal => "crystal", SimDut.Inductor => "inductor", SimDut.Capacitor => "capacitor", SimDut.BridgeOpen or SimDut.BridgeShort or SimDut.BridgeLoad or SimDut.BridgeAntenna => "bridge", _ => PartName(p) };
    public static string ShortSource(string c) => c switch { nameof(SimDut.Antenna) => "antenna", nameof(SimDut.Oscillator) => "oscillator", nameof(SimDut.Clock) => "crystal oscillator", nameof(SimDut.SenderQpsk) => "QPSK transmitter", nameof(SimDut.SenderQam) => "QAM transmitter", nameof(SimDut.SenderFsk) => "FSK transmitter", nameof(SimDut.SenderOok) => "remote control", nameof(SimDut.NoiseSource) => "noise source", nameof(SimDut.NoiseSourceOff) => "noise source, off", _ => Label(c) };
    public static string PartName(SimDut p) => p switch { SimDut.Cable => "Only the cable", SimDut.AudioAmplifier => "Small audio amplifier", SimDut.Mixer => "Mixer, oscillator 800 MHz", SimDut.Crystal => "Quartz crystal 12 MHz", SimDut.Inductor => "Inductor 100 nH", SimDut.Capacitor => "Capacitor 10 pF", SimDut.BridgeOpen => "Bridge, open end", SimDut.BridgeShort => "Bridge, short", SimDut.BridgeLoad => "Bridge, 50 Ω load", SimDut.BridgeAntenna => "Bridge, antenna 868 MHz", _ => Array.Find(SimCmu.Names, n => n.Dut == p).Name ?? p.ToString() };
    public static CableLoss[] Losses(string from) => IsAudio(from) ? [CableLoss.Fixed, CableLoss.Table] : [CableLoss.Fixed, CableLoss.Typical, CableLoss.Table];

    // ------------------------------------------------------------------ what it does
    /// <summary>The loss at a frequency in dB, without the part. Outside its frequencies a table keeps the value of its first or last point.</summary>
    public double At(double f) => Kind switch { CableLoss.Typical => SimCmu.Typical(f), CableLoss.Table => F.Length == 0 ? 0 : f <= F[0] ? Db[0] : f >= F[^1] ? Db[^1] : SpectrumAnalysis.Interpolate(F, Db, f), _ => Loss };
    /// <summary>It has more than the loss of a cable: a device under test.</summary>
    [JsonIgnore] public bool IsDevice => Part != SimDut.Cable || Kind == CableLoss.Table && F.Length > 0 || Kind == CableLoss.Fixed && Loss != 0;
    /// <summary>A cable between RF 1 and RF 2 works in both directions, unless there is an amplifier, a mixer or a bridge in it.</summary>
    [JsonIgnore] public bool Both => From is "RF1" or "RF2" && To is "RF1" or "RF2" && Passive.Contains(Part);
    /// <summary>The start of the signal that comes out at this input; null = this cable does not go there.</summary>
    public string? Into(string input) => !On ? null : To == input ? From : Both && From == input ? To : null;
    [JsonIgnore] public string Way => $"{Label(From)} {(Both ? "↔" : "→")} {Label(To)}";
    [JsonIgnore] public string LossText => Kind switch { CableLoss.Typical => "loss of a usual cable", CableLoss.Table => F.Length == 0 ? "no table yet" : Table.Length > 0 ? $"loss {Table}" : "loss of a table", _ => Loss == 0 ? "no loss" : $"{Math.Abs(Loss).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} dB {(Loss < 0 ? "gain" : "loss")}" };
    [JsonIgnore] public string Describe => Part == SimDut.Cable ? LossText : $"{PartName(Part)}{(Kind == CableLoss.Fixed && Loss == 0 ? "" : ", " + LossText)}";
    public VirtualCable Copy() => (VirtualCable)MemberwiseClone();

    // ------------------------------------------------------------------ the list
    /// <summary>What the simulator has when nothing was chosen.</summary>
    public static List<VirtualCable> Start() => [new() { Kind = CableLoss.Typical }, new() { From = "AFOUT", To = "AFIN", Part = SimDut.AudioAmplifier }, new() { From = "AUX2", To = "AUX1" }];
    /// <summary>After a change of the start: the other choices follow when they do not fit any more.</summary>
    public void Fit()
    {
        From ??= "RF3"; To ??= "RF2"; if (!RfOut.Contains(From) && !AfOut.Contains(From) && !IsSource(From)) From = "RF3"; if (!Inputs(From).Contains(To)) To = Inputs(From).Contains("RF2") ? "RF2" : Inputs(From)[0]; if (!Parts(From).Contains(Part)) Part = SimDut.Cable; if (!Losses(From).Contains(Kind)) Kind = CableLoss.Fixed;
        Loss = double.IsFinite(Loss) ? Math.Clamp(Loss, Least, Most) : 0; Table ??= ""; F ??= []; Db ??= []; if (F.Length != Db.Length || F.Concat(Db).Any(v => !double.IsFinite(v)) || F.Zip(F.Skip(1)).Any(p => p.Second <= p.First)) (F, Db, Table) = ([], [], "");
    }
    private IEnumerable<string> Plugs => IsSource(From) ? [To] : [From, To];
    /// <summary>A connector has one cable: the others that use one of these connectors are taken off. Returns them.</summary>
    public static VirtualCable[] Plug(IEnumerable<VirtualCable> l, VirtualCable c) { if (!c.On) return []; VirtualCable[] off = [.. l.Where(q => q != c && q.On && q.Plugs.Intersect(c.Plugs).Any())]; foreach (var q in off) q.On = false; return off; }
    /// <summary>A new cable between two connectors that are still free; when there are none left, one beside the others that is not connected yet.</summary>
    public static VirtualCable Next(IReadOnlyCollection<VirtualCable> l)
    {
        bool Free(string c) => !l.Any(q => q.On && q.Plugs.Contains(c)); foreach (var (from, to) in new[] { ("RF3", "RF2"), ("RF3", "RF4"), ("RF1", "RF4"), ("RF2", "RF4"), ("RF1", "RF2"), ("RF2", "RF1"), ("RF3", "RF1"), ("AFOUT", "AFIN"), ("AUX2", "AUX1"), ("AFOUT", "AUX1"), ("AUX2", "AFIN") }) if (Free(from) && Free(to)) return new() { From = from, To = to }; return new() { On = false };
    }
    /// <summary>Repairs a list of a file.</summary>
    public static List<VirtualCable> Check(List<VirtualCable>? l) { if (l == null) return Start(); l.RemoveAll(c => c == null); foreach (var c in l) c.Fit(); foreach (var c in l) Plug(l, c); return l; }
    /// <summary>The simulated part of the versions before 1.19, as a cable between the connectors in use.</summary>
    public static (List<VirtualCable> Cables, SimDut Device) Before(SimDut part, string output, string input)
    {
        var l = Start(); if (part is SimDut.Radio or SimDut.Tuner) return (l, part); var c = l[0]; if (output != input && RfOut.Contains(output) && RfIn.Contains(input)) (c.From, c.To) = (output, input); var (source, inside) = SimCmu.Split(part);
        if (part == SimDut.Attenuator) (c.Kind, c.Loss) = (CableLoss.Fixed, 20); else if (part == SimDut.Nothing) c.On = false; else if (IsSource(source.ToString())) (c.From, c.Kind, c.Part) = (source.ToString(), CableLoss.Fixed, inside); else c.Part = inside; return (Check(l), SimDut.Cable);
    }
    /// <summary>A step of a wizard has an example in the simulator. When the user has a device of their own at the connectors of the wizard that fits to the step, that one is used in place of the example.</summary>
    public static VirtualCable? ForStep(SimDut step, IEnumerable<VirtualCable> l, string output, string input)
    {
        if (l.FirstOrDefault(q => q.Into(input) != null) is not { } c) return null; string from = c.Into(input)!; bool source = IsSource(from), inside = !source && from == output, curve = c.Part == SimDut.Cable && c.Kind == CableLoss.Table, plain = c.Part == SimDut.Mixer || Bridges.Contains(c.Part); return step switch
        {
            SimDut.Antenna or SimDut.Oscillator or SimDut.Clock => source && !from.StartsWith("Noise") ? c : null, SimDut.NoiseThroughFilter or SimDut.NoiseThroughAmplifier or SimDut.NoiseOffThroughAmplifier => c.IsDevice && !plain ? c : null, SimDut.BandPass or SimDut.Amplifier => inside && c.IsDevice && !plain ? c : null,
            SimDut.Crystal or SimDut.Inductor => inside && (curve && c.IsDevice || c.Part is SimDut.Crystal or SimDut.Inductor or SimDut.Capacitor) ? c : null, SimDut.Mixer or SimDut.BridgeAntenna => inside && c.Part == step ? c : null, _ => null,
        };
    }
}
