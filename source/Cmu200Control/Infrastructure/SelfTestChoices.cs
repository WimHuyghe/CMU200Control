// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Stopwatch = System.Diagnostics.Stopwatch;
using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.App.Wizards;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>Goes through the drop-down lists of all pages and wizards: no combination may leave an empty list or settings that do not fit together.</summary>
public static partial class SelfTest
{
    private static string Shown(ComboBox c) => c.SelectedItem?.ToString() ?? "–"; private static string Of(ComboBox c) => (c.ToolTip as string ?? "?").Split('\n', '.')[0];
    /// <summary>The lists that the user can change now. Not those that start something: another device in the simulator, the reference oscillator.</summary>
    private static ComboBox[] Lists(DependencyObject o) => [.. All<ComboBox>(o).Where(c => c.IsVisible && c.IsEnabled && !c.IsEditable && c.Items.Count > 1 && !Of(c).StartsWith("What is connected to the simulator") && !Of(c).StartsWith("The reference oscillator"))];
    /// <summary>What is wrong with the present choices; empty = nothing.</summary>
    private static string Wrong(MainWindow w, DependencyObject o)
    {
        var bad = All<ComboBox>(o).Where(c => c.IsVisible && !c.IsEditable && c.SelectedIndex < 0).Select(c => $"no choice at \"{Of(c)}\" ({c.Items.Count} items)").ToList(); if (w.Ui.Suit(w.Info) is { Length: > 0 } t) bad.Add("does not fit: " + t); return string.Join("; ", bad);
    }
    /// <summary>Every choice of every list, and with each of them every choice of all other lists.</summary>
    private static (int One, int Two, List<string> Bad) Crawl(MainWindow w, DependencyObject o, double seconds)
    {
        var clock = Stopwatch.StartNew(); var bad = new List<string>(); int one = 0, two = 0; var all = Lists(o); void Look(string what) { if (Wrong(w, o) is { Length: > 0 } t && bad.Count < 8) bad.Add($"{what}: {t}"); }
        bool Set(ComboBox c, int i) { if (!c.IsVisible || !c.IsEnabled || i >= c.Items.Count) return false; if (c.SelectedIndex != i) c.SelectedIndex = i; return true; } void Back(ComboBox c, string text) { for (int i = 0; i < c.Items.Count; i++) if (c.Items[i].ToString() == text) { Set(c, i); return; } }
        foreach (var c in all) { string was = Shown(c); for (int i = 0; i < c.Items.Count; i++) { if (!Set(c, i)) break; one++; Look($"{Of(c)} = {Shown(c)}"); } Back(c, was); }
        // the pairs; when there are too many for the time, evenly spread over all of them
        var pairs = new List<(ComboBox A, int I, ComboBox B)>(); foreach (var a in all) for (int i = 0; i < a.Items.Count; i++) foreach (var b in all) if (a != b) pairs.Add((a, i, b)); int step = 1; var order = Enumerable.Range(0, pairs.Count).OrderBy(k => (k * 7919L) % Math.Max(1, pairs.Count)).ToArray();
        for (int k = 0; k < order.Length && clock.Elapsed.TotalSeconds < seconds; k += step) { var (a, i, b) = pairs[order[k]]; string wasA = Shown(a), wasB = Shown(b); if (!Set(a, i)) continue; for (int j = 0; j < b.Items.Count; j++) { if (!Set(b, j)) break; two++; Look($"{Of(a)} = {Shown(a)} and {Of(b)} = {Shown(b)}"); } Back(b, wasB); Back(a, wasA); }
        return (one, two, bad);
    }
    private static async Task ChoiceParts(MainWindow w)
    {
        var old = w.Confirm;
        foreach (var (name, tabs) in new (string, int[])[] { ("Choices of Spectrum, Time and Signal", [0, 1, 2]), ("Choices of Power and Response", [3, 4]), ("Choices of Audio", [MainWindow.AudioTab]), ("Choices of the generators and connections", [6, 7, MainWindow.ConnectTab]) }) await Part(name, async () =>
        {
            Connected(w, SimDut.Cable); w.Run(false); w.GeneratorOn(false); w.Confirm = _ => true; try
            {
                foreach (int tab in tabs) foreach (string input in tab is 2 or 3 or 4 ? new[] { "RF2", "RF4" } : ["RF2"])
                {
                    w.Ui.Input.Connector = input; w.Tab = tab; await Task.Delay(250); w.Changed(); if (w.Page == null) continue; var (one, two, bad) = Crawl(w, w, 9); Check($"{w.Page.GetType().Name.Replace("Page", "")} with {input}: every choice alone and in pairs", bad.Count == 0 && one > 0, bad.Count > 0 ? string.Join(" || ", bad) : $"{one} choices, {two} pairs"); await Task.Delay(50);
                }
            }
            finally { w.Confirm = old; w.Ui.Input.Connector = "RF2"; w.Run(false); w.GeneratorOn(false); w.Changed(); w.Tab = 0; }
        });
        await Part("Choices of the wizards", async () =>
        {
            Connected(w, SimDut.Cable); w.Run(false); w.Confirm = _ => true; try
            {
                foreach (var e in Catalog.For(w)) { var z = Catalog.Start(w, e.Key); await Task.Delay(300); var (one, two, bad) = Crawl(w, z.Window, 4); var lists = Lists(z.Window); string from = w.Ui.Generator.Output, to = w.Ui.Input.Connector; Check($"{e.Key}: every choice alone and in pairs", bad.Count == 0, bad.Count > 0 ? string.Join(" || ", bad) : $"{one} choices, {two} pairs, {from} to {to}"); z.Window.Close(); await Task.Delay(50); }
                // the device is between two connectors: the list of one of them leaves out the other
                w.Ui.Generator.Output = "RF1"; w.Ui.Input.Connector = "RF2"; var f = Catalog.Start(w, "filter"); await Task.Delay(300); string Items(string start) => string.Join(", ", All<ComboBox>(f.Window).First(c => c.IsVisible && Of(c).StartsWith(start)).Items.Cast<object>().Select(i => i.ToString())); string outs = Items("The output"), ins = Items("The input"); Check("a wizard offers two different connectors", outs == "RF 1, RF 3 OUT" && ins == "RF 2, RF 4 IN", $"{outs} and {ins}"); f.Window.Close();
            }
            finally { w.Confirm = old; (w.Ui.Generator.Output, w.Ui.Input.Connector) = ("RF3", "RF2"); w.Changed(); }
        });
        await Part("Choices that depend on others", async () =>
        {
            Connected(w, SimDut.Cable); w.Run(false); w.GeneratorOn(false); var u = w.Ui; w.Confirm = _ => true; ComboBox Box(string tip) => All<ComboBox>(w).First(c => c.IsVisible && ((c.ToolTip as string) ?? "").StartsWith(tip)); string Items(string tip) => string.Join(", ", Box(tip).Items.Cast<object>().Select(i => i.ToString())); async Task Go(int tab) { w.Tab = tab; await Task.Delay(300); w.Changed(); } try
            {
                // power meter
                await Go(3); (u.PowerBurst, u.Power.Frequency, u.Power.Bandwidth, u.Power.Mode) = (false, 1e9, 2e6, PowerMode.Wideband); w.Changed(); string mode = Items("Selective: only"); u.Input.Connector = "RF4"; w.Changed(); Check("RF 4 IN: no wideband power meter", mode.Contains("Wideband") && !Items("Selective: only").Contains("Wideband") && u.Power.Mode == PowerMode.Selective && MainWindow.LastMessage.Contains("RF 4 IN"), MainWindow.LastMessage);
                string trig = Items("What starts a measurement"); u.Input.Connector = "RF2"; w.Changed(); Check("and no trigger on the power of everything", !trig.Contains("wideband") && Items("What starts a measurement").Contains("wideband"), trig); Box("Selective: only").SelectedIndex = 2; Check("with the frequency counter at most 1 MHz", u.Power.Mode == PowerMode.Tracking && u.Power.Bandwidth == 1e6 && Items("Bandwidth of the filter").EndsWith("1 MHz"), Items("Bandwidth of the filter")); u.Power.Frequency = 3e5; w.Changed(); Check("the filter is not wider than the frequency", u.Power.Bandwidth == 2e5 && Items("Bandwidth of the filter").EndsWith("200 kHz"), MainWindow.LastMessage); (u.Power.Mode, u.Power.Frequency, u.Power.Bandwidth) = (PowerMode.Selective, 1e9, 1e6);
                // records
                await Go(2); u.Signal.Filter = "NYQ F2M"; u.Signal.Center = 5e5; w.Changed(); Check("a record does not go past 0 Hz", u.Signal.IqFilter.Bandwidth == 1e6 && Items("Bandwidth of the record").Contains("1 MHz flat") && !Items("Bandwidth of the record").Contains("2 MHz"), MainWindow.LastMessage); u.Signal.Center = 1e9; w.Changed(); Check("and is wide again at 1 GHz", Items("Bandwidth of the record").Contains("2 MHz flat")); await Look(w, "pic_choice_signal"); u.Signal.Filter = "NYQ F2M";
                // response
                await Go(4); u.Response.Job = ResponseJob.Transmission; (u.Response.Factor, u.Response.Offset, u.Response.Start, u.Response.Stop, u.Response.Points) = (2, 0, 1e8, 1e9, 41); w.Changed(); await Task.Delay(100); string shows = Items("What the curve shows"); w.Single(); await Wait(() => !w.Running && w.Data.Response?.Complete == true, 20000); await Task.Delay(300); var p = w.View<ResponsePage>(4); p.Low.Go(0); string table = p.Low.Csv!(); Check("a harmonic is no gain and has no pass band", shows == "2nd harmonic, Level" && table.Contains("Highest 2nd harmonic") && !table.Contains("Bandwidth") && p.Plot.Curves[0].AxisTitle == "2nd harmonic", $"{shows}; {table.Split('\n').ElementAtOrDefault(1)?.Trim()}"); await Look(w, "pic_choice_harmonic");
                Box("Transmission: gain").SelectedIndex = 1; await Task.Delay(200); Check("a reflection has no other receiver frequency", Choices.Same(u.Response) && !All<ComboBox>(w).Any(c => c.IsVisible && Of(c).StartsWith("Where the receiver")), $"× {u.Response.Factor} + {u.Response.Offset}"); Box("Transmission: gain").SelectedIndex = 0;
                (u.Generator.Output, u.Input.Connector) = ("RF2", "RF2"); w.Changed(); w.Single(); await Wait(() => !w.Running, 5000); await Task.Delay(300); Check("one connector for both is refused", MainWindow.LastMessage.Contains("two different connectors"), MainWindow.LastMessage); (u.Generator.Output, u.Input.Connector) = ("RF3", "RF2"); w.Changed(); string ins = Items("Connector with the signal that is measured"); u.Generator.Output = "RF1"; w.ApplyGenerator(); w.Changed(); Check("the lists leave out the other connector", ins == "RF 1, RF 2, RF 4 IN" && Items("Connector with the signal that is measured") == "RF 2, RF 4 IN", Items("Connector with the signal that is measured")); u.Generator.Output = "RF3";
                // calculated curves
                await Go(0); var maths = u.Maths.ToArray(); var spare = new Cmu200.Core.Data.Trace { Name = "Stored one", X = [1e8, 2e8], Y = [-10, -20], Color = "#F2A33A" }; w.Traces.Add(spare); u.Maths.Clear(); u.Maths.Add(new() { Name = "Sum", A = "live", B = "Stored one" }); u.Maths.Add(new() { Name = "Old", A = "gone", B = "" }); var mw = MathsWindow.Make(w); mw.Show(); await Task.Delay(300); ComboBox In(string tip) => All<ComboBox>(mw).First(c => ((c.ToolTip as string) ?? "").StartsWith(tip)); string Are(string tip) => string.Join(", ", In(tip).Items.Cast<object>().Select(i => i.ToString())); string a1 = Are("The first curve"), b1 = Are("The second curve"); bool calc = In("Sum and difference").IsVisible; await Look(mw, "pic_choice_maths"); In("The second curve").SelectedIndex = 0; await Task.Delay(100); bool none = In("Sum and difference").IsVisible; var mt = All<ResultTable>(mw).First(); mt.Click(1, 1); await Task.Delay(200); Check("a curve is not calculated with itself", !a1.Contains("Stored one") && a1.Contains("Live") && b1.Contains("Stored one") && !b1.Contains("Live spectrum") && calc && !none, $"A: {a1}; B: {b1}"); Check("a curve that is gone stays visible in the list", In("The first curve").SelectedIndex >= 0 && Shown(In("The first curve")).Contains("gone"), Are("The first curve")); mw.Close(); w.Traces.Remove(spare); u.Maths.Clear(); u.Maths.AddRange(maths);
                // generator
                await Go(6); var g = u.Generator; (g.Modulation, g.FmDeviation, g.FmFrequency, g.ModFilter) = (Modulation.Fm, 5000, 1000, 1); w.ApplyGenerator(); string narrow = Items("Filter of the modulator"); g.FmDeviation = 5e4; w.ApplyGenerator(); string normal = Items("Filter of the modulator"); int now = g.ModFilter; g.FmDeviation = 3e5; w.ApplyGenerator(); Check("the filter of the modulator is wide enough", narrow.Contains("30 kHz, Off") && normal == "300 kHz (normal), Off: broadband" && now == 0 && g.ModFilter == 2 && Box("Filter of the modulator").Items.Count == 1, MainWindow.LastMessage); await Look(w, "pic_choice_generator"); (g.Modulation, g.FmDeviation, g.ModFilter) = (Modulation.Off, 5000, 0); w.ApplyGenerator();
                // audio
                if (w.HasAudioTab) { await Go(MainWindow.AudioTab); var a = u.Audio; a.Mode = AudioMode.Values; a.Ch[0].In.Dc = a.Ch[1].In.Dc = false; w.RefreshAll(); w.Changed(); string values = Items("What the plot shows"); a.Ch[0].In.Dc = a.Ch[1].In.Dc = true; w.RefreshAll(); w.Changed(); Check("DC voltage only with the coupling DC", !values.Contains("DC voltage") && Items("What the plot shows").Contains("DC voltage"), values); a.Ch[0].In.Dc = a.Ch[1].In.Dc = false; foreach (var c in a.Ch) (c.In.Filter, c.In.Weighting) = (7, "CCI"); await Look(w, "pic_choice_audio_values"); bool weigh = All<ComboBox>(w).Any(c => c.IsVisible && Of(c).StartsWith("A curve that")); a.Mode = AudioMode.Sweep; (a.Sweep.Kind, a.Sweep.Start, a.Sweep.Stop) = (AudioSweepKind.Frequency, 20, 20000); w.RefreshAll(); w.Changed(); string bands = Items("Band-pass filter"), gain = Items("What the plot shows"); var used = u.Setup().Audio; Check("a frequency response is not weighted and not cut off", weigh && !All<ComboBox>(w).Any(c => c.IsVisible && Of(c).StartsWith("A curve that")) && !bands.Contains("300 Hz") && used.Ch[0].In is { Filter: 16, Weighting: "OFF" } && a.Ch[0].In is { Filter: 7, Weighting: "CCI" }, bands); await Look(w, "pic_choice_audio_sweep"); a.Sweep.Kind = AudioSweepKind.RfLevel; w.RefreshAll(); w.Changed(); Check("against the RF level there is no gain", gain.StartsWith("Gain") && !Items("What the plot shows").Contains("Gain") && Items("Band-pass filter").Contains("300 Hz to 3 kHz") && u.Setup().Audio.Ch[0].In.Weighting == "CCI", Items("What the plot shows")); a.Mode = AudioMode.Multitone; foreach (var c in a.Ch) c.Reference = 3; w.RefreshAll(); w.Changed(); string tones = Items("What the results are"); foreach (var c in a.Ch) c.Tones[2].On = false; w.Changed(); Check("a tone that is off is no reference", tones.Contains("Tone 3") && !Items("What the results are").Contains("Tone 3,") && a.Ch[0].Reference == -1, MainWindow.LastMessage); foreach (var c in a.Ch) { c.Tones[2].On = true; (c.In.Filter, c.In.Weighting) = (16, "OFF"); } a.Sweep.Kind = AudioSweepKind.Frequency; a.Mode = AudioMode.Values; }
            }
            finally { w.Confirm = old; (u.Response.Factor, u.Response.Offset) = (1, 0); w.Data.Response = null; (u.Generator.Output, u.Input.Connector) = ("RF3", "RF2"); w.GeneratorOn(false); w.RefreshAll(); w.Changed(); w.Tab = 0; }
        });
    }
}
