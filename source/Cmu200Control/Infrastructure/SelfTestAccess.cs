// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Cmu200.App.Controls;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>The parts of the self test for the trigger, the clock and the hard disk (simulator or real unit), and for the operation of the lists, plots and messages.</summary>
public static partial class SelfTest
{
    private static async Task Access(MainWindow w, bool real)
    {
        var u = w.Ui;
        // on the real unit: pulses of 2 Hz at AUX 3 pin 8, and a cable from RF 3 to RF 4. When the file report.off appears the pulses must be switched off, and the file deleted; the same with report.on
        if (!real || _only.Contains("Trigger", StringComparison.OrdinalIgnoreCase)) await Part("Trigger", async () =>
        {
            async Task Pulses(bool on) { if (!real) { SimCmu.External = on ? .25 : double.PositiveInfinity; return; } string f = _report + (on ? ".on" : ".off"); File.WriteAllText(f, ""); await Wait(() => !File.Exists(f), 15000); Check(on ? "pulses are on" : "pulses are off", !File.Exists(f)); }
            (double e, double gives, double patience) = (SimCmu.External, SimCmu.GivesUp, Cmu.TriggerPatience); var all = new[] { u.Sweep.Trigger, u.Signal.Trigger, u.Power.Trigger, u.Response.Trigger }; string input = u.Input.Connector; try
            {
                if (real) u.Input.Connector = "RF4"; (u.Generator.Output, u.Generator.Frequency, u.Generator.Level, u.Generator.Modulation) = ("RF3", 1e9, -20, Modulation.Off); w.ApplyGenerator(); w.GeneratorOn(true); u.Sweep.Set(990e6, 1010e6); (u.Signal.Center, u.Signal.Samples, u.Power.Frequency, u.Power.Averages) = (1e9, 2048, 1e9, 1); (u.Response.Start, u.Response.Stop, u.Response.Points, u.Response.Level, u.Response.Family) = (9.9e8, 1.01e9, 3, -20, false); w.RefreshAll(); await Task.Delay(500); await Pulses(true); foreach (var t in all) (t.Source, t.Pin, t.Falling, t.Quiet) = (TriggerKind.External, 8, false, 0);
                object? Newest(int tab) => tab switch { 0 => w.Data.Spectrum, 2 => w.Data.Signal, 3 => u.PowerBurst ? w.Data.Burst : w.Data.Readings.LastOrDefault(), _ => w.Data.Response is { Complete: true } r ? r : null };
                double Level(int tab, PowerMode? mode) => tab switch { 0 => w.Data.Y.Length > 0 ? w.Data.Y.Max() : double.NaN, 2 => w.Data.Signal?.Average ?? double.NaN, 3 when mode != null => w.Data.Readings.LastOrDefault()?.Dbm ?? double.NaN, 3 => w.Data.Burst?.Dbm.Average() ?? double.NaN, _ => w.Data.Response?.Dbm.Max() ?? double.NaN };
                async Task<(int N, double[] Gaps)> Count(int tab, double seconds) { var at = new List<double>(); var clock = Stopwatch.StartNew(); object? last = Newest(tab); w.Run(true); while (clock.Elapsed.TotalSeconds < seconds) { await Task.Delay(8); var now = Newest(tab); if (now != null && !Equals(now, last)) { at.Add(clock.Elapsed.TotalSeconds); last = now; } } w.Run(false); await w.Engine.Run(m => 0); await Task.Delay(150); /* the last reading of this mode may still come */ return (at.Count, [.. at.Zip(at.Skip(1), (a, b) => b - a)]); }
                foreach (var (tab, mode, name) in new (int, PowerMode?, string)[] { (0, null, "spectrum"), (2, null, "I/Q record"), (3, PowerMode.Selective, "power, selective"), (3, PowerMode.Wideband, "power, wideband"), (3, PowerMode.Tracking, "power with frequency"), (3, null, "power against time"), (4, null, "response") })
                {
                    w.Tab = tab; if (tab == 3) (u.PowerBurst, u.Power.Mode) = (mode == null, mode ?? u.Power.Mode); foreach (var t in all) t.Source = TriggerKind.Free; w.RefreshAll(); w.Changed(); var first = Newest(tab); w.Run(true); await Wait(() => Newest(tab) is { } q && !Equals(q, first), 8000); w.Run(false); await w.Engine.Run(m => 0); double free1 = Level(tab, mode); foreach (var t in all) t.Source = TriggerKind.External; w.RefreshAll(); w.Changed(); var (n, gaps) = await Count(tab, real ? 5 : 3); double usual = gaps.Length == 0 ? double.NaN : gaps.Order().ElementAt(gaps.Length / 2), rest = usual / .5; bool steady = !real || Math.Abs(rest - Math.Round(rest)) < .16 && rest > .8;
                    Check(name + " follows the trigger", n >= 2 && steady, $"{n} in {(real ? 5 : 3)} s, usually {F(usual * 1e3, "0")} ms apart"); double with = Level(tab, mode); Check(name + " gives the same level as free running", Math.Abs(with - free1) < 3 || double.IsNaN(with) && double.IsNaN(free1) && mode == PowerMode.Wideband, $"{F(with)} and {F(free1)} dBm");
                }
                // without pulses nothing may be measured, also after the unit itself has given up (after about 10 s); the reason is at the top of the window, and Stop works at once
                if (!real) (SimCmu.GivesUp, Cmu.TriggerPatience) = (.3, .25); await Pulses(false); foreach (int tab in new[] { 3, 2, 0, 4 }) { w.Tab = tab; u.PowerBurst = tab == 3; w.RefreshAll(); w.Changed(); await Task.Delay(300); var last = Newest(tab); w.Run(true); bool told = false; var clock = Stopwatch.StartNew(); while (clock.Elapsed.TotalSeconds < (!real ? 1.6 : tab == 3 ? 13 : 3.5)) { await Task.Delay(40); told |= w.ProgressBox.IsVisible && w.ProgressText.Contains("Waiting for the trigger"); } bool none = Equals(Newest(tab), last) && w.Running; clock.Restart(); w.Run(false); await w.Engine.Run(m => m.Unit.Info.Serial); Check($"page {MainWindow.TabNames[tab]} waits without a trigger", none && told && clock.ElapsedMilliseconds < 1800 && !w.ProgressBox.IsVisible, $"told {told}, nothing measured {none}, stopped after {clock.ElapsedMilliseconds} ms"); }
                w.Tab = 0; w.Changed(); w.Run(true); await Task.Delay(700); var before = w.Data.Spectrum; await Pulses(true); await Wait(() => !ReferenceEquals(w.Data.Spectrum, before), 6000); Check("the first pulse starts it", !ReferenceEquals(w.Data.Spectrum, before) && w.Running); w.Run(false);
                Check("a wizard does not wait for a trigger", !u.Setup().Sweep.Trigger.On && !u.Setup().Response.Trigger.On && u.Setup(true).Sweep.Trigger.On);
            }
            finally { foreach (var t in all) t.Source = TriggerKind.Free; (SimCmu.External, SimCmu.GivesUp, Cmu.TriggerPatience) = (e, gives, patience); u.PowerBurst = false; u.Power.Mode = PowerMode.Selective; u.Response.Points = 201; }
            w.Tab = 0; w.Changed(); var free = Stopwatch.StartNew(); await Once(w, () => w.Data.Spectrum); Check("free running again", free.ElapsedMilliseconds < 3000 && await w.Engine.Run(m => m.Unit.Q("TRIG:SOUR?")) == "IMM", $"{free.ElapsedMilliseconds} ms"); w.GeneratorOn(false); u.Input.Connector = input; w.RefreshAll();
        });
        if (!real || _only.Contains("Clock", StringComparison.OrdinalIgnoreCase)) await Part("Clock", async () =>
        {
            w.Tab = MainWindow.UnitTab; var v = w.View<UnitPage>(MainWindow.UnitTab); v.View(0); await Wait(() => !double.IsNaN(v.ClockOff), 5000); Note("before: " + v.ClockText); await v.SetClock(); Check("the clock has the time of the computer", Math.Abs(v.ClockOff) <= 1.5, v.ClockText); double off = await w.Engine.Run(m => (m.Unit.Now() - DateTime.Now).TotalSeconds); Check("the unit tells the same", Math.Abs(off) <= 2, $"{F(off, "0.0")} s"); if (!real) GpibFactory.Simulator.ClockOff = TimeSpan.FromMinutes(14);
        });
        if (!real || _only.Contains("Hard disk", StringComparison.OrdinalIgnoreCase)) await Part("Hard disk", async () =>
        {
            w.Tab = MainWindow.UnitTab; var v = w.View<UnitPage>(MainWindow.UnitTab); var d = v.Disk; v.View(4); await Wait(() => !d.Reading && d.List.Rows == d.Files.Count && (d.Files.Count > 0 || real), 6000); await Task.Delay(500); Note($"{d.Folder}: {d.Files.Count} entries"); string was = await w.Engine.Run(m => m.Unit.Folder()); const string own = "CMUTEST"; Check("the folder of the user data opens", await d.Open(@"\USERDATA") && d.Files.Count > 0, string.Join(" ", d.Files.Select(f => f.Name))); await Wait(() => !d.Reading, 5000); string[] there = [.. d.Files.Select(f => f.Name)]; if (there.Contains(own)) { Check("the test folder is free", false); return; }
            string dir = Path.Combine(AppPaths.DataDir, "disk"), back = Path.Combine(dir, "back"); Directory.CreateDirectory(back); var r = new Random(1); byte[] small = [.. "a text\r\nof two lines\r\n#1x\n"u8], big = new byte[70000]; r.NextBytes(big); string f1 = Path.Combine(dir, "small.txt"), f2 = Path.Combine(dir, "A long name of a picture.bitmap"), f3 = Path.Combine(dir, "A long name of another one.bitmap"); File.WriteAllBytes(f1, small); File.WriteAllBytes(f2, big); File.WriteAllBytes(f3, [.. big.Reverse()]); var ask = w.Confirm; var asked = new List<string>(); w.Confirm = t => { asked.Add(t); return true; }; try
            {
                Check("new folder", await d.MakeFolder(own) && await d.Open($@"\USERDATA\{own}") && d.Files.Count == 0, d.Folder); var time = Stopwatch.StartNew(); Check("copy to the unit", await d.Put([f1, f2, f3]) && d.Files.Count == 3 && asked.Count == 0, $"{string.Join(" ", d.Files.Select(f => f.Name + " " + UnitDisk.Size(f.Size)))}, {time.ElapsedMilliseconds} ms; {MainWindow.LastMessage}"); await Wait(() => d.Files.All(f => f.Size >= 0), 5000); time.Restart(); bool got = await d.Get([.. d.Files], back); byte[] B(int i) => File.ReadAllBytes(Path.Combine(back, d.Files[i].Name)); Check("copy to the computer gives the same bytes", got && d.Files.Count == 3 && B(2).SequenceEqual(small) && B(0).SequenceEqual(big) && B(1).SequenceEqual(big.Reverse()), $"{time.ElapsedMilliseconds} ms");
                Check("replacing asks first", await d.Put([f1]) && asked.Count == 1 && asked[0].Contains("replaced"), asked.LastOrDefault()?.Replace("\n", " ") ?? ""); w.Confirm = _ => false; Check("a no keeps the files", !await d.Delete([.. d.Files]) && d.Files.Count == 3); w.Confirm = _ => true; await Task.Delay(300); PlotKit.SavePng(HelpShots.Render(w), Path.Combine(Path.GetDirectoryName(_report)!, "disk.png"));
            }
            finally { w.Confirm = _ => true; if (d.Folder.EndsWith(own)) { if (d.Files.Count > 0) await d.Delete([.. d.Files]); Check("the files are deleted", d.Files.Count == 0); await d.Open(@"\USERDATA"); if (d.Files.FirstOrDefault(f => f.Name == own) is { } folder) await d.Delete([folder]); } w.Confirm = ask; }
            Check("the disk is as before", d.Files.Select(f => f.Name).SequenceEqual(there), string.Join(" ", d.Files.Select(f => f.Name))); Check("the unit has its own folder again", await w.Engine.Run(m => m.Unit.Folder()) == was, was); Check("no error is left", await w.Engine.Run(m => m.Unit.QB("SYST:ERR?")) is var err && err.StartsWith('0'), err); v.View(0);
        });
        if (!real || _only.Contains("Persistence", StringComparison.OrdinalIgnoreCase)) await Part("Persistence", async () =>
        {
            var p = w.View<SpectrumPage>(0); w.Tab = 0; string input = u.Input.Connector; if (real) { u.Input.Connector = "RF2"; w.GeneratorOn(false); u.Sweep.Set(2.35e9, 2.45e9); } else { w.GeneratorOn(true); u.Generator.Frequency = 1e9; w.ApplyGenerator(); u.Sweep.Set(990e6, 1010e6); } u.Averages = 50; u.Persistence = true; w.RefreshAll(); w.Changed(); w.Run(true); await Wait(() => w.Data.Stats.Count >= 55, 40000); Check("persistence follows the statistics", w.Data.Persistence.Traces == 50 && w.Data.Stats.Used == 50, $"{w.Data.Persistence.Traces} of {w.Data.Stats.Count} spectra"); await Task.Delay(200); w.Run(false); await Task.Delay(300); PlotKit.SavePng(HelpShots.Render(w), Path.Combine(Path.GetDirectoryName(_report)!, "persistence.png"));
            if (!real) { double low = p.Plot.VisibleY.Low; w.GeneratorOn(false); await Task.Delay(300); w.Run(true); int n = w.Data.Stats.Count; await Wait(() => w.Data.Stats.Count > n + 8, 8000); w.Run(false); await Task.Delay(300); Check("the scale also shows what is only in the persistence", w.Data.Y.Max() < -60 && p.Plot.VisibleY.High > -30, $"now at most {F(w.Data.Y.Max())} dBm, scale up to {F(p.Plot.VisibleY.High)} dBm"); u.Persistence = false; w.Touch(); await Task.Delay(300); Check("without it the scale fits the curve", p.Plot.VisibleY.High < -40, $"{F(p.Plot.VisibleY.High)} dBm"); }
            (u.Persistence, u.Averages, u.Input.Connector) = (false, 0, input); w.RefreshAll();
        });
    }

    private static MouseWheelEventArgs Wheel(int delta) => new(Mouse.PrimaryDevice, 0, delta) { RoutedEvent = UIElement.PreviewMouseWheelEvent };
    private static async Task Operation(MainWindow w)
    {
        var u = w.Ui;
        await Part("Time window", async () =>
        {
            w.Tab = 1; var t = w.View<TimePage>(1); w.GeneratorOn(true); u.Sweep.Set(995e6, 1005e6); (u.HistoryTime, u.TimeShown, u.HistoryEvery) = (600, 0, 0); (u.MapLo, u.MapHi) = (double.NaN, double.NaN); w.Data.ClearHistory(); w.RefreshAll(); w.Changed(); w.Run(true); await Wait(() => w.Data.History.Count > 20, 15000); await Task.Delay(300); var m = t.Map.Shown!; double Span(MapPlot.Data d) => (d.Shown!.Value.Hi - d.Shown.Value.Lo) * 86400; Check("the axis has its whole length from the start", Math.Abs(Span(m) - 10) < .1, $"{F(Span(m))} s with {w.Data.History.Count} spectra");
            // what is finished does not change any more, and the picture moves by whole columns
            u.TimeShown = 10; w.RefreshAll(); await Wait(() => w.Data.History.Count > 0 && (w.Data.History[^1].Time - w.Data.History[0].Time).TotalSeconds > 11, 15000); await Task.Delay(200); var a = t.Map.Shown!; await Task.Delay(1500); var b = t.Map.Shown!; w.Run(false); int n = a.Z.GetLength(1), rows = a.Z.GetLength(0); double dt = (a.X1 - a.X0) / (n - 1), move = (b.X0 - a.X0) / dt; int k = (int)Math.Round(move); int bad = 0; if (b.Z.GetLength(1) == n && b.Z.GetLength(0) == rows && k > 0 && k < n) for (int c = k; c < n - 1; c++) for (int r = 0; r < rows; r++) if (!a.Z[r, c].Equals(b.Z[r, c - k])) { bad++; break; }
            Check("the waterfall moves evenly", k > 0 && k < n && Math.Abs(move - k) < .02 && bad == 0 && b.Z.GetLength(1) == n, $"{n} columns, moved by {F(move)}, {bad} columns changed"); Check("both plots show the same time", Math.Abs(t.Trend.VisibleX.Right - b.Shown!.Value.Hi) * 86400 < .2 && Math.Abs(Span(b) - 10) < .1, $"{F((t.Trend.VisibleX.Right - b.Shown.Value.Hi) * 86400, "0.000")} s");
            int all = w.Data.History.Count; u.HistoryTime = 5; w.Data.Forget(); int five = w.Data.History.Count; Check("the memory keeps a time", five < all && (w.Data.History[^1].Time - w.Data.History[0].Time).TotalSeconds <= 5.01 && u.Follows.All(f => f.Values.Count == five), $"{all} → {five} spectra; about {F(w.Data.SpectraIn(5), "0")} expected"); (u.HistoryTime, u.HistoryMax) = (0, 10); w.Data.Forget(); Check("or a number of spectra", w.Data.History.Count == 10); (u.HistoryTime, u.HistoryMax, u.TimeShown) = (600, 500, 0);
            // one fixed limit of the colors, the other one follows the data
            u.MapLo = -100; w.RefreshAll(); w.Touch(); await Task.Delay(500); var one = t.Map.Range; u.MapHi = 7; w.RefreshAll(); w.Touch(); await Task.Delay(500); var two = t.Map.Range; Check("a pin for each color limit", one.Lo == -100 && one.Hi != 7 && two is { Lo: -100, Hi: 7 }, $"{one}, {two}"); (u.MapLo, u.MapHi) = (double.NaN, double.NaN); w.RefreshAll();
        });
        await Part("Fields and lists", async () =>
        {
            w.Tab = 0; w.RefreshAll(); await Task.Delay(300); var p = w.View<SpectrumPage>(0); u.Sweep.Set(105.9e6, 106.4e6); p.Widen(2.69e9); Check("the full span moves the center", u.Sweep.Start == 10e6 && u.Sweep.Stop == 2.7e9, $"{Eng.Neat(u.Sweep.Start, "Hz", 5)} to {Eng.Neat(u.Sweep.Stop, "Hz", 5)}; {MainWindow.LastMessage}"); u.Sweep.Set(105.9e6, 106.4e6); p.Widen(220e6); Check("and only as far as needed", u.Sweep.Start == 100e3 && Math.Abs(u.Sweep.Stop - 220.1e6) < 1); p.Widen(1e6); Check("a smaller span keeps the center", Math.Abs(u.Sweep.Center - 110.1e6) < 1);
            var boxes = All<ComboBox>((FrameworkElement)w.Content).Where(c => c.IsVisible && c.IsEnabled && c.Items.Count > 1).ToArray(); int changed = 0; foreach (var c in boxes) { int i = c.SelectedIndex; foreach (int d in new[] { -120, 120 }) c.RaiseEvent(Wheel(d)); if (c.SelectedIndex != i) changed++; } Check("the wheel changes no list", boxes.Length > 6 && changed == 0, $"{boxes.Length} lists"); var side = boxes.Select(c => { DependencyObject? o = c; while (o != null && o is not ScrollViewer { ScrollableHeight: > 50 }) o = System.Windows.Media.VisualTreeHelper.GetParent(o); return (c, s: o as ScrollViewer); }).First(q => q.s != null); side.s!.ScrollToTop(); side.s.UpdateLayout(); side.c.RaiseEvent(Wheel(-120)); side.s.UpdateLayout(); Check("but moves the panel", side.s.VerticalOffset > 0, F(side.s.VerticalOffset)); side.s.ScrollToTop();
            u.Sweep.AutoDetector = u.Sweep.AutoRbw = true; w.RefreshAll(); await Task.Delay(200); var lines = boxes.Select(c => c.SelectedItem?.ToString() ?? "").ToArray(); Check("automatic choices tell what they are", Words(w).Any(t => t is "RMS" or "Peak"), string.Join(" | ", lines.Take(8))); string tip = All<ValueBox>((FrameworkElement)w.Content).Where(b => b.IsVisible).First(b => b.About.StartsWith("Center frequency")).ToolTip as string ?? ""; Check("the letters are explained", tip.Contains("M = mega") && tip.Contains("G = giga"), tip.Replace("\n", " / "));
            foreach (var (tab, box) in new (int, Func<LowerBox>)[] { (0, () => All<LowerBox>(w.Page!).First()), (4, () => All<LowerBox>(w.Page!).First()) }) { w.Tab = tab; u.LowerOpen = true; await Task.Delay(300); var b = box(); double open = b.ActualHeight; var fold = All<System.Windows.Controls.Primitives.ToggleButton>(b).First(q => (q.ToolTip as string)?.StartsWith("Show or hide") == true); void Click(System.Windows.Controls.Primitives.ButtonBase q) { if (q is System.Windows.Controls.Primitives.ToggleButton g) g.IsChecked = g.IsChecked != true; q.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } Click(fold); await Task.Delay(200); double shut = b.ActualHeight; var name = All<System.Windows.Controls.Primitives.ToggleButton>(b).First(q => Equals(q.Content, tab == 0 ? "Peaks" : "Component")); Click(name); await Task.Delay(300); Check($"page {MainWindow.TabNames[tab]}: a name opens the minimized section", shut < 80 && b.ActualHeight > shut + 40, $"{open:0} → {shut:0} → {b.ActualHeight:0}"); }
            w.Tab = 0; w.GeneratorOn(false); await Task.Delay(200); var on = All<System.Windows.Controls.Primitives.ToggleButton>((FrameworkElement)w.Content).Last(c => c.IsVisible && (c.ToolTip as string)?.StartsWith("Starts or stops generator 1 (F4)") == true); bool off = on.IsChecked == false && on.TransformToAncestor((System.Windows.Media.Visual)w.Content).Transform(new Point()).Y > 150; on.IsChecked = true; on.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); await Task.Delay(500); Check("the button in the card switches the generator", off && u.Generator.On && on.IsChecked == true && Green(on)); w.GeneratorOn(false); await Task.Delay(200); Check("and follows the one at the top", on.IsChecked == false);
        });
        await Part("Page change, stay", async () =>
        {
            var old = w.Confirm; int n = 0; bool answer = false; w.Confirm = _ => { n++; return answer; }; try { w.Tab = 1; w.Changed(); w.Run(true); await Wait(() => w.Data.History.Count > 1, 6000); w.Tab = 2; await Task.Delay(600); Check("one question, and the page stays", n == 1 && w.Tab == 1 && w.Running, $"{n} questions, page {w.Tab}"); w.Tab = 2; await Task.Delay(600); Check("the second time too", n == 2 && w.Tab == 1 && w.Running, $"{n} questions"); answer = true; w.Tab = 2; await Task.Delay(600); Check("a yes opens the page", n == 3 && w.Tab == 2, $"{n} questions"); } finally { w.Confirm = old; w.Run(false); w.Tab = 0; }
        });
        await Part("Copy messages", async () =>
        {
            string got = ""; PlotKit.CopyTo = s => got = s; try
            {
                Log.Entries.Clear(); MainWindow.Say("first line"); MainWindow.Say("Error -222 of the unit", true); MainWindow.Say("last line"); var log = new LogWindow { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = 20, Top = 20 }; log.Show(); await Task.Delay(300); log.List.SelectedItems.Add(Log.Entries[2]); log.List.SelectedItems.Add(Log.Entries[1]); await Task.Delay(100); log.CopySelected(); Check("selected lines, in their order", got.Split('\n') is { Length: 2 } l && l[0].Contains("-222") && l[1].Contains("last line"), got.Replace("\r\n", " / ")); log.List.UnselectAll(); log.List.SelectedIndex = 1; ((MenuItem)log.List.ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Check("only the text", got == "Error -222 of the unit", got); log.Close();
                MainWindow.Say("Error -113 of the unit", true); await Task.Delay(100); var line = All<TextBlock>((FrameworkElement)w.Content).First(t => t.Text.Contains("-113")); ((MenuItem)line.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Check("the message at the bottom", got == "Error -113 of the unit", got);
            }
            finally { PlotKit.CopyTo = null; }
        });
        await Part("Connection box", async () =>
        {
            Check("one button with the state: connected", w.LinkText == "Disconnect: Simulator" && Green(w.LinkButton), w.LinkText); await w.Disconnect(); await Task.Delay(200); Check("disconnected", w.LinkText == "Connect" && w.LinkButton.IsChecked == false, w.LinkText); await w.Connect(); await Task.Delay(200); Check("and again", w.LinkText == "Disconnect: Simulator"); var d = ConnectionWindow.Make(w); (d.ShowActivated, d.WindowStartupLocation, d.Left, d.Top) = (false, WindowStartupLocation.Manual, 20, 20); d.Show(); await Task.Delay(200); var kinds = All<ComboBox>(d).First().Items.Cast<object>().Select(o => o.ToString()).ToArray(); Check("RS-232 is offered too", kinds.Length == 6 && kinds.Any(k => k!.Contains("RS-232")), string.Join(", ", kinds)); d.Close();
        });
    }
}
