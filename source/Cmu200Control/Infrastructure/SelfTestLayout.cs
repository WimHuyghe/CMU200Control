// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>The parts of the self test for version 1.7: the minimized panel, the menus, the order of the icons, fixed limits, the option B17 and the connection with RS-232.</summary>
public static partial class SelfTest
{
    /// <summary>The order of the icons above every plot: the one of the plot Spectrum.</summary>
    private static readonly string[] IconOrder = ["Reset", "Keep", "Fit all", "Auto X|Follow in time|Follow the newest", "Auto Y", "Previous view", "Axis limits|Color scale", "Zoom in", "Zoom out", "Ruler", "Cursors A", "Cursors C", "Legend", "Grid", "Open curves", "Copy or save", "Own window"];
    private static string TipOf(FrameworkElement e) => e.ToolTip as string ?? "";
    private static async Task Layout(MainWindow w, bool real)
    {
        var u = w.Ui; string Color(Control c) => (c.Foreground as SolidColorBrush)?.Color.ToString() ?? ""; string Brush(string key) => ((SolidColorBrush)Application.Current.FindResource(key)).Color.ToString();
        await Part("Minimized panel", async () =>
        {
            for (int tab = 0; tab < MainWindow.TabNames.Length; tab++)
            {
                if (tab == MainWindow.AudioTab && !w.HasAudioTab || tab == MainWindow.Generator2Tab && !w.HasSecond) continue; if (tab == MainWindow.UnitTab || tab == MainWindow.ConnectTab) { w.ShowPanel(true); w.Tab = tab; await Task.Delay(200); Check($"{MainWindow.TabNames[tab]}: no panel at the left", w.PanelWidth < 8 && !w.PanelOpen && !w.SmallCards.Any(c => c.IsVisible)); w.Tab = 0; await Task.Delay(150); Check("and it is back on the next page", w.PanelOpen && w.PanelWidth > 200, $"{w.PanelWidth:0} px"); continue; } foreach (var mode in tab == MainWindow.AudioTab ? Enum.GetValues<AudioMode>() : [AudioMode.Values])
                {
                    u.Audio.Mode = mode; w.ShowPanel(true); w.Tab = tab; w.RefreshAll(); await Task.Delay(250); string[] open = [.. w.PanelCards.Where(c => c.IsVisible).Select(c => UiBuild.TitleOf(c).Title)]; w.ShowPanel(false); await Task.Delay(150); string[] small = [.. w.SmallCards.Where(c => c.IsVisible).Select(c => c.Title)]; string[] cut = [.. w.SmallCards.Where(c => c.IsVisible).SelectMany(c => All<TextBlock>(c)).Where(t => Wide(t) > MainWindow.StripWidth - 4).Select(t => t.Text)];
                    Check($"{MainWindow.TabNames[tab]}{(tab == MainWindow.AudioTab ? $" ({mode})" : "")}: the same boxes in the same order", open.Length > 0 && open.SequenceEqual(small), $"{string.Join(", ", open)}{(open.SequenceEqual(small) ? "" : "; minimized: " + string.Join(", ", small))}"); Check("their names fit", cut.Length == 0, string.Join(", ", cut));
                }
            }
            u.Audio.Mode = AudioMode.Values; w.Tab = 0; w.ShowPanel(false); await Task.Delay(200); foreach (string name in new[] { "Spectrum", "CMU 200" })
            {
                w.ShowPanel(false); await Task.Delay(150); var m = w.SmallCards.First(c => c.Title == name); m.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent }); await Task.Delay(400); var card = w.PanelCards.First(c => UiBuild.TitleOf(c).Title == name); double y = card.TranslatePoint(new Point(), w.PanelView).Y; bool end = w.PanelScroll >= w.PanelView.ScrollableHeight - 1; Check($"a click on {name} opens the panel at this box", w.PanelWidth > 200 && (Math.Abs(y - 8) < 2 || end && y > 0 && y < w.PanelView.ViewportHeight), $"{F(y)} px below the top");
            }
        });
        await Part("List of curves", async () =>
        {
            w.Tab = 0; await Task.Delay(150); var had = w.Traces.ToArray(); w.Traces.Clear(); w.List.Rebuild(); await Task.Delay(200); Check("without curves the pane is away, but it can be opened", !w.List.IsVisible && w.ListButton is { IsChecked: false, IsEnabled: true }, TipOf(w.ListButton)); Click(w.ListButton); await Task.Delay(200); Check("opened without curves: it tells how they get there", w.List.IsVisible && w.ListButton.IsChecked == true && Words(w).Any(q => q.StartsWith("There are no stored curves on this page yet")) && Words(w).Any(q => q.Contains("The plus in the toolbar of a plot"))); Click(w.ListButton); await Task.Delay(200); Check("and it closes again", !w.List.IsVisible && w.ListButton is { IsChecked: false, IsEnabled: true }); u.ListOpen = true; var t = new Trace { Name = "One", X = [1e8, 2e8], Y = [-10, -5], Color = "#F2A33A" }; w.Keep(t); await Task.Delay(250); Check("with the first curve it is there again", w.List.IsVisible && w.ListButton is { IsChecked: true, IsEnabled: true }); Click(w.ListButton); await Task.Delay(200); Check("the icon closes it", !w.List.IsVisible && w.ListButton is { IsChecked: false, IsEnabled: true }); Click(w.ListButton); await Task.Delay(200); bool open = w.List.IsVisible; w.Traces.Clear(); w.List.Rebuild(); await Task.Delay(200); Check("the last curve removed: away again", open && !w.List.IsVisible && w.ListButton is { IsChecked: false, IsEnabled: true }); foreach (int tab in Enumerable.Range(0, MainWindow.TabNames.Length)) { if (tab == MainWindow.AudioTab && !w.HasAudioTab || tab == MainWindow.Generator2Tab && !w.HasSecond) continue; w.Tab = tab; await Task.Delay(200); int all = All<Button>((FrameworkElement)w.Content).Count(b => TipOf(b).StartsWith("Open curves")), page = All<Button>(w.Page!).Count(b => TipOf(b).StartsWith("Open curves")); bool can = w.Page!.Kinds.Length > 0; if (can) { Click(w.ListButton); await Task.Delay(120); Check($"{MainWindow.TabNames[tab]}: the pane opens without curves", w.ListButton.IsVisible && w.List.IsVisible); Click(w.ListButton); await Task.Delay(120); } else Check($"{MainWindow.TabNames[tab]}: no icon for the pane, and no pane", !w.ListButton.IsVisible && !w.List.IsVisible && tab is MainWindow.GeneratorTab or MainWindow.Generator2Tab or MainWindow.UnitTab or MainWindow.ConnectTab); Check($"{MainWindow.TabNames[tab]}: files with curves are opened {(can ? "at the plot" : "nowhere")}", all == page && page > 0 == can, $"{page} in the page, {all - page} beside it"); }
            // the user deletes the last curve: the pane closes, also when it was opened while it was still empty
            foreach (int tab in new[] { 0, MainWindow.AudioTab }) { if (tab == MainWindow.AudioTab && !w.HasAudioTab) continue; w.Tab = tab; u.Audio.Mode = AudioMode.Values; w.RefreshAll(); await Task.Delay(100); Click(w.ListButton); await Task.Delay(100); bool empty = w.List.IsVisible; Trace N(string s) => new() { Name = s, Kind = w.Page!.Kinds[0], X = [1, 2], Y = [1, 2], XUnit = "s", YUnit = "V", YTitle = "Level", Color = "#F2A33A" }; Trace a = N("One"), b = N("Two"); w.Keep(a); w.Keep(b); await Task.Delay(150); void Remove(Trace x) { w.List.Select(x); ((MenuItem)w.List.Menu().Items[^1]!).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); } Remove(a); await Task.Delay(120); bool one = w.List.IsVisible && w.Traces.Count == 1; Remove(b); await Task.Delay(120); Check($"{MainWindow.TabNames[tab]}: deleting the last curve closes the pane", empty && one && w.Traces.Count == 0 && !w.List.IsVisible && w.ListButton is { IsVisible: true, IsChecked: false }); w.Keep(N("Three")); await Task.Delay(120); Check("and the next curve opens it again", w.List.IsVisible && w.ListButton.IsChecked == true); w.Traces.Clear(); w.List.Rebuild(); }
            w.Tab = 0; foreach (var x in had) w.Traces.Add(x); w.List.Rebuild();
        });
        await Part("Menus", async () =>
        {
            w.Tab = 0; w.NewPages(); w.Tab = 0; await Task.Delay(300); var p = w.View<SpectrumPage>(0); p.Plot.SetCursors(false); p.Plot.SetLevels(false); string Of(IEnumerable<string> l) => string.Join(" | ", l); string all = Of(p.Plot.ShownMenu());
            Check("the plot Spectrum", all == "Save image… | Copy image to clipboard | - | Previous view (undo zoom / scroll) | Zoom: center here and a span of one tenth | - | Cursor A here | Cursor B here | Horizontal cursor C here | Horizontal cursor D here | - | Add a marker here | Add a marker at the nearest peak | - | Center frequency here | Follow this frequency in time | Signal analysis at this frequency | Power meter at this frequency | Generator at this frequency | - | Help: mouse navigation and zoom shortcuts…", all);
            foreach (int tab in new[] { 1, 2, 3, 4, MainWindow.AudioTab }) { if (tab == MainWindow.AudioTab && !w.HasAudioTab) continue; w.Tab = tab; await Task.Delay(250); foreach (var plot in All<MultiPlot>(w.Page!)) { string[] l = plot.ShownMenu(); Check($"{MainWindow.TabNames[tab]}, {plot.PlotName}", l.Length > 7 && !l.Any(t => t.Contains("Fit all") || t.Contains("Legend")) && Of(l).Contains("- | Cursor A here") && l[^2] == "-" && !Of(l).Contains("- | -"), Of(l.Skip(3).SkipLast(2))); } }
            w.Tab = 0; u.Markers.Clear(); p = w.View<SpectrumPage>(0); u.Sweep.Set(900e6, 1100e6); w.Changed(); await Once(w, () => w.Data.Spectrum); p.AddMarker(950e6); p.AddMarker(1010e6); var m = u.Markers[1]; var menu = p.MarkerMenu(m); string items = Of(menu.Items.OfType<Control>().Select(i => i is MenuItem q ? $"{q.Header}" : "-")); Check("the menu of a marker", items == "Use as the reference | - | Follow this frequency in time | Signal analysis at this frequency | Power meter at this frequency | Generator at this frequency | Use as center frequency | - | Remove", items);
            void Do(string t) => p.MarkerMenu(m).Items.OfType<MenuItem>().First(i => Equals(i.Header, t)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); double was = u.Generator.Frequency; Do("Generator at this frequency"); await Task.Delay(150); Check("generator", u.Generator.Frequency == 1010e6); u.Generator.Frequency = was; w.ApplyGenerator(); Do("Signal analysis at this frequency"); await Task.Delay(250); Check("signal analysis", w.Tab == 2 && u.Signal.Center == 1010e6); w.Tab = 0; Do("Power meter at this frequency"); await Task.Delay(250); Check("power meter", w.Tab == 3 && u.Power.Frequency == 1010e6); w.Tab = 0; int n = u.Follows.Count; Do("Follow this frequency in time"); await Task.Delay(250); Check("follow in time", w.Tab == 1 && u.Follows.Count(f => f.Marker == m.Number) == 1); while (u.Follows.Count > n) u.Follows.RemoveAt(n); w.Tab = 0; Do("Use as center frequency"); await Task.Delay(150); Check("center frequency", Math.Abs(u.Sweep.Center - 1010e6) < 1 && Math.Abs(u.Sweep.Span - 200e6) < 1, $"{u.Sweep.Center / 1e6} MHz, span {u.Sweep.Span / 1e6} MHz"); u.Markers.Clear(); w.RefreshAll(); w.Touch();
        });
        await Part("Order of the icons", async () =>
        {
            for (int tab = 0; tab < MainWindow.TabNames.Length; tab++)
            {
                if (tab == MainWindow.AudioTab && !w.HasAudioTab) continue; w.Tab = tab; await Task.Delay(300); foreach (var box in All<PlotBox>(w.Page!).Where(b => b.IsVisible))
                {
                    var l = All<Control>(box).Where(c => c is ButtonBase or ComboBox && c.IsVisible && TipOf(c).Length > 0 && !All<ResultTable>(box).Any(t => t.IsAncestorOf(c)) && c.TemplatedParent == null).Select(c => (Tip: TipOf(c), At: c.TranslatePoint(new Point(), box))).Where(c => !c.Tip.StartsWith("More buttons")).OrderBy(c => Math.Round(c.At.Y / 20)).ThenBy(c => c.At.X).ToList(); /* a plot with a bar of its own has the last two buttons beside its title */ bool Last((string Tip, Point At) c) => c.Tip.StartsWith("Open curves") || c.Tip.StartsWith("Copy or save") || c.Tip.StartsWith("Own window"); bool right = l.Where(Last).All(a => !l.Any(b => !Last(b) && Math.Abs(b.At.Y - a.At.Y) < 10 && b.At.X > a.At.X)); l = [.. l.Where(c => !Last(c)), .. l.Where(Last)]; int Rank(string t) => Array.FindIndex(IconOrder, k => k.Split('|').Any(t.StartsWith)); var known = l.Select(c => Rank(c.Tip)).Where(r => r >= 0).ToList(); int fit = l.FindIndex(c => c.Tip.StartsWith("Fit all")); var late = fit < 0 ? [] : l.Skip(fit).Where(c => Rank(c.Tip) < 0 && !c.Tip.StartsWith("Scroll")).Select(c => c.Tip.Split(':')[0]).ToArray(); if (known.Count < 3) continue;
                    Check($"{MainWindow.TabNames[tab]}, {box.Title}", known.SequenceEqual(known.Order()) && right && late.Length == 0, string.Join(", ", l.Select(c => { string s = c.Tip.Split(':', '\n', '.')[0]; return s.Length > 24 ? s[..24] : s; })) + (late.Length > 0 ? $"; after Fit all: {string.Join(", ", late)}" : ""));
                }
            }
            w.Tab = 0;
        });
        await Part("Fixed limits", async () =>
        {
            string on = Brush("OnBrush"), off = Brush("TextPrimary"); foreach (int tab in new[] { 0, 1, 2, 3, 4 })
            {
                w.Tab = tab; await Task.Delay(250); foreach (var box in All<PlotBox>(w.Page!).Where(b => b.IsVisible)) if (All<MultiPlot>(box).FirstOrDefault(q => q.IsVisible) is { } plot && All<Button>(box).FirstOrDefault(b => TipOf(b).StartsWith("Axis limits")) is { } b)
                {
                    string before = Color(b); plot.SetPin("", true, plot.VisibleX.Left); plot.Redraw(); await Task.Delay(100); string pinned = Color(b), tip = TipOf(b); plot.FitAll(); await Task.Delay(100); Check($"{MainWindow.TabNames[tab]}, {plot.PlotName}: green only with a fixed limit", before == off && pinned == on && tip.Contains("fixed") && Color(b) == off, $"{before}, {pinned}, {Color(b)}");
                }
            }
            w.Tab = 1; await Task.Delay(200); var t = w.View<TimePage>(1); var scale = All<Button>(w.Page!).First(b => TipOf(b).StartsWith("Color scale")); string free = Color(scale); u.MapLo = -90; w.RefreshAll(); await Task.Delay(100); string held = Color(scale); u.MapLo = double.NaN; w.RefreshAll(); await Task.Delay(100); Check("color scale of the waterfall", free == off && held == on && Color(scale) == off); w.Tab = 0;
        });
        await Part("Without B17", async () =>
        {
            if (real) { bool has = w.Info!.HasIq; Check("the wizards belong to the options of this unit", Wizards.Catalog.For(w).Any(e => e.Key == "iq") == has, has ? "with B17" : "without B17"); return; }
            async Task Look(bool want, string when)
            {
                w.View<ConnectionsPage>(MainWindow.ConnectTab).ShowRear(true); w.RefreshAll(); await Task.Delay(300); string[] words = [.. Words(w)]; bool card = words.Any(t => t == "I/Q and IF connectors"), wizard = Wizards.Catalog.For(w).Any(e => e.Key == "iq"); var m = new ContextMenu(); Wizards.Catalog.Fill(m, w); bool menu = m.Items.OfType<MenuItem>().Any(i => $"{i.Header}".Contains("I/Q")); var d = Wizards.Catalog.List(w); bool window = LogicalTexts(d.Content).Any(t => t.Contains("I/Q and IF interface")); d.Close(); bool row = !w.Connected || Routing.Rear(w, w.Info!).Any(r => r.Name == "I/Q CH 1" || r.Name.StartsWith("IF 3"));
                if (!w.Connected) row = want; Check($"{when}: {(want ? "shown" : "hidden")}", card == want && wizard == want && menu == want && window == want && row == want, $"page Connections {card}, wizard {wizard}, menu {menu}, window {window}, connectors {row}"); if (w.Connected) { var p = w.View<UnitPage>(MainWindow.UnitTab); p.View(3); await Task.Delay(500); bool test = p.Self.All.Any(q => q.Name == "IQIF Selftest"); Check($"{when}: its hardware test", test == want && p.Self.All.Count > 5, $"{p.Self.All.Count} tests"); p.View(0); }
            }
            await Look(true, "with the option"); u.Input.RxPath = IqPath.IqInOut; await w.Disconnect(); GpibFactory.Simulator.NoIq = true; await w.Connect(); await Task.Delay(300); Check("the receiver gets its signal from the RF input again", u.Input.RxPath == IqPath.Bypass); await Look(false, "without the option"); Check("only what needs it is away", Routing.Rear(w, w.Info!).Count == 6 && Wizards.Catalog.For(w).Count() == Wizards.Catalog.All.Length - 1); await w.Disconnect(); await Look(false, "remembered without connection"); GpibFactory.Simulator.NoIq = false; await w.Connect(); await Task.Delay(300); await Look(true, "and with the option again"); w.Tab = 0;
        });
        await Part("Connection window", async () =>
        {
            var c = u.Connection; var kept = (c.Backend, c.ComPort); try { foreach (var b in Enum.GetValues<GpibBackend>()) { c.Backend = b; var d = ConnectionWindow.Make(w); d.ShowActivated = false; d.Show(); await Task.Delay(150); var text = All<TextBlock>((FrameworkElement)d.Content).Where(t => t.IsVisible).Select(t => t.Text).ToArray(); bool Has(string s) => text.Any(t => t.StartsWith(s)); bool com = b is GpibBackend.PrologixUsb or GpibBackend.Serial, gpib = b is not (GpibBackend.Serial or GpibBackend.Simulator); Check(GpibFactory.BackendName(b), Has("COM port") == com && Has("Address of the CMU") == gpib && Has("Search") == gpib && Has("The cable goes to COM 1") == (b == GpibBackend.Serial), string.Join(" | ", text.Where(t => t.Length is > 1 and < 40))); d.Close(); } } finally { (c.Backend, c.ComPort) = kept; }
        });
        await Part("Old spelling", async () =>
        {
            await Task.Yield(); string f = Path.Combine(AppPaths.DataDir, "british.json"); File.WriteAllText(f, "{ \"Sweep\": { \"Centre\": 123e6, \"Start\": 100e6, \"Stop\": 146e6 }, \"Signal\": { \"Centre\": 433.92e6 }, \"ChannelCentre\": 145e6, \"Markers\": [ { \"Number\": 1, \"F\": 1e8, \"Colour\": \"#112233\" } ] }"); var o = UiState.Read(f); Check("settings of version 1.6 are kept", o.Signal.Center == 433.92e6 && o.Sweep.Start == 100e6 && o.ChannelCenter == 145e6 && o.Markers[0].Color == "#112233", $"{o.Signal.Center}, {o.ChannelCenter}, {o.Markers[0].Color}"); string now = Path.Combine(AppPaths.DataDir, "american.json"); o.Write(now); string t = File.ReadAllText(now); Check("and written with the new names", !t.Contains("Centre") && !t.Contains("Colour"));
        });
    }
    /// <summary>The width of the longest word: the names wrap between words.</summary>
    private static double Wide(TextBlock t) => t.Text.Split(' ').Max(s => { var q = new TextBlock { Text = s, FontSize = t.FontSize, FontFamily = t.FontFamily, FontWeight = t.FontWeight }; q.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return q.DesiredSize.Width; });
    private static IEnumerable<string> LogicalTexts(object? o) { if (o is TextBlock t) yield return t.Text; else if (o is DependencyObject d) foreach (var c in LogicalTreeHelper.GetChildren(d)) foreach (string s in LogicalTexts(c)) yield return s; }
}
