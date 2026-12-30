// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.App.Wizards;
using Cmu200.App.Model;
using Cmu200.Core.Data;
using Cmu200.Core.Measure;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Infrastructure;

/// <summary>All keys on all pages, pressed as Windows does it: a message for the window that has the keyboard. An event that is raised by the program itself also arrives when nothing has the keyboard, and then a real key would do nothing.</summary>
public static partial class SelfTest
{
    [DllImport("user32.dll")] private static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern bool SetKeyboardState(byte[] s);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyW(uint c, uint t);
    /// <summary>Presses and releases a key. False: no window of the program has the keyboard.</summary>
    private static async Task<bool> RealKey(Window w, Key k, ModifierKeys mods = ModifierKeys.None)
    {
        var h = GetFocus(); bool there = h != IntPtr.Zero; if (!there) h = new WindowInteropHelper(w).Handle; int v = KeyInterop.VirtualKeyFromKey(k); bool far = k is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.Delete; var s = new byte[256]; if (mods.HasFlag(ModifierKeys.Control)) s[0x11] = s[0xA2] = 0x80; if (mods.HasFlag(ModifierKeys.Shift)) s[0x10] = s[0xA0] = 0x80; SetKeyboardState(s);
        long l = 1 | (long)MapVirtualKeyW((uint)v, 0) << 16 | (far ? 1L << 24 : 0); PostMessageW(h, 0x100, v, (IntPtr)l); await w.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle); await Task.Delay(40); PostMessageW(h, 0x101, v, (IntPtr)(l | 0xC0000000L)); await Task.Delay(20); SetKeyboardState(new byte[256]); return there;
    }
    private static string Who() => Keyboard.FocusedElement is { } f ? f.GetType().Name : "nothing";

    /// <summary>Everything in the window that can have the keyboard, and how it gets it.</summary>
    private static List<(string Name, Func<bool> Go)> Places(MainWindow w, int tab)
    {
        var strip = All<TabControl>(w).First(); ValueBox? Number() => All<ValueBox>(w).FirstOrDefault(b => b.IsVisible && b.IsEnabled && !b.EnterOnly); bool Give(UIElement? e) { if (e == null) return false; e.Focus(); return e.IsKeyboardFocusWithin; }
        return [("title of the page", () => Give((TabItem)strip.Items[tab])), ("field for a number", () => Give(Number())), ("click beside a field", () => { bool ok = Give(Number()); Click(w); return ok; }), ("list", () => Give(All<ComboBox>(w).FirstOrDefault(b => b.IsVisible && b.IsEnabled && !b.IsEditable))), ("list with a text", () => Give(All<ComboBox>(w).FirstOrDefault(b => b.IsVisible && b.IsEnabled && b.IsEditable))), ("button Run", () => Give(w.RunButton)),
            ("button that is switched off", () => { var b = All<Button>(w.Page!).FirstOrDefault(b => b.IsVisible && b.IsEnabled && b.Focusable); if (!Give(b)) return false; b!.IsEnabled = false; w.UpdateLayout(); b.Dispatcher.BeginInvoke(() => b.IsEnabled = true, System.Windows.Threading.DispatcherPriority.ApplicationIdle); return true; }), ("table", () => { var r = All<ResultTable>(w).FirstOrDefault(q => q.IsVisible); r?.TakeFocus(); return r is { IsKeyboardFocusWithin: true }; }), ("nothing at all", () => { Keyboard.ClearFocus(); return true; })];
    }
    private static async Task Keys(MainWindow w, bool real)
    {
        var u = w.Ui; if (real) await Part("Keys with the unit", async () =>
        {
            // only receiving: the generators stay off
            w.GeneratorOn(false); w.Generator2On(false); w.Activate(); var sweep = (u.Sweep.Start, u.Sweep.Stop, u.Sweep.AutoRbw); var signal = (u.Signal.Center, u.Signal.Samples, u.Signal.Filter); u.Sweep.Set(990e6, 1010e6); u.Sweep.AutoRbw = true; (u.Signal.Center, u.Signal.Samples, u.Signal.Filter) = (1e9, 2048, "NYQ F2M"); w.Changed(); w.RefreshAll();
            foreach (int tab in new[] { 0, 1, 2, 3 }) { w.Tab = tab; await Task.Delay(200); All<ValueBox>(w).First(b => b.IsVisible && b.IsEnabled).Focus(); Click(w); await RealKey(w, Key.F5); await Task.Delay(50); bool runs = w.Running; int n = w.Data.History.Count + w.Data.Memory.All.Count; await Task.Delay(1200); int got = w.Data.History.Count + w.Data.Memory.All.Count - n; await RealKey(w, Key.Escape); Check($"F5 and Esc on the page {MainWindow.TabNames[tab]}", runs && !w.Running && (tab == 3 || got > 0), $"{got} measured"); await Wait(() => !w.Running); }
            w.Tab = 2; await Task.Delay(200); w.RunButton.Focus(); double c0 = u.Signal.Center; await RealKey(w, Key.Right); double c1 = u.Signal.Center; await RealKey(w, Key.Left); int i0 = w.Data.Memory.Index; await RealKey(w, Key.Left, ModifierKeys.Control); Check("arrows for the center, with Ctrl for the records", c1 > c0 && u.Signal.Center == c0 && w.Data.Memory.Index == i0 - 1, $"{F(c0 / 1e6)}, {F(c1 / 1e6)} MHz, record {i0} to {w.Data.Memory.Index}");
            w.Tab = 1; await Task.Delay(200); w.RunButton.Focus(); int Shown() => w.View<TimePage>(1).ShownIndex; int s0 = Shown(); double c2 = u.Sweep.Center; await RealKey(w, Key.Left, ModifierKeys.Control); int s1 = Shown(); bool same = u.Sweep.Center == c2; await RealKey(w, Key.Right); double c3 = u.Sweep.Center; await RealKey(w, Key.Left); Check("Time: Ctrl for the spectra, without Ctrl for the center", s1 == s0 - 1 && same && c3 > c2 && u.Sweep.Center == c2 && Shown() == s1 && w.Tab == 1, $"spectrum {s0} to {s1}, {F(c2 / 1e6)}, {F(c3 / 1e6)} MHz");
            // limits in the live spectrum, with an antenna
            w.Tab = 0; w.Run(true); await Task.Delay(1000); var (tables, limits, shown) = (u.RangeTables, u.Limits.ToArray(), u.ShowLimits); u.Limits.Clear(); u.RangeTables = RangeTable.Examples(); var t = u.RangeTables[3]; (t.Antenna, t.Gain) = (AntennaKind.Gain, 2.15); var sp = w.View<SpectrumPage>(0); Check("limits of a field strength", sp.AddLimits(t) && Math.Abs(u.Limits[0].At(1e9) - (54 - 20 * Math.Log10(9.7305e9 / 299792458) + 2.15 - 106.99)) < .1, MainWindow.LastMessage); await Task.Delay(500); int h = w.Data.History.Count; await Task.Delay(2000); Check("the spectrum stays fast", w.Data.History.Count - h > 10, $"{F((w.Data.History.Count - h) / 2.0)} per second"); var (margin, where) = u.Limits[0].Check(w.Data.X, w.Data.Y); Note($"noise {F(margin)} dB below the limit at {F(where / 1e6)} MHz"); Note($"highest level {F(w.Data.Y.Max())} dBm; the table of the noise says {F(ReceiverNoise.Highest(u.Input.Connector, u.Sweep.UsedRbw, u.Sweep.UsedDetector))} dBm for {u.Input.Connector}, {F(u.Sweep.UsedRbw / 1e3)} kHz, {u.Sweep.UsedDetector}"); await Look(w, "pic_keys_unit"); w.Run(false); await Wait(() => !w.Running);
            u.RangeTables = tables; u.Limits.Clear(); u.Limits.AddRange(limits); u.ShowLimits = shown; (u.Sweep.Start, u.Sweep.Stop, u.Sweep.AutoRbw) = sweep; (u.Signal.Center, u.Signal.Samples, u.Signal.Filter) = signal; w.Changed(); w.NewPages(); w.Tab = 0;
        });
        if (real) return; string[] names = MainWindow.TabNames; void Say(string what, List<string> bad, int good) { foreach (string s in bad) Note(s); Check(what, bad.Count == 0 && good > 0, $"{good} good, {bad.Count} bad"); }
        /* the window takes the keyboard back within a moment */ async Task Held() { await Task.Delay(20); await Wait(() => Keyboard.FocusedElement != null, 1000); }
        async Task Stopped() { w.Run(false); await Wait(() => !w.Running, 4000); }
        foreach (var (part, from, to) in new[] { ("Keys to measure on the first pages", 0, 5), ("Keys to measure on the last pages", 5, names.Length) }) await Part(part, async () =>
        {
            Connected(w, SimDut.Cable); w.GeneratorOn(false); w.Activate(); var bad = new List<string>(); int good = 0; void T(string where, string key, bool ok) { if (ok) good++; else bad.Add($"{where}: {key} does nothing"); }
            for (int tab = from; tab < to; tab++)
            {
                w.Tab = tab; await Task.Delay(250); foreach (var (place, go) in Places(w, tab))
                {
                    await Stopped(); if (!go()) continue; await Held(); string at = $"{names[tab]}, {place} ({Who()})"; int n = w.Starts; bool there = await RealKey(w, Key.F5); await Task.Delay(30); at += $" then {Who()}"; T(at, "F5" + (there ? "" : " (no window has the keyboard)"), w.Starts == n + 1 && w.Running); await RealKey(w, Key.F5); await Task.Delay(30); T(at, "F5 for stop", !w.Running && w.Starts == n + 1);
                    await Stopped(); go(); await Held(); n = w.Starts; await RealKey(w, Key.F7); T(at, "F7", w.Starts == n + 1); await Stopped(); w.Run(true); await Task.Delay(30); go(); await Held(); await RealKey(w, Key.Escape); await Task.Delay(30); T(at, "Esc", !w.Running); n = w.Starts; await RealKey(w, Key.F5); T(at, "F5 after Esc", w.Starts == n + 1);
                }
                await Stopped();
            }
            Say("F5, F7 and Esc", bad, good); w.Tab = 0;
        });
        await Part("Keys for generators and help", async () =>
        {
            Connected(w, SimDut.Cable); w.GeneratorOn(false); w.Activate(); var bad = new List<string>(); int good = 0; void T(string where, string key, bool ok) { if (ok) good++; else bad.Add($"{where}: {key} does nothing"); }
            for (int tab = 0; tab < names.Length; tab++)
            {
                w.Tab = tab; await Task.Delay(250); bool curves = tab is 0 or 1 or 2 or 3 or 5; if (tab == MainWindow.AudioTab) { u.Audio.Mode = AudioMode.Values; w.RefreshAll(); } if (curves) { w.Run(true); await Task.Delay(900); if (tab == 1) await Wait(() => w.Data.History.Count >= 3, 8000); await Stopped(); await Task.Delay(100); } foreach (var (place, go) in Places(w, tab).Where((_, i) => i is 0 or 1 or 2 or 4))
                {
                    if (!go()) continue; string at = $"{names[tab]}, {place} ({Who()})"; if (curves) { int n = w.Traces.Count; await RealKey(w, Key.F8); await Task.Delay(30); T(at, "F8", w.Traces.Count > n); if (w.Traces.Count <= n) Note($"{MainWindow.LastMessage}; {w.Data.History.Count} spectra, {u.Follows.Count(q => q.Visible)} followed"); w.Traces.Clear(); }
                    go(); bool on = u.Generator.On; await RealKey(w, Key.F4); T(at, "F4", u.Generator.On != on); await RealKey(w, Key.F4); T(at, "F4 again", u.Generator.On == on); if (w.HasSecond) { on = u.Generator.AuxOn; await RealKey(w, Key.F4, ModifierKeys.Shift); T(at, "Shift+F4", u.Generator.AuxOn != on); await RealKey(w, Key.F4, ModifierKeys.Shift); T(at, "Shift+F4 again", u.Generator.AuxOn == on); }
                    int h = w.HelpOpened; await RealKey(w, Key.F1); T(at, "F1", w.HelpOpened == h + 1); go(); await RealKey(w, Key.F1, ModifierKeys.Shift); T(at, "Shift+F1", ClickHelp.Active); await RealKey(w, Key.Escape); T(at, "Esc for What's this", !ClickHelp.Active); ClickHelp.Set(false);
                    if (place == "click beside a field") { go(); var had = Application.Current.Windows.Count; await RealKey(w, Key.F9); await Task.Delay(120); var list = Application.Current.Windows.OfType<Window>().FirstOrDefault(q => q != w && q.IsVisible && q.Title.Contains("izard")); T(at, "F9", list != null); list?.Close(); w.Activate(); await Task.Delay(60); }
                }
            }
            Say("F1, F4, F8 and F9", bad, good); w.GeneratorOn(false); w.Generator2On(false); w.Tab = 0;
        });
        await DeleteKeys(w);
        await Part("Keys with arrows", async () =>
        {
            Connected(w, SimDut.Cable); w.GeneratorOn(false); w.Activate(); var sweep = (u.Sweep.Start, u.Sweep.Stop); double had = u.Signal.Center; void Beside() { All<ValueBox>(w).First(b => b.IsVisible && b.IsEnabled).Focus(); Click(w); } async Task K(Key k, ModifierKeys m = ModifierKeys.None) { await RealKey(w, k, m); await Task.Delay(20); }
            // Spectrum and Signal: the same keys for the center
            w.Tab = 0; await Task.Delay(200); u.Sweep.Set(995e6, 1005e6); w.Changed(); w.RefreshAll(); Beside(); await K(Key.Right); double a = u.Sweep.Center; await K(Key.Left); double b = u.Sweep.Center; await K(Key.Right, ModifierKeys.Shift); double c = u.Sweep.Center; await K(Key.Left, ModifierKeys.Shift); Check("Spectrum: left and right", a == 1005e6 && b == 1000e6 && c == 1001e6 && u.Sweep.Center == 1000e6, $"{F(a / 1e6)}, {F(b / 1e6)}, {F(c / 1e6)} MHz"); await K(Key.Up); double narrow = u.Sweep.Span; await K(Key.Down); Check("Spectrum: up and down", Math.Abs(narrow - 5e6) < 10 && Math.Abs(u.Sweep.Span - 10e6) < 10, $"{F(narrow / 1e6)}, {F(u.Sweep.Span / 1e6)} MHz"); await K(Key.Left, ModifierKeys.Control); Check("Spectrum: with Ctrl the center stays", u.Sweep.Center == 1000e6, MainWindow.LastMessage);
            ((TabItem)All<TabControl>(w).First().Items[0]).Focus(); await K(Key.Right); Check("Spectrum: also on the title of the page", u.Sweep.Center == 1005e6 && w.Tab == 0); w.RunButton.Focus(); await K(Key.Left); Check("Spectrum: also on a button", u.Sweep.Center == 1000e6); var box = All<ValueBox>(w).First(q => q.IsVisible && q.IsEnabled); box.Focus(); box.SelectAll(); await K(Key.Left); Check("in a field they move the cursor", u.Sweep.Center == 1000e6 && ReferenceEquals(Keyboard.FocusedElement, box) && box.SelectionLength == 0);
            box.Text = "1010 MHz"; await K(Key.F5); await Task.Delay(60); Check("F5 uses what was just typed", w.Running && u.Sweep.Center == 1010e6, $"{F(u.Sweep.Center / 1e6)} MHz"); await Stopped(); u.Sweep.Set(995e6, 1005e6); w.Changed(); w.RefreshAll();
            var sp = w.View<SpectrumPage>(0); (u.View, u.LowerOpen) = (Model.SpectrumView.Markers, true); w.NewPages(); w.Tab = 0; sp = w.View<SpectrumPage>(0); w.RefreshAll(); w.Run(true); await Wait(() => w.Data.Spectrum != null, 5000); await Stopped(); int m0 = u.Markers.Count; sp.AddMarker(u.Sweep.Center); await Task.Delay(60); int m1 = u.Markers.Count; Beside(); await K(Key.Delete); Check("Spectrum: Delete removes the marker", m1 == m0 + 1 && u.Markers.Count == m0, $"{m0}, {m1}, {u.Markers.Count}");
            w.Tab = 2; u.Signal.Center = 1e9; (u.Signal.Samples, u.Signal.Filter) = (512, "NYQ F2M"); w.Changed(); w.RefreshAll(); await Task.Delay(200); w.Data.Memory.Clear(); w.Run(true); await Wait(() => w.Data.Memory.All.Count >= 25, 15000); await Stopped(); await Task.Delay(500); var mem = w.Data.Memory; int last = mem.All.Count - 1; Beside(); await K(Key.Right); a = u.Signal.Center; await K(Key.Left); b = u.Signal.Center; await K(Key.Left, ModifierKeys.Shift); c = u.Signal.Center; await K(Key.Right, ModifierKeys.Shift); double half = u.Signal.IqFilter.Bandwidth / 2; Check("Signal: left and right", a == 1e9 + half && b == 1e9 && c == 1e9 - half / 5 && u.Signal.Center == 1e9 && mem.Index == last, $"{F(a / 1e6)}, {F(b / 1e6)}, {F(c / 1e6)} MHz, record {mem.Index + 1} of {last + 1}");
            await K(Key.Left, ModifierKeys.Control); int i1 = mem.Index; await K(Key.Left, ModifierKeys.Control | ModifierKeys.Shift); int i2 = mem.Index; await K(Key.Right, ModifierKeys.Control); int i3 = mem.Index; await K(Key.Home); int i4 = mem.Index; await K(Key.End); Check("Signal: Ctrl with left and right, Home and End", i1 == last - 1 && i2 == last - 11 && i3 == last - 10 && i4 == 0 && mem.Index == last && u.Signal.Center == 1e9, $"{i1}, {i2}, {i3}, {i4}, {mem.Index} of {last}");
            w.Tab = 1; await Task.Delay(200); u.HistoryTime = 600; w.Run(true); await Wait(() => w.Data.History.Count >= 25, 15000); await Stopped(); await Task.Delay(100); var time = w.View<TimePage>(1); Beside(); int Shown() => time.ShownIndex; int n0 = w.Data.History.Count - 1; u.Sweep.Set(995e6, 1005e6); w.Changed(); const ModifierKeys ctrl = ModifierKeys.Control; await K(Key.Left, ctrl); int t1 = Shown(); await K(Key.Left, ctrl); int t2 = Shown(); await K(Key.Left, ctrl | ModifierKeys.Shift); int t3 = Shown(); await K(Key.Right, ctrl); int t4 = Shown(); Check("Time: with Ctrl the center stays", u.Sweep.Center == 1000e6); int tab = w.Tab; await K(Key.Right); a = u.Sweep.Center; string said = MainWindow.LastMessage; await K(Key.Left); b = u.Sweep.Center; await K(Key.Right, ModifierKeys.Shift); c = u.Sweep.Center; await K(Key.Left, ModifierKeys.Shift); await K(Key.Up); narrow = u.Sweep.Span; await K(Key.Down); Check("Time: without Ctrl the center and the span", a == 1005e6 && b == 1000e6 && c == 1001e6 && u.Sweep.Center == 1000e6 && Math.Abs(narrow - 5e6) < 10 && Math.Abs(u.Sweep.Span - 10e6) < 10 && Shown() == t4 && w.Tab == tab, $"{F(a / 1e6)}, {F(b / 1e6)}, {F(c / 1e6)} MHz, spectrum {Shown()}; {said}"); await K(Key.Home); int t5 = Shown(); await K(Key.Space); await Task.Delay(100); bool plays = w.Replay.Playing; await K(Key.Space); bool holds = !w.Replay.Playing; await K(Key.End); Check("Time: Ctrl with left and right, Home and End", t1 == n0 - 1 && t2 == n0 - 2 && t3 == n0 - 12 && t4 == n0 - 11 && t5 == 0 && Shown() == n0, $"{t1}, {t2}, {t3}, {t4}, {t5}, {Shown()} of {n0}"); Check("Time: Space plays and stops", plays && holds, $"{plays}, {holds}");
            // a plot in its own window: its keys are for its own page
            w.Tab = 2; await Task.Delay(200); var plot = All<PlotBox>(w.Page!).First(q => q.IsVisible); plot.Undock(); await Task.Delay(300); plot.Window!.Activate(); plot.Window.Focus(); await Task.Delay(60); double s0 = u.Signal.Center; int st = w.Starts; await RealKey(plot.Window, Key.Right); await Task.Delay(30); bool moved = u.Signal.Center > s0; w.Tab = 0; plot.Window.Activate(); plot.Window.Focus(); await Task.Delay(60); double c0 = u.Sweep.Center; s0 = u.Signal.Center; await RealKey(plot.Window, Key.Left); await Task.Delay(30); Check("own window: the arrows belong to its page", moved && u.Signal.Center < s0 && u.Sweep.Center == c0); await RealKey(plot.Window, Key.F5); await Task.Delay(40); Check("own window: F5", w.Starts == st + 1); await RealKey(plot.Window, Key.Escape); await Task.Delay(40); Check("own window: Esc", !w.Running); plot.Dock(); w.Activate(); await Task.Delay(60);
            await Stopped(); u.Sweep.Set(sweep.Start, sweep.Stop); u.Signal.Center = had; w.Changed(); w.RefreshAll(); w.Tab = 0;
        });
    }
    /// <summary>The Delete key in every table with rows that can be removed, pressed as a real key.</summary>
    private static async Task DeleteKeys(MainWindow w)
    {
        var u = w.Ui; await Part("Delete in every table", async () =>
        {
            Connected(w, SimDut.Cable); w.Activate(); var (limits, list, on, maths, floors, cals, losses, tables, chosen, confirm) = (u.Limits.ToArray(), u.Generator.List, u.Generator.ListOn, u.Maths.ToArray(), u.Floors.ToArray(), u.ResponseCals.ToArray(), u.Corrections.ToArray(), u.RangeTables, u.RangeChosen, w.Confirm);
            try
            {
                // a row is selected as with the mouse; Delete removes it and the next one is selected, so that the key can be pressed again
                async Task Try(string name, Window at, ResultTable t, Func<string> now, int row, string one, string two)
                {
                    at.Activate(); await Task.Delay(80); t.Click(row, 1); await Task.Delay(20); await RealKey(at, Key.Delete); await Task.Delay(40); string a = now(); int next = t.Selected; await RealKey(at, Key.Delete); await Task.Delay(40); Check($"{name}: Delete removes the selected row, and again the next one", a == one && now() == two, $"{a}, row {next}; {now()}; keyboard {Who()}"); t.Select(-1); await RealKey(at, Key.Delete); await Task.Delay(20); Check($"{name}: nothing without a selected row", now() == two, now());
                }
                LimitLine L(string n) => new() { Name = n, F = [900e6, 1100e6], Level = [-20, -20] }; u.Limits.Clear(); u.Limits.AddRange([L("a"), L("b"), L("c"), L("d")]); (u.View, u.LowerOpen) = (Model.SpectrumView.Limits, true); w.NewPages(); w.Tab = 0; w.RefreshAll(); w.Run(true); await Wait(() => w.Data.Spectrum != null, 5000); w.Run(false); await Wait(() => !w.Running, 4000); await Task.Delay(200); var p = w.View<SpectrumPage>(0); string Lim() => string.Concat(u.Limits.Select(l => l.Name));
                await Try("limit lines", w, p.LimitTable, Lim, 1, "acd", "ad"); u.Limits.Clear(); u.Limits.AddRange([L("a"), L("c"), L("b")]); w.Touch(); await Task.Delay(300); p.LimitTable.SortBy(0); p.LimitTable.Click(2, 1); await RealKey(w, Key.Delete); await Task.Delay(40); Check("sorted: the row on the screen goes, and the one below it is selected", Lim() == "ac" && p.LimitTable.Selected == 1, $"{Lim()}, {p.LimitTable.Selected}"); p.LimitTable.SortBy(0); p.LimitTable.SortBy(0);
                p.LimitTable.Click(0, 1); w.RunButton.Focus(); await RealKey(w, Key.Delete); await Task.Delay(40); Check("also when a button got the keyboard", Lim() == "c", Lim()); p.LimitTable.Select(-1); p.LimitTable.Click(0, 1); var box = All<ValueBox>(w).First(q => q.IsVisible && q.IsEnabled); box.Focus(); box.SelectAll(); await RealKey(w, Key.Delete); await Task.Delay(40); Check("in a field it is for the text", Lim() == "c" && box.Text.Length < 3, $"{Lim()}, \"{box.Text}\""); box.Refresh(true); Click(w);
                // the window with the limits, and the wizard
                u.RangeTables = [new() { Name = "T", Ranges = [.. "abcd".Select((c, i) => new FrequencyRange { Name = $"{c}", Start = 100e6 * (i + 1), Stop = 100e6 * (i + 2), Limit = -30, LimitEnd = -30 })] }]; u.RangeChosen = 0; string Rg() => string.Concat(u.RangeNow.Ranges.Select(r => r.Name)); LimitTables.Open(w); await Task.Delay(300); var z = LimitTables.Now!; await Try("limits of a table", z.Window, z.Table, Rg, 0, "bcd", "cd"); z.Window.Close();
                u.RangeNow.Ranges.InsertRange(0, [new() { Name = "a", Start = 20e6, Stop = 30e6 }, new() { Name = "b", Start = 30e6, Stop = 40e6 }]); var g = (LimitsGuide)Catalog.Start(w, "limits"); await Task.Delay(300); await Try("ranges in the wizard", g.Window, g.Table, Rg, 3, "abc", "ab"); g.Window.Close(); await Task.Delay(60);
                // the list of the generator
                u.Generator.List = [.. Enumerable.Range(1, 5).Select(i => new ListStep { Frequency = i * 100e6, Level = -30 })]; u.Generator.ListOn = false; w.NewPages(); w.Tab = Array.IndexOf(MainWindow.TabNames, "Generator"); if (w.Tab < 0) w.Tab = 6; await Task.Delay(300); var gt = All<ResultTable>(w.Page!).First(t => t.Remove != null); string St() => string.Join(" ", u.Generator.List.Select(s => F(s.Frequency / 1e8, "0"))); await Try("steps of the generator", w, gt, St, 4, "1 2 3 4", "1 2 3");
                // calculated curves
                w.Tab = 0; u.Maths.Clear(); u.Maths.AddRange("abc".Select(c => new MathCurve { Name = $"{c}" })); MathsWindow.Open(w); await Task.Delay(300); var mw = Application.Current.Windows.OfType<Window>().First(q => q.Title == "Calculate with curves"); var mt = All<ResultTable>(mw).First(); mt.Select(-1); await Try("calculated curves", mw, mt, () => string.Concat(u.Maths.Select(m => m.Name)), 0, "bc", "c"); mw.Close();
                // the calibration window: noise spectra, references and external losses
                u.Floors.Clear(); u.Floors.AddRange("abc".Select(c => new NoiseFloor { Connector = $"{c}", X = [1e8, 2e8], Y = [-100, -100], Rbw = 1e4 })); u.ResponseCals.Clear(); u.ResponseCals.AddRange(Enumerable.Range(1, 3).Select(i => new ResponseCal { Kind = "thru", Output = "RF3", Input = $"RF{i}", X = [1e8, 2e8], Y = [0, 0], Tables = [0, 0], Time = DateTime.Now.AddMinutes(i) })); u.Corrections.Clear(); u.Corrections.AddRange("abc".Select(c => new Correction { Name = $"{c}", Connector = "RF2", F = [1e8], Loss = [1] }));
                CalibrationWindow.Open(w); await Task.Delay(400); var cw = CalibrationWindow.Now!.Window; var tabs = All<TabControl>(cw).First(); foreach (var (name, now) in new (string, Func<string>)[] { ("noise spectra", () => string.Concat(u.Floors.Select(q => q.Connector))), ("references", () => string.Concat(u.ResponseCals.Select(q => "abc"[q.Input[2] - '1']))) })
                { ResultTable? t = null; for (int i = 0; i < tabs.Items.Count && t == null; i++) { tabs.SelectedIndex = i; await Task.Delay(150); t = All<ResultTable>(cw).FirstOrDefault(q => q.IsVisible && q.Remove != null && (name == "references") == ReferenceEquals(q, CalibrationWindow.Now!.References)); } if (t == null) { Check($"{name}: found", false); continue; } t.Select(-1); await Try(name, cw, t, now, 0, "bc", "c"); }
                tabs.SelectedIndex = 0; await Task.Delay(200); string Loss() => string.Concat(u.Corrections.Select(c => c.Name)); cw.Activate(); var line = CalibrationWindow.Now!.Lines[0]; line.Box.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseDownEvent, Source = line.Box }); line.Box.Focus(); await Task.Delay(60); await RealKey(cw, Key.Delete); await Task.Delay(60); string l1 = Loss(); await RealKey(cw, Key.Delete); await Task.Delay(60); Check("external losses: Delete removes the selected one, and again the next one", l1 == "bc" && Loss() == "c", $"{l1}, {Loss()}; keyboard {Who()}"); cw.Close();
            }
            finally
            {
                LimitTables.Close(); CalibrationWindow.Now?.Window.Close(); u.Limits.Clear(); u.Limits.AddRange(limits); (u.Generator.List, u.Generator.ListOn) = (list, on); u.Maths.Clear(); u.Maths.AddRange(maths); u.Floors.Clear(); u.Floors.AddRange(floors); u.ResponseCals.Clear(); u.ResponseCals.AddRange(cals); u.Corrections.Clear(); u.Corrections.AddRange(losses); (u.RangeTables, u.RangeChosen, w.Confirm) = (tables, chosen, confirm); w.NewPages(); w.Tab = 0; w.RefreshAll();
            }
        });
    }
    /// <summary>A click on an empty place of the page.</summary>
    private static void Click(MainWindow w) { var e = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseDownEvent, Source = w }; w.RaiseEvent(e); }
}
