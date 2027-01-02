// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace Cmu200.App.Wizards;

/// <summary>One measurement inside a wizard: how to connect, and what to do then. Run gives a short text with the result, or null when it failed.</summary>
public sealed class Shot(string title, string text, Func<Wiring> picture, Func<IProgress<double>, CancellationToken, Task<string?>> run)
{
    public string Title => title; public string Text => TextNow?.Invoke() ?? text; /// <summary>A text that depends on the settings.</summary>
    public Func<string>? TextNow { get; set; } public Func<Wiring> Picture => picture; public Func<IProgress<double>, CancellationToken, Task<string?>> Run => run; public DateTime? Done { get; set; } public string Result { get; set; } = "";
    /// <summary>What the simulator has between its connectors in this step.</summary>
    public Func<SimDut>? Sim { get; init; } public bool Optional { get; init; } /// <summary>The curves of this step for the plot at the right.</summary>
    public Func<IEnumerable<Curve>>? Curves { get; init; } /// <summary>A result from an earlier session that can be used again; null = none.</summary>
    public Func<string?>? Earlier { get; init; } /// <summary>The curves of this step while it is measured, with the level (true) or the frequency on the x axis; null = nothing yet.</summary>
    public Func<(bool ByLevel, List<Curve> Curves)?>? Live { get; init; } /// <summary>The curves of this step do not belong in one plot with those of the other steps: the plot shows the step that is chosen.</summary>
    public bool Own { get; init; } /// <summary>A large reading above the button, for something that is adjusted while it is measured.</summary>
    public FrameworkElement? Meter { get; init; }
}

/// <summary>
/// A window that leads through a measurement: the steps from left to right at the top, one page per step, Back and Next at the bottom. A wizard works with its own copy of the settings; the generator gets its
/// settings back after every measurement.
/// </summary>
public abstract class Guide
{
    protected readonly MainWindow W; public Window Window { get; } protected UiState Ui => W.Ui; private readonly StackPanel _steps = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) }; private readonly ContentControl _page = new() { Focusable = false }; private readonly Button _back, _next; private readonly StackPanel _extra = new() { Orientation = Orientation.Horizontal }; private readonly string[] _pages; private readonly FrameworkElement?[] _made; public int Step { get; private set; } = -1; public int Steps => _pages.Length;
    public static Guide? Open { get; private set; } private readonly string _key; protected readonly string Help; private CancellationTokenSource? _stop; private readonly int _sim; public bool Busy => _stop != null;

    protected Guide(MainWindow w, string key, string title, params string[] pages)
    {
        W = w; F = new(Changed); _key = key; Help = "wizard " + key; _pages = pages; _made = new FrameworkElement?[pages.Length]; _sim = w.Ui.SimulatedDut; var root = new DockPanel(); root.Help(Help); Window = Dialogs.Make(w, title, root, 1240, 760, true); Window.MinWidth = 1040; Window.MinHeight = 690; DockPanel.SetDock(_steps, Dock.Top); root.Children.Add(_steps);
        _back = new Button { Content = "Back", MinWidth = 90 }; _back.Click += (_, _) => Go(Step - 1); _next = new Button { Content = "Next", MinWidth = 90 }; _next.Click += (_, _) => Go(Step + 1); var close = new Button { Content = "Close", MinWidth = 90 }; close.Click += (_, _) => Window.Close();
        var foot = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false }; foreach (var b in new[] { close, _next, _back }) { b.Margin = new Thickness(8, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); foot.Children.Add(b); } foot.Children.Add(_extra); DockPanel.SetDock(foot, Dock.Bottom); root.Children.Add(foot); root.Children.Add(_page);
        Window.Closed += (_, _) => { _stop?.Cancel(); if (Ui.SimulatedDut != _sim) { Ui.SimulatedDut = _sim; W.SimDutChanged(); W.RefreshCards(); } if (Open == this) Open = null; W.SaveSoon(); W.Touch(); };
    }
    /// <summary>Opens a wizard on the full screen, on the monitor of the main window; the one that was open is closed.</summary>
    public static Guide Show(Guide z) { Open?.Window.Close(); z.Go(0); Open = z; z.Window.SourceInitialized += (_, _) => z.Window.WindowState = WindowState.Maximized; z.Window.Show(); return z; }

    // ------------------------------------------------------------------ settings of the wizard, remembered
    private Dictionary<string, double> Mine => Ui.Wizards.TryGetValue(_key, out var d) ? d : Ui.Wizards[_key] = []; protected double Get(string k, double start) => Mine.TryGetValue(k, out double v) ? v : start; protected void Set(string k, double v) { Mine[k] = v; W.SaveSoon(); }
    protected Fields F { get; } /// <summary>A setting on the first page was changed: the measurements do not belong to it any more.</summary>
    protected virtual void Changed() { if (Step == 0) { foreach (var r in _run.Values) foreach (var s in r.Shots) s.Done = null; } else Recalculate(); } protected virtual void Recalculate() { }
    protected ValueBox Num(string unit, string k, double start, double lo, double hi, string tip, int digits = 7, Action? then = null) => F.Value(unit, () => Get(k, start), v => { Set(k, unit == "Hz" ? Math.Round(v) : v); then?.Invoke(); }, lo, hi, tip, Help, digits);
    protected ComboBox Pick(string k, double start, string tip, Action? then, params (double, string)[] items) => F.Combo(items, () => Get(k, start), v => { Set(k, v); then?.Invoke(); }, tip, Help); protected CheckBox Tick(string text, string k, bool start, string tip, Action? then = null) => F.Check(text, () => Get(k, start ? 1 : 0) != 0, v => { Set(k, v ? 1 : 0); then?.Invoke(); }, tip, Help); protected bool On(string k, bool start = false) => Get(k, start ? 1 : 0) != 0;
    protected ComboBox InputBox(Action? then = null) { var c = F.List(() => [.. RfConnectors.Inputs(W.Info).Where(q => q.Item1 == To || !(Both && q.Item1 == From))], () => Ui.Input.Connector, v => { Ui.Input.Connector = v; W.Changed(); then?.Invoke(); }, "Input", Help); _in = true; F.Also(() => c.ToolTip = RfConnectors.InputTip(W.Info, "The input where the signal comes in." + (Both ? "\nThe connector of the generator is not in the list: the device is between two different connectors." : ""))); return c; }
    protected ComboBox OutputBox(Action? then = null) { var c = F.List(() => [.. RfConnectors.Outputs(W.Info).Where(q => q.Item1 == From || !(Both && q.Item1 == To))], () => Ui.Generator.Output, v => { Ui.Generator.Output = v; W.ApplyGenerator(); W.Changed(); then?.Invoke(); }, "Output", Help); _out = true; F.Also(() => c.ToolTip = RfConnectors.OutputTip(W.Info, "The output of the generator." + (Both ? "\nThe connector of the input is not in the list: the device is between two different connectors." : ""))); return c; }
    private bool _in, _out; /// <summary>The device is between an output and an input of the unit: these must be two different connectors, so the lists leave out the one that the other has.</summary>
    protected virtual bool Both => _in && _out;
    protected string From => Ui.Generator.Output; protected string To => Ui.Input.Connector;

    // ------------------------------------------------------------------ steps
    protected virtual bool Can(int step) => true; protected abstract FrameworkElement Make(int step); protected virtual void Shown(int step) { } protected void Forget(int step) => _made[step] = null;
    protected void Extra(params UIElement[] b) { _extra.Children.Clear(); foreach (var e in b) { ((FrameworkElement)e).Margin = new Thickness(0, 0, 8, 0); _extra.Children.Add(e); } }
    public void Go(int i) { if (Busy || i < 0 || i >= Steps || i > Step && !Can(i)) return; Step = i; Extra(); _page.Content = _made[i] ??= Make(i); F.Refresh(); if (_run.TryGetValue(i, out var r)) r.Show(); Shown(i); Refresh(); }
    public void Refresh()
    {
        _steps.Children.Clear(); for (int i = 0; i < Steps; i++)
        {
            int k = i; bool now = i == Step, may = !Busy && (i < Step || i > Step && Can(i)); var n = new TextBlock { Text = i < Step ? "\uE73E" : $"{i + 1}", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = now ? Brushes.White : UiKit.Brush("TextSecondary") }; if (i < Step) { n.FontFamily = (FontFamily)Application.Current.FindResource("IconFont"); n.Foreground = UiKit.Brush("OnBrush"); }
            var c = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Child = n, BorderThickness = new Thickness(1.5) }; c.SetResourceReference(Border.BorderBrushProperty, now ? "AccentBrush" : i < Step ? "OnBrush" : "CardBorder"); if (now) c.SetResourceReference(Border.BackgroundProperty, "AccentBrush"); var t = UiKit.Colored(_pages[i], now ? "TextPrimary" : "TextSecondary", 14, now); t.TextWrapping = TextWrapping.NoWrap; t.Margin = new Thickness(8, 0, 0, 0); var p = new StackPanel { Orientation = Orientation.Horizontal, Background = Brushes.Transparent }; p.Children.Add(c); p.Children.Add(t); if (may) { p.Cursor = System.Windows.Input.Cursors.Hand; p.MouseLeftButtonUp += (_, _) => Go(k); } _steps.Children.Add(p); if (i < Steps - 1) { var l = new System.Windows.Shapes.Rectangle { Width = 30, Height = 1.5, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center }; l.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "CardBorder"); _steps.Children.Add(l); }
        }
        _back.Visibility = Step > 0 ? Visibility.Visible : Visibility.Collapsed; _next.Visibility = Step < Steps - 1 ? Visibility.Visible : Visibility.Collapsed; _next.IsEnabled = !Busy && Step < Steps - 1 && Can(Step + 1); _back.IsEnabled = !Busy; _next.IsDefault = _next.IsEnabled;
    }

    /// <summary>The frequency axis of the plots is logarithmic.</summary>
    protected virtual bool LogPlots => false; protected Button Standard() => UiBuild.Button("Standard settings", "\uE72C", () => { Ui.Wizards.Remove(_key); Changed(); F.Refresh(); }, "Sets the values of this wizard back to the standard");

    // ------------------------------------------------------------------ measuring
    /// <summary>A job on the measuring thread; null when it failed (the reason is in the status bar) or was stopped. The generator gets its own settings back.</summary>
    protected async Task<T?> Unit<T>(Func<Meters, T> job) where T : class { if (!W.Connected) return null; if (W.Running) W.Run(false); try { return await W.Engine.Run(job); } catch (OperationCanceledException) { return null; } catch (CmuException e) { MainWindow.Say(e.Message, true); return null; } finally { W.ApplyGenerator(); } }
    /// <summary>The settings of the unit, with the generator switched off: for everything that measures a signal from outside.</summary>
    protected MeasureSetup Quiet() { var s = Ui.Setup(); s.Generator.On = s.Generator.AuxOn = s.Generator.ListOn = false; return s; }
    /// <summary>The average power spectrum of several sweeps (RMS), at one level setting.</summary>
    protected static SpectrumData Mean(Meters m, MeasureSetup s, int count, IProgress<double> p, CancellationToken stop, double from = 0, double part = 1) { double[] sum = []; SpectrumData d = null!; for (int k = 0; k < count; k++) { stop.ThrowIfCancellationRequested(); d = m.Spectrum(s, stop, q => p.Report(from + part * (k + q.Done) / count)); if (sum.Length == 0) sum = new double[d.Y.Length]; for (int i = 0; i < sum.Length; i++) sum[i] += Math.Pow(10, d.Y[i] / 10); } return d with { Y = [.. sum.Select(v => 10 * Math.Log10(v / count))] }; }

    // ------------------------------------------------------------------ parts of the pages
    protected static Border Card(string title, UIElement content, string? glyph = null, params UIElement[] head) { var c = UiBuild.Card(title, content, glyph, head); c.Margin = new Thickness(0); return c; }
    protected static Grid Beside(FrameworkElement a, FrameworkElement b, double left = 604) { var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new GridLength(left) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.ColumnDefinitions.Add(new()); Grid.SetColumn(b, 2); g.Children.Add(a); g.Children.Add(b); return g; }
    /// <summary>Two boxes with a border between them that can be moved; the sizes are remembered for all wizards.</summary>
    protected static Grid Movable(FrameworkElement a, FrameworkElement b, bool rows, double leastA, double leastB, Func<double> share, Action<double> set, double start)
    {
        var g = new Grid(); foreach (double least in new[] { leastA, 0, leastB }) { var size = least == 0 ? new GridLength(8) : new GridLength(1, GridUnitType.Star); if (rows) g.RowDefinitions.Add(new() { Height = size, MinHeight = least }); else g.ColumnDefinitions.Add(new() { Width = size, MinWidth = least }); } if (rows) Grid.SetRow(b, 2); else Grid.SetColumn(b, 2); g.Children.Add(a); g.Children.Add(b); UiKit.Splitter(g, 1, rows, share, set, start); return g;
    }
    // ------------------------------------------------------------------ the part of the curve that is analyzed
    private readonly TextBlock _partNote = VisiblePart.NoteText(); private bool _partSoon;
    /// <summary>The setting "Analysis on" for the plot with the result. With "Visible part" the results follow the zoom.</summary>
    protected FrameworkElement OnPart(MultiPlot plot)
    {
        plot.RangeChanged += () => { if (_partSoon || !On("part")) return; _partSoon = true; Window.Dispatcher.BeginInvoke(() => { _partSoon = false; if (_page.Content != null) Recalculate(); }); }; if (_partNote.Parent is Panel old) old.Children.Remove(_partNote); return VisiblePart.Setting(F, () => On("part"), v => Set("part", v ? 1 : 0), _partNote);
    }
    /// <summary>First point, and the point after the last one, that are analyzed.</summary>
    protected (int A, int B) Part(double[] x, MultiPlot plot, Func<double, string>? text = null) { VisiblePart.Tell(_partNote, VisiblePart.Note(x, On("part"), plot.ZoomedX, text ?? (v => Hz(v)))); return VisiblePart.Of(x, On("part"), plot.ZoomedX); }
    /// <summary>The first row of the table, when only a part is analyzed: it also stands in the exported file.</summary>
    protected static void PartRow(List<string[]> rows, double[] x, int a, int b, int columns = 3) { if ((a, b) == (0, x.Length)) return; var r = Enumerable.Repeat("", columns).ToArray(); (r[0], r[1], r[^1]) = ("Analyzed part", $"{Hz(x[a])} to {Hz(x[b - 1])}", $"the visible part, {b - a} of {x.Length} points"); rows.Insert(0, r); }
    protected static TextBlock Para(string s, double top = 0) { var t = UiKit.Colored(s, "TextPrimary", 13.5); t.LineHeight = 20; t.Margin = new Thickness(0, top, 0, 0); return t; } protected static TextBlock Small(string s, double top = 8) { var t = UiKit.Colored(s, "TextSecondary", 12.5); t.Margin = new Thickness(0, top, 0, 0); return t; }
    /// <summary>First page: the settings at the left, what is needed and the complete connection at the right.</summary>
    protected FrameworkElement Setup(FrameworkElement rows, string what, string needed, Func<Wiring> picture)
    {
        var pic = new ContentControl { Focusable = false, Content = new Viewbox { Child = picture(), StretchDirection = StretchDirection.DownOnly } }; F.Also(() => pic.Content = new Viewbox { Child = picture(), StretchDirection = StretchDirection.DownOnly }); var left = Card("Settings", UiKit.Side(rows, false, false, 12), "\uE9E9"); var right = new StackPanel(); right.Children.Add(Para(what)); right.Children.Add(Dialogs.Caption("What is needed")); right.Children.Add(Para(needed)); var last = picture(); if (last.UsesInput || last.UsesOutput) { right.Children.Add(Dialogs.Caption("What the connectors can stand and give")); var a = new PowerNote(4); var b = new PowerNote(4); right.Children.Add(a); right.Children.Add(b); F.Also(() => { var p = picture(); a.Text = p.UsesInput ? $"{Pages.UnitPage.Label(To)}, input: {RfConnectors.Measured(W.Info, To).ToLowerInvariant().Replace("dbm", "dBm").TrimEnd('.')}. {RfConnectors.Highest(W.Info, To)}" : ""; b.Text = p.UsesOutput ? $"{Pages.UnitPage.Label(From)}, generator: gives {Levels.Range(RfConnectors.Gives(W.Info, From).Lo, RfConnectors.Gives(W.Info, From).Hi)}. {RfConnectors.FromOutside(From, W.Info)}" : ""; }); }
        right.Children.Add(Dialogs.Caption("The complete connection")); right.Children.Add(pic); return Beside(left, Card("What this wizard does", UiKit.Side(right, false, false, 12), "\uE946"), 430);
    }
    /// <summary>A page with one or more measurements that belong together, each with its own connection.</summary>
    protected FrameworkElement Measure(MultiPlot plot, string plotTitle, params Shot[] shots)
    {
        var pic = new ContentControl { Focusable = false }; var text = Para(""); var state = UiKit.Colored("", "TextSecondary", 13.5, true); state.VerticalAlignment = VerticalAlignment.Center; state.Margin = new Thickness(12, 0, 0, 0); var bar = new ProgressBar { Height = 6, Maximum = 1, Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Hidden }; int now = 0; var tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) }; var go = UiBuild.Button("Measure", "\uE768", () => { }); go.MinWidth = 120; var again = UiBuild.Button("Use the last one", "\uE81C", () => { }); again.Margin = new Thickness(8, 0, 0, 0); var has = UiKit.Colored("", "TextSecondary", 12.5); has.Margin = new Thickness(0, 8, 0, 0); has.Visibility = Visibility.Collapsed; has.Help("simulator"); var line = new DockPanel { Margin = new Thickness(0, 12, 0, 0) }; foreach (var e in new[] { go, again }) { DockPanel.SetDock(e, Dock.Left); line.Children.Add(e); } line.Children.Add(state); var meter = new ContentControl { Focusable = false }; var card = Card("Connect", UiKit.Side(UiBuild.Stack(tabs, new Viewbox { Child = pic, StretchDirection = StretchDirection.DownOnly }, text, has, meter, line, bar), false, false, 12), "\uE8CE");
        var (xTitle, xUnit) = (plot.XTitle, plot.XUnit); void DrawPlot() { bool own = shots[now].Own && shots[now].Done != null; var live = _stop != null || own ? shots[now].Live?.Invoke() : null; bool by = live?.ByLevel == true; plot.LogX = LogPlots && !by; (plot.XTitle, plot.XUnit) = by ? ("Level of the generator", "dBm") : (xTitle, xUnit); var l = new List<Curve>(); foreach (var s in shots) if (s.Curves != null && s.Done != null && !by && !s.Own) l.AddRange(s.Curves()); if (live != null) l.AddRange(live.Value.Curves); plot.SetCurves(l); }
        void Tabs() { tabs.Children.Clear(); tabs.Visibility = shots.Length > 1 ? Visibility.Visible : Visibility.Collapsed; for (int i = 0; i < shots.Length; i++) { int k = i; var b = new System.Windows.Controls.Primitives.ToggleButton { Content = (shots[i].Done != null ? "✓  " : "") + shots[i].Title, IsChecked = i == now, Style = UiKit.Style("SelectButton"), Margin = new Thickness(0, 0, 6, 0), IsEnabled = !Busy }; b.Click += (_, _) => { now = k; ShowNow(); }; tabs.Children.Add(b); } }
        void ShowNow() { var s = shots[now]; Tabs(); pic.Content = s.Picture(); text.Text = s.Text; meter.Content = s.Meter; meter.Margin = new Thickness(0, s.Meter == null ? 0 : 12, 0, 0); bool busy = Busy; go.Content = busy ? "Stop" : s.Done != null ? "Measure again" : "Measure"; go.Tag = busy ? "\uE71A" : "\uE768"; go.IsEnabled = W.Connected; string? old = s.Done == null && !busy ? s.Earlier?.Invoke() : null; again.Visibility = old != null ? Visibility.Visible : Visibility.Collapsed; again.ToolTip = old; state.Text = !W.Connected ? "Connect the unit first" : busy ? "Measuring…" : s.Done != null ? s.Result : s.Optional ? "Can be skipped" : ""; state.SetResourceReference(TextBlock.ForegroundProperty, !W.Connected ? "WarningBrush" : s.Done != null && !busy ? "OnBrush" : "TextSecondary"); bar.Visibility = busy ? Visibility.Visible : Visibility.Hidden; if (W.Simulated && s.Sim != null && !busy) { has.Text = "Simulator: " + W.Simulate(s.Sim(), _sim < 0); has.Visibility = Visibility.Visible; } DrawPlot(); }
        go.Click += async (_, _) => await Run(); again.Click += (_, _) => { var s = shots[now]; s.Result = again.ToolTip as string ?? ""; s.Done = DateTime.Now; Next(); }; void Next() { int k = Array.FindIndex(shots, q => q.Done == null); if (k >= 0) now = k; ShowNow(); Refresh(); }
        async Task Run()
        {
            if (_stop != null) { _stop.Cancel(); return; } if (W.Busy is { } other) { state.Text = $"Wait until this is ready, or stop it: {other.What}"; state.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush"); return; } if (Both && From == To) { state.Text = $"The generator and the input both use {Pages.UnitPage.Label(To)}: choose two different connectors in step 1."; state.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush"); return; } var s = shots[now]; var own = _stop = new(); using var a = W.Begin($"{Window.Title}: {s.Title}", () => { try { own.Cancel(); } catch (ObjectDisposedException) { } }); bar.Value = 0; s.Done = null; ShowNow(); Refresh(); string? r = null; try { r = await s.Run(new Progress<double>(p => { bar.Value = p; a.Report(p); if (s.Live != null && _stop != null) DrawPlot(); }), _stop.Token); } catch (OperationCanceledException) { } catch (Exception e) when (e is CmuException or InvalidOperationException) { MainWindow.Say(e.Message, true); } finally { _stop.Dispose(); _stop = null; } if (r != null) { s.Done = DateTime.Now; s.Result = r; Next(); } else { ShowNow(); Refresh(); state.Text = MainWindow.LastMessage.Length > 0 && !MainWindow.LastMessage.Contains("Measuring") ? MainWindow.LastMessage : "Not measured"; state.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush"); }
        }
        _run[Step] = (ShowNow, Run, i => { now = i; ShowNow(); }, shots); var box = new PlotBox(plotTitle, "wizard plot", plot, [.. PlotTools.ForCurves(plot, "Wizard")]); ShowNow(); return Movable(card, box, false, 480, 360, () => Ui.WizardConnect, v => { Ui.WizardConnect = v; W.SaveSoon(); }, .42);
    }
    private readonly Dictionary<int, (Action Show, Func<Task> Run, Action<int> Pick, Shot[] Shots)> _run = [];
    /// <summary>For the self test and the pictures: all measurements of the open page.</summary>
    /// <summary>For tests: called before every measurement of a page, for example to switch a noise source.</summary>
    public static Func<Shot, Task>? Before;
    /// <summary>For tests: "Use the last one" for a measurement of the open page.</summary>
    public bool Reuse(int i) { if (!_run.TryGetValue(Step, out var r) || r.Shots[i].Earlier?.Invoke() is not { } old) return false; r.Shots[i].Result = old; r.Shots[i].Done = DateTime.Now; r.Show(); Refresh(); return true; }
    public async Task RunPage(bool optional = true, int count = 99) { if (!_run.TryGetValue(Step, out var r)) return; for (int i = 0; i < r.Shots.Length && i < count; i++) { if (r.Shots[i].Optional && !optional) continue; r.Pick(i); if (Before != null) await Before(r.Shots[i]); await r.Run(); } }
    /// <summary>For the self test: one measurement of the open page.</summary>
    public async Task RunShot(int i) { if (!_run.TryGetValue(Step, out var r) || i >= r.Shots.Length) return; r.Pick(i); await r.Run(); }
    protected static bool Ready(params Shot[] s) => s.All(q => q.Done != null || q.Optional);

    /// <summary>What the user knows about the device under test; a change calculates the result again.</summary>
    /// <summary>What is known, on the first page: the button beside the frequency sets start and stop of this wizard.</summary>
    /// <summary>What the automatic choice of the device found, in gray in the list.</summary>
    protected string FoundKind { get => _foundKind; set { if (_foundKind == value) return; _foundKind = value; Window.Dispatcher.BeginInvoke(F.Refresh); } } private string _foundKind = "";
    protected FrameworkElement KnownFirst() => UiBuild.Stack(Dialogs.Caption("What do you know about the device?"), Known.Device(F, () => Ui.Device, () => { if (Ui.Device.Sweep() is not { } s) return; Set("start", s.Start); Set("stop", s.Stop); Changed(); F.Refresh(); }, "device analysis"), Small("Leave open what you do not know. The button beside the frequency sets start and stop around it."), Dialogs.Caption("Measurement"));
    protected FrameworkElement KnownOptions(MultiPlot plot, FrameworkElement? before = null) { var s = new StackPanel(); s.Children.Add(OnPart(plot)); if (before != null) s.Children.Add(before); s.Children.Add(Dialogs.Caption("What do you know about the device?")); s.Children.Add(Known.Device(F, () => Ui.Device, null, "device analysis", () => FoundKind)); s.Children.Add(Small("Leave open what you do not know. The table tells how well the curve agrees.")); return s; }
    /// <summary>The last page: the curve above, the table with the results below, the options at the left. All borders can be moved.</summary>
    protected FrameworkElement Result(string title, MultiPlot plot, ResultTable table, FrameworkElement? options = null)
    {
        var box = new PlotBox(title, "wizard plot", plot, [.. PlotTools.ForCurves(plot, "Wizard")]); var head = UiKit.IconButton("\uE74E", "Export: the table as a CSV file", () => PlotTools.SaveText(Window, table.Csv(), title)).Help("export"); FrameworkElement? all = null; var pdf = UiKit.IconButton("\uEA90", "PDF report: the plot, the results, the settings of this wizard and your notes", () => ReportWindow.Open(W, Window, Window.Title.Split(" – ")[0], () => all!, () => [.. _made.Take(1).OfType<DependencyObject>()])).Help("pdf report"); var low = UiBuild.Fill("Results", table, "\uE9D2", pdf, head); low.Margin = new Thickness(0); var d = Movable(box, low, true, 180, 120, () => Ui.WizardRows, v => { Ui.WizardRows = v; W.SaveSoon(); }, .62); all = d; if (options == null) return d; var side = Card("Options", UiKit.Side(options, false, false, 12), "\uE9E9"); return Movable(side, d, false, 300, 480, () => Ui.WizardColumns, v => { Ui.WizardColumns = v; W.SaveSoon(); }, .22);
    }
    protected static Curve Line(string name, double[] x, double[] y, string color, string title = "Level", string unit = "dBm", float width = 1.8f, ScottPlot.LinePattern? p = null, bool scale = true, string label = "") => new() { Label = label, Name = name, Group = unit + title, AxisTitle = title, AxisShort = title, Unit = unit, Color = color, AxisColor = color, X = x, Y = y, Width = width, Pattern = p ?? ScottPlot.LinePattern.Solid, ForScale = scale };
    protected static string Hz(double f, int digits = 6) => double.IsNaN(f) ? "–" : Eng.Neat(f, "Hz", digits); protected static string Db(double v, string f = "0.00", string unit = "dB") => double.IsNaN(v) ? "–" : $"{Units.F(v, f)} {unit}";
}

/// <summary>All wizards: the menu under the button, and the window with all of them.</summary>
public static class Catalog
{
    public sealed record Entry(string Key, string Group, string Title, string Tip, string Glyph, Func<MainWindow, Guide> Make);
    public static readonly Entry[] All =
    [
        new("limits", "Spectrum", "Check limits", "Mask of a transmitter, spurious emissions or field strength: all ranges of a table against their limits, whatever the spectrum shows now", "\uE73E", w => new LimitsGuide(w)),
        new("filter", "Frequency response", "Filter, cable or attenuator", "Gain or loss against frequency, bandwidth, ripple and attenuation", "\uE9D9", w => new FilterGuide(w)),
        new("amplifier", "Frequency response", "Amplifier: gain and compression", "Gain, 1 dB compression point and highest output power", "\uE9F5", w => new CompressionGuide(w)),
        new("reflection", "Frequency response", "Antenna or input match", "Return loss and VSWR with a measuring bridge", "\uEC05", w => new ReflectionGuide(w)),
        new("impedance", "Frequency response", "Component: resistor, coil, capacitor, quartz", "Impedance against frequency and the values of the component", "\uE950", w => new ImpedanceGuide(w)),
        new("mixer", "Frequency response", "Mixer or frequency converter", "Conversion loss or gain against frequency", "\uE8AB", w => new MixerGuide(w)),
        new("noise source", "Noise", "Device with a noise source", "The spectrum of the noise source first, then through the device: gain over the whole range at once", "\uE95A", w => new NoiseSourceGuide(w)),
        new("noise figure", "Noise", "Noise figure", "Noise figure and gain of an amplifier with a calibrated noise source (Y factor)", "\uE8EF", w => new NoiseFigureGuide(w)),
        new("phase noise", "Noise", "Phase noise of an oscillator", "Phase noise from 20 Hz to 800 kHz beside the carrier, phase error and jitter", "\uE916", w => new PhaseNoiseGuide(w)),
        new("stability", "Noise", "Oscillator stability", "Frequency error, drift and Allan deviation, with a large reading for adjusting a 10 MHz reference", "\uE823", w => new StabilityGuide(w)),
        new("intermodulation", "Distortion", "Intermodulation: two tones", "Third order intercept point (IP3) with both generators", "\uE9D2", w => new IntermodulationGuide(w)),
        new("transceiver", "Radio", "FM transceiver", "Power, deviation, distortion, hum and noise of the transmitter; sensitivity, audio and squelch of the receiver", "\uE720", w => new TransceiverGuide(w)),
        new("fm receiver", "Radio", "FM broadcast receiver", "Stereo separation, signal to noise, pilot tone, distortion and frequency response", "\uE767", w => new TunerGuide(w)),
        new("selectivity", "Radio", "Receiver: selectivity and blocking", "How strong a signal beside the channel may be, with both generators or with one", "\uE71C", w => new SelectivityGuide(w)),
        new("iq", "I/Q interface", "I/Q and IF interface", "Vector modulator, I/Q outputs, test of an I/Q mixer, own IF filter", "\uE95B", w => new IqGuide(w)),
    ];
    /// <summary>The wizards that this unit can do: the one for the I/Q interface needs the option B17.</summary>
    public static IEnumerable<Entry> For(MainWindow w) => All.Where(e => (e.Key != "iq" || w.HasIq) && (e.Key != "fm receiver" || w.Info?.HasStereo != false));
    public static void Fill(ContextMenu m, MainWindow w) { string g = ""; foreach (var e in For(w)) { if (e.Group != g) { if (g.Length > 0) m.Items.Add(new Separator()); g = e.Group; } var i = new MenuItem { Header = e.Title, ToolTip = e.Tip, Icon = UiKit.Glyph(e.Glyph, 15) }; i.Click += (_, _) => Guide.Show(e.Make(w)); m.Items.Add(i); } }
    public static Guide Start(MainWindow w, string key) => Guide.Show(All.First(e => e.Key == key).Make(w));
    public static Window List(MainWindow w)
    {
        var s = new StackPanel(); Window d = null!; string g = ""; foreach (var e in For(w)) { if (e.Group != g) { g = e.Group; s.Children.Add(Dialogs.Caption(g)); } var ic = UiKit.Glyph(e.Glyph, 22); ic.Margin = new Thickness(4, 0, 14, 0); var a = new TextBlock { Text = e.Title, FontSize = 14.5, FontWeight = FontWeights.SemiBold }; var t = new StackPanel(); t.Children.Add(a); t.Children.Add(UiKit.Colored(e.Tip, "TextSecondary", 12.5)); var p = new DockPanel(); DockPanel.SetDock(ic, Dock.Left); p.Children.Add(ic); p.Children.Add(t); var b = new Button { Content = p, HorizontalContentAlignment = HorizontalAlignment.Stretch, HorizontalAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 5) }; System.Windows.Automation.AutomationProperties.SetName(b, e.Title); b.Click += (_, _) => { d.Close(); Guide.Show(e.Make(w)); }; s.Children.Add(b); }
        var all = new DockPanel(); d = Dialogs.Make(w, "Wizards", all, 640, Math.Min(860, SystemParameters.WorkArea.Height - 40), true); var foot = Dialogs.Footer(d); DockPanel.SetDock(foot, Dock.Bottom); all.Children.Add(foot); all.Children.Add(UiKit.Side(s, false, false, 16)); all.Help("wizards"); return d;
    }
    public static void OpenList(MainWindow w) => List(w).Show();
}
