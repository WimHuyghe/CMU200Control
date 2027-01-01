// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Wizards;

/// <summary>Compares a signal with a table of frequency ranges and limits: the mask of a transmitter, spurious emissions, or a pre-scan of the field strength. The ranges are measured one after the other, whatever the page Spectrum shows.</summary>
public sealed class LimitsGuide : Guide
{
    private RangeTable T => Ui.RangeNow; private RangeResult? R { get => W.Data.Ranges; set => W.Data.Ranges = value; } private readonly List<RangeCurve> _live = []; private double _carrier; private Shot? _shot; private MultiPlot _p = null!; private bool _draw;
    private readonly TextBlock _note = UiKit.Colored("", "TextSecondary", 12.5), _about = UiKit.Colored("", "TextSecondary", 12.5), _verdict = UiKit.Colored("", "TextSecondary", 16, true), _more = UiKit.Colored("", "TextSecondary", 13); private readonly ContentControl _one = new() { Focusable = false }; private FrequencyRange? _shown;
    public ResultTable Table { get; } = new(12, 30, 110, 70, 70, 60, 50, 70, 70) { EmptyText = "The plus adds a range", MarkTip = "Measure this range" }; public ResultTable Points { get; } = new(12, 30, 120, 100) { EmptyText = "Nothing was measured yet" }; public string Verdict => _verdict.Text; public string About => _about.Text;
    /// <summary>The plot with the limits (first page), and the one with the result (last page).</summary>
    public MultiPlot Plot { get; } = FilterGuide.Plot_("Limits"); public MultiPlot ResultPlot { get; } = FilterGuide.Plot_("Wizard");
    public LimitsGuide(MainWindow w) : base(w, "limits", "Check limits", "Table and limits", "Measure", "Result") { Plot.EmptyText = "Add a range"; Table.Checked += (i, on) => { if (i < T.Ranges.Count) { T.Ranges[i].Enabled = on; Changed(); } }; Table.Picked += _ => One(); Table.Remove = i => { if (i >= T.Ranges.Count) return false; T.Ranges.RemoveAt(i); Changed(); return true; }; void Theme() => W.Dispatcher.BeginInvoke(DrawAll); ThemeManager.ThemeChanged += Theme; Window.Closed += (_, _) => { ThemeManager.ThemeChanged -= Theme; }; }
    protected override bool LogPlots => Ui.RangeLogX && !T.Mask;
    /// <summary>The last measurement belongs to the table as it is now.</summary>
    private bool Valid => R is { } r && r.Table.Csv() == T.Csv();
    protected override bool Can(int s) => s == 0 || T.Fault().Length == 0 && T.Missing().Length == 0 && (s < 2 || Valid);
    protected override FrameworkElement Make(int s) => s switch { 0 => First(), 1 => Second(), _ => Third() };
    protected override void Shown(int s) { if (s == 0) { Rows(); One(); } if (s != 1) DrawAll(); }
    protected override void Changed() { if (_draw) return; base.Changed(); if (Step != 0) return; Forget(1); Rows(); DrawAll(); Refresh(); }
    protected override void Recalculate() { if (Step == 2) DrawAll(); }
    /// <summary>Another table, or another kind of it.</summary>
    public void Chosen() { Table.Leave(); _shown = null; Changed(); F.Refresh(); One(); }

    // ------------------------------------------------------------------ 1: the table
    private FrameworkElement First()
    {
        Button B(string glyph, string tip, Action a) => UiKit.IconButton(glyph, tip, a).Help(Help); void Use(RangeTable t) { Ui.RangeTables.Add(t); Ui.RangeChosen = Ui.RangeTables.Count - 1; Chosen(); } string Free(string name) { string n = name; for (int i = 2; Ui.RangeTables.Any(t => t.Name == n); i++) n = $"{name} ({i})"; return n; }
        var choice = F.List(() => [.. Ui.RangeTables.Select((t, i) => (i, t.Name, ""))], () => Ui.RangeChosen, v => { Ui.RangeChosen = v; Chosen(); }, "The table that is measured. The first ones are examples: copy or change them.\nThe rule that counts for your device must always be looked up.", Help);
        UIElement[] tools = [B("\uE710", "New empty table", () => Use(new RangeTable { Name = Free("Ranges"), Ranges = [new() { Name = "Range 1", Start = 10e6, Stop = 1e9, Limit = -60, LimitEnd = -60 }] })), B("\uE8C8", "Copy of this table", () => { var t = T.Copy(); t.Name = Free(t.Name); Use(t); }), B("\uE74D", "Remove this table", () => { if (!MainWindow.Ask(Window, $"Remove the table \"{T.Name}\"?")) return; Ui.RangeTables.Remove(T); if (Ui.RangeTables.Count == 0) Ui.RangeTables = RangeTable.Examples(); Ui.RangeChosen = 0; Chosen(); }), B("\uE777", "Adds the examples of the program that are not in the list any more, or were changed", () => { int n = Ui.RangeTables.Count; foreach (var t in RangeTable.Examples().Where(t => !Ui.RangeTables.Any(t.Same)).ToList()) { t.Name = Free(t.Name); Ui.RangeTables.Add(t); } if (Ui.RangeTables.Count == n) { MainWindow.Say("All examples are in the list"); return; } MainWindow.Say($"Added: {string.Join(", ", Ui.RangeTables.Skip(n).Select(t => t.Name))}"); Ui.RangeChosen = n; Chosen(); }), B("\uE8E5", "Open a table from a file", Load), B("\uE74E", "Save this table in a file (CSV)", Save)];
        ValueBox V(string unit, Func<double> g, Action<double> s, double lo, double hi, string tip, int digits = 7) => F.Value(unit, g, s, lo, hi, tip, Help, digits); var name = F.Text(() => T.Name, v => { string was = T.Name, name = v.Trim().Length > 0 ? v.Trim() : was; T.Name = name; foreach (var l in Ui.Limits.Where(l => l.Table == was)) l.Table = name; }, () => "Name", "The name of the table", Help);
        var kind = F.Combo([(false, "Frequencies"), (true, "Distances (mask)")], () => T.Mask, v => { T.Mask = v; Chosen(); }, "Frequencies: from 100 kHz to 2.7 GHz.\nDistances: every range is measured below and above the carrier, with the same limit.", Help);
        var margin = V("dB", () => T.Margin, v => T.Margin = v, 0, 60, "Points that are closer to the limit than this are marked", 3); var read = UiBuild.Button("How to read limits", "\uE946", () => LimitsReading.Open(W, Window), "What the units mean, how a limit gets its height in the plot, and what the CMU 200 can and cannot do for EMI work. With a converter for dBm, dBµV and dBµV/m.").Help(Help).LeftSide().Top(8); var place = new LimitPlace(W, F, () => T, Changed, Help);
        _about.Margin = _note.Margin = new Thickness(0, 8, 0, 0); var left = UiBuild.Fill("Table", UiKit.Side(UiBuild.Stack(choice, _note, UiBuild.Rows(("Input", InputBox())).Top(8), Dialogs.Caption("Settings of this table"), UiBuild.Rows(("Name", name), ("Ranges are", kind), ("Mark within", margin)), Dialogs.Caption("Unit of the limits, and what is needed for their height"), place, _about, read), false, false, 12), "\uE8FD", tools); left.Margin = new Thickness(0);
        // ------------------------------------------------------------ the ranges
        FrequencyRange? Open_() => Table.EditRow >= 0 && Table.EditRow < T.Ranges.Count ? T.Ranges[Table.EditRow] : null; void Set(Action<FrequencyRange> a) { if (Open_() is { } r) a(r); } const string keys = "\nEnter applies and goes to the next range, Tab goes to the next field, Esc cancels."; (double, double) Span() => T.Mask ? (0, 2.69e9) : (LowRange.Lowest, LowRange.Highest);
        ValueBox Freq(Func<FrequencyRange, double> g, Action<FrequencyRange, double> s, string tip) => F.Value("Hz", () => Open_() is { } r ? g(r) : 1e9, v => Set(r => s(r, v)), 0, 2.7e9, tip + keys, Help, 9, limits: Span); ValueBox Lim(Func<FrequencyRange, double> g, Action<FrequencyRange, double> s, string tip) { var b = F.Value("", () => Open_() is { } r ? r.HasLimit ? g(r) : double.NaN : 0, v => Set(r => s(r, v)), -300, 300, tip + " Empty = no limit: the range is only shown." + keys, Help, 5, units: () => T.UnitText); (b.Unknown, b.NoValue) = ("none", double.NaN); return b; }
        Table.Editable(2, Freq(r => r.Start, (r, v) => { r.Start = v; r.Stop = Math.Max(r.Stop, v + 100); }, "Start of the range")); Table.Editable(3, Freq(r => r.Stop, (r, v) => { r.Stop = v; r.Start = Math.Min(r.Start, v - 100); }, "Stop of the range")); Table.Editable(6, Lim(r => r.Limit, (r, v) => { if (r.LimitEnd == r.Limit || !r.HasLimit || double.IsNaN(v)) r.LimitEnd = v; r.Limit = v; }, "The limit at the start of the range. A limit that was the same at the stop goes along.")); Table.Editable(7, Lim(r => r.LimitEnd, (r, v) => { if (!r.HasLimit || double.IsNaN(v)) r.Limit = v; r.LimitEnd = v; }, "The limit at the stop of the range; between the two it is a straight line"));
        var own = new[] { B("\uE710", "New range after the selected one", () => { int at = Table.Selected >= 0 ? Table.Selected + 1 : T.Ranges.Count; var p = at > 0 ? T.Ranges[at - 1] : null; double from = p?.Stop ?? (T.Mask ? 0 : 10e6), to = T.Mask ? from + Math.Max(1e3, (p?.Stop - p?.Start) ?? 10e3) : Math.Min(2.7e9, from * 2); if (to - from < 100) from = to - 1e6; T.Ranges.Insert(at, new() { Name = $"Range {T.Ranges.Count + 1}", Start = from, Stop = to, Rbw = p?.Rbw ?? 0, Detector = p?.Detector ?? Detector.Peak, Limit = p?.LimitEnd ?? -60, LimitEnd = p?.LimitEnd ?? -60 }); Changed(); Table.Select(at); One(); }), B("\uE74D", "Remove the selected range (Delete)", () => { if (!Table.Delete()) MainWindow.Say("Select a range in the table first", true); }) };
        var body = new DockPanel(); DockPanel.SetDock(_one, Dock.Bottom); body.Children.Add(_one); body.Children.Add(Table); var ranges = UiBuild.Fill("Ranges", body, "\uE9E9", own); ranges.Margin = new Thickness(0);
        var box = new PlotBox("Limits", "wizard plot", Plot, [LogX(), .. PlotTools.ForCurves(Plot, "Range table")]); var right = Movable(ranges, box, true, 170, 200, () => Ui.RangeRows, v => { Ui.RangeRows = v; W.SaveSoon(); }, .45); return Beside(left, right, 380);
    }
    private ToggleButton LogX() => F.Drawn("log x", "Log X: logarithmic frequency axis (not for a mask)", () => Ui.RangeLogX, v => Ui.RangeLogX = v, "log scale");
    private void Rows()
    {
        string u = RangeTable.KindText(T.Kind); Table.Set(["No.", "Name", T.Mask ? "From" : "Start", T.Mask ? "To" : "Stop", "Resolution", "Detector", $"Limit from ({u})", $"Limit to ({u})"], [.. T.Ranges.Select((r, i) => new[] { $"{i + 1}", r.Name, Hz(r.Start), Hz(r.Stop), r.Rbw > 0 ? Hz(r.UsedRbw, 3) : $"auto, {Hz(r.UsedRbw, 3)}", r.Detector == Detector.Rms ? "RMS" : "Peak", r.HasLimit ? Units.F(r.Limit, "0.##") : "none", r.HasLimit ? Units.F(r.LimitEnd, "0.##") : "none" })], [.. T.Ranges.Select(r => r.Enabled ? null : "TextDimmed")], [.. T.Ranges.Select((r, i) => new RowMark(r.Enabled, "", $"range {i + 1}"))]);
        _note.Text = T.Note; _note.Visibility = T.Note.Length > 0 ? Visibility.Visible : Visibility.Collapsed; string fault = T.Fault() is { Length: > 0 } wrong ? wrong : T.Missing(); string doubt = T.Doubt(); if (fault.Length == 0 && T.Guess) fault = "Without the antenna factor the measured levels are too low, and the lines in the spectrum too high: only an indication."; if (doubt.Length > 0) fault = $"{doubt}\n{fault}".TrimEnd(); _about.Text = fault.Length > 0 ? fault : $"About {Eng.Duration(T.Seconds)} for one measurement. {(T.Kind == LimitKind.Microvolt ? "This is only a check before the real test: the unit has no quasi-peak detector, and below 500 kHz its level is less exact. Look at the result with the device switched off as well." : T.Unit == RangeUnit.Field ? "This is only a check before the real test: the unit has no quasi-peak detector, and its filter is 100 kHz in place of 120 kHz. The room and the cables are measured too: look at the result with the device switched off as well." : "This is only a check before the real test, not a proof that a device follows the rules.")}"; _about.SetResourceReference(TextBlock.ForegroundProperty, fault.Length > 0 ? "WarningBrush" : "TextSecondary");
    }
    /// <summary>Name, resolution and detector of the selected range.</summary>
    private void One()
    {
        var r = Table.Selected >= 0 && Table.Selected < T.Ranges.Count ? T.Ranges[Table.Selected] : null; if (r == null) { _shown = null; _one.Content = UiKit.Colored(T.Ranges.Count == 0 ? "" : "Double click on a frequency or limit to change it. Select a range to change its name, resolution or detector.", "TextSecondary", 12.5).Top(6); return; } if (ReferenceEquals(r, _shown)) return; _shown = r; var f = new Fields(Changed);
        string Wrong(double q) => q == LowRange.Emi && (T.Mask || r.Stop > 30e6) ? "only up to 30 MHz" : q > r.Stop - r.Start ? "wider than the range" : ""; var name = UiBuild.TextBox(() => r.Name, v => { r.Name = v; Changed(); }); name.Width = 190; name.ToolTip = "Name of this range"; var rbw = f.List(() => [(0.0, "Automatic", Hz(Cmu.AutoRbw(Math.Max(100, r.Stop - r.Start)), 3)), .. Cmu.Rbws.Append(LowRange.Emi).Order().Select(q => (q, Hz(q, 3), Wrong(q))).Where(q => q.Item3.Length == 0 || q.Item1 == r.Rbw)], () => r.Rbw, v => r.Rbw = v, "Resolution bandwidth. The rules say which one belongs to a limit; a range that is long for its filter is measured in several parts.", Help); rbw.Width = 170; var det = f.Combo([(Detector.Peak, "Peak"), (Detector.Rms, "RMS")], () => r.Detector, v => r.Detector = v, "Peak: the highest level at every point. RMS: the average power.", Help); det.Width = 90;
        TextBlock L(string t) { var l = UiKit.Colored(t, "TextSecondary", 13); l.VerticalAlignment = VerticalAlignment.Center; l.Margin = new Thickness(12, 0, 6, 0); return l; } var first = L($"Range {T.Ranges.IndexOf(r) + 1}"); first.Margin = new Thickness(0, 0, 6, 0); _one.Content = UiBuild.Together(first, name, L("Resolution"), rbw, L("Detector"), det).Top(8);
    }
    private static double Limit(RangeTable t, RangePart p, double carrier, double f) => t.Ranges[p.Range].At(t.Mask ? Math.Abs(f - carrier) : f);

    // ------------------------------------------------------------------ 2: measuring
    private FrameworkElement Second()
    {
        _p = FilterGuide.Plot_("Wizard", T.Mask ? "Distance from the carrier" : "Frequency"); bool field = T.HasAntenna || T.Guess, wire = T.Kind == LimitKind.Microvolt; Wiring Picture() => field ? new(null, To, new Part(PartKind.Antenna, "Antenna", true)) : wire ? new(null, To, new Part(PartKind.Device, "LISN or probe"), new Part(PartKind.Attenuator, "Pulse limiter", true)) : new(null, To, new Part(PartKind.Oscillator, "Your transmitter"), new Part(PartKind.Attenuator, "Attenuator", true));
        _shot = new(T.Name, "", Picture, Run) { Curves = () => Curves(R), Live = () => (false, [.. Curves(null)]), Sim = () => Ui.Generator.On ? SimDut.Cable : field ? SimDut.Antenna : SimDut.Oscillator, Earlier = () => Valid ? $"Measured at {R!.Time:HH:mm:ss}" : null, TextNow = () => (field ? "Connect the antenna to the input. Measure once with the device switched on and once with it switched off: what stays comes from the room." : wire ? "Connect the LISN or the probe to the input, with a pulse limiter or an attenuator between them: switching a LISN can give pulses of many volts. The loss of the limiter belongs in the calibration as an external loss." : "Connect the transmitter to the input, through an attenuator when it can give more than the input can stand, and switch it on. An attenuator belongs in the calibration as an external loss.") + $" {RfConnectors.Highest(W.Info, To)}\nThe generators of the unit stay as they are: they can also drive the device." };
        var page = Measure(_p, "Spectrum and limits", _shot); if (Valid) { _shot.Done = R!.Time; _shot.Result = Ranges.Say(R).Text; } return page;
    }
    private async Task<string?> Run(IProgress<double> p, CancellationToken stop)
    {
        var t = T.Copy(); var s = Ui.Setup(); if (t.Mask && t.Carrier <= 0) s.Sweep.Set(Ui.Sweep.Start, Ui.Sweep.Stop); _live.Clear(); _carrier = 0; R = null; var r = await Unit(m => m.Ranges(s, t, Ranges.Most, (q, _) => p.Report(q), c => W.Dispatcher.BeginInvoke(() => { if (!Busy) return; _live.Add(c); if (t.Mask) _carrier = c.Part.Below ? c.Part.Stop + t.Ranges[c.Part.Range].Start : c.Part.Start - t.Ranges[c.Part.Range].Start; }), stop));
        if (r == null) return null; R = r; W.Touch(); var (text, _) = Ranges.Say(r); MainWindow.Say(text); return text;
    }
    /// <summary>For the self test: measures the present table and shows the result.</summary>
    public async Task<bool> MeasureNow() { Go(1); if (Step != 1) return false; var job = RunPage(); await job; Go(2); return Step == 2; }

    // ------------------------------------------------------------------ 3: the result
    private readonly Fields _r = new(() => { });
    private FrameworkElement Third()
    {
        FrameworkElement? all = null; Points.Opened += i => { if (R is not { } r || i >= r.Points.Count) return; var p = r.Points[i]; double span = Math.Max(100 * r.Table.Ranges[p.Range].UsedRbw, 10e3); Window.Close(); if (W.Go(0)) W.View<SpectrumPage>(0).Tune(p.F, span); }; Points.ToolTip = "Double click: closes the wizard and measures around this frequency on the page Spectrum. The result stays: the wizard has it when you open it again.";
        var box = new PlotBox("Spectrum and limits", "wizard plot", ResultPlot, [LogX(), .. PlotTools.ForCurves(ResultPlot, "Range table")]); var report = UiKit.IconButton("\uEA90", "PDF report: the plot, the limits, the points closest to them and your notes", () => ReportWindow.Open(W, Window, T.Name, () => all!, () => [_r1], () => Verdict)).Help("pdf report"); var points = UiBuild.Fill("Points closest to the limit", Points, "\uE9D9", report, PlotTools.Export("Range table points", PointsCsv, () => PlotTools.Picture(Points)).Help("export")); points.Margin = new Thickness(0);
        var margin = F.Value("dB", () => T.Margin, v => { T.Margin = v; if (R != null) R.Table.Margin = v; }, 0, 60, "Points that are closer to the limit than this are marked", Help, 3); var lines = UiBuild.Button("Limits in the spectrum", "\uE9D9", () => { W.Go(0); W.View<SpectrumPage>(0).AddLimits(T, R is { } r ? (r.Carrier, r.CarrierLevel) : null); }, "Adds the limits of this table as limit lines to the plot of the page Spectrum, so they are compared with every spectrum there").LeftSide(); all = Movable(box, points, true, 200, 120, () => Ui.RangeRows2, v => { Ui.RangeRows2 = v; W.SaveSoon(); }, .62);
        _r1 = Card("Result", UiKit.Side(UiBuild.Stack(_verdict, _more.Top(8), Dialogs.Caption("Options"), UiBuild.Rows(("Mark within", margin)), lines.Top(12)), false, false, 12), "\uE9E9"); return Beside(_r1, all, 300);
    }
    private FrameworkElement _r1 = null!;
    private void DrawAll()
    {
        if (_draw) return; _draw = true; try
        {
            var r = Valid ? R : null; foreach (var plot in new[] { Plot, ResultPlot }) { plot.LogX = LogPlots; plot.XTitle = T.Mask ? "Distance from the carrier" : "Frequency"; plot.SetCurves([.. Curves(r)], [], r == null ? [] : Marks(r)); }
            if (r == null) { Points.Set([], []); (_verdict.Text, _more.Text) = ("", ""); return; } Points.Set(Ranges.Heads(r), Ranges.Rows(r), Ranges.Colors(r)); var (text, brush) = Ranges.Say(r); _verdict.Text = text; _verdict.SetResourceReference(TextBlock.ForegroundProperty, brush); bool bad = r.State != InputState.Ok;
            _more.Text = string.Join("\n", new[] { $"{r.Table.Name}, measured at {r.Time:HH:mm:ss}", r.Table.NeedsCarrier ? $"Carrier {Hz(r.Carrier, 9)}, {Units.F(r.CarrierLevel, "0.0")} dBm" : "", bad ? "The input was not in its range during the measurement: check the attenuation." : "", r.Table.Guess ? "The antenna factor is not known: the real levels are higher, by the factor of the antenna and the loss of its cable." : "", r.TooNoisy.Any() ? "Less attenuation, a narrower resolution or a preamplifier makes the noise lower." : "" }.Where(q => q.Length > 0)); _more.SetResourceReference(TextBlock.ForegroundProperty, bad ? "WarningBrush" : "TextSecondary");
        }
        finally { _draw = false; }
    }
    /// <summary>The measured spectrum and its limits; for a mask against the distance from the carrier. During a measurement: what is ready.</summary>
    private IEnumerable<Curve> Curves(RangeResult? r)
    {
        var t = T; IReadOnlyList<RangeCurve> done = r?.Curves ?? (Busy ? [.. _live] : []); double carrier = r?.Carrier ?? (Busy && _carrier > 0 ? _carrier : t.Carrier > 0 ? t.Carrier : Ui.Sweep.Center), zero = t.Mask ? carrier : 0; var parts = t.Fault().Length > 0 ? [] : t.Parts(carrier).OrderBy(p => p.Start).ToList(); string title = t.Unit == RangeUnit.Field ? "Field strength" : "Level"; List<double> x = [], y = []; void Gap(double at) { if (x.Count > 0) { x.Add(at); y.Add(double.NaN); } } Curve C(string name, string color, float w) => new() { Name = name, Group = "level", AxisTitle = title, AxisShort = "Level", Unit = t.UnitText, Color = color, AxisColor = SpectrumPage.LiveColor, X = [.. x], Y = [.. y], Width = w };
        foreach (var m in done.OrderBy(m => m.X[0])) { Gap(m.X[0] - zero); x.AddRange(m.X.Select(f => f - zero)); y.AddRange(m.Y); } if (x.Count > 0) yield return C("Measured", SpectrumPage.LiveColor, 1.4f); (x, y) = ([], []);
        foreach (var p in parts) { Gap(p.Start - zero); x.AddRange([p.Start - zero, p.Stop - zero]); y.AddRange([Limit(t, p, carrier, p.Start), Limit(t, p, carrier, p.Stop)]); } if (x.Count > 0) yield return C("Limit", PlotKit.LimitColor, 2f);
    }
    private static List<PlotPoint> Marks(RangeResult r) { var t = r.Table; double zero = t.Mask ? r.Carrier : 0; return [.. r.Points.Where(p => !p.Noise).Select((p, i) => new PlotPoint(p.F - zero, p.Level, "level", i < 12 || p.Margin < 0 ? t.Mask ? (p.F < r.Carrier ? "−" : "+") + Hz(Math.Abs(p.F - r.Carrier), 4) : Hz(p.F, 6) : "", p.Margin < 0 ? PlotKit.LimitColor : p.Margin < t.Margin ? SpectrumPage.HarmonicColor : SpectrumPage.LiveColor))]; }
    private string PointsCsv() => R is not { } r ? "" : r.Csv(p => [$"\"{r.Table.Ranges[p.Range].Name.Replace('"', '\'')}\"", Eng.Sci(p.F), Eng.Sci(p.Level), Eng.Sci(p.Limit), Eng.Sci(p.Margin), $"\"{Ranges.Judge(p, r.Table.Margin)}\""], ["Range", "Frequency (Hz)", $"Level ({r.Table.UnitText})", $"Limit ({r.Table.UnitText})", "Below limit (dB)", "Result"]);
    // ------------------------------------------------------------------ files
    private void Load() { var d = new OpenFileDialog { Filter = "Range table (*.csv)|*.csv|All files|*.*", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, Window) == true) Dialogs.Try(Window, () => { Ui.RangeTables.Add(RangeTable.Read(File.ReadAllText(d.FileName))); Ui.RangeChosen = Ui.RangeTables.Count - 1; Chosen(); MainWindow.Say($"Opened: {Path.GetFileName(d.FileName)}"); }); }
    private void Save() { var d = new SaveFileDialog { Filter = "Range table (*.csv)|*.csv", InitialDirectory = AppPaths.DataDir, FileName = string.Concat(T.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".csv" }; if (FileDialogs.Show(d, Window) == true) Dialogs.Try(Window, () => { File.WriteAllText(d.FileName, T.Csv(), new System.Text.UTF8Encoding(true)); MainWindow.Say($"Saved: {Path.GetFileName(d.FileName)}"); }); }
}

/// <summary>The result of a range table in words.</summary>
public static class Ranges
{
    /// <summary>So many points of every range are shown at most.</summary>
    public const int Most = 12;
    public static string Judge(RangePoint p, double margin) => p.Noise ? p.Margin < 3 ? "noise of the unit: cannot tell" : "only noise" : p.Margin < 0 ? "FAIL" : p.Margin < margin ? "close to the limit" : "ok";
    public static string?[] Colors(RangeResult r) => [.. r.Points.Select(p => p.Noise ? "TextSecondary" : p.Margin < 0 ? "ErrorBrush" : p.Margin < r.Table.Margin ? "WarningBrush" : null)];
    public static string[] Heads(RangeResult r) => r.Table.NeedsCarrier ? ["No.", "Range", "Frequency", "From carrier", $"Level ({r.Table.UnitText})", $"Limit ({r.Table.UnitText})", "Below limit (dB)", "Result"] : ["No.", "Range", "Frequency", $"Level ({r.Table.UnitText})", $"Limit ({r.Table.UnitText})", "Below limit (dB)", "Result"];
    public static List<string[]> Rows(RangeResult r) => [.. r.Points.Select((p, i) => { var rg = r.Table.Ranges[p.Range]; double d = p.F - r.Carrier; return (string[])[$"{i + 1}", rg.Name.Length > 0 ? rg.Name : $"Range {p.Range + 1}", Hz(p.F), .. r.Table.NeedsCarrier ? new[] { (d < 0 ? "−" : "+") + Hz(Math.Abs(d), 6) } : [], Units.F(p.Level, "0.0"), Units.F(p.Limit, "0.0"), Units.F(p.Margin, "0.0"), Judge(p, r.Table.Margin)]; })];
    /// <summary>The result in one line, and the name of its color.</summary>
    public static (string Text, string Brush) Say(RangeResult r)
    {
        int over = r.Points.Count(p => !p.Noise && p.Margin < 0); string Name(int i) => r.Table.Ranges[i].Name is { Length: > 0 } n ? n : $"range {i + 1}"; var real = r.Points.Where(p => !p.Noise).ToArray(); return r.Verdict switch { RangeVerdict.Fail => ($"FAIL: {over}{(r.Points.Where(p => !p.Noise && p.Margin < 0).GroupBy(p => p.Range).Any(g => g.Count() >= Most) ? " or more" : "")} {(over == 1 ? "point" : "points")} above the limit, at most {Units.F(-r.Points.Where(p => !p.Noise).Min(p => p.Margin), "0.0")} dB", "ErrorBrush"), RangeVerdict.Pass => (real.Length == 0 ? "PASS: nothing above the noise" : $"PASS: at least {Units.F(real.Min(p => p.Margin), "0.0")} dB below the limit", "OnBrush"), _ when r.Table.Guess && !r.TooNoisy.Any() => ("NOT SURE: nothing above the limit, but the antenna factor is not known", "WarningBrush"), _ => ($"NOT SURE: the noise of the unit is too close to the limit in {string.Join(", ", r.TooNoisy.Take(2).Select(Name))}{(r.TooNoisy.Count() > 2 ? " …" : "")}", "WarningBrush") };
    }
    private static string Hz(double f, int digits = 9) => Eng.Neat(f, "Hz", digits);
}
