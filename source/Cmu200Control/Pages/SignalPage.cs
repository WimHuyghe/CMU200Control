// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using ScottPlot;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using HorizontalAlignment = System.Windows.HorizontalAlignment;

namespace Cmu200.App.Pages;

/// <summary>Analysis of a modulated signal from the I/Q recorder: four plots, each with its own view of the same record.</summary>
public sealed class SignalPage : TabView
{
    private readonly Fields _f; private readonly Border _card, _part; private readonly TextBlock _time = UiKit.Colored("", "TextSecondary", 12.5); private readonly SignalBox[] _box = new SignalBox[4]; private readonly ComboBox _filter;
    public override Job? Measures => Model.Job.Signal; public override TraceKind[] Kinds => [TraceKind.Spectrum, TraceKind.Signal, TraceKind.Distribution]; public override FrameworkElement[] Cards => [_card, Kept.Card, _part, _digital]; /// <summary>The memory with the last records.</summary>
    public SignalKept Kept { get; } private readonly Border _digital; private readonly Fields _digitalFields; /// <summary>The demodulated symbols of the present record.</summary>
    public DigitalNow Digital { get; } public IReadOnlyList<SignalBox> Boxes => _box;

    /// <summary>The movable borders between the plots.</summary>
    public GridSplitter RowGrip { get; } public GridSplitter ColumnGrip { get; } /// <summary>The border above the box with the records.</summary>
    public GridSplitter RecordsGrip { get; }
    public SignalPage(MainWindow w) : base(w)
    {
        _f = new(W.Changed); var center = Dialogs.Beside(UiKit.Sides(_f.Value("Hz", () => Ui.Signal.Center, v => Ui.Signal.Center = Math.Round(v), 50e3, 2.7e9, "Center frequency of the record", "signal center", 10), () => Half(-1), () => Half(1), "Half of the bandwidth lower (left arrow key; with Shift a tenth of the bandwidth)\nWith Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.", "Half of the bandwidth higher (right arrow key; with Shift a tenth of the bandwidth)\nWith Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.", "signal center"), UiKit.IconButton("\uE9D9", "To the carrier: moves the center to the frequency of the signal in this record", () => { if (D.Signal is { } s && Math.Abs(s.Offset) > 1) { Ui.Signal.Center = Math.Round(s.Whole.Center + s.Offset); W.Changed(); } }).Help("signal center"));
        _filter = _f.Combo(Cmu.Filters.Select(f => ($"{f.Kind} {f.Code}", $"{Eng.Neat(f.Bandwidth, "Hz", 3)} {(f.Kind == "NYQ" ? "flat" : "Gauss")}{(f.Bandwidth > 2.5e6 ? " (option U65)" : "")}")), () => Ui.Signal.Filter, v => { if (Cmu.Filters.First(f => $"{f.Kind} {f.Code}" == v).Bandwidth > 2.5e6 && W.Info?.Has("U65") != true) { MainWindow.Say("This unit does not have the option U65: 2 MHz is the largest bandwidth", true); W.Dispatcher.BeginInvoke(_f!.Refresh); return; } Ui.Signal.Filter = v; Ui.From = Ui.To = 0; }, "Bandwidth of the record. Flat (Nyquist): the same level over the whole bandwidth, for spectra and power. Gauss: no ringing on pulses.\nA narrow filter takes fewer samples per second, so the record becomes longer.", "signal filter");
        var n = _f.List(() => [.. new[] { 256, 512, 1024, 2048, 4096, 8192, 16384, 32768 }.Select(k => (k, $"{k}", Ui.Connection.Backend == GpibBackend.Serial ? "" : $"≈ {1 / SignalKept.Usual(k):0} per second"))], () => Ui.Signal.Samples, v => { Ui.Signal.Samples = v; Ui.From = Ui.To = 0; }, "Number of samples of a record. Fewer samples give more records per second, more samples a longer record and a finer resolution of the spectrum.\nIn gray: about how many records per second the unit can send.", "signal samples"); var delay = _f.Value("", () => Ui.Signal.Delay, v => Ui.Signal.Delay = (int)v, -32000, 1000000, "Samples between the trigger and the start of the record; negative = before the trigger", "trigger", 7); var trig = new TriggerRows(_f, () => Ui.Signal.Trigger, "What starts a record. It starts exactly at the trigger, or as many samples before or after it as Start tells."); var dr = UiBuild.Rows(("Start", delay)); _f.Also(() => dr.Visibility = Ui.Signal.Trigger.Source == TriggerKind.Free ? Visibility.Collapsed : Visibility.Visible);
        _time.Margin = new Thickness(0, 6, 0, 0); _card = UiBuild.Card("Signal record", UiBuild.Stack(UiBuild.Rows(("Center", center), ("Bandwidth", _filter), ("Samples", n)), trig.Root, dr, _time), "\uE9D2").Help("signal settings");
        // ------------------------------------------------------------ how the record is analyzed: works on the present record at once
        Digital = new(W); var a = new Fields(() => { D.AgainSignal(); W.Touch(); W.SaveSoon(); }); _f.Also(a.Refresh); var known = Known.Signal(a, () => Ui.Known, v => { Ui.Signal.Center = Math.Clamp(v, 50e3, 2.7e9); W.Changed(); }, "signal analysis", () => D.Signal is { } s && Digital.Report(s) is { Present: true } r ? SignalAnalysis.Name(r) : ""); _known = a; var kind = Ui.Known.Kind; a.Also(() => { if (Ui.Known.Kind == kind) return; kind = Ui.Known.Kind; (Ui.Views[1], Ui.Views[2]) = Known.Views(kind); if (kind is SignalKind.Am or SignalKind.Fm or SignalKind.Pm) Ui.AudioKind = kind == SignalKind.Am ? IqAnalysis.Kind.Am : kind == SignalKind.Fm ? IqAnalysis.Kind.Fm : IqAnalysis.Kind.Pm; if (!Ui.Views.Contains(SignalView.Report)) Ui.Views[3] = SignalView.Report; foreach (var b in _box) b?.Refresh(); });
        _part = UiBuild.Card("Analysis", UiBuild.Stack(known, a.Check("Only records with a signal", () => Ui.OnlySignals, v => Ui.OnlySignals = v, "For a transmitter that is on the air only now and then: Run leaves out the records without a signal, so the last one with a signal stays visible.\nSingle shows every record.", "signal analysis").Top(6), Dialogs.Caption("Part and resolution"), UiBuild.Rows(("From", a.Value("s", () => Ui.From, v => Ui.From = v, 0, 10, "Start of the part of the record that is analyzed", "signal part")), ("To", a.Value("s", () => Ui.To, v => Ui.To = v, 0, 10, "End of the part that is analyzed; 0 = the end of the record", "signal part")), ("FFT points", a.Combo(new[] { 256, 512, 1024, 2048, 4096, 8192, 16384, 32768 }.Select(k => (k, $"{k}")), () => Ui.FftSize, v => Ui.FftSize = v, "More points: finer resolution of the spectrum, but coarser steps in time for the spectrogram", "fft")), ("FFT window", a.Combo(Core.Dsp.Windows.All.Select(q => (q.Kind, q.Name)), () => Ui.FftWindow, v => Ui.FftWindow = v, "Blackman-Harris for weak signals beside strong ones, flat top for the exact level of a line, rectangular for the best resolution", "fft")),
            ("Audio up to", a.Value("Hz", () => Ui.AudioLimit, v => Ui.AudioLimit = v, 100, 2e6, "Low-pass filter behind the demodulator", "demodulation")), ("Audio from", a.Combo([(IqAnalysis.Kind.Am, "AM"), (IqAnalysis.Kind.Fm, "FM"), (IqAnalysis.Kind.Pm, "PM")], () => Ui.AudioKind, v => Ui.AudioKind = v, "The demodulator for the view Audio spectrum and for SINAD and distortion", "demodulation"))), a.Check("Remove the frequency offset", () => Ui.CenterCarrier, v => Ui.CenterCarrier = v, "For phase, vector diagram and the difference in frequency: the carrier is turned back to the center, so its small offset does not turn the picture", "signal offset"), _f.Check("Swap I and Q", () => Ui.Signal.SwapIq, v => Ui.Signal.SwapIq = v, "Mirrors the spectrum, for example behind a mixer with a higher oscillator frequency", "signal offset")), "\uE9E9", UiKit.IconButton("\uE9A6", "The whole record", () => { Ui.From = Ui.To = 0; D.AgainSignal(); _f.Refresh(); W.Touch(); }).Help("signal part")).Help("signal part");
        _digital = DigitalViews.Card(W, DigitalToggle, () => Digital.Result); _digitalFields = (Fields)_digital.Tag; _f.Also(_digitalFields.Refresh); Digital.Changed += _digitalFields.Refresh;
        var g = new Grid(); for (int i = 0; i < 2; i++) { g.ColumnDefinitions.Add(new() { MinWidth = 160 }); g.RowDefinitions.Add(new() { MinHeight = 100 }); if (i == 0) { g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.RowDefinitions.Add(new() { Height = new GridLength(8) }); } } for (int i = 0; i < 4; i++) { _box[i] = new SignalBox(W, i, Digital); Grid.SetRow(_box[i].Root, 2 * (i / 2)); Grid.SetColumn(_box[i].Root, 2 * (i % 2)); g.Children.Add(_box[i].Root); }
        Kept = new(W); var page = new Grid(); page.RowDefinitions.Add(new() { MinHeight = 200 }); page.RowDefinitions.Add(new() { Height = new GridLength(8) }); page.RowDefinitions.Add(new()); page.Children.Add(g); Grid.SetRow(Kept.Bar, 2); page.Children.Add(Kept.Bar); Content = page;
        // the box with the records has a height in pixels: in a larger window only the plots become larger
        RecordsGrip = UiKit.BottomSplitter(page, 1, v => { Ui.RecordsHeight = v; Records(); W.SaveSoon(); }, UiState.RecordsStart); void Records() { bool on = Kept.Bar.Visibility == Visibility.Visible; double most = ActualHeight > 0 ? Math.Max(UiState.RecordsLeast, ActualHeight - 208) : 2000; var row = page.RowDefinitions[2]; (row.MinHeight, row.Height) = on ? (UiState.RecordsLeast, new GridLength(Math.Clamp(Ui.RecordsHeight, UiState.RecordsLeast, most))) : (0, new GridLength(0)); page.RowDefinitions[1].Height = new GridLength(on ? 8 : 0); RecordsGrip!.Visibility = Kept.Bar.Visibility; } Kept.Placed += Records; SizeChanged += (_, e) => { Kept.Fit(e.NewSize.Height); Records(); }; Records();
        // one border between the two rows and one between the two columns: the four plots stay in line. The place where they cross moves both
        RowGrip = UiKit.Splitter(g, 1, true, () => Ui.SignalRows, v => { Ui.SignalRows = v; W.SaveSoon(); }); ColumnGrip = UiKit.Splitter(g, 1, false, () => Ui.SignalColumns, v => { Ui.SignalColumns = v; W.SaveSoon(); });
    }
    public override void Refresh()
    {
        _f.Refresh(); var f = Ui.Signal.IqFilter; _time.Text = $"{Eng.Neat(f.SampleRate, "Hz", 3).Replace("Hz", "samples/s")}, {Eng.Neat(Ui.Signal.Samples / f.SampleRate, "s", 3)} long, resolution {Eng.Neat(f.SampleRate / Math.Min(Ui.FftSize, Ui.Signal.Samples) * 2, "Hz", 2)}";
        foreach (var b in _box) b.Refresh(); Kept.Refresh();
    }
    /// <summary>The four plots show the digital views, or again what they showed before.</summary>
    public void DigitalToggle()
    {
        if (Ui.Views.All(DigitalViews.Is) && Ui.ViewsBefore.Length == 4) { Ui.Views = [.. Ui.ViewsBefore]; Ui.ViewsBefore = []; } else { if (!Ui.Views.All(DigitalViews.Is)) Ui.ViewsBefore = [.. Ui.Views]; Ui.Views = [.. DigitalViews.All]; } foreach (var b in _box) b.Refresh(); W.Touch(); W.SaveSoon();
    }
    private readonly Fields _known; private string _kind = "";
    public override double Pictures => Boxes.Sum(b => b.Picture);
    public override void Show()
    {
        D.Signal?.Prepare(Ui.Views, false); var r = D.Signal is { } s ? Digital.Report(s) : null; if (D.Signal is { } n && (Ui.Views.Any(DigitalViews.Is) || SignalAnalysis.MayBeDigital(n.Report))) { Digital.Look(n, Ui.Views.Any(DigitalViews.Is)); r = Digital.Report(n); }
        string k = r is { Present: true } ? SignalAnalysis.Name(r) : ""; if (k.Length > 0 && D.Signal is { } now && (D.Memory.Chosen ?? D.Memory.All.LastOrDefault()) is { } kept && kept.Is(now)) kept.Kind = k; foreach (var b in _box) b.Show(); Kept.Show(); if (k != _kind) { _kind = k; _known.Refresh(); }
    }
    /// <summary>Moves the center by half of the bandwidth: what was at the edge of the record comes to the middle.</summary>
    public void Half(int way) => Aside(way * .5);
    /// <summary>Moves the center by a part of the bandwidth.</summary>
    private void Aside(double part) { int way = Math.Sign(part); double c = Math.Clamp(Ui.Signal.Center + part * Ui.Signal.IqFilter.Bandwidth, 50e3, 2.7e9); if (Math.Abs(c - Ui.Signal.Center) < 1) { MainWindow.Say($"This is the {(way < 0 ? "lower" : "upper")} end of the range of the unit"); return; } Ui.Signal.Center = Math.Round(c); W.Changed(); }
    public override bool Key(System.Windows.Input.KeyEventArgs e)
    {
        // the arrows move the center, as on the page Spectrum; with Ctrl they go through the records
        int way = e.Key switch { System.Windows.Input.Key.Left => -1, System.Windows.Input.Key.Right => 1, _ => 0 }; var with = System.Windows.Input.Keyboard.Modifiers; if (way != 0 && !with.HasFlag(System.Windows.Input.ModifierKeys.Control)) { Aside(way * (with.HasFlag(System.Windows.Input.ModifierKeys.Shift) ? .1 : .5)); return true; } if (Kept.Key(e) || way != 0) return true; if (e.Key != System.Windows.Input.Key.F8) return false; (_box.FirstOrDefault(b => b.HasCurve) ?? _box[0]).Keep(); return true;
    }
    public override TileData[] Results()
    {
        const string help = "signal analysis"; if (D.Signal is not { } s) return [new("Signal", "–", "", "", Help: help), new("Frequency", "–", "", "", Help: help), new("Power", "–", "", "", Help: "tile:signal power"), new("Peak", "–", "", "", Help: "tile:papr")];
        var r = Digital.Report(s); var (p, pu) = Levels.Split(s.Average, Ui.Unit); var (c, cu) = SpectrumPage.Split(Math.Round(r.Frequency, 1), 11); double off = r.Frequency - (Ui.Known.Frequency > 0 ? Ui.Known.Frequency : s.Whole.Center); var ccdf = D.GetCcdf(); string name = !r.Present && !r.Chosen ? "None" : r.Digital is { } dig ? DigitalViews.Short(dig.Kind) : r.Kind switch { SignalKind.Carrier => "Carrier", SignalKind.Pm => "PM", SignalKind.Fsk => "FSK", SignalKind.Pulses => "Pulses", SignalKind.TwoTones => "2 carriers", SignalKind.Wideband => "Wideband", _ => SignalAnalysis.Name(r.Kind) };
        TileData Of(string n) { if (r[n] is not { } f || double.IsNaN(f.Value)) return new(n, "–", "", "", Help: help); string t = Known.Text(f); int i = t.LastIndexOf(' '); return i < 0 ? new(n, t, "", f.Remark, Help: help) : new(n, t[..i], t[(i + 1)..], f.Remark, Help: help); }
        if (Ui.Views.Any(DigitalViews.Is) && Digital.Result is { } z) return DigitalViews.Tiles(z, s, Ui.Unit);
        return [new("Signal", name, "", !r.Present ? "only noise in this record" : $"{(r.Chosen ? "chosen" : "found")}, certainty {r.Certainty.ToString().ToLowerInvariant()}", r.Certainty == Certainty.High ? "TextPrimary" : "WarningBrush", help), new("Frequency", c, cu, $"{(off < 0 ? "−" : "+")}{Eng.Neat(Math.Round(Math.Abs(off), 1), "Hz", 5)} from the {(Ui.Known.Frequency > 0 ? "expected one" : "center")}", Help: "tile:carrier"), new("Power", p, pu, $"average in {Eng.Neat(s.Whole.Bandwidth, "Hz", 3)}", Help: "tile:signal power"), new("Peak", Units.F(s.Peak - s.Average, "0.0"), "dB", $"above the average{(ccdf is { Readouts.Length: > 2 } ? $"; {D.Records.Count} record{(D.Records.Count == 1 ? "" : "s")}" : "")}", Help: "tile:papr"), .. Known.Chief(r).Select(Of)];
    }
}

/// <summary>One of the four plots of the page Signal.</summary>
public sealed class SignalBox
{
    private static readonly (SignalView V, string Name, string Tip)[] All = [(SignalView.Spectrum, "Spectrum", ""), (SignalView.Spectrogram, "Spectrogram", ""), (SignalView.Level, "Level", ""), (SignalView.IQ, "I and Q", ""), (SignalView.Frequency, "Frequency", ""), (SignalView.Phase, "Phase", ""), (SignalView.Constellation, "Vector diagram", ""), (SignalView.Ccdf, "Distribution", ""), (SignalView.Am, "AM", ""), (SignalView.Fm, "FM", ""), (SignalView.Pm, "PM", ""), (SignalView.Audio, "Audio spectrum", ""), (SignalView.Pulses, "Pulses", ""), (SignalView.Report, "Analysis", ""), (SignalView.Symbols, "Constellation", ""), (SignalView.Eye, "Eye diagram", ""), (SignalView.EyeQ, "Eye diagram, Q", ""), (SignalView.Bits, "Bits", ""), (SignalView.Digital, "Digital results", "")];
    private readonly MainWindow _w; private readonly int _i; public MultiPlot Plot { get; } public MapPlot Map { get; } private readonly ResultTable _table = new(10, 50, 90, 90, 90, 80, 80, 80) { EmptyText = "No pulses in the record: the level must go up and down by more than 10 dB" }, _report = new(10, 110, 90) { EmptyText = "Press Run", WidestLast = 100 }; public PlotBox Root { get; } private readonly UIElement[] _curveTools, _mapTools, _pointTools; private readonly Fields _f; private SignalView _drawn = (SignalView)(-1); private UiState Ui => _w.Ui; private readonly Border _tableHost, _reportHost, _bitHost, _digitalHost; private readonly DigitalNow _now; private readonly ResultTable _bits = new(10, 60, 250, 90, 60) { EmptyText = "No bits yet" }, _digital = new(10, 110, 90) { EmptyText = "Press Run", WidestLast = 100 }; public PointPlot Points { get; } public ResultTable BitTable => _bits; public ResultTable DigitalTable => _digital;
    private readonly UIElement _keep, _load; public SignalView View => Ui.Views[_i];
    public SignalBox(MainWindow w, int i, DigitalNow now)
    {
        _w = w; _i = i; _now = now; Points = new PointPlot("Press Run", "Signal"); _bitHost = new Border { Padding = new Thickness(0, 4, 0, 0), Child = _bits }; _digitalHost = new Border { Padding = new Thickness(0, 4, 0, 0), Child = _digital }; Plot = new MultiPlot("Signal " + (i + 1)) { EmptyText = "Press Run", XTitle = "Time", XUnit = "s" }; Map = new MapPlot("Press Run", false, "Signal"); _tableHost = new Border { Padding = new Thickness(0, 4, 0, 0), Child = _table }; _reportHost = new Border { Padding = new Thickness(0, 4, 0, 0), Child = _report }; _f = new(() => { w.Touch(); w.SaveSoon(); }); var c = _f.Combo(All.Select(v => (v.V, v.Name)), () => View, v => Ui.Views[_i] = v, "What this plot shows", "signal view", 156); _curveTools = PlotTools.Curves(Plot); var colors = _f.Combo(Tint.Names.Select(n => (n, n)), () => Ui.Colors, v => Ui.Colors = v, "Color table", "color table", 112); colors.Margin = new Thickness(0, 0, 4, 0); _mapTools = [colors, .. PlotTools.Plane(Map, true)]; _pointTools = PlotTools.Plane(Points, false);
        Root = new PlotBox("Spectrum", "plot:signal", Plot, [c, _keep = UiKit.IconButton("\uE710", "Keep: puts the curve in the list (F8: the curve of the first plot that has one)", Keep).Help("keep"), .. _curveTools, .. _mapTools, .. _pointTools, _load = PlotTools.OpenCurves(w), PlotTools.Export("Signal", Csv, () => View == SignalView.Bits ? PlotTools.Picture(_bits) : View == SignalView.Digital ? PlotTools.Picture(_digital) : Points_ ? Points.RenderImage(1000, 1000) : View == SignalView.Pulses ? PlotTools.Picture(_table) : View == SignalView.Report ? PlotTools.Picture(_report) : Map_ ? PlotTools.Picture(Map) : Plot.RenderImage(1400, 800))]);
        Plot.MenuItems = [("Analyze from here", () => { if (!Timed) return; Ui.From = Math.Max(0, Plot.MenuX); Part(); }), ("Analyze up to here", () => { if (!Timed) return; Ui.To = Math.Max(0, Plot.MenuX); Part(); })];
    }
    private void Part() { if (Ui.To > 0 && Ui.To < Ui.From) (Ui.From, Ui.To) = (Ui.To, Ui.From); _w.Data.AgainSignal(); _w.RefreshCards(); _w.Touch(); _w.SaveSoon(); }
    private bool Map_ => View is SignalView.Spectrogram or SignalView.Constellation; private bool Timed => View is SignalView.Level or SignalView.IQ or SignalView.Frequency or SignalView.Phase or SignalView.Am or SignalView.Fm or SignalView.Pm; public void Refresh() => _f.Refresh(); private bool Points_ => View is SignalView.Symbols or SignalView.Eye or SignalView.EyeQ; private bool Table_ => View is SignalView.Pulses or SignalView.Report or SignalView.Bits or SignalView.Digital; private string Csv() => View == SignalView.Bits ? _bits.Csv() : View == SignalView.Digital ? _digital.Csv() : Points_ ? Points.Csv() : View == SignalView.Pulses ? _table.Csv() : View == SignalView.Report ? _report.Csv() : Map_ ? Map.Csv() : PlotTools.Csv(Plot);
    private const string Blue = SpectrumPage.LiveColor;
    private static Curve C(string name, string group, string title, string unit, double[] x, double[] y, string color = Blue, string? axis = null, float width = 1.4f, LinePattern? p = null, bool scale = true) => new() { Name = name, Group = group, AxisTitle = title, AxisShort = title, Unit = unit, X = x, Y = y, Color = color, AxisColor = axis ?? Blue, Width = width, Pattern = p ?? LinePattern.Solid, ForScale = scale };
    /// <summary>The name of a view, as in the list above its plot.</summary>
    public static string NameOf(SignalView v) => All.First(a => a.V == v).Name;
    private double _work; /// <summary>The time to put the last result in this plot and to draw it (ms).</summary>
    public double Drawing => _work + Picture; /// <summary>The time of the last picture alone.</summary>
    public double Picture => Table_ ? 0 : Points_ ? Points.Drawing : Map_ ? Map.Drawing : Plot.Drawing;
    public void Show() { long t = System.Diagnostics.Stopwatch.GetTimestamp(); Fill(); _work = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; }
    private void Fill()
    {
        var v = View; Root.Title = All.First(a => a.V == v).Name; Root.Body = v == SignalView.Bits ? _bitHost : v == SignalView.Digital ? _digitalHost : Points_ ? Points : v == SignalView.Pulses ? _tableHost : v == SignalView.Report ? _reportHost : Map_ ? Map : Plot; Visibility Only(bool on) => on ? Visibility.Visible : Visibility.Collapsed; void Group(UIElement[] l, bool on) { var vis = Only(on); foreach (var e in l) e.Visibility = vis; } if (v != _drawn) { _drawn = v; Group(_curveTools, !(Map_ || Table_ || Points_)); Group(_mapTools, Map_); Group(_pointTools, Points_); _keep.Visibility = _load.Visibility = Only(!(Points_ || Map_ || Table_)); /* only for curves */ Root.Fit(); if (Map_) { Array.Clear(Map.Fixed); Map.SetAuto(true, true); } Plot.Pins.Clear(); (Plot.LogX, Plot.LogY) = (false, v == SignalView.Ccdf); (Plot.XTitle, Plot.XUnit) = v switch { SignalView.Spectrum => ("Frequency", "Hz"), SignalView.Audio => ("Audio frequency", "Hz"), SignalView.Ccdf => ("Above the average", "dB"), _ => ("Time", "s") }; Plot.SetAuto(true, true); }
        var s = _w.Data.Signal; Plot.Warning = _i == 0 ? _w.InputProblem : ""; if (DigitalViews.Is(v)) { Digital_(v, s); return; } if (s == null) { Root.Sub = ""; if (Map_) Map.Set(null, Ui.Colors); else if (v == SignalView.Pulses) _table.Set(["No."], []); else if (v == SignalView.Report) _report.Set(Known.Heads, []); else Plot.SetCurves(Stored(v)); return; } var c = new List<Curve>(); var marks = new List<PlotMark>(); string sub = ""; string un = Levels.Unit(Ui.Unit); switch (v)
        {
            case SignalView.Spectrum: var q = s.Spectrum; c.Add(C("Spectrum", "level", "Level", un, q.F, Levels.To(q.Dbm, Ui.Unit))); sub = $"RBW {Eng.Neat(q.Rbw, "Hz", 3)}, average of {q.Frames.Length} parts"; break;
            case SignalView.Level: c.Add(C("Level", "level", "Level", un, s.Time, Levels.To(s.Level, Ui.Unit))); marks = Marks(s); sub = $"average {Levels.Text(s.Average, Ui.Unit)}"; break;
            case SignalView.IQ: c.Add(C("I", "volt", "Voltage", "V", s.Time, s.Whole.I)); c.Add(C("Q", "volt", "Voltage", "V", s.Time, s.Whole.Q, "#F2A33A")); marks = Marks(s); break;
            case SignalView.Frequency: c.Add(C("Frequency", "frequency", "From the center", "Hz", s.PartTime, s.Frequency)); sub = $"average {(s.Offset < 0 ? "−" : "+")}{Eng.Neat(Math.Round(Math.Abs(s.Offset), 1), "Hz", 6)}"; break;
            case SignalView.Phase: c.Add(C("Phase", "phase", "Phase", "°", s.PartTime, s.Phase)); sub = Ui.CenterCarrier ? "carrier offset removed" : ""; break;
            case SignalView.Ccdf: if (_w.Data.GetCcdf() is { } cc) { double[] keep = [.. cc.Percent.Select(p => p > 0 ? p : double.NaN)]; c.Add(C("Signal", "percent", "Part of the time", "%", cc.Db, keep, width: 2)); var x = Enumerable.Range(0, 121).Select(k => k / 10.0).ToArray(); c.Add(C("Noise (Gauss)", "percent", "Part of the time", "%", x, [.. x.Select(IqAnalysis.GaussCcdf).Select(p => p < 1e-4 ? double.NaN : p)], "#94A3B8", p: LinePattern.Dashed)); sub = $"peak {cc.PeakToAverage:0.0} dB above the average, {_w.Data.Records.Count} records"; } break;
            case SignalView.Am or SignalView.Fm or SignalView.Pm: var kind = v == SignalView.Am ? IqAnalysis.Kind.Am : v == SignalView.Fm ? IqAnalysis.Kind.Fm : IqAnalysis.Kind.Pm; var d = s.Demod(kind); string u = v == SignalView.Am ? "%" : v == SignalView.Fm ? "Hz" : "rad"; c.Add(C(All.First(a => a.V == v).Name, "mod", v == SignalView.Am ? "Modulation depth" : v == SignalView.Fm ? "Deviation" : "Phase deviation", u, [.. d.T.Select(t => t + s.From)], d.Y, width: 1.8f)); string One(double w) => u == "Hz" ? Eng.Neat(Math.Abs(w), "Hz", 4) : $"{Units.Digits(Math.Abs(w), 4)} {u}"; sub = $"+{One(d.Plus)} / −{One(d.Minus)}, rms {One(d.Rms)}{(d.Rate > 0 ? $", rate {Eng.Neat(d.Rate, "Hz", 5)}" : "")}"; break;
            case SignalView.Audio: var a2 = s.Demod(Ui.AudioKind); c.Add(C("Audio", "db", "Level", "dB", a2.AudioF, a2.AudioDb)); sub = $"{Ui.AudioKind.ToString().ToUpperInvariant()}{(a2.Rate > 0 ? $", {Eng.Neat(a2.Rate, "Hz", 5)}, SINAD {a2.Sinad:0.0} dB, distortion {Units.Digits(a2.Thd, 3)} %" : ": no tone")}"; break;
            case SignalView.Pulses: var l = s.Pulses; string T(double t) => t > 0 ? Eng.Neat(t, "s", 4) : "–"; _table.Set(["No.", "Start", "Width", "Period", "Duty", "Rise", "Fall", "Level", "On to off"], [.. l.Take(200).Select((p, k) => new[] { $"{k + 1}", T(p.Start), T(p.Width), T(p.Period), p.Period > 0 ? $"{100 * p.Duty:0.0} %" : "–", T(p.Rise), T(p.Fall), Levels.Text(p.Top, Ui.Unit), $"{p.Top - p.Base:0.0} dB" })]); Root.Sub = l.Count == 0 ? "" : $"{l.Count} pulses"; return;
            case SignalView.Report: var rep = _now.Report(s); Known.Set(_report, Known.Rows(rep, Ui.Known, Ui.Unit)); Root.Sub = rep.Present ? SignalAnalysis.Name(rep) : "no signal"; return;
            case SignalView.Spectrogram: Gram(s); return;
            default: Vector(s); return;
        }
        c.AddRange(Stored(v)); Plot.SetCurves(c, marks); Root.Sub = sub;
    }
    private void Digital_(SignalView v, SignalResult? s)
    {
        if (s == null) _now.Clear(); else _now.Look(s); var r = _now.Result; string none = _now.Of == null && _now.Busy ? "Analyzing…" : _now.Problem; Root.Sub = r == null ? "" : r.Linear ? $"{Core.Dsp.Digital.Name(r.Kind)}, {Eng.Neat(r.Rate, "Hz", 6).Replace("Hz", "Bd")}, EVM {Units.F(r.Error, "0.0")} %" : $"{Core.Dsp.Digital.Name(r.Kind)}, {Eng.Neat(r.Rate, "Hz", 6).Replace("Hz", "Bd")}";
        switch (v)
        {
            case SignalView.Symbols: Points.Set(r == null ? null : DigitalViews.Symbols(r), none); break; case SignalView.Eye or SignalView.EyeQ: Points.Set(r == null ? null : DigitalViews.Eye(r, v == SignalView.EyeQ), r != null ? "This modulation has no Q" : none); break;
            case SignalView.Bits: if (r == null) { _bits.EmptyText = none; _bits.Set(DigitalViews.BitHeads, []); } else _bits.Set(DigitalViews.BitHeads, DigitalViews.BitRows(r, Ui.Digital.First)); break;
            default: if (r == null) { _digital.EmptyText = none; _digital.Set(Known.Heads, []); } else _digital.Set(Known.Heads, DigitalViews.Rows(r, Ui.Unit), DigitalViews.Brushes(r)); break;
        }
    }
    private List<PlotMark> Marks(SignalResult s) { var l = new List<PlotMark>(); if (Ui.From > 0) l.Add(new(Ui.From, "from", "#94A3B8")); if (Ui.To > 0 && Ui.To < s.Whole.Duration) l.Add(new(Ui.To, "to", "#94A3B8")); return l; }
    private List<Curve> Stored(SignalView v)
    {
        var l = new List<Curve>(); if (v == SignalView.Spectrum) l.AddRange(_w.Traces.Where(t => t.Kind == TraceKind.Spectrum && t.Visible).Select(t => SpectrumPage.CurveOf(t, Ui.Unit))); else if (v == SignalView.Ccdf) l.AddRange(_w.Traces.Where(t => t.Kind == TraceKind.Distribution && t.Visible).Select(t => C(t.Name, "percent", "Part of the time", "%", t.X, t.Y, t.Color, null, t.Width))); else if (Plot.Curves.Count > 0 || true) { string name = All.First(a => a.V == v).Name; l.AddRange(_w.Traces.Where(t => t.Kind == TraceKind.Signal && t.Visible && t.Notes.GetValueOrDefault("View") == name).Select(t => t.YUnit == "dBm" ? C(t.Name, "level", "Level", Levels.Unit(Ui.Unit), t.X, Levels.To(t.Y, Ui.Unit), t.Color) : C(t.Name, t.YUnit == "V" ? "volt" : t.YUnit is "Hz" && v == SignalView.Frequency ? "frequency" : t.YUnit == "°" ? "phase" : t.YUnit == "dB" ? "db" : "mod", t.YTitle, t.YUnit, t.X, t.Y, t.Color))); } return l;
    }
    private void Gram(SignalResult s)
    {
        if (s.Gram is not { } g) { Map.Set(null, Ui.Colors); Root.Sub = "the record is too short for this number of FFT points"; return; }
        Map.Set(new(g.Z, s.From + g.X0, s.From + g.X1, g.Y0, g.Y1, "Time", "s", "Frequency", "Hz", "Level", "dBm", (g.Bottom, g.Top), Smooth: true), Ui.Colors); Root.Sub = $"RBW {Eng.Neat(s.Spectrum.Rbw, "Hz", 3)}, resolution in time {Eng.Neat(1 / s.Spectrum.Rbw, "s", 2)}";
    }
    /// <summary>The path of the signal in the plane of I and Q; the color tells how often it is at a place.</summary>
    private void Vector(SignalResult s)
    {
        if (s.Plane is not { } g) { Map.Set(null, Ui.Colors); Root.Sub = ""; return; }
        Map.Set(new(g.Z, g.X0, g.X1, g.Y0, g.Y1, "I", "V", "Q", "V", "How often", "dB", (g.Bottom, g.Top), Smooth: true), Ui.Colors); Root.Sub = Ui.CenterCarrier ? $"offset of {Eng.Neat(Math.Round(Math.Abs(s.Offset), 1), "Hz", 4)} removed" : "";
    }
    /// <summary>Shows this plot a curve, that can be put in the list? Not for tables, pictures and points.</summary>
    public bool HasCurve => !(Map_ || Table_ || Points_);
    public void Keep()
    {
        if (_w.Data.Signal is not { } s) { MainWindow.Say("There is no record yet", true); return; } var v = View; string at = s.Whole.Time.ToString("HH:mm:ss"), name = All.First(a => a.V == v).Name; Trace T(double[] x, double[] y, string yt, string yu, TraceKind k = TraceKind.Signal, string xt = "Time", string xu = "s", string? n = null) => new() { Name = $"{n ?? name} {at}", Kind = k, X = [.. x], Y = [.. y], XTitle = xt, XUnit = xu, YTitle = yt, YUnit = yu, Time = s.Whole.Time, Notes = new() { ["View"] = name, ["Center"] = $"{s.Whole.Center:0} Hz", ["Bandwidth"] = $"{s.Whole.Bandwidth:0} Hz" } };
        switch (v)
        {
            case SignalView.Spectrum: _w.Keep(T(s.Spectrum.F, s.Spectrum.Dbm, "Level", "dBm", TraceKind.Spectrum, "Frequency", "Hz").With(t => t.Rbw = s.Spectrum.Rbw)); break; case SignalView.Level: _w.Keep(T(s.Time, s.Level, "Level", "dBm")); break; case SignalView.IQ: _w.Keep(T(s.Time, s.Whole.I, "Voltage", "V", n: "I"), false); _w.Keep(T(s.Time, s.Whole.Q, "Voltage", "V", n: "Q")); break; case SignalView.Frequency: _w.Keep(T(s.PartTime, s.Frequency, "From the center", "Hz")); break; case SignalView.Phase: _w.Keep(T(s.PartTime, s.Phase, "Phase", "°")); break;
            case SignalView.Ccdf: if (_w.Data.GetCcdf() is { } c) { int n = c.Percent.TakeWhile(p => p > 0).Count(); _w.Keep(T(c.Db[..n], c.Percent[..n], "Part of the time", "%", TraceKind.Distribution, "Above the average", "dB")); } break;
            case SignalView.Am: _w.Keep(T(s.Demod(IqAnalysis.Kind.Am).T, s.Demod(IqAnalysis.Kind.Am).Y, "Modulation depth", "%")); break; case SignalView.Fm: _w.Keep(T(s.Demod(IqAnalysis.Kind.Fm).T, s.Demod(IqAnalysis.Kind.Fm).Y, "Deviation", "Hz")); break; case SignalView.Pm: _w.Keep(T(s.Demod(IqAnalysis.Kind.Pm).T, s.Demod(IqAnalysis.Kind.Pm).Y, "Phase deviation", "rad")); break; case SignalView.Audio: _w.Keep(T(s.Demod(Ui.AudioKind).AudioF, s.Demod(Ui.AudioKind).AudioDb, "Level", "dB", xt: "Audio frequency", xu: "Hz")); break; default: MainWindow.Say($"{name} has no curve that can be kept: use the button Copy or save", true); break;
        }
    }
}
