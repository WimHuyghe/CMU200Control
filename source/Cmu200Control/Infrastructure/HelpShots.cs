// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Cmu200.App.Controls;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.Core.Comm;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>Pictures of all pages and dialogs with the simulator, for the help and to check the layout.</summary>
public static partial class HelpShots
{
    private static string _dir = "", _sfx = "";
    public static MainWindow CreateWindow(App app, bool dark, double w = 1560, double h = 960, GpibConnection? c = null)
    {
        AppPaths.BaseDirOverride = AppPaths.Ensure(Path.Combine(Path.GetTempPath(), $"Cmu200Control_test_{Environment.ProcessId}")) + Path.DirectorySeparatorChar; ThemeManager.Apply(dark); var u = new UiState { Dark = dark, Connection = c ?? new() { Backend = GpibBackend.Simulator, Address = 20 } };
        var m = new MainWindow(u, []) { Width = w, Height = h, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0, ShowActivated = false, Confirm = _ => true }; app.MainWindow = m; m.Show(); return m;
    }
    public static void CleanUp() { try { if (AppPaths.BaseDirOverride is { } d && d.Contains("Cmu200Control_test_")) Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static async Task Until(Func<bool> ok, int ms = 8000) { long end = Environment.TickCount64 + ms; while (!ok() && Environment.TickCount64 < end) await Task.Delay(40); }

    public static BitmapSource Render(Window w)
    {
        var e = (FrameworkElement)w.Content; e.UpdateLayout(); var g = e.Margin; double x = e.ActualWidth + g.Left + g.Right, y = e.ActualHeight + g.Top + g.Bottom; var v = new DrawingVisual(); using (var dc = v.RenderOpen()) { dc.DrawRectangle(w.Background, null, new Rect(0, 0, x, y)); dc.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, x, y) }, null, new Rect(0, 0, x, y)); }
        var r = new RenderTargetBitmap((int)Math.Ceiling(x), (int)Math.Ceiling(y), 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }
    public static async Task Shot(Window w, string name) { await Task.Delay(450); PlotKit.SavePng(Render(w), Path.Combine(_dir, name + _sfx + ".png")); }
    private static async Task Dialog(Window d, string name) { d.ShowActivated = false; d.WindowStartupLocation = WindowStartupLocation.Manual; d.Left = d.Top = 20; d.Show(); await Shot(d, name); d.Close(); }

    /// <summary>The buttons, fields and menus of everything that has a page of explanation, for the help: all pages in all their modes, the dialogs and the wizards. The file goes to source/Cmu200Control/Help.</summary>
    public static async Task<string> Collect(MainWindow w)
    {
        var c = new HelpParts.Collector(); var u = w.Ui; var (follows, markers) = (u.Follows.ToList(), u.Markers.ToList()); u.Follows.Clear(); u.Markers.Clear(); void Cards() { foreach (var q in new SideCard[] { w.UnitCard, w.InputCard, w.GeneratorCard, w.Generator2Card, w.OutputsCard }) c.Visit(q.Root); if (w.Page is { } p) { foreach (var q in p.Cards) c.Visit(q); c.Visit(p.Content); } }
        async Task Page(int tab, int wait = 120) { w.NewPages(); w.Tab = tab; w.RefreshAll(); await Task.Delay(wait); Cards(); }
        // always the same state, so the same buttons and results are there
        w.GeneratorOn(false); (u.Generator.Modulation, u.Generator.ListOn, u.Generator.Hopping, u.Generator.Pulses, u.Generator.Frequency, u.Generator.Output, u.Input.Connector, u.Signal.Center) = (Modulation.Off, false, false, false, 1e9, "RF3", "RF2", 1e9); u.Generator.Level = -20; w.GeneratorOn(true); await Task.Delay(300); w.NewPages(); w.Tab = 0; w.RefreshAll(); w.Single(); await Until(() => !w.Running && w.Data.Spectrum != null, 9000); await Task.Delay(300);
        c.Visit(w.Content); u.LowerOpen = true; u.Markers.Add(new() { F = 1e9 }); foreach (var v in Enum.GetValues<SpectrumView>()) { u.View = v; await Page(0); } u.Follows.Add(new()); await Page(1); await Page(2); u.PowerBurst = false; foreach (var m in Enum.GetValues<PowerMode>()) { u.Power.Mode = m; await Page(3); } u.PowerBurst = true; await Page(3); u.PowerBurst = false; u.Power.Mode = PowerMode.Selective;
        foreach (var j in Enum.GetValues<ResponseJob>()) { u.Response.Job = j; await Page(4); for (int i = 0; i < 3; i++) { w.View<ResponsePage>(4).Low.Go(i); await Task.Delay(60); Cards(); } } u.Response.Job = ResponseJob.Transmission; foreach (var m in Enum.GetValues<AudioMode>()) { u.Audio.Mode = m; await Page(MainWindow.AudioTab); } foreach (var m in Enum.GetValues<Modulation>()) { u.Generator.Modulation = m; await Page(MainWindow.GeneratorTab); } u.Generator.Modulation = Modulation.Off; u.Generator.Hopping = true; await Page(MainWindow.GeneratorTab); u.Generator.Hopping = false; await Page(MainWindow.Generator2Tab); await Page(MainWindow.UnitTab); await Page(MainWindow.ConnectTab);
        // the boxes of every page, as a table of contents
        for (int i = 0; i < MainWindow.TabNames.Length; i++) { w.Tab = i; await Task.Delay(60); if (w.Page!.Measures != null) { w.Single(); await Task.Delay(300); await Until(() => !w.Running, 9000); await Task.Delay(250); } foreach (var t in w.Tiles) if (t.Caption.Length > 0 && t.IsVisible) c.Whole(t, MainWindow.TabKeys[i]); c.Boxes(MainWindow.TabKeys[i], [.. SelfTest.All<Border>(w.Page!).Where(b => b.IsVisible && (b is PlotBox || UiBuild.TitleOf(b).Title.Length > 0)), .. w.Page!.Cards]); }
        void Dialog(Window d, string key) { c.Whole(d, key); c.Visit(d.Content); d.Close(); } var was = u.Connection.Backend; foreach (var b in Enum.GetValues<GpibBackend>()) { u.Connection.Backend = b; Dialog(ConnectionWindow.Make(w), "connection"); } u.Connection.Backend = was; Dialog(SettingsWindow.Make(w), "settings"); u.Maths.Add(new() { Name = "M" }); Dialog(MathsWindow.Make(w), "maths"); u.Maths.Clear(); Dialog(PropertiesWindow.Make(w, new() { Name = "Curve", X = [1e8, 2e8], Y = [1, 2], YUnit = "dBm" }), "properties"); Dialog(LimitsWindow.Make(w, new() { F = [1e8, 2e8], Level = [-10, -20] }), "limits");
        var losses = u.Corrections.ToArray(); u.Corrections.Clear(); u.Corrections.Add(new() { Name = "Loss 1", Connector = "RF2", F = [1e8, 2e9], Loss = [1, 2] }); CalibrationWindow.Open(w); CalibrationWindow.Now!.Select(u.Corrections[0]); await Task.Delay(150); foreach (var tab in SelfTest.All<TabControl>(CalibrationWindow.Now!.Window).Take(1).SelectMany(t => t.Items.OfType<TabItem>())) { tab.IsSelected = true; await Task.Delay(60); c.Whole((DependencyObject)tab.Content, "calibration"); c.Visit(tab.Content); } CalibrationWindow.Now!.Window.Close(); u.Corrections.Clear(); u.Corrections.AddRange(losses);
        foreach (var e in Wizards.Catalog.All) { var g = Wizards.Catalog.Start(w, e.Key); await Task.Delay(120); c.Whole(g.Window, "wizard " + e.Key); c.Visit(g.Window.Content); g.Window.Close(); } u.Markers.Clear(); u.Follows.Clear(); u.Follows.AddRange(follows); u.Markers.AddRange(markers); w.NewPages(); w.RefreshAll(); return c.Text();
    }
    private static async Task Parts(MainWindow w) => await File.WriteAllTextAsync(Path.Combine(_dir, "HelpParts.txt"), (await Collect(w)).Replace("\n", "\r\n"), new System.Text.UTF8Encoding(false));

    public static async Task RunAsync(App app, string folder, bool dark, string only)
    {
        int code = 0; try
        {
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown; Directory.CreateDirectory(folder); (_dir, _sfx) = (folder, dark ? "" : "_light"); bool Want(string p) => only.Length == 0 || only.Replace('_', ' ').Split(',').Contains(p); var w = CreateWindow(app, dark);
            if (Want("empty")) await Shot(w, "00_empty"); await w.Connect(); w.Ui.Generator.Level = -20; w.GeneratorOn(true); await Task.Delay(300);
            if (Want("dialogs2"))
            {
                w.Traces.Add(new Core.Data.Trace { Name = "Test curve", X = [1e8, 2e8, 3e8], Y = [-10, -20, -15], Color = "#F2A33A", Time = DateTime.Today.AddHours(12) }); w.List.Rebuild(); foreach (var (name, make) in new (string, Func<Window>)[] { ("connection", () => ConnectionWindow.Make(w)), ("settings", () => SettingsWindow.Make(w)), ("calculate", () => MathsWindow.Make(w)), ("curve", () => PropertiesWindow.Make(w, w.Traces[^1])), ("limit", () => LimitsWindow.Make(w, new Core.Data.LimitLine { Name = "Mask", F = [1e8, 2e8, 3e8], Level = [-10, -20, -20] })), ("about", () => new AboutWindow()), ("log", () => new LogWindow()) }) await Dialog(make(), "d_" + name); w.Traces.Clear(); w.List.Rebuild();
            }
            if (Want("analysis"))
            {
                w.Tab = 0; w.Ui.Sweep.Set(990e6, 1010e6); w.Changed(); var p = w.View<SpectrumPage>(0); (w.Ui.ShowMax, w.Ui.ShowMin, w.Ui.ShowBand, w.Ui.ShowPeaks) = (true, true, true, true); w.Ui.Limits.Add(new() { Name = "Mask", F = [990e6, 999e6, 999e6, 1001e6, 1001e6, 1010e6], Level = [-75, -75, -10, -10, -75, -75] }); w.Run(true); await Task.Delay(2500); p.AddMarker(1e9); w.Ui.Markers[^1].Follow = true; p.AddMarker(1.0005e9); w.Ui.Markers[^1].Kind = MarkerKind.Noise; w.Ui.View = SpectrumView.Markers; p.KeepShown(); w.RefreshAll(); await Task.Delay(700); w.Run(false); await Shot(w, "10_markers"); p.AddNear(1.0095e9); p.AddMarker(9.95e8); await Task.Delay(300); var sorted = SelfTest.All<Views.ResultTable>(w).First(t => t.IsVisible); sorted.SortBy(2); await Task.Delay(300); await Shot(w, "10_sorted");
                foreach (var v in new[] { SpectrumView.Peaks, SpectrumView.Channels, SpectrumView.Bandwidth, SpectrumView.Limits }) { w.Ui.View = v; w.NewPages(); w.Touch(); await Shot(w, "11_" + v.ToString().ToLowerInvariant()); } w.Ui.HarmonicCount = 5; w.Ui.ShowPeaks = false; var (f1, f2, fg) = (w.Ui.Sweep.Start, w.Ui.Sweep.Stop, w.Ui.Generator.Frequency); w.Ui.Generator.Frequency = 4e8; w.ApplyGenerator(); w.Ui.Limits.Clear(); w.Ui.Markers.Clear(); (w.Ui.ShowMax, w.Ui.ShowMin, w.Ui.ShowBand) = (false, false, false); w.Traces.Clear(); w.Ui.Sweep.Set(3e8, 2.2e9); w.Changed(); await Task.Delay(500); w.Single(); await Task.Delay(300); await Until(() => !w.Running, 20000); w.Ui.View = SpectrumView.Harmonics; w.NewPages(); p = w.View<SpectrumPage>(0); var busy = p.MeasureHarmonics(); await Task.Delay(3000); await Shot(w, "11_harmonics_busy"); await busy; await Shot(w, "11_harmonics"); var g0 = w.Ui.Generator; (g0.Frequency, g0.Modulation, g0.FmFrequency, g0.FmDeviation) = (1e9, Modulation.Fm, 2000, 75e3); w.ApplyGenerator(); w.Ui.Sweep.Set(999.75e6, 1000.25e6); var (ex0, th0) = (w.Ui.Excursion, w.Ui.Threshold); (w.Ui.Sweep.AutoRbw, w.Ui.Sweep.Rbw, w.Ui.ShowPeaks, w.Ui.View, w.Ui.Excursion, w.Ui.Threshold) = (false, 5000, true, SpectrumView.Peaks, 15, -80); w.NewPages(); w.Changed(); await Task.Delay(500); w.Single(); await Task.Delay(300); await Until(() => !w.Running, 20000); await Task.Delay(300); await Shot(w, "11_fm"); g0.Modulation = Modulation.Off; w.ApplyGenerator(); (w.Ui.Sweep.AutoRbw, w.Ui.ShowPeaks, w.Ui.View, w.Ui.Excursion, w.Ui.Threshold) = (true, false, SpectrumView.Harmonics, ex0, th0); w.Ui.Generator.Frequency = fg; w.ApplyGenerator(); w.Ui.Sweep.Set(f1, f2); (w.Ui.ShowMax, w.Ui.ShowMin, w.Ui.ShowBand, w.Ui.ShowPeaks, w.Ui.Persistence) = (false, false, false, false, true); w.Ui.Limits.Clear(); w.Ui.Markers.Clear(); w.Ui.View = SpectrumView.Peaks; w.Traces.Clear(); w.List.Rebuild(); w.NewPages(); w.Ui.Generator.Modulation = Modulation.Fm; w.Ui.Generator.FmDeviation = 2e5; w.Ui.Sweep.Set(999.4e6, 1000.6e6); w.Ui.Averages = 100; w.ApplyGenerator(); w.Run(true); await Until(() => w.Data.Stats.Count >= 100, 25000); await Shot(w, "12_persistence"); w.Ui.Averages = 0; w.Run(false); w.Ui.Persistence = false; w.Ui.Generator.Modulation = Modulation.Off; w.ApplyGenerator();
            }
            if (Want("layout"))
            {
                w.Tab = 0; w.Run(true); await Task.Delay(1500); w.ShowPanel(false); var pl = w.View<SpectrumPage>(0).Plot; pl.SetCursors(true); pl.SetLevels(true); await Shot(w, "20_minimized"); w.ShowPanel(true); (w.Width, w.Height) = (1100, 700); for (int i = 0; i < 8; i++) { w.Tab = i; if (w.Page!.Measures != null) w.Single(); await Task.Delay(900); await Shot(w, $"21_small_{i + 1}"); } (w.Width, w.Height) = (1560, 960);
            }
            if (Want("parts")) await Parts(w);
            if (Want("whatsthis"))
            {
                // the window of "What's this?": a page as a whole, a clicked button, and pages with tables
                async Task Page(string name, DependencyObject? at, string? topic = null) { var (t, d) = at == null ? (HelpTopics.Find(topic), null) : ClickHelp.Hit(at); if (t == null) return; var h = HelpWindow.Open(w, t, d, at == null ? null : HelpParts.At(at)); h.Height = 1000; await Task.Delay(500); await Shot(h, "24_" + name); }
                w.Tab = 0; w.Single(); await Until(() => !w.Running, 8000); await Page("spectrum", SelfTest.All<System.Windows.Controls.Primitives.ButtonBase>(w.Page!).First(b => (b.ToolTip as string)?.StartsWith("Persistence") == true)); await Page("input", SelfTest.All<System.Windows.Controls.ComboBox>(w.InputCard.Root).First()); await Page("peaks", null, "peaks"); w.Tab = 1; await Task.Delay(500); await Page("waterfall", null, "plot:waterfall"); await Page("amplifier", null, "wizard amplifier"); await Page("numbers", null, "numbers"); HelpWindow.Open(w, HelpTopics.All[0]).Close();
            }
            if (Want("strip"))
            {
                // the minimized panel of every page beside each other
                w.ShowPanel(false); var l = new List<BitmapSource>(); for (int i = 0; i < MainWindow.TabNames.Length; i++) { w.Tab = i; await Task.Delay(300); await Shot(w, "x"); string f = Path.Combine(_dir, "x" + _sfx + ".png"); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.UriSource = new Uri(f); b.EndInit(); l.Add(new CroppedBitmap(b, new Int32Rect(0, 195, Math.Min(90, b.PixelWidth), b.PixelHeight - 195))); File.Delete(f); }
                var v = new DrawingVisual(); using (var d = v.RenderOpen()) for (int i = 0; i < l.Count; i++) d.DrawImage(l[i], new Rect(i * 94, 0, l[i].PixelWidth, l[i].PixelHeight)); var r = new RenderTargetBitmap(94 * l.Count, l[0].PixelHeight, 96, 96, PixelFormats.Pbgra32); r.Render(v); PlotKit.SavePng(r, Path.Combine(_dir, "22_strips" + _sfx + ".png")); w.ShowPanel(true);
            }
            if (Want("pins")) { w.Tab = 0; w.Run(true); await Task.Delay(1500); var pl = w.View<SpectrumPage>(0).Plot; pl.SetPin(SpectrumPage.LevelGroup, false, 0); pl.Redraw(); await Task.Delay(500); await Shot(w, "23_pins"); pl.FitAll(); w.Run(false); }
            if (Want("rs232")) { var with = w.Ui.Connection; var was = with.Backend; await w.Disconnect(); (with.Backend, with.ComPort) = (GpibBackend.Serial, "COM1"); await Dialog(ConnectionWindow.Make(w), "d_rs232"); with.Backend = was; await w.Connect(); }
            if (Want("markers"))
            {
                w.Tab = 0; w.Ui.Sweep.Set(999e6, 1001e6); w.Ui.Generator.Modulation = Modulation.Am; (w.Ui.Generator.ModFrequency, w.Ui.Generator.AmDepth) = (250e3, 60); w.Ui.Generator.Level = -20; w.ApplyGenerator(); w.Changed(); var p = w.View<SpectrumPage>(0); w.Run(true); await Task.Delay(1500); foreach (var (f, k, name) in new[] { (1e9, MarkerKind.Normal, ""), (1.00025e9, MarkerKind.Delta, "Upper sideband"), (.99975e9, MarkerKind.Delta, ""), (1.0007e9, MarkerKind.Noise, "Noise") }) { p.AddMarker(f); (p.Marker!.Kind, p.Marker.Name, p.Marker.Follow) = (k, name, k is MarkerKind.Delta); } p.Marker = w.Ui.Markers[2]; await Task.Delay(500); await Shot(w, "12_markers"); w.Ui.Markers[2].Visible = false; p.Marker = w.Ui.Markers[1]; w.Ui.MarkerValues = false; await Shot(w, "12_markers_names"); w.Ui.MarkerValues = true; p.Plot.SetAuto(false, true);
                w.Ui.Follows.Clear(); w.Tab = 1; var t = w.View<TimePage>(1); t.Add(new() { Marker = 1 }); t.Add(new() { Marker = 2, Kind = FollowKind.Difference }); await Task.Delay(3000); await Shot(w, "12_markers_time"); if (w.Question(2) is { } ask) await Dialog(ask, "12_warning"); w.Run(false); w.Ui.Markers.Clear(); w.Ui.Follows.Clear(); w.Ui.Follows.Add(new()); w.Ui.Generator.Modulation = Modulation.Off; w.ApplyGenerator(); w.NewPages();
            }
            if (Want("spectrum")) { w.Tab = 0; w.Single(); await Until(() => !w.Running && w.Data.Spectrum != null, 8000); await Task.Delay(200); w.View<SpectrumPage>(0).KeepShown(); w.Run(true); await Task.Delay(1500); await Shot(w, "01_spectrum"); w.Traces.Clear(); w.List.Rebuild(); }
            if (Want("long"))
            {
                w.Tab = 0; w.Ui.Sweep.Set(997.5e6, 1002.5e6); (w.Ui.Sweep.AutoRbw, w.Ui.Sweep.Rbw) = (false, 1e3); w.Changed(); w.Run(true); await Task.Delay(7500); await Shot(w, "13_long"); File.AppendAllText(Path.Combine(_dir, "long.txt"), w.ProgressText + "\n"); var boxes = new List<System.Windows.Controls.ComboBox>(); void Look(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.ComboBox b) boxes.Add(b); Look(c); } } Look(w);
                foreach (var (what, name) in new[] { ("Resolution bandwidth", "14_rbw"), ("Width of the spectrum", "14_span") }) { var b = boxes.First(q => q.ToolTip is string t && t.Contains(what)); w.Run(false); w.Ui.Sweep.Set(1e9 - 135e3, 1e9 + 135e3); w.RefreshAll(); b.IsDropDownOpen = true; await Task.Delay(700); if (b.Template.FindName("PART_Popup", b) is System.Windows.Controls.Primitives.Popup { Child: FrameworkElement pc }) { var r = new RenderTargetBitmap((int)Math.Ceiling(pc.ActualWidth), (int)Math.Ceiling(pc.ActualHeight), 96, 96, PixelFormats.Pbgra32); r.Render(pc); PlotKit.SavePng(r, Path.Combine(_dir, name + _sfx + ".png")); } b.IsDropDownOpen = false; }
            }
            if (Want("time")) { w.Tab = 1; w.Run(true); await Task.Delay(3000); await Shot(w, "02_time"); }
            if (Want("signal")) { w.Tab = 2; var g = w.Ui.Generator; (g.Modulation, g.FmFrequency, g.FmDeviation) = (Modulation.Fm, 5e3, 75e3); w.ApplyGenerator(); (w.Ui.Views[0], w.Ui.Views[1], w.Ui.Views[2], w.Ui.Views[3]) = (SignalView.Spectrogram, SignalView.Constellation, SignalView.Frequency, SignalView.Report); w.RefreshAll(); w.Changed(); w.Run(true); await Task.Delay(2500); await Shot(w, "03_signal"); g.Modulation = Modulation.Off; w.ApplyGenerator(); }
            if (Want("alone"))
            {
                var g = w.Ui.Generator; w.Tab = 0; w.Ui.Sweep.Set(999.8e6, 1000.2e6); (g.Modulation, g.FmFrequency, g.FmDeviation) = (Modulation.Fm, 5e3, 40e3); w.ApplyGenerator(); (w.Ui.Persistence, w.Ui.ShowNow) = (true, false); w.Traces.Clear(); w.List.Rebuild(); if (w.ListButton.IsChecked != true) { w.ListButton.IsChecked = true; w.ListButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); } w.RefreshAll(); w.Changed(); w.Run(true); await Task.Delay(4000); await Shot(w, "25_persistence_alone"); w.ListButton.IsChecked = false; w.ListButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); (w.Ui.Persistence, w.Ui.ShowNow) = (false, true);
                w.Tab = 2; foreach (var (mod, name) in new[] { (Modulation.Fm, "fm"), (Modulation.Am, "am"), (Modulation.Off, "carrier") }) { g.Modulation = mod; w.ApplyGenerator(); (w.Ui.Views[0], w.Ui.Views[1], w.Ui.Views[2], w.Ui.Views[3]) = (SignalView.Spectrogram, SignalView.Constellation, SignalView.Spectrum, SignalView.Level); w.RefreshAll(); w.Changed(); w.Run(true); await Task.Delay(1800); await Shot(w, "25_signal_" + name); }
                w.Run(false); g.Modulation = Modulation.Off; w.ApplyGenerator(); w.Tab = 3; (w.Ui.PowerUpper, w.Ui.PowerLower) = (-15, -30); w.RefreshAll(); w.Changed(); w.Touch(); await Task.Delay(300); await Shot(w, "25_power_before"); w.Run(true); await Task.Delay(2500); await Shot(w, "25_power_limits"); (w.Ui.Relative, w.Ui.ReferenceDbm) = (true, -22); w.RefreshAll(); await Task.Delay(500); await Shot(w, "25_power_relative"); w.Ui.PowerBurst = true; w.RefreshAll(); w.Changed(); await Task.Delay(1500); await Shot(w, "25_power_burst"); w.Run(false); (w.Ui.PowerBurst, w.Ui.Relative, w.Ui.PowerUpper, w.Ui.PowerLower) = (false, false, double.NaN, double.NaN);
            }
            if (Want("power")) { w.Tab = 3; w.Run(true); await Task.Delay(2500); await Shot(w, "04_power"); }
            if (Want("response")) { w.Tab = 4; w.Run(true); await Task.Delay(5000); await Shot(w, "05_response"); }
            if (Want("steps")) { w.Run(false); await Task.Delay(300); w.Tab = MainWindow.GeneratorTab; w.Ui.Generator.List = Core.Instrument.ListStep.Fill((900e6, -30), (920e6, -20), 11, false, Core.Instrument.ListDirection.UpAndDown); w.RefreshAll(); await Task.Delay(300); var gp = w.View<GeneratorPage>(MainWindow.GeneratorTab); gp.Steps.Edit(2, 1); await Shot(w, "26_steps"); gp.Steps.EditBox!.Text = "905.5 MHz"; await gp.Steps.Press(System.Windows.Input.Key.Tab); await Shot(w, "26_steps_level"); (w.Width, w.Height) = (1100, 700); await Task.Delay(300); await Shot(w, "26_steps_small"); (w.Width, w.Height) = (1560, 960); }
            if (Want("tones")) { var a = w.Ui.Audio; (a.Channels, a.Mode) = (2, Core.Measure.AudioMode.Multitone); (a.Ch[0].TotalLevel, a.Ch[0].Reference, a.Ch[0].ReferenceLevel) = (1, 0, .1); w.Tab = MainWindow.AudioTab; w.ApplyAudio(); w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 10000); await Shot(w, "26_tones_same"); a.SameForBoth = false; w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 10000); await Shot(w, "26_tones_own"); a.SameForBoth = true;
                var ap = w.View<AudioPage>(MainWindow.AudioTab); foreach (var q in a.Ch[0].Tones) (q.Lower, q.Upper) = (-7, 1); a.Ch[0].Tones[4].On = false; a.Ch[0].Reference = -1; w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 10000); ap.Table.Edit(2, 3); await Shot(w, "26_tones_edit"); ap.Table.Leave(); w.Run(true); await Task.Delay(1500); await Shot(w, "26_tones_run"); w.Run(false); (w.Width, w.Height) = (1100, 700); await Task.Delay(300); await Shot(w, "26_tones_small"); (w.Width, w.Height) = (1560, 960);
                a.Mode = Core.Measure.AudioMode.Sweep; a.Sweep.Points = 201; w.RefreshAll(); w.Changed(); w.Single(); await Task.Delay(1800); await Shot(w, "26_sweep_run"); w.Run(false); a.Sweep.Points = 31; a.Mode = Core.Measure.AudioMode.Harmonics; w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 10000); await Shot(w, "26_harmonics"); a.Mode = Core.Measure.AudioMode.Values; w.RefreshAll(); w.Changed(); w.Run(true); await Task.Delay(1500); await Shot(w, "26_values_run"); w.Run(false); foreach (var q in a.Ch[0].Tones) (q.Lower, q.Upper, q.On) = (double.NaN, double.NaN, true); }
            if (Want("generator")) { w.Run(false); await Task.Delay(400); w.Tab = MainWindow.GeneratorTab; w.Ui.Generator.List = Core.Instrument.ListStep.Fill((900e6, -30), (920e6, -20), 11, false, Core.Instrument.ListDirection.UpAndDown); w.RefreshAll(); await Shot(w, "06_generator"); w.Generator2On(true); w.Tab = MainWindow.Generator2Tab; await Shot(w, "06_generator2"); w.Generator2On(false); }
            if (Want("unit")) { w.Tab = MainWindow.UnitTab; await Shot(w, "07_unit"); w.Tab = MainWindow.ConnectTab; await Shot(w, "07_connections"); w.Ui.Input.RxPath = IqPath.IqInOut; w.View<ConnectionsPage>(MainWindow.ConnectTab).ShowRear(true); w.RefreshAll(); await Shot(w, "07_connections_rear"); w.Ui.Input.RxPath = IqPath.Bypass; w.View<ConnectionsPage>(MainWindow.ConnectTab).ShowRear(false); }
            if (Want("audio"))
            {
                var a = w.Ui.Audio; a.Channels = 2; foreach (var q in a.Ch) { q.Out.On = true; q.Out.Level = .5; q.In.On = true; } w.Tab = MainWindow.AudioTab; w.ApplyAudio(); w.Changed(); w.Run(true); await Task.Delay(6000); await Shot(w, "15_audio_values");
                a.Channels = 0; a.Mode = Core.Measure.AudioMode.Sweep; a.Sweep.Points = 41; w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 30000); await Shot(w, "15_audio_sweep"); a.Mode = Core.Measure.AudioMode.Multitone; w.RefreshAll(); w.Single(); await Until(() => !w.Running, 10000); await Shot(w, "15_audio_tones"); a.Mode = Core.Measure.AudioMode.Harmonics; w.RefreshAll(); w.Single(); await Until(() => !w.Running, 10000); await Shot(w, "15_audio_harmonics");
            }
            if (Want("audiobad")) { var a = w.Ui.Audio; a.Channels = 0; Core.Comm.GpibFactory.Simulator.AudioCable[0] = false; foreach (var q in a.Ch) (q.Out.On, q.In.On) = (true, true); w.Tab = MainWindow.AudioTab; foreach (var (mode, name) in new[] { (Core.Measure.AudioMode.Harmonics, "harmonics"), (Core.Measure.AudioMode.Multitone, "tones"), (Core.Measure.AudioMode.Values, "values") }) { a.Mode = mode; w.ApplyAudio(); w.RefreshAll(); w.Changed(); w.Single(); await Until(() => !w.Running, 12000); await Shot(w, "16_nocable_" + name); } Core.Comm.GpibFactory.Simulator.AudioCable[0] = true; }
            if (Want("follow"))
            {
                var o = w.Ui.Audio.Ch; (o[0].Out.Source, o[0].Out.On) = (Core.Measure.AudioSource.Follow, true); (o[1].Out.Source, o[1].Out.On, o[1].Out.Followed) = (Core.Measure.AudioSource.Follow, true, Core.Measure.FollowedLevel.PeakFrequency); w.Ui.Sweep.Set(990e6, 1010e6); w.ApplyAudio(); w.Tab = 0; w.Changed(); w.RefreshAll(); w.Run(true); await Task.Delay(2500); await Shot(w, "17_follow_spectrum"); o[0].Out.Followed = Core.Measure.FollowedLevel.Power; o[1].Out.Followed = Core.Measure.FollowedLevel.PowerFrequency; w.Ui.Power.Mode = Core.Measure.PowerMode.Tracking; w.ApplyAudio(); w.Tab = 3; w.Changed(); w.RefreshAll(); await Task.Delay(2500); await Shot(w, "17_follow_power"); w.Run(false);
            }
            if (Want("part"))
            {
                w.Ui.SimulatedDut = (int)Core.Instrument.SimDut.Cable; w.SimDutChanged(); w.Tab = 4; var p = w.View<ResponsePage>(4); (w.Ui.Response.Start, w.Ui.Response.Stop, w.Ui.Response.Points) = (100e6, 2.5e9, 201); w.Changed(); w.RefreshAll(); await ResponsePage.Calibrate(w, "thru"); w.Ui.SimulatedDut = (int)Core.Instrument.SimDut.LowPass; w.SimDutChanged(); w.Single(); await Until(() => !w.Running && w.Data.Response?.Complete == true, 25000); await Shot(w, "18_lowpass"); p.Plot.Zoom(.5, 1); w.Ui.AnalyzeVisible = true; w.RefreshAll(); w.Touch(); await Task.Delay(400); await Shot(w, "18_part"); w.Ui.AnalyzeVisible = false;
            }
            if (Want("component"))
            {
                w.Ui.SimulatedDut = (int)Core.Instrument.SimDut.Inductor; w.SimDutChanged(); w.Tab = 4; var p = w.View<ResponsePage>(4); (w.Ui.Response.Start, w.Ui.Response.Stop, w.Ui.Response.Points) = (10e6, 1e9, 101); w.Changed(); w.RefreshAll(); w.Single(); await Until(() => !w.Running && w.Data.Response?.Complete == true, 25000); p.Low.Go(1); await Shot(w, "18_component_1"); p.Component(ResponseShow.SeriesZ); await Task.Delay(2500); await Shot(w, "18_component_2"); p.Low.Go(0); await Shot(w, "18_component_3");
            }
            if (Want("calibration"))
            {
                w.Ui.SimulatedDut = (int)Core.Instrument.SimDut.Cable; w.SimDutChanged(); w.Tab = 4; var p = w.View<ResponsePage>(4); var r = w.Ui.Response; (r.Start, r.Stop, r.Points, r.Family, r.LevelFrom, r.LevelTo, r.LevelStep) = (100e6, 2.5e9, 51, true, -40, 0, 10); w.Ui.CalLevels = true; w.Changed(); w.RefreshAll(); var t = p.Calibrate("thru"); await Task.Delay(4000); await Shot(w, "19_calibration"); (w.Width, w.Height) = (1100, 700); await Shot(w, "19_calibration_small"); (w.Width, w.Height) = (1560, 960); await t; w.Single(); await Until(() => !w.Running && w.Data.Family.Count >= 5, 25000); p.Low.Go(2); await Shot(w, "19_calibrated"); double[] x = [.. Enumerable.Range(0, 201).Select(i => 100e6 + i * 12e6)]; double Cable(double f) => -.4 - 1.6 * Math.Sqrt(f / 2.5e9); ResponseCal Of(Func<double, double> y, int hours) => new() { Input = "RF2", Output = "RF3", Time = DateTime.Today.AddHours(hours), X = x, Y = [.. x.Select((f, i) => y(f) + .04 * Math.Sin(i * 1.7))], Level = -10 }; await Dialog(CalibrationCheck.Make(w, Of(f => Cable(f) - 7 / (1 + Math.Pow((f - 1.62e9) / 70e6, 2)), 15), Of(Cable, 9)), "d_direct_bad"); await Dialog(CalibrationCheck.Make(w, Of(Cable, 15), Of(f => Cable(f) + .05, 9)), "d_direct"); await Dialog(CalibrationCheck.Make(w, p.Cal("thru")!, null), "d_direct_levels");
            }
            if (Want("overlay"))
            {
                w.Tab = 0; w.Ui.Sweep.Set(990e6, 1010e6); w.Changed(); w.Run(true); await Task.Delay(1500); w.View<SpectrumPage>(0).KeepShown(); w.Run(false); var t = w.Traces[^1]; t.Note = "Carrier of the test generator, with 20 dB attenuator.\nCable 2, measured before the repair."; w.List.Rebuild(); await Dialog(PropertiesWindow.Make(w, t), "d_overlay"); var tip = new System.Windows.Controls.ToolTip { Content = TraceList.Summary(t) }; tip.Measure(new Size(600, 600)); tip.Arrange(new Rect(tip.DesiredSize)); tip.UpdateLayout(); var b = new RenderTargetBitmap((int)Math.Ceiling(tip.ActualWidth), (int)Math.Ceiling(tip.ActualHeight), 96, 96, PixelFormats.Pbgra32); b.Render(tip); PlotKit.SavePng(b, Path.Combine(_dir, "d_overlay_tip" + _sfx + ".png"));
            }
            if (Want("disk"))
            {
                w.Tab = MainWindow.UnitTab; var v = w.View<UnitPage>(MainWindow.UnitTab); v.View(4); await Until(() => v.Disk.Files.Count > 0 && !v.Disk.Reading, 5000); await Task.Delay(500); await Shot(w, "07_disk"); v.View(0);
            }
            if (Want("persistence"))
            {
                w.Tab = 0; w.Ui.Generator.Modulation = Modulation.Off; w.Ui.Sweep.Set(950e6, 1050e6); w.Ui.Persistence = true; w.Ui.Averages = 50; w.Changed(); w.RefreshAll(); w.Run(true); await Until(() => w.Data.Stats.Count >= 60, 20000); await Shot(w, "12_persistence"); w.Ui.Sweep.Set(999.9e6, 1000.1e6); w.Changed(); await Task.Delay(3000); await Shot(w, "12_persistence_narrow"); w.Run(false); w.Ui.Persistence = false; w.Ui.Averages = 0;
            }
            if (Want("timewindow"))
            {
                w.Tab = 1; w.Run(true); await Task.Delay(9000); await Shot(w, "02_time_9s"); w.Ui.TimeShown = 10; w.RefreshAll(); await Task.Delay(6000); await Shot(w, "02_time_10s"); var pin = SelfTest.All<System.Windows.Controls.Button>(w.Page!).First(b => (b.ToolTip as string)?.StartsWith("Color scale: type") == true); pin.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); await Task.Delay(400); if (PlotTools.LimitsBox is { } box) { box.UpdateLayout(); var r = new RenderTargetBitmap((int)Math.Ceiling(box.ActualWidth * 1.5), (int)Math.Ceiling(box.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); r.Render(box); PlotKit.SavePng(r, Path.Combine(_dir, "02_time_pins.png")); if (box.Parent is System.Windows.Controls.Primitives.Popup q) q.IsOpen = false; } w.Run(false); w.Ui.TimeShown = 0;
            }
            if (Want("trigger"))
            {
                Core.Instrument.SimCmu.External = double.PositiveInfinity; foreach (var (tab, t, n) in new[] { (0, w.Ui.Sweep.Trigger, "spectrum"), (3, w.Ui.Power.Trigger, "power"), (4, w.Ui.Response.Trigger, "response") }) { t.Source = Core.Instrument.TriggerKind.External; w.Tab = tab; w.RefreshAll(); w.Changed(); w.Run(true); await Task.Delay(1500); await Shot(w, "16_trigger_" + n); w.Run(false); t.Source = Core.Instrument.TriggerKind.Free; }
            }
            if (Want("tests"))
            {
                Core.Comm.GpibFactory.Simulator.BadBoard = "Internal AuxTxW LoopPath 1"; w.Tab = MainWindow.UnitTab; var v = w.View<UnitPage>(MainWindow.UnitTab); v.View(3); await Until(() => v.Self.All.Count > 0, 5000); await Shot(w, "07_tests_1"); v.Self.Mark("REF Selftest", "IQIF Selftest", "AUXTX Selftest", "Internal AuxTxW LoopPath 1", "Audio loop 2"); var t = v.Self.Run(); await Task.Delay(9000); await Shot(w, "07_tests_2"); await t; await Shot(w, "07_tests_3"); File.WriteAllText(Path.Combine(_dir, "tests.csv"), v.Self.Csv());
            }
            foreach (var e in Wizards.Catalog.All) if (Want("wizards") || Want("w:" + e.Key))
            {
                w.Ui.EnrF = [10e6, 1e9, 2.7e9]; w.Ui.Enr = [35, 34.26, 33]; w.Ui.Input.Connector = "RF2"; var g = e.Make(w); g.Window.WindowStartupLocation = WindowStartupLocation.Manual; g.Window.Left = g.Window.Top = 20; Wizards.Guide.Show(g); if (!Want("full")) { g.Window.WindowState = WindowState.Normal; (g.Window.Width, g.Window.Height) = (1240, 760); } string n = "w_" + e.Key.Replace(' ', '_').Replace("/", ""); for (int i = 0; i < g.Steps; i++) { g.Go(i); if (g.Step != i) { File.AppendAllText(Path.Combine(folder, "error.txt"), $"{e.Key}: step {i + 1} is not possible: {MainWindow.LastMessage}\n"); code = 3; break; } if (i > 0 && i < g.Steps - 1) await g.RunPage(); if (i == g.Steps - 1) await Task.Delay(1200); await Shot(g.Window, $"{n}_{i + 1}"); } g.Window.Close();
            }
            if (only == "fail") throw new InvalidOperationException("test of the error path"); if (Want("dialogs")) { await Dialog(Wizards.Catalog.List(w), "d_wizards"); foreach (var (name, place, x0, loss) in new (string, string, double[], double[])[] { ("Cable 1", "RF2", [10e6, 1e9, 2.7e9], [.1, .6, 1.2]), ("Attenuator 6 dB", "RF2", [10e6, 1e9, 2.7e9], [5.98, 6.05, 6.2]), ("Notch filter", "RF2", [300e6, 850e6, 900e6, 950e6, 1.8e9], [.5, 1.2, 14, 1.3, .7]), ("Cable 2", "RF3", [10e6, 1e9, 2.7e9], [.3, 1.5, 2.8]) }) w.Ui.Corrections.Add(new() { Name = name, Connector = place, ForInput = place == "RF2", F = x0, Loss = loss });
                double[] x = [.. Enumerable.Range(0, 201).Select(i => 100e6 + 12e6 * i)]; w.Ui.ResponseCals.Clear(); foreach (var (kind, output, input, loss) in new[] { ("open", "RF3", "RF2", 6.4), ("short", "RF3", "RF2", 6.6), ("thru", "RF3", "RF2", 0.0) }) w.Ui.ResponseCals.Add(new() { Kind = kind, Output = output, Input = input, Time = DateTime.Today.AddHours(10.4), Level = -10, X = x, Y = [.. x.Select(f => -loss - .25 - 1.5 * Math.Sqrt(f / 2.5e9) + .06 * Math.Sin(f / 7e7))] }); CalibrationWindow.Open(w); var cw = CalibrationWindow.Now!; cw.Select(w.Ui.Corrections[0]); for (int i = 0; i < 5; i++) { cw.Tab = i; await Shot(cw.Window, $"d_calibration_{i + 1}"); } cw.Window.Close(); w.Ui.Corrections.Clear(); w.Ui.ResponseCals.Clear(); }
            w.Close();
        }
        catch (Exception e) { File.AppendAllText(Path.Combine(folder, "error.txt"), only + ": " + e + "\n"); code = 1; }
        if (App.LastCrash is { } c) { File.WriteAllText(Path.Combine(folder, "crash.txt"), c.ToString()); code = 2; }
        CleanUp(); app.Shutdown(code);
    }
}
