// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.App.Wizards;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>The virtual cables of the simulator: the card on the page Connections, and what the measurements and the wizards make of it.</summary>
public static partial class SelfTest
{
    private static async Task Cables(MainWindow w)
    {
        var u = w.Ui; VirtualCable Of(string from, string to, double loss = 0, SimDut part = SimDut.Cable) => new() { From = from, To = to, Loss = loss, Part = part }; void Use(params VirtualCable[] l) { u.VirtualCables = [.. l]; (u.VirtualDevice, u.SimulatedDut) = (SimDut.Cable, -1); w.SimDutChanged(); w.RefreshCards(); }
        void Choose<T>(ComboBox c, T text) { for (int i = 0; i < c.Items.Count; i++) if (c.Items[i].ToString()!.StartsWith(text!.ToString()!)) { c.SelectedIndex = i; return; } throw new InvalidOperationException($"{text} is not in the list"); }
        void Generator(double level, double f = 900e6) { (u.Generator.Output, u.Generator.Frequency, u.Generator.Level, u.Generator.Modulation, u.Generator.AuxOn, u.Generator.Loss, u.Input.Connector, u.Input.Loss) = ("RF3", f, level, Modulation.Off, false, 0, "RF2", 0); u.Sweep.Set(f - 5e6, f + 5e6); w.GeneratorOn(true); w.Changed(); } async Task<double> Peak() { w.Tab = 0; await Task.Delay(100); await Once(w, () => w.Data.Spectrum); return w.Data.Spectrum!.Y.Max(); } async Task<ConnectionsPage> Page() { w.Tab = MainWindow.ConnectTab; await Task.Delay(200); return w.View<ConnectionsPage>(MainWindow.ConnectTab); }
        void Mouse_(UIElement e, RoutedEvent r) => e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = r }); void Click(UIElement e) { Mouse_(e, Mouse.PreviewMouseDownEvent); Mouse_(e, Mouse.MouseDownEvent); }
        try
        {
            await Part("Virtual cables", async () =>
            {
                Use([.. VirtualCable.Start()]); w.Run(false); var p = await Page(); var c = p.Cables; Check("the card is there with the simulator", c.Root.IsVisible && c.Lines.Count == 3 && p.CablesDrawn == 3, $"{c.Lines.Count} cables, {p.CablesDrawn} in the picture"); await Look(w, "pic_cables_start");
                w.Tab = 0; await Task.Delay(200); string text = string.Join("\n", All<TextBlock>(w.UnitCard.Root).Where(t => t.IsVisible).Select(t => t.Text)); Check("the card CMU 200 tells what is connected", text.Contains("RF 3 OUT → RF 2"), w.SimulatedNow().Text); Check("its button goes to this page", ButtonOf(w.UnitCard.Root, "Virtual cables") is { IsVisible: true }); w.UnitCard.Root.BringIntoView(); await Look(w, "pic_cables_unit"); ButtonOf(w.UnitCard.Root, "Virtual cables")?.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(200); Check("and opens it", w.Tab == MainWindow.ConnectTab);
                // the loss of a cable
                Choose(c.Lines[0].Kind, "Value"); Check("a field for the loss", c.Lines[0].Loss.IsVisible && !c.Lines[0].Say.IsVisible); Generator(-10); foreach (double loss in new[] { 0.0, 20, 41.5, -3 }) { p = await Page(); u.VirtualCables[0].Loss = loss; w.SimDutChanged(); double y = await Peak(); Check($"{F(loss)} dB loss", Math.Abs(y - (-10 - loss)) < .5, $"{F(y, "0.00")} dBm with the generator at -10 dBm"); }
                u.VirtualCables[0].Loss = 20; w.SimDutChanged(); u.Input.Loss = 20; w.Changed(); double right = await Peak(); Check("the external loss of the unit corrects it", Math.Abs(right + 10) < .5, $"{F(right, "0.00")} dBm"); u.Input.Loss = 0; w.Changed();
                // another connector
                u.Input.Connector = "RF4"; w.Changed(); double none = await Peak(); Check("nothing at the other input", none < -80 && w.SimulatedNow().Missing && w.SimulatedNow().Text.Contains("Nothing"), $"{F(none, "0.0")} dBm; {w.SimulatedNow().Text}"); p = await Page(); c = p.Cables; Choose(c.Lines[0].To, "RF 4"); double there = await Peak(); Check("a cable to RF 4 IN", Math.Abs(there + 30) < .6 && !w.SimulatedNow().Missing, $"{F(there, "0.00")} dBm; {w.SimulatedNow().Text}");
                // one connector, one cable
                p = await Page(); c = p.Cables; int had = c.Lines.Count; c.Add(); var n = c.Selected!; Check("the plus adds a cable at free connectors", c.Lines.Count == had + 1 && n.On && n.From != "RF3" && n.To != "RF4", n.Way); Choose(c.Lines[^1].From, "RF 3"); Choose(c.Lines[^1].To, "RF 4"); Check("another one on the same connectors is taken off", n.On && !u.VirtualCables[0].On && c.Lines[0].On.IsChecked == false && MainWindow.LastMessage.Contains("RF 3 OUT → RF 4 IN"), MainWindow.LastMessage); await Look(w, "pic_cables_plug");
                c.Lines[0].On.IsChecked = true; c.Lines[0].On.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); await Task.Delay(50); Check("the mark connects it again", u.VirtualCables[0].On && !n.On, string.Join(", ", u.VirtualCables.Select(q => $"{q.Way} {(q.On ? "on" : "off")}")));
                // the selected line
                c.Select(null); Click(c.Lines[1].Box); bool one = c.Selected == u.VirtualCables[1]; Click(c.Lines[1].Box); Check("a second click takes the selection away", one && c.Selected == null); Click(c.Lines[1].Box); c.Lines[1].Box.Focus(); int k = c.Lines.Count; var e = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(w)!, 0, Key.Delete) { RoutedEvent = Keyboard.KeyDownEvent }; if (c.Lines[1].Box.IsFocused) c.Lines[1].Box.RaiseEvent(e); else c.Drop(c.Selected!); Check("the Delete key removes it", c.Lines.Count == k - 1, $"{k} to {c.Lines.Count}");
                while (c.Lines.Count > 0) c.Drop(c.Lines[0].Of); Check("an empty list tells it", p.CablesDrawn == 0 && All<TextBlock>(c.Root).Any(t => t.IsVisible && t.Text.StartsWith("Nothing is connected"))); double quiet = await Peak(); Check("and nothing is measured", quiet < -80, $"{F(quiet, "0.0")} dBm"); w.GeneratorOn(false);
            });
            await Part("Virtual cables with a table", async () =>
            {
                Use(Of("RF3", "RF2")); w.Run(false); var p = await Page(); var c = p.Cables; Choose(c.Lines[0].Kind, "Table"); await Task.Delay(100); Check("the table opens", c.TableOpen && c.Selected == u.VirtualCables[0] && c.Points.IsVisible);
                string s2p = Path.Combine(Path.GetDirectoryName(_report)!, "virtual.s2p"), csv = Path.Combine(Path.GetDirectoryName(_report)!, "virtual.csv"); File.WriteAllText(s2p, "! a filter\n# MHz S DB R 50\n850 -10 0 -40 0 -40 0 -10 0\n880 -20 0 -1 0 -1 0 -20 0\n920 -20 0 -1 0 -1 0 -20 0\n950 -10 0 -40 0 -40 0 -10 0\n"); c.Open(s2p); var q = u.VirtualCables[0]; Check("an S2P file of a filter", q.F.Length == 4 && q.At(900e6) == 1 && q.At(850e6) == 40 && q.Table == "virtual.s2p", q.Describe); Generator(0); double pass = await Peak(); Generator(0, 850e6); double stop = await Peak(); Check("is a filter between the connectors", Math.Abs(pass + 1) < .5 && Math.Abs(stop + 40) < .6, $"{F(pass, "0.00")} dBm at 900 MHz, {F(stop, "0.00")} dBm at 850 MHz");
                File.WriteAllText(s2p, "# MHz S DB R 50\n100 -10 0 18 0 -30 0 -10 0\n1000 -10 0 15 0 -30 0 -10 0\n"); c.Open(s2p); Check("an S2P file of an amplifier is a gain", q.At(100e6) == -18 && q.At(1e9) == -15, $"{F(q.At(100e6))} dB"); p = await Page(); await Look(w, "pic_cables_table"); Check("the scroll bars of the page", Bars(w) is { Count: 0 }, string.Join(", ", Bars(w)));
                var (loss, turned) = CalibrationWindow.LossOf(Trace.Read(s2p).First(t => t.Name.EndsWith("S21"))); Check("the calibration takes the same sign", turned && loss[0] == -18, $"{F(loss[0])} dB"); File.WriteAllText(csv, "Frequency (Hz),Loss (dB)\n1e8,3\n1e9,6\n"); c.Open(csv); Check("a CSV file with a loss stays a loss", q.At(1e8) == 3 && q.At(1e9) == 6, $"{F(q.At(1e8))} and {F(q.At(1e9))} dB"); File.Delete(s2p); File.Delete(csv);
                // what the program already has
                u.Corrections.Add(new() { Name = "Long cable", Connector = "RF2", F = [1e8, 1e9], Loss = [2, 7] }); var m = c.FromMenu(new Button()); var item = m.Items.OfType<MenuItem>().First(i => i.Header.ToString() == "Long cable"); item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Check("an external loss as the table", q.At(1e9) == 7 && q.Table == "Long cable", q.Describe); u.Corrections.RemoveAt(u.Corrections.Count - 1); w.GeneratorOn(false); Choose(c.Lines[0].Kind, "Value"); Check("the table closes", !c.TableOpen);
            });
            await Part("Virtual cables for audio", async () =>
            {
                Use(Of("AFOUT", "AFIN", 6.0206), Of("AUX2", "AUX1", 20)); w.Run(false); w.Tab = 0; await Task.Delay(100); w.Tab = MainWindow.AudioTab; await Task.Delay(200); string told = string.Join("; ", All<TextBlock>(w.UnitCard.Root).Where(t => t.IsVisible).Select(t => t.Text)); Check("the card tells the audio cable here", told.Contains("AF OUT → AF IN") && !told.Contains("RF 2"), w.SimulatedNow().Text); var a = w.Engine; async Task<double> Volts(int n) => await a.Run(m => { m.Unit.AudioOut(0, true, false, 1000, .2); m.Unit.AudioOut(1, true, false, 1000, .2); var r = m.Unit.ReadAudio(n).Rms; m.Unit.AudioOut(0, false, false, 1000, .2); m.Unit.AudioOut(1, false, false, 1000, .2); return r; }); double x = await Volts(0), y = await Volts(1); Check("the loss of each cable", Math.Abs(x - .1) < .002 && Math.Abs(y - .02) < .001, $"{F(x * 1e3, "0.0")} and {F(y * 1e3, "0.0")} mV of 200 mV"); var p = await Page(); Choose(p.Cables.Lines[0].To, "AUX 1"); x = await Volts(0); y = await Volts(1); Check("AF OUT to AUX 1", x < .002 && Math.Abs(y - .1) < .002 && !u.VirtualCables[1].On, $"{F(x * 1e3, "0.0")} and {F(y * 1e3, "0.0")} mV"); await Look(w, "pic_cables_audio"); w.ApplyAudio();
                // a source and an audio cable offer different things
                string Items(ComboBox b) => string.Join(", ", b.Items.Cast<object>().Select(i => i.ToString())); var l = p.Cables.Lines[0]; Check("an audio cable ends at an audio input", Items(l.To).Contains("AF IN") && !Items(l.To).Contains("RF"), Items(l.To)); Choose(l.From, "RF 1"); Check("RF 1 cannot be connected to itself", Items(l.To).Contains("RF 2") && Items(l.To).Contains("RF 4") && !Items(l.To).Contains("RF 1") && !Items(l.To).Contains("AF"), Items(l.To));
            });
            await Part("Virtual cables are stored", async () =>
            {
                Use(Of("RF2", "RF4", 12, SimDut.LowPass), new() { From = "AFOUT", To = "AFIN", Kind = CableLoss.Table, F = [100, 1000], Db = [1, 2], Table = "mine" }); string file = Path.Combine(Path.GetDirectoryName(_report)!, "virtual.json"); u.Write(file); var back = UiState.Read(file); back.Check(); Check("in the settings file", back.CablesStored && string.Join("; ", back.VirtualCables.Select(q => q.Way + q.Describe)) == string.Join("; ", u.VirtualCables.Select(q => q.Way + q.Describe)), string.Join("; ", back.VirtualCables.Select(q => q.Way + " " + q.Describe)));
                foreach (var (part, text) in new[] { (SimDut.Cable, "cable"), (SimDut.BandPass, "filter"), (SimDut.Radio, "radio") }) { var n = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject(); n.Remove("VirtualCables"); n.Remove("VirtualDevice"); n["SimulatedDut"] = (int)part; File.WriteAllText(file, n.ToJsonString()); var old = UiState.Read(file); old.Check(); Check($"a file of an older version: {text}", old.VirtualDevice == (part == SimDut.Radio ? part : SimDut.Cable) && (part != SimDut.BandPass || old.VirtualCables[0].Part == part), $"{old.VirtualDevice}, {string.Join("; ", old.VirtualCables.Select(q => q.Way + " " + q.Describe))}"); u.Write(file); } File.Delete(file);
                // a list that is longer than the window
                (w.Width, w.Height) = (1200, 700); Use([.. Enumerable.Range(0, 9).Select(i => { var q = Of(i % 2 == 0 ? "RF3" : "Antenna", i % 2 == 0 ? "RF2" : "RF4", i); q.On = i < 2; return q; })]); var p = await Page(); await Task.Delay(200); var bad = Bars(w); Check("a long list scrolls with the connectors", bad.Count == 0 && All<ScrollBar>(w).Any(b => b.IsVisible && b.Orientation == Orientation.Vertical) && p.Table.ActualHeight > 100 && p.Cables.Lines.Count == 9, $"{string.Join(", ", bad)} table {F(p.Table.ActualHeight)} high"); await Look(w, "pic_cables_small"); (w.Width, w.Height) = (1560, 960); await Task.Delay(150);
                u.VirtualDevice = SimDut.Radio; w.SimDutChanged(); w.RefreshCards(); await Task.Delay(50); Check("with a radio there is no list", !p.Cables.Lines.Any(l => l.Box.IsVisible) && p.CablesDrawn == 0 && w.SimulatedNow().Text.Contains("radio"), w.SimulatedNow().Text); await Look(w, "pic_cables_radio"); u.VirtualDevice = SimDut.Cable;
                // with the real unit there are no virtual cables
                await w.Disconnect(); u.Connection.Backend = GpibBackend.Visa; w.RefreshCards(); await Task.Delay(50); Check("the card is not there for the real unit", !p.Cables.Root.IsVisible && p.CablesDrawn == 0 && ButtonOf(w.UnitCard.Root, "Virtual cables") is not { IsVisible: true }); u.Connection.Backend = GpibBackend.Simulator; w.RefreshCards(); await w.Connect(); await Task.Delay(200); Check("and it is there again", p.Cables.Root.IsVisible);
            });
            await Part("Virtual cables in the wizards", async () =>
            {
                string table = ""; string Said(Guide g) => All<TextBlock>(g.Window).FirstOrDefault(t => t.IsVisible && t.Text.StartsWith("Simulator: "))?.Text ?? "nothing"; async Task<string> Steps(string key) { var g = Catalog.Start(w, key); await Task.Delay(300); var l = new List<string>(); for (int i = 0; i < g.Steps; i++) { g.Go(i); await Task.Delay(60); if (Said(g) is var t && t != "nothing" && (l.Count == 0 || l[^1] != t)) l.Add(t); if (i == 2) await Look(g.Window, "pic_cables_wizard_" + (u.VirtualCables[0].IsDevice ? "own" : "example")); await g.RunPage(); } table = string.Join("; ", All<ResultTable>(g.Window).Where(t => t.IsVisible).Select(t => t.Csv())).ReplaceLineEndings("; "); g.Window.Close(); await Task.Delay(50); return string.Join(" | ", l); }
                (u.Generator.Output, u.Input.Connector) = ("RF3", "RF2"); Use([.. VirtualCable.Start()]); string plain = await Steps("filter"); Check("without a device: the example of the wizard", plain.Contains("Direct connection") && plain.Contains("Band-pass") && !plain.Contains("your device"), plain); Use(Of("RF3", "RF2", 2, SimDut.LowPass)); string own = await Steps("filter"); Check("with a device: the device of the user", own.Contains("Direct connection") && own.Contains("your device: Low-pass"), own); Note(table.Length > 300 ? table[..300] : table); Check("and its result", table.Contains("Low-pass")); Check("afterwards the cables are back", u.SimulatedDut == -1 && u.VirtualCables[0].Part == SimDut.LowPass, w.SimulatedNow().Text);
            });
            await Part("Choices of the virtual cables", async () =>
            {
                Use([.. VirtualCable.Start()]); w.Run(false); w.GeneratorOn(false); var p = await Page(); var l = p.Cables.Lines; int n = 0; var bad = new List<string>(); void Look_(string what) { if (Wrong(w, p.Cables.Root) is { Length: > 0 } t && bad.Count < 6) bad.Add($"{what}: {t}"); foreach (var q in u.VirtualCables) { var before = (q.From, q.To, q.Part, q.Kind); q.Fit(); if (before != (q.From, q.To, q.Part, q.Kind) && bad.Count < 6) bad.Add($"{what}: {q.Way} did not fit"); } var on = u.VirtualCables.Where(q => q.On).SelectMany(q => VirtualCable.IsSource(q.From) ? [q.To] : new[] { q.From, q.To }).ToList(); if (on.Distinct().Count() != on.Count && bad.Count < 6) bad.Add($"{what}: two cables on one connector"); }
                var a = l[0]; for (int i = 0; i < a.From.Items.Count; i++) { a.From.SelectedIndex = i; for (int j = 0; j < a.To.Items.Count; j++) { a.To.SelectedIndex = j; for (int k = 0; k < a.Kind.Items.Count; k++) { a.Kind.SelectedIndex = k; n++; Look_($"{a.From.SelectedItem} to {a.To.SelectedItem}, {a.Kind.SelectedItem}"); } } for (int k = 0; k < a.Through.Items.Count; k++) { a.Through.SelectedIndex = k; n++; Look_($"{a.From.SelectedItem} through {a.Through.SelectedItem}"); } } Check("every choice of a cable", bad.Count == 0 && n > 50, bad.Count > 0 ? string.Join(" || ", bad) : $"{n} choices"); await Task.CompletedTask;
            });
        }
        finally { u.VirtualCables = VirtualCable.Start(); (u.VirtualDevice, u.SimulatedDut) = (SimDut.Cable, 0); w.SimDutChanged(); w.GeneratorOn(false); w.Tab = 0; w.RefreshCards(); }
    }
}
