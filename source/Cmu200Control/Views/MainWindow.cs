// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Trace = Cmu200.Core.Data.Trace;
using Process = System.Diagnostics.Process;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>A number for one of the results in large type.</summary>
public sealed record TileData(string Caption, string Value, string Unit, string Sub, string Brush = "TextPrimary", string Help = "summary");

/// <summary>One page of the window: its plots, its own cards for the left panel, its results.</summary>
public abstract class TabView : ContentControl
{
    protected readonly MainWindow W; protected UiState Ui => W.Ui; protected Live D => W.Data; protected TabView(MainWindow w) { W = w; Focusable = false; }
    /// <summary>New data, another selection or another choice: draw again.</summary>
    public abstract void Show(); /// <summary>The time of the last pictures of the plots in ms, and of what the page calculates itself.</summary>
    public virtual double Pictures => 0; public virtual double Calculated => 0;
    /// <summary>What Run measures on this page; null = the measurement of the page before goes on.</summary>
    public virtual Job? Measures => null;
    /// <summary>The kinds of stored curves that this page can draw.</summary>
    public virtual TraceKind[] Kinds => [];
    /// <summary>The cards of this page in the left panel, on top of the general ones.</summary>
    public virtual FrameworkElement[] Cards => [];
    /// <summary>The page has settings in the panel at the left. Without them the page gets the whole width.</summary>
    public virtual bool HasPanel => true;
    /// <summary>The settings were changed somewhere else.</summary>
    public virtual void Refresh() { }
    public virtual TileData[] Results() => [];
    /// <summary>Keys of this page; true = used.</summary>
    public virtual bool Key(KeyEventArgs e) => false;
}

/// <summary>The main window: pages with plots in the middle, the settings at the left, the stored curves at the right.</summary>
public sealed partial class MainWindow : Window
{
    private static MainWindow? _me;
    /// <summary>Plays the memory of the page Time.</summary>
    public Replay Replay { get; private set; } = null!;
    public UiState Ui { get; private set; } public Live Data { get; private set; } public Engine Engine { get; } = new(); public List<Trace> Traces { get; } public TraceList List { get; } public CmuInfo? Info => Engine.Info; public bool Connected => Engine.State == LinkState.On;
    private sealed record Work(Job Job, MeasureSetup Setup, bool Burst); private volatile Work _work = null!; private volatile bool _once; private bool _one; private readonly ConcurrentQueue<(object Item, double At)> _queue = new(); private void Put(object o) { _queue.Enqueue((o, _clock.Elapsed.TotalMilliseconds)); if (Interlocked.Exchange(ref _woken, 1) == 0) Dispatcher.BeginInvoke(DispatcherPriority.Background, Tick); /* not only with the clock: it would miss every third spectrum */ } private int _woken; private Job _job = Job.Spectrum; public Job Job => _job;
    /// <summary>Progress of a sweep that takes several steps, 0 to 1; NaN = none.</summary>
    public double Progress { get; private set; } = double.NaN; /// <summary>Seconds until the running sweep is complete.</summary>
    public double TimeLeft { get; private set; } = double.NaN; private long _progressFrom; private readonly TextBlock _progWhat = UiKit.Colored("", "TextPrimary", 13.5, true), _progText = UiKit.Colored("", "TextPrimary", 13.5); private readonly ProgressBar _progBar = new() { Maximum = 1, Height = 10, MinHeight = 10, Margin = new Thickness(0, 5, 0, 0) }; private readonly Border _prog; public Border ProgressBox => _prog; public string ProgressText => $"{_progWhat.Text}   •   {_progText.Text}";
    public (double Level, InputState State, DateTime Time, double Power)? InputNow { get; private set; }

    public static readonly string[] TabNames = ["Spectrum", "Time", "Signal", "Power", "Response", "Audio", "Generator 1", "Generator 2", "Unit", "Connections"], TabKeys = ["tab:spectrum", "tab:time", "tab:signal", "tab:power", "tab:response", "tab:audio", "tab:generator", "tab:generator2", "tab:unit", "tab:connections"]; public const int ResponseTab = 4, AudioTab = 5, GeneratorTab = 6, Generator2Tab = 7, UnitTab = 8, ConnectTab = 9;
    private readonly TabControl _strip = new() { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Height = 40 }; private readonly ContentControl _page = new() { Focusable = false, Margin = new Thickness(0, 8, 0, 8) }; private readonly TabView?[] _views = new TabView?[TabNames.Length];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(60) }, _save = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly ToggleButton _link; public ToggleButton ListButton => _showList;
    private readonly ToggleButton _run, _gen, _gen2, _what, _showLeft, _showList, _showTiles; private readonly Button _single; private readonly TextBlock _status = new() { FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }, _rate = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0) };
    private readonly UniformGrid _tiles = new() { Rows = 1, Margin = new Thickness(8, 8, 0, 0) }; private readonly Tile[] _tile = new Tile[6]; private readonly StackPanel _cards = new() { Margin = new Thickness(0, 0, 0, 8) }, _small = new(); private readonly ColumnDefinition _left = new() { MinWidth = LeftMin, MaxWidth = LeftMax }, _right = new() { MinWidth = 230, MaxWidth = 560 }, _gap = new() { Width = new GridLength(8) }; private readonly ScrollViewer _side, _strip8; private readonly GridSplitter _leftGrip; private bool _closing, _dirty, _tilesDirty; private readonly Stopwatch _clock = Stopwatch.StartNew();
    /// <summary>The panel with the settings: its limits, and the width of the minimized strip.</summary>
    public const double LeftMin = 348, LeftMax = 560, StripWidth = 58;
    public UnitCard UnitCard { get; } public InputCard InputCard { get; } public GeneratorCard GeneratorCard { get; } public Generator2Card Generator2Card { get; } public OutputsCard OutputsCard { get; } public bool PanelOpen => _side.Visibility == Visibility.Visible; public GridSplitter LeftGrip => _leftGrip; public double PanelWidth => _left.ActualWidth; public Func<string, bool>? Confirm; /* tests: no questions */ public IReadOnlyList<Tile> Tiles => _tile;

    public MainWindow(UiState ui, List<Trace> traces)
    {
        Wizards.Wiring.Unit = () => Info;
        _me = this; Ui = ui; Data = new(ui); Traces = traces; Title = AppInfo.Name; Width = 1560; Height = 960; MinWidth = 1200; MinHeight = 700; AllowDrop = true; Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Cmu200Control;component/Assets/app.ico")); _work = new(Job.Spectrum, ui.Setup(), false);
        SetResourceReference(BackgroundProperty, "AppBackground"); SetResourceReference(ForegroundProperty, "TextPrimary"); ValueBox.Report = t => Say(t, true); foreach (var (k, l) in ui.Legends) { var o = LegendOptions.For(k); (o.Position, o.Transparent) = (l.Position, l.Transparent); } LegendOptions.AnyChanged += OnLegend;

        // ------------------------------------------------------------ toolbar
        _link = UiKit.Toggle("\uE703", "", false, async _ => { LinkLook(); if (Engine.State == LinkState.Off) await Connect(); else if (Engine.State != LinkState.Connecting) await Disconnect(); LinkLook(); }, "Connect", "ModeToggle").Help("connection"); _link.MinWidth = 186; /* the longest text: nothing moves at connecting */ LinkLook();
        _run = UiKit.Toggle("\uE768", "", false, _ => RunOrStop(), "Run", "ModeToggle").Help("run"); _run.Margin = new Thickness(0, 0, 4, 0); _run.MinWidth = 82;
        _single = UiBuild.Button("Single", "\uE722", Single, "Measures once: one spectrum, one record, one reading or one sweep (F7)").Help("single"); _single.Margin = new Thickness(0); RunLook();
        _gen = UiKit.Toggle("\uE768", "", ui.Generator.On, GeneratorOn, "Generator", "ModeToggle").Help("generator on"); _gen2 = UiKit.Toggle("\uE768", "Starts or stops generator 2 (Shift+F4). Its frequency and level are in the panel at the left, everything else is on the page Generator 2.", ui.Generator.AuxOn, Generator2On, "Generator 2", "ModeToggle").Help("generator2 on"); foreach (var b in new[] { _gen, _gen2 }) b.Margin = new Thickness(0, 0, 4, 0);
        var cal = UiBuild.Button("Calibration", "\uEC4A", () => CalibrationWindow.Open(this), "Corrections for the errors of the hardware: loss of cables and attenuators, noise of the receiver, frequency of the reference oscillator, offset of the I/Q converter").Help("calibration"); cal.Margin = new Thickness(0, 0, 4, 0);
        var wiz = UiBuild.Button("Wizards", "\uE9D5", () => { }, "Step by step, with a drawing of the connections: filters, amplifiers, antennas, impedance, noise figure, intermodulation, phase noise… (F9)").Help("wizards"); wiz.Click += (_, _) => WizardMenu(wiz); wiz.Margin = new Thickness(0);
        _what = UiKit.Toggle("\uE9CE", "What's this? Press it, then click on any value, button or plot for a page of explanation (Shift+F1)", false, ClickHelp.Set).Help("help"); ClickHelp.Changed += OnWhat;
        var wrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; foreach (var b in new[] { UiKit.Box(_link, UiKit.IconButton("\uE713", "Connection: the interface and the address of the unit", () => ConnectionWindow.Open(this)).Help("connection")), UiKit.Box(_run, _single), UiKit.Box(_gen, _gen2, cal, wiz) }) { b.Margin = new Thickness(0, 2, 8, 2); b.MinHeight = 42; wrap.Children.Add(b); }
        var right = UiKit.Box(UiKit.IconButton("\uE793", "Dark or light", () => { Ui.Dark = !ThemeManager.IsDark; ThemeManager.Apply(Ui.Dark); List!.Rebuild(); RefreshCards(); Touch(); SaveSoon(); }).Help("theme"), UiKit.IconButton("\uE8E5", "Load a setup: all settings, calibrations and choices", LoadSetup).Help("setup"), UiKit.IconButton("\uE74E", "Save the setup in a file", SaveSetup).Help("setup"), UiKit.IconButton("\uEA90", "PDF report: the results, plots and tables of this page and other pages, with the settings and your notes", () => ReportWindow.Open(this)).Help("pdf report"), UiKit.IconButton("\uE713", "Settings", () => SettingsWindow.Open(this)).Help("settings"), _what, UiKit.IconButton("\uE897", "Help (F1)", OpenHelp).Help("help"), UiKit.IconButton("\uE946", "About " + AppInfo.Name, () => new AboutWindow { Owner = this }.ShowDialog()).Help("about"));
        right.Margin = new Thickness(0, 2, 0, 2); right.MinHeight = 42; right.VerticalAlignment = VerticalAlignment.Top; var bar = new DockPanel(); DockPanel.SetDock(right, Dock.Right); DockPanel.SetDock(wrap, Dock.Left); bar.Children.Add(right); bar.Children.Add(wrap);
        // progress of everything that takes longer than a moment: sweeps, calibrations, wizards and self-tests
        var pl = new DockPanel(); foreach (var t in new[] { _progWhat, _progText }) { t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; } _progText.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(_progText, Dock.Right); pl.Children.Add(_progText); pl.Children.Add(_progWhat); var ps = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; ps.Children.Add(pl); ps.Children.Add(_progBar);
        _prog = new Border { Style = UiKit.Style("ToolbarBox"), Margin = new Thickness(0, 2, 8, 2), Padding = new Thickness(12, 2, 12, 3), MinHeight = 42, Child = ps, Visibility = Visibility.Collapsed }.Help("progress"); _prog.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); /* in a narrow window only the time; the rest is in the tooltip */ _prog.SizeChanged += (_, _) => { bool narrow = _prog.ActualWidth < 260; _progWhat.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible; _progText.Margin = new Thickness(narrow ? 0 : 14, 0, 0, 0); _progText.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Right; }; var pg = new Grid(); pg.ColumnDefinitions.Add(new() { Width = new GridLength(1000, GridUnitType.Star), MaxWidth = 480 }); pg.ColumnDefinitions.Add(new()); pg.Children.Add(_prog); bar.Children.Add(pg); var top = Band(bar, new Thickness(8, 4, 8, 4), new Thickness(0, 0, 0, 1));

        // ------------------------------------------------------------ status bar
        foreach (var t in new[] { _status, _rate }) t.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); _status.Help("status"); _status.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { ClearMessage(); e.Handled = true; } }; _status.ContextMenu = CopyMenu(() => LastMessage); _status.ContextMenuOpening += (_, e) => { if (LastMessage.Length == 0) e.Handled = true; }; var logB = UiKit.IconButton("\uE81C", "Log of this session", () => new LogWindow { Owner = this }.Show(), "Log"); var sb = new DockPanel(); DockPanel.SetDock(logB, Dock.Right); DockPanel.SetDock(_rate, Dock.Right); sb.Children.Add(logB); sb.Children.Add(_rate); sb.Children.Add(_status); var bottom = Band(sb, new Thickness(10, 3, 8, 3), new Thickness(0, 1, 0, 0));

        // ------------------------------------------------------------ results in large type
        for (int i = 0; i < 6; i++) { _tile[i] = new Tile("", ""); _tiles.Children.Add(_tile[i]); }

        // ------------------------------------------------------------ body: the pages are across the whole width, so all cards below start at the same height
        UnitCard = new(this); InputCard = new(this); GeneratorCard = new(this); Generator2Card = new(this); OutputsCard = new(this); List = new TraceList(this); _left.Width = new GridLength(Math.Clamp(ui.LeftWidth, LeftMin, LeftMax)); _right.Width = new GridLength(Math.Clamp(ui.RightWidth, 230, 560)); var body = new Grid(); body.ColumnDefinitions.Add(_left); body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2) }); body.ColumnDefinitions.Add(new ColumnDefinition { MinWidth = 420 }); body.ColumnDefinitions.Add(_gap); body.ColumnDefinitions.Add(_right); body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        _side = UiKit.Side(_cards); Grid.SetColumnSpan(_side, 2); body.Children.Add(_side); _strip8 = new ScrollViewer { Content = _small, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Visibility = Visibility.Collapsed }; Grid.SetColumnSpan(_strip8, 2); body.Children.Add(_strip8); Grid.SetColumn(_page, 2); body.Children.Add(_page); List.Margin = new Thickness(0, 8, 0, 8); Grid.SetColumn(List, 4); body.Children.Add(List); 
        GridSplitter Split(int col) { var s = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext, Background = Brushes.Transparent, Focusable = false, ToolTip = "Drag: another width" }; ToolTipService.SetInitialShowDelay(s, 900); Grid.SetColumn(s, col); s.DragCompleted += (_, _) => { body.UpdateLayout(); if (PanelOpen) Ui.LeftWidth = _left.ActualWidth; if (List.IsVisible) Ui.RightWidth = _right.ActualWidth; SaveSoon(); }; body.Children.Add(s); return s; }
        // the gap is 2 px beside the scroll bar, too narrow for a mouse: the grip goes on over the empty edge of the next card, and without a scroll bar over the whole gap
        _leftGrip = Split(1); void Grip() => _leftGrip.Margin = new Thickness(_side.ComputedVerticalScrollBarVisibility == Visibility.Visible ? 0 : -6, 0, -6, 0); _side.ScrollChanged += (_, _) => Grip(); _side.SizeChanged += (_, _) => Grip(); Grip(); Split(3);
        for (int i = 0; i < TabNames.Length; i++) _strip.Items.Add(new TabItem { Header = TabNames[i] }.Help(TabKeys[i])); _strip.SelectedIndex = -1; _strip.SelectionChanged += (_, e) => { if (ReferenceEquals(e.OriginalSource, _strip)) Chosen(); };
        _showList = UiKit.Toggle("\uE8A0", "Stored curves: shows or hides the list", ui.ListOpen, on => { if (List!.HasSome) Ui.ListOpen = on; else if (on) { StayOpen(); Ui.ListOpen = true; } else _openEmpty.Remove(Tab); Layout_(); SaveSoon(); }).Help("curve list"); _showTiles = UiKit.Toggle("\uE8A9", "Results: show or hide the numbers in large type", ui.Results, on => { Ui.Results = on; Layout_(); _tilesDirty = true; SaveSoon(); }).Help("summary"); _showLeft = UiKit.Toggle("\uE89F", "Settings: shows the panel at the left, or minimizes it to a narrow strip", ui.LeftOpen, ShowPanel).Help("minimize panel"); _showLeft.Margin = new Thickness(0, 0, 6, 0); ToolTipService.SetShowOnDisabled(_showLeft, true);
        var sd = new DockPanel(); foreach (var (b, d) in new (ButtonBase, Dock)[] { (_showList, Dock.Right), (_showTiles, Dock.Right), (_showLeft, Dock.Left) }) { b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, d); sd.Children.Add(b); }
        sd.Children.Add(_strip); var strip = new Border { Child = sd, Margin = new Thickness(8, 6, 8, 0) };
        var main = new DockPanel(); foreach (var (e, d) in new (UIElement, Dock)[] { (top, Dock.Top), (bottom, Dock.Bottom), (_tiles, Dock.Top), (strip, Dock.Top) }) { DockPanel.SetDock(e, d); main.Children.Add(e); } main.Children.Add(body); Content = main;

        Replay = new(this); _timer.Tick += (_, _) => Tick(); _save.Tick += (_, _) => { _save.Stop(); SaveNow(); }; PreviewKeyDown += OnKey; PreviewMouseDown += Release; Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] f) OpenFiles(f); };
        SourceInitialized += (_, _) => { WindowPlacement.Restore(this, Ui.Window); WindowPlacement.KeepOnScreen(this); if (Ui.Maximized) WindowState = WindowState.Maximized; }; Closing += (_, _) => Shut();
        Engine.Changed += () => Dispatcher.BeginInvoke(OnLink); Engine.Reconnected += () => Dispatcher.BeginInvoke(() => { Say("The connection is back"); _ = Do(m => m.Unit.ShowDisplay(Ui.ShowDisplay)); ApplyGenerator(); ApplyAudio(); }); Engine.Failed += (t, lost) => Dispatcher.BeginInvoke(() => { if (lost && Engine.State == LinkState.Lost) Say("The connection is lost: " + t + "  The program tries again every 5 seconds.", true); else Say(t, true); }); Engine.Stopped += t => Dispatcher.BeginInvoke(() => { SetRun(false); Say("The measurement was stopped: " + t, true); });
        if (ui.Connection.Backend == GpibBackend.Simulator) SimDutChanged(); ShowPanel(ui.LeftOpen); Layout_(); List.Rebuild(); OnLink(); _strip.SelectedIndex = ui.Tab == AudioTab && !HasAudioTab || ui.Tab == Generator2Tab && !HasSecond ? 0 : Math.Clamp(ui.Tab, 0, TabNames.Length - 1); _timer.Start(); Say("Press Connect at the top left, then Run");
        if (ui.ConnectAtStart && !App.Testing) Loaded += (_, _) => _ = Connect();
    }
    private static Border Band(UIElement child, Thickness pad, Thickness line) { var b = new Border { Child = child, Padding = pad, BorderThickness = line }; b.SetResourceReference(BackgroundProperty, "HeaderBackground"); b.SetResourceReference(BorderBrushProperty, "CardBorder"); return b; }
    private readonly HashSet<int> _openEmpty = []; /// <summary>The list stays open on this page, also without a curve.</summary>
    public void StayOpen() => _openEmpty.Add(Tab); /// <summary>The last curve was deleted: the list closes, also when it was opened before there was a curve.</summary>
    public void CloseEmpty() => _openEmpty.Remove(Tab);
    public void Layout_()
    {
        // an empty list does not open by itself, because the plot can use that room; the user can always open it, and then it tells how a curve gets there. A page without curves has no list and no button for it (the other button keeps its place)
        bool some = List.HasSome, on = some ? Ui.ListOpen : List.HasKinds && _openEmpty.Contains(Tab); _showList.Visibility = List.HasKinds ? Visibility.Visible : Visibility.Hidden; _showList.IsChecked = on; _showList.ToolTip = some ? "Stored curves: shows or hides the list" : "Stored curves: shows or hides the list. On this page it is empty now. The plus in the toolbar of a plot stores the present curves, and the folder in that toolbar opens files."; if (on != (List.Visibility == Visibility.Visible)) { if (!on && _right.ActualWidth > 0) Ui.RightWidth = _right.ActualWidth; List.Visibility = on ? Visibility.Visible : Visibility.Collapsed; } _right.MinWidth = on ? 230 : 0; _right.Width = new GridLength(on ? Math.Clamp(Ui.RightWidth, 230, 560) : 0); _gap.Width = new GridLength(on ? 8 : 0); _tiles.Visibility = Ui.Results ? Visibility.Visible : Visibility.Collapsed;
    }
    /// <summary>The panel with the settings in full, or minimized to a strip.</summary>
    public void ShowPanel(bool open)
    {
        Ui.LeftOpen = open; PanelNow(); SaveSoon();
    }
    /// <summary>The panel as the user wants it, but not on a page that has no settings there: that one gets the whole width.</summary>
    private void PanelNow()
    {
        bool has = Page?.HasPanel != false, open = has && Ui.LeftOpen; if (!open && PanelOpen && _left.ActualWidth > 0) Ui.LeftWidth = _left.ActualWidth; _showLeft.IsEnabled = has; _showLeft.IsChecked = open; _showLeft.ToolTip = has ? "Settings: shows the panel at the left, or minimizes it to a narrow strip" : "This page has no settings in the panel at the left"; _side.Visibility = _leftGrip.Visibility = open ? Visibility.Visible : Visibility.Collapsed; _strip8.Visibility = open || !has ? Visibility.Collapsed : Visibility.Visible;
        _left.MinWidth = open ? LeftMin : 0; _left.Width = new GridLength(open ? Math.Clamp(Ui.LeftWidth, LeftMin, LeftMax) : has ? 8 + StripWidth + 6 : 6); // 8 px at the window, and 6 + 2 px to the plot
    }
    private void OnLegend(LegendOptions o) { Ui.Legends[o.Name] = new LegendSetting { Position = o.Position, Transparent = o.Transparent }; SaveSoon(); }
    private void OnWhat() => _what.IsChecked = ClickHelp.Active;

    // ================================================================== messages
    public static string LastMessage { get; private set; } = "";
    public static void Say(string text, bool warn = false) { LastMessage = text; if (warn) Log.Warn(text); else Log.Info(text); if (_me == null) return; string t = text.Replace("\r", "").Replace('\n', ' '); _me._status.Text = $"{DateTime.Now:HH:mm:ss}  {t}"; _me._status.ToolTip = text + "\n\nRight mouse button: copy. Double click: takes the message away here, it stays in the log"; _me._status.SetResourceReference(TextBlock.ForegroundProperty, warn ? "WarningBrush" : "TextSecondary"); }
    /// <summary>The user has seen the last message: the line is empty until there is a new one, which then draws the attention.</summary>
    /// <summary>The menu of a message: copies its text.</summary>
    public static ContextMenu CopyMenu(Func<string> text) { var i = new MenuItem { Header = "Copy the message", Icon = UiKit.Glyph("\uE8C8", 14) }; i.Click += (_, _) => { if (text() is { Length: > 0 } t) PlotKit.CopyText(t); }; return new ContextMenu { Items = { i } }; }
    public static void ClearMessage() { LastMessage = ""; if (_me == null) return; _me._status.Text = ""; _me._status.ToolTip = null; }
    public static void Warn(DependencyObject? at, string text) { Say(text, true); if (!App.Testing) ThemedMessageBox.Show(at == null ? _me : GetWindow(at) ?? _me, text, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
    public static bool Ask(DependencyObject? at, string text) => _me?.Confirm?.Invoke(text) ?? ThemedMessageBox.Show(at == null ? _me : GetWindow(at) ?? _me, text, AppInfo.Name, MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;

    // ================================================================== connection
    public async Task<bool> Connect()
    {
        if (Engine.State is LinkState.On or LinkState.Lost) return true; if (Engine.State == LinkState.Connecting) return false; SimDutChanged(); try
        {
            var i = await Engine.Connect(Ui.Connection); ThisUnit.Serial = i.Serial; Ui.UseLow(); Ui.ExternalReference = i.ReferenceExternal; Ui.ReferenceHz = i.ReferenceFrequency; var app = Ui.Setup(); Ui.Generator = await Engine.Run(m => m.ReadGenerator(Ui.Generator, app)); Ui.Audio = await Engine.Run(m => m.ReadAudio(Ui.Audio)); Ui.AudioKnown = i.HasAudio; Ui.SecondKnown = i.HasAux; Ui.IqMissing = !i.HasIq; SaveSoon(); /* with RS-232 also that the unit has another speed now */ if (i.AudioProblem.Length > 0) Say(i.AudioProblem, true); await Engine.Run(m => m.Unit.ShowDisplay(Ui.ShowDisplay)); FitToUnit(); Changed(); RefreshAll(); Say($"Connected: {i.Model} {i.Serial}, firmware {i.Firmware}{(Engine.IsSimulator ? " (simulator)" : "")}. The settings of the generator were read from the unit."); return true;
        }
        catch (CmuException e) { Warn(this, "The CMU 200 could not be connected.\n\n" + e.Message); return false; }
    }
    /// <summary>Settings that this unit does not have are switched off.</summary>
    private void FitToUnit() { if (Info is not { } i) return; if (!i.HasIq) Ui.Input.RxPath = Ui.Generator.TxPath = IqPath.Bypass; if (!i.HasAux) Ui.Generator.AuxOn = false; Suit(false); }
    /// <summary>Ends the connection. The unit stays as it is, so the work goes on at the next connection.</summary>
    public async Task Disconnect() { bool had = Connected; await End(); var on = StillOn(); Say("Disconnected" + (!had ? "" : on.Length == 0 ? ". The unit keeps its settings." : $". The unit keeps its settings; still on: {string.Join(", ", on)}. For that it stays in remote.")); }
    private string[] StillOn() { var g = Ui.Generator; var a = Ui.Audio; return [.. g.On ? new[] { Generator1.ToLowerInvariant() } : [], .. g.AuxOn && HasSecond ? new[] { "generator 2" } : [], .. HasAudioTab && a.Ch[0].Out.On ? new[] { "AF OUT" } : [], .. HasAudioTab && a.Ch[1].Out.On ? new[] { "AUX 2" } : []]; }
    /// <summary>A sweep, a calibration or a test uses the generators itself: they get their own settings again before the connection ends.</summary>
    private Task End() { _activity?.Stop(); SetRun(false); var s = Ui.Setup(); return Engine.Disconnect(m => { m.Generate(s); m.AudioOutputs(s); }); }
    /// <summary>The button at the top left has both: what a click does, and the state of the connection.</summary>
    private void LinkLook()
    {
        var st = Engine.State; _link.IsChecked = st == LinkState.On; _link.IsEnabled = st != LinkState.Connecting; _link.SetResourceReference(ForegroundProperty, st == LinkState.Lost ? "WarningBrush" : "TextPrimary");
        _link.Content = st switch { LinkState.On => "Disconnect: " + Ui.Connection.Short, LinkState.Connecting => "Connecting…", LinkState.Lost => "Disconnect: lost, retrying", _ => "Connect" };
        _link.ToolTip = st switch { LinkState.On => "Connected. A click ends the connection and gives the unit back to its own keys. It keeps all its settings.", LinkState.Connecting => "The connection is being made", LinkState.Lost => "The connection is lost; the program tries again every 5 seconds. A click stops that.", _ => "Not connected. A click connects the CMU 200: all settings, options and ranges are read from the unit." } + "\n" + Ui.Connection.Describe();
    }
    public ToggleButton LinkButton => _link; public string LinkText => (string)_link.Content;
    private void OnLink()
    {
        bool on = Connected; _single.IsEnabled = _gen.IsEnabled = _gen2.IsEnabled = on; LinkLook(); RunLook(); if (Engine.State == LinkState.Off) { SetRun(false); InputNow = null; } AudioTabNow(); SecondNow(); RefreshCards(); if (_strip.SelectedIndex >= 0) _views[_strip.SelectedIndex]?.Refresh(); Touch();
    }
    /// <summary>The page Audio is only there for a unit with the option B41.</summary>
    public bool HasAudioTab => Connected ? Info?.HasAudio == true : Ui.AudioKnown;
    /// <summary>The second generator has a button, a card and a page only when the unit has it.</summary>
    /// <summary>The unit has the I/Q and IF interface (option B17). What needs it is only shown then.</summary>
    public bool HasIq => Connected ? Info?.HasIq == true : !Ui.IqMissing;
    public bool HasSecond => Connected ? Info?.HasAux == true : Ui.SecondKnown; public string Generator1 => HasSecond ? "Generator 1" : "Generator"; private bool? _second; private string TabName(int i) => i == GeneratorTab ? Generator1 : TabNames[i];
    private void SecondNow()
    {
        bool on = HasSecond; if (_second == on) return; _second = on; if (!on && _strip.SelectedIndex == Generator2Tab) { _sure = true; _strip.SelectedIndex = 0; _sure = false; } var v = on ? Visibility.Visible : Visibility.Collapsed; ((TabItem)_strip.Items[Generator2Tab]).Visibility = _gen2.Visibility = v; ((TabItem)_strip.Items[GeneratorTab]).Header = _gen.Content = Generator1;
        _gen.ToolTip = $"Starts or stops {(on ? "generator 1" : "the signal generator")} (F4). Frequency and level are in the panel at the left, everything else is on the page {Generator1}."; GeneratorCard.Rebuild(); if (_open >= 0) ShowTab();
    }
    private void AudioTabNow() { var t = (TabItem)_strip.Items[AudioTab]; var v = HasAudioTab ? Visibility.Visible : Visibility.Collapsed; if (t.Visibility == v) return; if (v != Visibility.Visible && _strip.SelectedIndex == AudioTab) { _sure = true; _strip.SelectedIndex = 0; _sure = false; } t.Visibility = v; if (_open is 0 or 3) ShowTab(); }
    /// <summary>The simulated unit is connected, or will be at the next connection.</summary>
    public bool Simulated => Engine.State == LinkState.Off ? Ui.Connection.Backend == GpibBackend.Simulator : Engine.IsSimulator; private bool _ownDevice;
    /// <summary>The simulator gets what is connected to it: the virtual cables of the user, or the part of a step of a wizard.</summary>
    public void SimDutChanged()
    {
        var s = Core.Comm.GpibFactory.Simulator; if (Ui.SimulatedDut < 0) { _ownDevice = false; if (Ui.VirtualDevice == SimDut.Cable) s.Cables = [.. Ui.VirtualCables.Select(c => c.Copy())]; else s.Dut = Ui.VirtualDevice; return; }
        var step = (SimDut)Ui.SimulatedDut; if (Mine(step) is not { } c) s.Dut = step; else if (VirtualCable.IsSource(c.From) && !step.ToString().StartsWith("Noise")) s.Cables = [c.Copy()]; else s.Example(step, c.Copy());
    }
    private VirtualCable? Mine(SimDut step) => _ownDevice && Ui.VirtualDevice == SimDut.Cable ? VirtualCable.ForStep(step, Ui.VirtualCables, Ui.Generator.Output, Ui.Input.Connector) : null;
    /// <summary>A step of a wizard: the simulator has the example of this step, or the device of the user when there is one that fits. Returns what it is.</summary>
    /// <param name="own">The user works with virtual cables (not in a test with one part).</param>
    public string Simulate(SimDut step, bool own) { (Ui.SimulatedDut, _ownDevice) = ((int)step, own); SimDutChanged(); UnitCard.Refresh(); return SimulatedNow().Text; }
    /// <summary>What is connected to the input in use of the simulator.</summary>
    public (string Text, bool Missing) SimulatedNow()
    {
        string Name(SimDut d) => d == SimDut.Cable ? "Direct connection" : Array.Find(SimCmu.Names, n => n.Dut == d).Name ?? ""; if (Ui.SimulatedDut >= 0) { var d = (SimDut)Ui.SimulatedDut; return (Mine(d) is { } c ? $"your device: {(VirtualCable.IsSource(c.From) ? VirtualCable.Label(c.From) + ", " : "")}{c.Describe}" : Name(d), false); } if (Ui.VirtualDevice != SimDut.Cable) return (Name(Ui.VirtualDevice), false);
        string[] ends = Page is AudioPage ? [.. VirtualCable.AfIn.Where((_, n) => Ui.Audio.Uses(n))] : [Ui.Input.Connector]; var l = ends.Select(e => (End: e, C: Ui.VirtualCables.Find(c => c.Into(e) != null))).ToArray(); return (string.Join("\n", l.Select(q => q.C == null ? $"Nothing is connected to {VirtualCable.Label(q.End)}" : $"{VirtualCable.Label(q.C.Into(q.End)!)} → {VirtualCable.Label(q.End)}: {q.C.Describe}")), l.Any(q => q.C == null));
    }

    // ================================================================== measuring
    private bool _running; public bool Running => _running; /// <summary>For the self test: how often a measurement was started, also a short one.</summary>
    internal int Starts { get; private set; } private void SetRun(bool on) { _running = on; if (on) Starts++; _phase = null; RunLook(); if (!on) SetProgress(double.NaN, double.NaN); }
    /// <summary>A job of a button (calibration, wizard, self-test) on the measuring thread. While it runs its progress is at the top of the window, and Run is a Stop button.</summary>
    public sealed class Activity(MainWindow w, string what, Action stop) : IProgress<double>, IDisposable { /// <summary>What is done now; it can change on the way.</summary>
        public string What { get; set; } = what; public double Value { get; private set; } public Action Stop => stop; public void Report(double v) => Value = v; public void Dispose() => w.End(this); }
    private Activity? _activity; public Activity? Busy => _activity;
    public Activity Begin(string what, Action stop) { if (_running) Run(false); _activity = new(this, what, stop); _progressFrom = _clock.ElapsedMilliseconds; RunLook(); SetProgress(0, double.NaN, what); return _activity; }
    private void End(Activity a) { if (_activity != a) return; _activity = null; SetProgress(double.NaN, double.NaN); RunLook(); }
    /// <summary>The button at the top left: Run, or Stop as long as something is measured that can be stopped. It stays green: red looked like a fault.</summary>
    private void RunLook() { bool on = _running || _activity != null; _run.IsChecked = on; _run.Content = on ? "Stop" : "Run"; _run.Tag = on ? "\uE71A" : "\uE768"; _run.ToolTip = on ? "Stops the measurement (F5 or Esc)" : "Measures continuously what the open page shows (F5)"; _run.IsEnabled = Connected || on; _single.IsEnabled = Connected && _activity == null; }
    public ToggleButton RunButton => _run; private void RunOrStop() { if (_activity is { } a) { a.Stop(); RunLook(); } else Run(!_running); }
    /// <summary>The time of the last spectrum in seconds; NaN = not known yet with these settings. It decides whether the progress is shown: the estimate of the time that is left changes too much for that.</summary>
    private double _each = double.NaN; public int ProgressShown { get; private set; }
    private void SetProgress(double done, double left, string text = "")
    {
        if (double.IsNaN(done) || double.IsNaN(Progress) || done < Progress - .3) _progressFrom = _clock.ElapsedMilliseconds; (Progress, TimeLeft) = (done, left); if (double.IsNaN(done)) { _prog.Visibility = Visibility.Collapsed; return; } bool busy = _activity != null;
        double spent = (_clock.ElapsedMilliseconds - _progressFrom) / 1e3; if (double.IsNaN(left) && done > .02) TimeLeft = left = spent / done * (1 - done); if (!busy && (!Running || !(_work.Job != Job.Spectrum ? spent + left > 1.5 : double.IsNaN(_each) ? spent > .7 && spent + left > 2.5 : _each > 2))) { if (!Running) _prog.Visibility = Visibility.Collapsed; return; } _progBar.Visibility = Visibility.Visible; _progBar.Value = done; _progWhat.Text = text.Length > 0 ? text : _job switch { Job.Response => "Frequency response", _ => "Sweep" }; bool known = !(double.IsNaN(left) || busy && spent < 1); string time = known ? Eng.Duration(Math.Ceiling(left)) : "", full = $"{100 * done:0} %{(known ? $"   •   {time} left" : "")}"; _progText.Text = _prog.ActualWidth is > 0 and < 150 && known ? time : full; _prog.ToolTip = $"{_progWhat.Text}: {full}"; if (_prog.Visibility != Visibility.Visible) ProgressShown++; _prog.Visibility = Visibility.Visible;
    }
    public void Run(bool on)
    {
        if (on && (!Connected || _activity != null)) { RunLook(); return; } _once = _one = false; SetRun(on); if (on) TakeWork(); bool swept = _work.Job == Job.Response; Engine.Loop(on ? Step : null); if (!on && swept) ApplyGenerator(); if (!on) AfterAudio(_work); RefreshCards(); Touch();
    }
    public void Single() { if (!Connected || _activity != null) return; if (Running) Run(false); TakeWork(); _once = _one = true; SetRun(true); Engine.Loop(Step); }
    private void TakeWork() { _work = new(_job, Ui.Setup(true), Ui.PowerBurst); _each = double.NaN; _speed.Reset(); }
    /// <summary>A setting of the measurement was changed: the next step uses it, a long sweep starts again.</summary>
    /// <summary>Settings that do not fit to the others any more get a value that does, and the user is told.</summary>
    private void Suit(bool generator) { if (Ui.Suit(Info, generator) is { Length: > 0 } t) Say(t.Replace('\n', ' ')); }
    public void Changed() { Suit(false); TakeWork(); if (Running) Engine.Interrupt(); SaveSoon(); Touch(); RefreshCards(); }
    private void Step(Meters m, CancellationToken stop)
    {
        var w = _work; var s = w.Setup; m.Waits = t => { if (!stop.IsCancellationRequested) Put(new Waits(t)); }; m.Doing = p => { if (!stop.IsCancellationRequested) Put(p); }; try
        {
            switch (w.Job)
            {
                case Job.Spectrum: long begin = Stopwatch.GetTimestamp(); var sp = m.Spectrum(s, stop, s.Sweep.Seconds > .5 ? q => { if (!stop.IsCancellationRequested) Put(q); } : null, !_once); Put(new Timed(sp, Stopwatch.GetElapsedTime(begin).TotalMilliseconds)); break;
                case Job.Signal: long from = Stopwatch.GetTimestamp(); var got = m.Signal(s, stop); Put(Prepare(got, Stopwatch.GetElapsedTime(from).TotalMilliseconds)); break;
                case Job.Power: if (w.Burst) Put(m.Burst(s, stop)); else Put(m.Power(s, stop)); break;
                case Job.Audio: AudioStep(m, s, stop); break;
                default: Sweep(m, s, stop); break;
            }
        }
        catch (Exception e) when (_once && !stop.IsCancellationRequested && e is CmuException) { _once = false; Engine.Loop(null); Put(e); return; }
        if (_once && !stop.IsCancellationRequested) { _once = false; Engine.Loop(null); Put("done"); } // a step of an earlier run, that was still busy, does not end this one
    }
    /// <summary>The unit waits for something, for example a trigger: the banner tells it.</summary>
    private sealed record Waits(string What);
    private void AudioStep(Meters m, MeasureSetup s, CancellationToken stop)
    {
        switch (s.Audio.Mode)
        {
            case AudioMode.Values: Put(m.Audio(s)); break; case AudioMode.Multitone: Put(m.Multitone(s)); break; case AudioMode.Harmonics: Put(m.AudioHarmonics(s)); break;
            default: { double[] x = s.Audio.Sweep.Grid(); var d = new AudioSweepData { X = x, With = s.Audio }; m.AudioSweep(s, d, stop, () => Put(d.Copy())); break; }
        }
    }
    /// <summary>A measurement that used the audio outputs has ended: they get their own signal again.</summary>
    private void AfterAudio(Work w) { if (w.Job != Job.Audio || w.Setup.Audio.Mode == AudioMode.Values) return; if (w.Setup.Audio is { Mode: AudioMode.Sweep, Sweep.Kind: AudioSweepKind.RfLevel }) ApplyGenerator(); ApplyAudio(); }
    /// <summary>One curve of a frequency response, or a curve for every level.</summary>
    private sealed record Swept(ResponseData Data, MeasureSetup Setup, bool First, bool Family);
    private void Sweep(Meters m, MeasureSetup s, CancellationToken stop)
    {
        var r = s.Response; double[] levels = r.Job != ResponseJob.LevelSweep && r.Family ? r.Levels() : [r.Level]; for (int k = 0; k < levels.Length; k++)
        {
            double[] x = r.Job == ResponseJob.LevelSweep ? r.Levels() : r.Grid(); var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = levels[k] }; int i = k; m.Response(s, d, stop, () => { Put(new Swept(new ResponseData { X = d.X, Dbm = [.. d.Dbm], Level = d.Level, OverLevel = d.OverLevel, Time = d.Time, Complete = d.Complete, Done = d.Done }, s, i == 0, levels.Length > 1)); Put((i + (double)d.Done / d.X.Length) / levels.Length); });
        }
    }
    /// <summary>One sweep for a calibration or a wizard, with its own settings; null = it was stopped or it failed (the reason is in the status bar). A running measurement is stopped first, and the generator gets its own settings back. <paramref name="at"/>: only these frequencies (or levels).</summary>
    public async Task<ResponseData?> SweepOnce(MeasureSetup s, IProgress<double>? progress = null, CancellationToken stop = default, Action<ResponseData>? part = null, double[]? at = null, bool restore = true)
    {
        if (!Connected) { Say("Connect the unit first", true); return null; } if (Running) Run(false); using var link = CancellationTokenSource.CreateLinkedTokenSource(stop); stop = link.Token; using var own = _activity == null ? Begin("Frequency response", link.Cancel) : null; var r = s.Response; double[] x = at ?? (r.Job == ResponseJob.LevelSweep ? r.Levels() : r.Grid()); var d = new ResponseData { X = x, Dbm = [.. x.Select(_ => double.NaN)], Level = r.Level };
        try { await Engine.Run(m => m.Response(s, d, stop, () => { double p = (double)d.Done / x.Length; own?.Report(p); progress?.Report(p); part?.Invoke(d); })); return d; } catch (OperationCanceledException) { return null; } catch (CmuException e) { Say(e.Message, true); return null; } finally { if (restore) ApplyGenerator(); }
    }
    // ------------------------------------------------------------ the audio part tells what it does; its box stays there as long as it measures
    private Phase? _phase; private long _phaseAt, _phaseFrom; private AudioMode _phaseMode; private int _phaseCount; /// <summary>How long a measurement really took, compared with the estimate.</summary>
    private readonly double[] _pace = [1, 1, 1, 1];
    private void Take(Phase p)
    {
        if (!Running || _activity != null) return; long now = _clock.ElapsedMilliseconds; var mode = _work.Setup.Audio.Mode; if (_phase == null || mode != _phaseMode) (_phaseMode, _phaseCount) = (mode, 0); if (p.From == 0) _phaseFrom = now; else if (p.From > .1) _pace[(int)mode] = Math.Clamp((now - _phaseFrom) / 1e3 / (p.From * p.Seconds), .01, 20); (_phase, _phaseAt) = (p, now);
    }
    /// <summary>A measurement is complete: the next one takes as long.</summary>
    private void Phased() { _phaseCount++; if (_phase is { Seconds: > 0 } p) _pace[(int)_phaseMode] = Math.Clamp((_clock.ElapsedMilliseconds - _phaseFrom) / 1e3 / p.Seconds, .01, 20); }
    /// <summary>The bar goes on between two parts, with the time that they need.</summary>
    private void ShowPhase()
    {
        if (_phase is not { } p || !Running || _activity != null) return; if (_work.Job != Job.Audio) { _phase = null; SetProgress(double.NaN, double.NaN); return; }
        bool bar = p.Seconds > 0; double total = p.Seconds * _pace[(int)_phaseMode], part = (p.To - p.From) * total, spent = (_clock.ElapsedMilliseconds - _phaseAt) / 1e3, done = p.From + (p.To - p.From) * (part > 0 ? Math.Min(.97, spent / part) : 0), left = total * (1 - done); bool known = bar && total > 3;
        (Progress, TimeLeft) = (bar ? done : double.NaN, known ? left : double.NaN); _progBar.Visibility = bar ? Visibility.Visible : Visibility.Collapsed; _progBar.Value = done; _progWhat.Text = p.What; string time = known ? Eng.Duration(Math.Ceiling(left)) : "", full = known ? $"{100 * done:0} %   •   {time} left" : bar ? "" : _phaseCount == 1 ? "1 reading" : $"{_phaseCount} readings"; _progText.Text = _prog.ActualWidth is > 0 and < 150 && known ? time : full; _prog.ToolTip = full.Length > 0 ? $"{p.What}: {full}" : p.What; _prog.Visibility = Visibility.Visible;
    }
    /// <summary>A record of the page Signal whose calculations run beside the window; they are shown in the order of the records.</summary>
    private sealed record Prepared(Core.Measure.SignalData Data, Task<SignalResult> Result, double Unit); private int _preparing;
    private Prepared Prepare(Core.Measure.SignalData d, double unit)
    {
        // when records come faster than they can be calculated, only the newest one gets its pictures
        bool all = _one || !Ui.OnlySignals; int busy = Interlocked.Increment(ref _preparing); var t = Task.Run(() => { try { var r = new SignalResult(d, Ui); r.Prepare(busy > 2 ? [] : [.. Ui.Views], true, !all); return r; } finally { Interlocked.Decrement(ref _preparing); } }); t.ContinueWith(_ => Dispatcher.BeginInvoke(Tick)); return new(d, t, unit);
    }
    /// <summary>A spectrum, and the time that the unit needed for it in ms.</summary>
    private sealed record Timed(SpectrumData Data, double Unit);
    private void Tick()
    {
        if (Keyboard.FocusedElement == null && Application.Current.Windows.OfType<Window>().FirstOrDefault(q => q.IsActive) is { } active) Hold(active); // whatever took the keyboard away
        Volatile.Write(ref _woken, 0);
        bool any = false; while (_queue.TryPeek(out var e0) && e0.Item is not Prepared { Result.IsCompleted: false } && _queue.TryDequeue(out e0))
        {
            object o = e0.Item; _cameAt = e0.At;
            if (_waits && o is not Waits) { _waits = false; SetProgress(double.NaN, double.NaN); }
            switch (o)
            {
                case Waits q: if (!Running || _activity != null) break; _waits = true; Progress = 0; _progBar.Value = 0; _progWhat.Text = q.What; _progWhat.ToolTip = null; _progText.Text = ""; _progBar.Visibility = Visibility.Collapsed; _prog.Visibility = Visibility.Visible; continue;
                case Timed { Data: var d } q: Data.Add(d); Note(d.Level, d.State, Highest(d)); Came(); Took(q.Unit); _each = q.Unit / 1e3; if (_once || !(_each > 2) || !Running) SetProgress(double.NaN, double.NaN); else _progressFrom = _clock.ElapsedMilliseconds; /* the next spectrum also takes long: the bar stays, otherwise it would flicker */ break;
                case SweepProgress q: if (!Running) break; if (q.Y != null) Data.Add(q); SetProgress(q.Done, q.Left, q.Stage.Length > 0 ? q.Stage : q.Parts > 1 ? $"Sweep {q.Part} of {q.Parts}" : "Sweep"); any |= q.Y != null; continue;
                case Prepared q: var d0 = q.Data; Note(d0.Level, d0.State, Mean(d0.Record)); Came(); _speed.Took("unit", q.Unit, _cameAt); if (q.Result.IsCompletedSuccessfully) Took(q.Result.Result); if (!Data.Add(q.Result.IsCompletedSuccessfully ? q.Result.Result : new SignalResult(d0, Ui), _one || !Ui.OnlySignals, Running || Data.Memory.Chosen == null)) continue; break;
                case PowerReading d: Data.Add(d); Note(d.Level, d.State, AtInput(d.Dbm, Ui.Power.Frequency)); Came(); break;
                case BurstData d: Data.Add(d); Note(d.Level, d.State, d.Dbm.Length == 0 ? double.NaN : AtInput(Core.Dsp.SpectrumAnalysis.Log(d.Dbm.Average(v => double.IsNaN(v) ? 0 : Core.Dsp.SpectrumAnalysis.Lin(v))), Ui.Power.Frequency)); Came(); TakeTimes(d); break;
                case Swept q: TakeSweep(q); break;
                case Phase p: Take(p); continue;
                case AudioReading d: Data.Add(d); Came(); Phased(); break; case MultitoneData d: Data.Multitone = d; Came(); Phased(); break; case HarmonicData d: Data.AudioHarmonics = d; Came(); Phased(); break; case AudioSweepData d: Data.AudioSweep = d; if (d.Complete) { Came(); Phased(); } break;
                case double p: SetProgress(p < 1 ? p : double.NaN, double.NaN); break;
                case string: SetRun(false); if (_work.Job == Job.Response) ApplyGenerator(); AfterAudio(_work); RefreshCards(); break;
                case CmuException e: SetRun(false); AfterAudio(_work); Say(e.Message, true); break;
            }
            any = true;
        }
        if (_activity is { } act) SetProgress(act.Value, double.NaN, act.What); ShowPhase(); if (any) _followNew = true; FollowAudio();
        // much data at once must not make the window slow: a page that needs long to draw is drawn less often
        if ((any || _dirty) && Now - _drawFrom > Math.Max(25, 1.2 * _whole)) { _dirty = false; Draw(); } else if (any) _dirty = true; else if (_tilesDirty) ShowTiles();
        ShowPace();
    }
    private double _cost; private bool _waits;
    /// <summary>The unit has limits for the length and the start of a curve, which depend on the bandwidth: the boxes show what it really used.</summary>
    private void TakeTimes(BurstData d)
    {
        var p = _work.Setup.Power; if (d.T.Length < 2 || p.PulseSpan != Ui.Power.PulseSpan || p.PulseDelay != Ui.Power.PulseDelay || p.PulseBandwidth != Ui.Power.PulseBandwidth) return; double span = d.T[^1] - d.T[0], del = d.T[0]; bool a = Math.Abs(span / p.PulseSpan - 1) > .005, b = Math.Abs(del - p.PulseDelay) > span / 1000; if (!a && !b) return;
        if (a) { Say($"At a bandwidth of {Eng.Neat(p.PulseBandwidth, "Hz", 3)} the {(span < p.PulseSpan ? "longest" : "shortest")} curve is {Eng.Neat(span, "s", 4)}{(span < p.PulseSpan ? ". A smaller bandwidth allows a longer curve" : "")}.", true); Ui.Power.PulseSpan = Math.Round(span, 9); } else Say($"With this length the curve can start at {Eng.Neat(del, "s", 4)} at the {(del > p.PulseDelay ? "earliest" : "latest")}.", true); Ui.Power.PulseDelay = Math.Round(del, 9); TakeWork(); SaveSoon(); RefreshCards();
    }
    /// <summary>What a measurement tells about the input; <paramref name="power"/>: the power at the connector itself in dBm, NaN = not known. More than the connector can stand gives a warning.</summary>
    public void Note(double level, InputState state, double power = double.NaN)
    {
        bool was = TooMuch; InputNow = (level, state, DateTime.Now, power); InputCard.Refresh(); if (TooMuch && !was) { Say(RfLimits.Warning(Ui.Input.Connector, power, Info), true); System.Media.SystemSounds.Hand.Play(); }
    }
    /// <summary>More power comes in than the connector can stand.</summary>
    public bool TooMuch => InputNow is { } n && Ui.Input.RxPath is IqPath.Bypass or IqPath.BypassWithOutput && InputNow is { } q && RfLimits.TooMuch(Ui.Input.Connector, q.Power, Info);
    /// <summary>The level at the connector itself: without the correction for the cable and the attenuator in front of it.</summary>
    private double AtInput(double dbm, double f) => dbm - Ui.Input.Loss - Ui.Setup().Loss(true, Ui.Input.Connector, f);
    private double Highest(SpectrumData d) { int k = -1; for (int i = 0; i < d.Y.Length; i++) if (!double.IsNaN(d.Y[i]) && (k < 0 || d.Y[i] > d.Y[k])) k = i; return k < 0 ? double.NaN : AtInput(d.Y[k], d.X[k]); }
    private double Mean(IqRecord r) { double p = 0; for (int i = 0; i < r.Length; i++) p += r.I[i] * r.I[i] + r.Q[i] * r.Q[i]; return r.Length == 0 || p <= 0 ? double.NaN : AtInput(10 * Math.Log10(p / r.Length / 50 * 1e3), r.Center); }
    private void TakeSweep(Swept q)
    {
        Data.Sweeps.With(ResponseSweeps.KeyOf(q.Setup)); if (q.First && q.Family && q.Data.Done <= 1) Data.Family.Clear(); if (!q.Family) Data.Family.Clear(); var old = Data.Response; if (!q.Family && !q.Data.Complete && old != null && old.X.AsSpan().SequenceEqual(q.Data.X)) for (int i = q.Data.Done; i < q.Data.Dbm.Length; i++) q.Data.Dbm[i] = old.Dbm[i]; // the curve of the sweep before stays until the new points come
        if (q.Family && q.Data.Complete) { Data.Family.RemoveAll(f => f.Level == q.Data.Level); Data.Family.Add(q.Data); } Data.Response = q.Data; Data.ResponseWith = q.Setup.Response; Data.ResponseSetup = q.Setup; if (q.Data.Complete) { Data.Sweeps.Window = Ui.ResponseAverages; Data.Sweeps.Add(q.Data); Came(); }
    }
    /// <summary>Draw with the next tick of the clock.</summary>
    public void Touch() => _dirty = true;
    public void TouchResults() => _tilesDirty = true;
    /// <summary>The start of the last drawing, and the time until its pictures were on the screen, in ms.</summary>
    private double _drawFrom = -1000, _whole;
    private void Draw() { double t = _drawFrom = Now; Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => _whole = Now - t); /* after the pictures */ DrawnBefore(); for (int i = 0; i < _views.Length; i++) if (_views[i] is { } v && (i == _strip.SelectedIndex || PlotBox.Outside.Any(b => b.Page == v))) v.Show(); ShowTiles(); _cost = Now - t; Draws++; DrawnNow(); }
    /// <summary>How often the page was drawn, for the self test.</summary>
    public int Draws { get; private set; }
    private void ShowTiles()
    {
        _tilesDirty = false; if (!Ui.Results || _strip.SelectedIndex < 0 || _views[_strip.SelectedIndex] is not { } v) return; var l = v.Results(); for (int i = 0; i < 6; i++) if (i < l.Length) { _tile[i].Visibility = Visibility.Visible; _tile[i].Set(l[i].Value, l[i].Unit, l[i].Sub, l[i].Brush, l[i].Caption); _tile[i].Help(l[i].Help); _tile[i].Alarm(l[i].Brush == "ErrorBrush"); } else _tile[i].Visibility = Visibility.Hidden;
    }
    /// <summary>What is wrong with the input, for the plots; empty = nothing.</summary>
    public string InputProblem => InputNow is not { } n ? "" : TooMuch ? RfLimits.Warning(Ui.Input.Connector, n.Power, Info) : n.State.HasFlag(InputState.Overload) ? $"Overload of the input {Ui.Input.Connector}: the levels are not correct. {(Ui.Input.AutoLevel ? "The signal is stronger than this input can measure: use an attenuator" : $"Raise the highest level (now {Ui.Input.Level:0.#} dBm) or choose the automatic level")}." : "";

    // ================================================================== generator
    private bool _genBusy; private int _genWant, _genDone;
    public void GeneratorOn(bool on) { Fits(g => g.On = on); ApplyGenerator(); } public void Generator2On(bool on) { Fits(g => g.AuxOn = on); ApplyGenerator(); } public ToggleButton GeneratorButton => _gen; public ToggleButton Generator2Button => _gen2;
    /// <summary>Changes the generators, when the unit allows the result for both of them. Otherwise it tells the reason, and nothing changes.</summary>
    public bool Fits(Action<GeneratorSettings> change) { var g = Ui.Generator.Copy(); change(g); if (g.Conflict is { } t) { Say(t, true); return false; } change(Ui.Generator); return true; }
    private void GeneratorLook() { GeneratorParts.Look(_gen, Ui.Generator.On); GeneratorParts.Look(_gen2, Ui.Generator.AuxOn); }
    /// <summary>Gives the unit the settings of the generator.</summary>
    public async void ApplyGenerator()
    {
        Suit(true); TakeWork(); SaveSoon(); GeneratorLook(); GeneratorCard.Refresh(); Generator2Card.Refresh(); InputCard.Refresh(); OutputsCard.Refresh(); foreach (var v in _views) if (v is GeneratorPage or Generator2Page) v.Refresh(); Touch(); if (!Connected) return; _genWant++; if (_genBusy) return; _genBusy = true; try { while (_genDone != _genWant) { _genDone = _genWant; var s = Ui.Setup(); await Engine.Run(m => m.Generate(s)); } } catch (CmuException e) { _genDone = _genWant; Say(e.Message, true); } finally { _genBusy = false; }
    }
    // ================================================================== audio outputs
    private bool _afBusy, _followNew; private int _afWant, _afDone; private long _followAt;
    /// <summary>Gives the unit the settings of the audio outputs.</summary>
    public void ApplyAudio() { TakeWork(); SaveSoon(); (_views[AudioTab] as AudioPage)?.Refresh(); _views[ConnectTab]?.Refresh(); OutputsCard.Refresh(); _followNew = true; _followAt = 0; FollowAudio(false); Touch(); SendAudio(); }
    private async void SendAudio()
    {
        // a sweep, the tones and the harmonics use the outputs themselves; they set the other output with every step
        if (!Connected || Info?.AudioReady != true) return; if (Running && _job == Job.Audio && Ui.Audio.Mode != AudioMode.Values) { Changed(); return; } _afWant++; if (_afBusy) return; _afBusy = true; try { while (_afDone != _afWant) { _afDone = _afWant; var s = Ui.Setup(); await Engine.Run(m => m.AudioOutputs(s)); } } catch (CmuException e) { _afDone = _afWant; Say(e.Message, true); } finally { _afBusy = false; }
    }
    /// <summary>The level (dBm) or the frequency (Hz) that an output follows; NaN = there is none.</summary>
    public double Followed(AudioOutput o) => o.Followed switch { FollowedLevel.PeakFrequency => Data.Base is { Length: > 4 } b && b.Length == Data.X.Length && Core.Dsp.SpectrumAnalysis.MaxIndex(b) is >= 0 and var k ? Core.Dsp.SpectrumAnalysis.PeakAt(Data.X, b, k, Ui.Excursion, Data.Spectrum?.Rbw ?? 0).X : double.NaN, FollowedLevel.MarkerFrequency => Data.Base.Length > 0 && Ui.Markers.Find(m => m.Number == o.Marker) is { } q ? q.F : double.NaN, FollowedLevel.PowerFrequency => Data.Readings.Count > 0 ? Data.Readings[^1].Frequency : double.NaN, FollowedLevel.Marker => Ui.Markers.Find(m => m.Number == o.Marker) is { } m ? Data.LevelAt(m.F) : double.NaN, FollowedLevel.Power => Data.Readings.Count > 0 ? Data.Readings[^1].Dbm : double.NaN, _ => Data.Base.Length > 0 ? Data.Base.Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Max() : double.NaN };
    /// <summary>The two ends of the scale of an output that follows, in dBm or in Hz.</summary>
    public (double Lo, double Hi) ScaleOf(AudioOutput o) => !o.FollowsFrequency ? (o.FromDbm, o.ToDbm) : !o.WholeSpan ? (o.FromHz, o.ToHz) : o.FollowsPower ? (Ui.Power.Frequency - Ui.Power.Bandwidth / 2, Ui.Power.Frequency + Ui.Power.Bandwidth / 2) : (Ui.Sweep.Start, Ui.Sweep.Stop);
    /// <summary>The tone of the demodulated signal: its frequency and the voltage that belongs to its deviation or depth. 0 V when there is no tone.</summary>
    private (double F, double V) DemodulatedTone(AudioOutput o) { if (Data.Signal is not { } s) return (1000, 0); var d = s.Demod(Ui.AudioKind); double per = Ui.AudioKind switch { Core.Dsp.IqAnalysis.Kind.Am => o.AmPerVolt, Core.Dsp.IqAnalysis.Kind.Fm => o.FmPerVolt, _ => o.PmPerVolt }; return !(d.Rate >= 20 && d.Rate <= 21000) || !(d.Sinad > 3) || double.IsNaN(d.Half) ? (1000, 0) : (Math.Round(d.Rate, 1), Math.Round(Math.Clamp(d.Half / per, 0, 5), 4)); }
    /// <summary>Outputs that follow a measurement get their new value, at most ten times per second.</summary>
    private void FollowAudio(bool send = true)
    {
        if (!_followNew || _clock.ElapsedMilliseconds - _followAt < 95) return; _followNew = false; _followAt = _clock.ElapsedMilliseconds; bool any = false; foreach (var c in Ui.Audio.Ch) { var o = c.Out; if (!o.On || !o.ByMeasurement) continue; var (lo, hi) = ScaleOf(o); var (f, v) = o.Source == AudioSource.Follow ? (o.NowFrequency, Math.Round(o.VoltsFor(Followed(o), lo, hi), 4)) : DemodulatedTone(o); if (f == o.NowFrequency && v == o.NowVolts) continue; (o.NowFrequency, o.NowVolts) = (f, v); any = true; }
        if (any) OutputsCard.Refresh(); if (any && send) SendAudio();
    }
    /// <summary>A job for the unit from a button; errors come in the status bar.</summary>
    public async Task<bool> Do(Action<Meters> job, string done = "") { try { await Engine.Run(job); if (done.Length > 0) Say(done); return true; } catch (CmuException e) { Say(e.Message, true); return false; } }

    // ================================================================== pages
    private int _open = -1; private bool _sure;
    /// <summary>What a page measures, also before it is made.</summary>
    private Job? JobOf(int i) => _views[i] is { } v ? v.Measures : i switch { 0 or 1 => Job.Spectrum, 2 => Job.Signal, 3 => Job.Power, 4 => Job.Response, AudioTab => Job.Audio, _ => null };
    /// <summary>The unit does one kind of measurement at a time. When a page would stop a running one whose results are collected, the user can still stay; empty = nothing is lost.</summary>
    private string Stops(int i)
    {
        if (!Ui.AskToStop || !Running || JobOf(i) is not { } j || j == _job || _job == Job.Signal || i == _open) return ""; string to = TabName(i), now = _job switch { Job.Spectrum => "The spectrum is being measured", Job.Power => "The power is being measured", Job.Audio => Ui.Audio.Mode == AudioMode.Values ? "The audio signals are being measured" : "An audio measurement is running", _ => "The frequency response is being measured" };
        return $"{now}{(_job == Job.Spectrum && Data.History.Count > 1 ? $", {Data.History.Count} spectra until now" : "")}. The page {to} needs another measurement, and only one can run at a time.\n\n{(_job == Job.Spectrum ? "If you go on, the spectrum stops and the time plot gets a gap." : _job == Job.Power ? "If you go on, the power measurement stops and its curve gets a gap." : _job == Job.Audio && Ui.Audio.Mode != AudioMode.Sweep ? "If you go on, the audio measurement stops. The audio outputs stay on." : "If you go on, this sweep is not completed.")}\n\nThis question can be switched off in the settings.";
    }
    private string[] StopNames(int i) => [$"Stop it and open {TabName(i)}", $"Stay on {TabName(Math.Max(0, _open))}"];
    /// <summary>The question that comes before another page is opened (pictures); null = none.</summary>
    public Window? Question(int i) => Stops(i) is { Length: > 0 } t ? ThemedMessageBox.Make(t, AppInfo.Name, MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel, StopNames(i)) : null;
    /// <summary>The user chose another page. The page stays the same until the question is answered.</summary>
    private void Chosen() { int to = _strip.SelectedIndex; if (_sure || to < 0 || Stops(to).Length == 0) { ShowTab(); return; } (_sure, _strip.SelectedIndex, _sure) = (true, _open, false); if (Confirm != null) Go(to); else Dispatcher.BeginInvoke(() => Go(to), DispatcherPriority.Input); }
    /// <summary>Opens a page; false = the user wants the running measurement to go on.</summary>
    public bool Go(int i)
    {
        if (i == _strip.SelectedIndex) return true;
        // the page that was clicked still has the keyboard: it would choose itself again as soon as the question is closed, and the question would come back for ever
        if (_open >= 0 && _strip.IsKeyboardFocusWithin) ((TabItem)_strip.Items[_open]).Focus(); if (Stops(i) is { Length: > 0 } t && !(Confirm?.Invoke(t) ?? ThemedMessageBox.Show(this, t, AppInfo.Name, MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel, StopNames(i)) == MessageBoxResult.OK)) { Say($"The measurement goes on; {TabName(i)} was not opened"); return false; }
        _sure = true; try { _strip.SelectedIndex = i; } finally { _sure = false; } return true;
    }
    private void ShowTab()
    {
        int i = _strip.SelectedIndex; if (i < 0) return; Ui.Tab = _open = i; var v = _views[i] ??= i switch { 0 => new SpectrumPage(this), 1 => new TimePage(this), 2 => new SignalPage(this), 3 => new PowerPage(this), 4 => new ResponsePage(this), AudioTab => new AudioPage(this), GeneratorTab => new GeneratorPage(this), Generator2Tab => new Generator2Page(this), ConnectTab => new ConnectionsPage(this), _ => new UnitPage(this) }; _page.Content = v; PanelNow();
        _cards.Children.Clear(); _small.Children.Clear(); foreach (var c in v.Cards) { _cards.Children.Add(c); if (!_mini.TryGetValue(c, out var m)) { m = MiniCard.Of(this, c); m.SetBinding(VisibilityProperty, new System.Windows.Data.Binding(nameof(Visibility)) { Source = c }); _mini.Add(c, m); } _small.Children.Add(m); } if (v.HasPanel) SideCards(i); _side.ScrollToTop(); _strip8.ScrollToTop();
        if (v.Measures is { } j && j != _job) { bool was = Running, swept = _work.Job == Job.Response; var old = _work; _job = j; if (was) { if (j == Job.Response) { Run(false); Say("Press Run to measure the frequency response: it uses the generator"); } else { Changed(); if (swept) ApplyGenerator(); AfterAudio(old); } } else TakeWork(); } v.Refresh(); if (Simulated) UnitCard.Refresh(); /* what is connected to the inputs of this page */ Layout_(); List.Rebuild(); Draw(); SaveSoon();
    }
    /// <summary>The general cards of a page: only those that it can use. The page Audio has no use for the RF generator (from 100 kHz up), except when it steps the level of that generator; then its own card tells what the generator gives.</summary>
    private void SideCards(int i)
    {
        void Add(SideCard c) { _cards.Children.Add(c.Root); _small.Children.Add(c.Small); } /* the strip of the minimized panel has the same order as the panel */ if (i is not (AudioTab or GeneratorTab or Generator2Tab)) Add(InputCard); /* the page of a generator shows only this one, so it is clear what belongs to it */ if (i is not (AudioTab or Generator2Tab)) Add(GeneratorCard); if (HasSecond && i is not (AudioTab or GeneratorTab or ResponseTab)) Add(Generator2Card); /* generator 1 makes the sweep of the frequency response, the other one cannot */ if (i is 0 or 3 && HasAudioTab) Add(OutputsCard); /* used less often than the input and the generator */ Add(UnitCard);
    }
    /// <summary>The small versions of the cards that the pages make.</summary>
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, MiniCard> _mini = []; /// <summary>The small cards of the minimized panel and the cards of the open panel, in their order.</summary>
    public IReadOnlyList<MiniCard> SmallCards => [.. _small.Children.OfType<MiniCard>()]; public IReadOnlyList<FrameworkElement> PanelCards => [.. _cards.Children.OfType<FrameworkElement>()]; public ScrollViewer PanelView => _side; public double PanelScroll => _side.VerticalOffset;
    /// <summary>Opens the panel with this card at the top, as far as the panel can be scrolled.</summary>
    public void OpenPanelAt(FrameworkElement card) { ShowPanel(true); Dispatcher.BeginInvoke(() => { if (_cards.Children.Contains(card)) _side.ScrollToVerticalOffset(Math.Max(0, card.TranslatePoint(new Point(), _cards).Y - 8)); }, DispatcherPriority.Loaded); }
    public int Tab { get => _strip.SelectedIndex; set => Go(value); }
    public T View<T>(int i) where T : TabView { Tab = i; return (T)_views[i]!; }
    /// <summary>The page Spectrum, without opening it: for what other pages and windows ask it.</summary>
    public SpectrumPage Spectrum => (SpectrumPage)(_views[0] ??= new SpectrumPage(this));
    /// <summary>A page that was opened before, or null.</summary>
    public TabView? ViewOf(int i) => _views[i];
    public TabView? Page => _strip.SelectedIndex >= 0 ? _views[_strip.SelectedIndex] : null;
    public void RefreshCards() { LinkLook(); UnitCard.Refresh(); InputCard.Refresh(); GeneratorCard.Refresh(); Generator2Card.Refresh(); OutputsCard.Refresh(); Page?.Refresh(); }
    public void RefreshAll() { GeneratorLook(); RefreshCards(); foreach (var v in _views) v?.Refresh(); List.Rebuild(); Touch(); }
    /// <summary>A stored curve is added to the list.</summary>
    public Trace Keep(Trace t, bool say = true) { if (t.Color.Length == 0) t.Color = FreeColor(t.Kind); string n = t.Name; for (int k = 2; Traces.Any(q => q.Name == t.Name); k++) t.Name = $"{n} ({k})"; Traces.Add(t); List.Rebuild(); List.Select(t); Touch(); SaveSoon(); if (say) Say($"{t.Name} is in the list"); return t; }
    /// <summary>The colors for stored curves, markers and followed frequencies: those of all plots, with the blue of the live curve as the last one.</summary>
    public static readonly string[] Palette = [.. PlotKit.Colors.Skip(1), PlotKit.Colors[0]];
    /// <summary>All colors to choose from, in one block.</summary>
    public static Panel Swatches(Action<string> pick, string now = "") { var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 8, HorizontalAlignment = HorizontalAlignment.Left }; foreach (var c in Palette) { var b = new Border { Width = 24, Height = 21, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(4), Background = UiKit.HexBrush(c), Cursor = System.Windows.Input.Cursors.Hand, ToolTip = PlotKit.ColorNames[Array.IndexOf(PlotKit.Colors, c)], BorderThickness = new Thickness(c == now ? 2.5 : 0), BorderBrush = UiKit.Brush("TextPrimary") }; b.MouseLeftButtonUp += (_, _) => pick(c); g.Children.Add(b); } return g; }
    /// <summary>The colors to choose from, in a menu.</summary>
    public static void Colors(ItemsControl to, Action<string> pick) => to.Items.Add(new MenuItem { Header = Swatches(pick), Focusable = false });
    public string FreeColor(TraceKind k) => Palette.FirstOrDefault(c => !Traces.Any(t => t.Kind == k && t.Color == c)) ?? Palette[Traces.Count % Palette.Length];
    private void WizardMenu(Button at) { var m = new ContextMenu { PlacementTarget = at, Placement = PlacementMode.Bottom }; Wizards.Catalog.Fill(m, this); m.IsOpen = true; }

    // ================================================================== files and settings
    public void OpenFiles(IEnumerable<string> files)
    {
        int n = 0; foreach (string f in files) try { if (f.EndsWith(Recording.Extension, StringComparison.OrdinalIgnoreCase)) { _ = Replay.Open(this, f); continue; } if (f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) { UseSetup(UiState.Read(f)); Say("Setup loaded: " + Path.GetFileName(f)); continue; } foreach (var t in Trace.Read(f)) { Keep(t, false); n++; } } catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException) { Warn(this, $"{Path.GetFileName(f)}: {e.Message}"); } if (n > 0) Say(n == 1 ? $"{Traces[^1].Name} is opened" : $"{n} curves are opened");
    }
    private void LoadSetup() { var d = new OpenFileDialog { Filter = "Setup (*.json)|*.json", InitialDirectory = AppPaths.SettingsDir }; if (FileDialogs.Show(d, this, FileDialogs.Setup) != true) return; try { UseSetup(UiState.Read(d.FileName)); Say($"Setup loaded: {Path.GetFileName(d.FileName)}{(Ui.Repaired is { } r ? ". " + r : "")}", Ui.Repaired != null); } catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidDataException or UnauthorizedAccessException) { Warn(this, "The setup could not be read.\n\n" + e.Message); } }
    private void SaveSetup() { var d = new SaveFileDialog { Filter = "Setup (*.json)|*.json", InitialDirectory = AppPaths.SettingsDir, FileName = $"setup_{DateTime.Now:yyyy-MM-dd}" }; if (FileDialogs.Show(d, this, FileDialogs.Setup) != true) return; try { Ui.Write(d.FileName); Say("Setup saved: " + d.FileName); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Warn(this, e.Message); } }
    /// <summary>Uses the settings of a file. The output of the generator is never switched on by a file.</summary>
    public void UseSetup(UiState u)
    {
        bool run = Running; if (run) Run(false); PlotBox.DockAll(); (u.Window, u.Maximized, u.LeftWidth, u.RightWidth, u.LeftOpen, u.ListOpen, u.Tab) = (Ui.Window, Ui.Maximized, Ui.LeftWidth, Ui.RightWidth, Ui.LeftOpen, Ui.ListOpen, Ui.Tab); u.Generator.On = u.Generator.AuxOn = false; foreach (var c in u.Audio.Ch) c.Out.On = false; u.AudioKnown = Ui.AudioKnown; u.SecondKnown = Ui.SecondKnown; u.IqMissing = Ui.IqMissing; if (Connected) (u.Connection, u.SimulatedDut) = (Ui.Connection, Ui.SimulatedDut); if (!u.CablesStored) (u.VirtualCables, u.VirtualDevice) = (Ui.VirtualCables, Ui.VirtualDevice); Ui = u; SimDutChanged(); Data = new(u); foreach (var (k, l) in u.Legends.ToArray()) { var o = LegendOptions.For(k); (o.Position, o.Transparent) = (l.Position, l.Transparent); } ThemeManager.Apply(u.Dark); Log.LogBus = u.LogBus; _showTiles.IsChecked = u.Results;
        FitToUnit(); UnitCard.Rebuild(); InputCard.Rebuild(); GeneratorCard.Rebuild(); Generator2Card.Rebuild(); OutputsCard.Rebuild(); NewPages(); RefreshAll(); ApplyGenerator(); ApplyAudio(); if (run) Run(true); SaveSoon();
    }
    /// <summary>Makes all pages again.</summary>
    public void NewPages() { PlotBox.DockAll(); Array.Clear(_views); ShowTab(); }
    public void SaveSoon() { if (App.Testing) return; _save.Stop(); _save.Start(); }
    private void SaveNow() { if (App.Testing) return; if (WindowState != WindowState.Minimized) { if (List.IsVisible) Ui.RightWidth = _right.ActualWidth; if (PanelOpen && _left.ActualWidth > 0) Ui.LeftWidth = _left.ActualWidth; Ui.Maximized = WindowState == WindowState.Maximized; Ui.Window = WindowPlacement.Save(this); } try { Ui.Write(AppPaths.SettingsFile); TraceStore.Save(Path.Combine(AppPaths.SettingsDir, "curves.json"), Traces); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say("The settings could not be saved: " + e.Message, true); } }
    private void Shut() { if (_closing) return; _closing = true; _timer.Stop(); _activity?.Stop(); Wizards.Guide.Open?.Window.Close(); CalibrationWindow.Now?.Window.Close(); PlotBox.DockAll(); SaveNow(); End().Wait(8000); Engine.Dispose(); LegendOptions.AnyChanged -= OnLegend; ClickHelp.Changed -= OnWhat; Log.Flush(); }
    public static void OpenFolder(string dir) { try { Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true })?.Dispose(); } catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { Say(e.Message, true); } }
    internal void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && ClickHelp.Active) { ClickHelp.Set(false); e.Handled = true; return; } if (e.Key == Key.Escape && (Running || _activity != null) && !Typing()) { if (_activity != null) RunOrStop(); else { Run(false); Say("The measurement was stopped"); } Free(sender as Window); e.Handled = true; return; }
        // the function keys work everywhere, the other keys of a page only when no field, list or table uses them itself; in a plot with its own window they are for the page of that plot
        var page = !ReferenceEquals(sender, this) && PlotBox.Outside.FirstOrDefault(b => ReferenceEquals(b.Window, sender))?.Page is { } own ? own : Page; if ((e.Key is >= Key.F1 and <= Key.F12 || Keyboard.FocusedElement is not (TextBoxBase or ListBoxItem or DataGridCell or ComboBoxItem)) && page?.Key(e) == true) { e.Handled = true; return; }
        if (e.Key is Key.F5 or Key.F7 && Pending()) Free(sender as Window); // a value that was typed but not entered yet counts, as with a click on Run
        switch (e.Key) { case Key.F1: if (Keyboard.Modifiers == ModifierKeys.Shift) ClickHelp.Set(!ClickHelp.Active); else OpenHelp(); break; case Key.F4 or Key.F5 or Key.F7 when !Connected: Say("Connect the unit first", true); break; case Key.F4 when Connected && Keyboard.Modifiers == ModifierKeys.None: GeneratorOn(!Ui.Generator.On); break; case Key.F4 when Connected && HasSecond && Keyboard.Modifiers == ModifierKeys.Shift: Generator2On(!Ui.Generator.AuxOn); break; case Key.F5: RunOrStop(); break; case Key.F7: Single(); break; case Key.F9: Wizards.Catalog.OpenList(this); break; default: return; } e.Handled = true;
    }
    /// <summary>Has Esc another use now? It closes an open list or menu, and takes back what was typed in a field. A field where nothing was typed only has the keyboard: then Esc stops the measurement.</summary>
    private static bool Typing() => Keyboard.FocusedElement switch { ComboBoxItem or MenuItem => true, ComboBox c => c.IsDropDownOpen, ValueBox v => v.IsModified, TextBox { TemplatedParent: ComboBox c } => c.IsDropDownOpen || Fields.Typed(c), TextBoxBase => true, _ => false };
    /// <summary>Was something typed in a field that is not used yet?</summary>
    private static bool Pending() => Keyboard.FocusedElement switch { ValueBox v => v.IsModified, TextBox { TemplatedParent: ComboBox c } => Fields.Typed(c), _ => false };
    /// <summary>Takes the keyboard away from a field, the window keeps it. It must never go to nothing: then Windows has no place to send a key to, and F5, Esc and the arrows do nothing.</summary>
    internal static void Free(Window? w = null) { w ??= (Keyboard.FocusedElement is DependencyObject d ? GetWindow(d) : null) ?? Application.Current.Windows.OfType<Window>().FirstOrDefault(q => q.IsActive); if (w == null || !Hold(w)) Keyboard.ClearFocus(); }
    /// <summary>The content of the window takes the keyboard. Not the window itself: that gives it back at once to the field that had it before.</summary>
    private static bool Hold(Window w) { if (w.Content is not FrameworkElement e) return false; if (!e.Focusable) { (e.Focusable, e.FocusVisualStyle) = (true, null); KeyboardNavigation.SetIsTabStop(e, false); } return e.Focus(); }
    /// <summary>The same when something that has the keyboard disappears or is switched off: the window takes it back.</summary>
    internal static void KeepKeyboard() => EventManager.RegisterClassHandler(typeof(UIElement), Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((s, e) => { if (e.NewFocus == null && ReferenceEquals(s, e.OriginalSource)) Application.Current?.Dispatcher.BeginInvoke(() => { if (Keyboard.FocusedElement == null && Application.Current.Windows.OfType<Window>().FirstOrDefault(q => q.IsActive) is { } w) Hold(w); }, System.Windows.Threading.DispatcherPriority.Input); }), true);
    /// <summary>A click beside the fields takes the keyboard away from them, so the arrow keys work for the plot again.</summary>
    internal static void Release(object sender, MouseButtonEventArgs e) { if (Keyboard.FocusedElement is not TextBoxBase t) return; var d = e.OriginalSource as DependencyObject; while (d != null) { if (d is TextBoxBase or ComboBox or ButtonBase or ListBoxItem or MenuItem or ScrollBar || ReferenceEquals(d, t)) return; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d); } Free(sender as Window); }
    /// <summary>For the self test: how often F1 asked for the help.</summary>
    public int HelpOpened { get; private set; }
    private void OpenHelp() { if (App.Testing) { HelpOpened++; return; } try { string f = AppPaths.HelpFile; if (File.Exists(f)) Process.Start(new System.Diagnostics.ProcessStartInfo(f) { UseShellExecute = true }); else if (HelpTopics.All.Count > 0) HelpWindow.Open(this, HelpTopics.All[0]); } catch (Exception ex) { Say(ex.Message, true); } }
}
