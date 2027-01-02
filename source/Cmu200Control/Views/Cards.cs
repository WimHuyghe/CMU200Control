// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Comm;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>The small version of a card for the minimized strip: icon, a short name and, where it says something, a dot. A click opens the panel at this card.</summary>
public sealed class MiniCard : Border
{
    private readonly TextBlock _text; private readonly Ellipse _dot = UiBuild.Dot(); private readonly FrameworkElement _card; public string Text => _text.Text; /// <summary>The card in the open panel.</summary>
    public FrameworkElement Card => _card; public string Title => UiBuild.TitleOf(_card).Title;
    public MiniCard(MainWindow w, FrameworkElement card, string glyph, string text)
    {
        _card = card; var ic = UiKit.Glyph(glyph, 17); ic.HorizontalAlignment = HorizontalAlignment.Center; _text = new TextBlock { FontSize = 11, Text = text, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) }; _text.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); _dot.Margin = new Thickness(0, 5, 0, 0); _dot.HorizontalAlignment = HorizontalAlignment.Center; _dot.Visibility = Visibility.Collapsed; var s = new StackPanel(); foreach (UIElement e in new UIElement[] { ic, _text, _dot }) s.Children.Add(e);
        Style = UiKit.Style("Card"); Width = MainWindow.StripWidth; Padding = new Thickness(0, 10, 0, 9); Margin = new Thickness(8, 8, 0, 0); HorizontalAlignment = HorizontalAlignment.Left; Child = s; Cursor = Cursors.Hand; Tip(""); MouseLeftButtonUp += (_, _) => w.OpenPanelAt(card);
    }
    /// <summary>The small version of a card that a page makes itself: the icon and the title are those of the card.</summary>
    public static MiniCard Of(MainWindow w, FrameworkElement card) { var (title, glyph, name) = UiBuild.TitleOf(card); var m = new MiniCard(w, card, glyph, name); m.Tip(title); if (ClickHelp.GetKey(card) is { Length: > 0 } k) m.Help(k); return m; }
    public void Tip(string t) => ToolTip = (t.Length > 0 ? t + "\n" : "") + "Click: opens the panel at this card";
    public void Set(string text, string brush, string tip) { if (_text.Text != text) _text.Text = text; _dot.Visibility = Visibility.Visible; _dot.SetResourceReference(Shape.FillProperty, brush); Tip(tip); }
}

/// <summary>A card of the left panel that several pages use, with its small version for the minimized strip.</summary>
public abstract class SideCard
{
    protected readonly MainWindow W; protected UiState Ui => W.Ui; public Border Root { get; } = new() { Padding = new Thickness(0) }; public MiniCard Small { get; }
    protected SideCard(MainWindow w, string glyph, string help)
    {
        W = w; Small = new MiniCard(w, Root, glyph, "").Help(help);
    }
    protected void Mini(string text, string brush, string tip) => Small.Set(text, brush, tip);
    protected abstract FrameworkElement Make(); public abstract void Refresh(); public void Rebuild() { Root.Child = Make(); Refresh(); }
}

/// <summary>The connected unit: what it is. The button and the settings of the connection are in the toolbar.</summary>
public sealed class UnitCard : SideCard
{
    private TextBlock _name = null!, _info = null!; private Ellipse _dot = null!; private FrameworkElement _dut = null!; private TextBlock _cable = null!;
    public UnitCard(MainWindow w) : base(w, "\uE839", "connection") => Rebuild();
    protected override FrameworkElement Make()
    {
        _dot = UiBuild.Dot(); _name = new TextBlock { FontSize = 13.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; _info = UiKit.Colored("", "TextSecondary", 12.5); _info.Margin = new Thickness(0, 4, 0, 0); var line = new DockPanel(); DockPanel.SetDock(_dot, Dock.Left); line.Children.Add(_dot); line.Children.Add(_name);
        _cable = UiKit.Colored("", "TextSecondary", 12.5); var go = UiKit.IconButton("\uE8CE", "Virtual cables: choose what is connected to the simulated unit (page Connections)", () => W.Tab = MainWindow.ConnectTab).Help("simulator"); _dut = Dialogs.Beside(_cable, go); _dut.Margin = new Thickness(0, 6, 0, 0);
        return UiBuild.Card("CMU 200", UiBuild.Stack(line, _info, _dut), "\uE839").Help("connection");
    }
    public override void Refresh()
    {
        var st = W.Engine.State; var i = W.Info; string brush = st == LinkState.On ? W.Running ? "OnBrush" : "AccentBrush" : st == LinkState.Off ? "TextDimmed" : "WarningBrush"; _dot.SetResourceReference(Shape.FillProperty, brush); _name.Text = st switch { LinkState.On when i != null => $"{(W.Engine.IsSimulator ? "Simulator" : "Serial " + i.Serial)}, {i.Firmware}", LinkState.Connecting => "Connecting…", LinkState.Lost => "Connection lost", _ => "Not connected" }; _info.Text = st == LinkState.On && i != null ? $"{Ui.Connection.Describe()}\n{(i.ReferenceExternal ? "External reference" : i.OvenText)}{(i.ReferenceLocked ? "" : ", NOT locked")}{(double.IsNaN(i.Temperature) ? "" : $", {i.Temperature:0} °C")}" : st == LinkState.Lost ? "The program tries again every 5 seconds" : Ui.Connection.Describe();
        _info.SetResourceReference(TextBlock.ForegroundProperty, i is { ReferenceLocked: false } ? "WarningBrush" : "TextSecondary"); _dut.Visibility = W.Simulated ? Visibility.Visible : Visibility.Collapsed; if (W.Simulated) { var (text, missing) = W.SimulatedNow(); _cable.Text = text; _cable.SetResourceReference(TextBlock.ForegroundProperty, missing ? "WarningBrush" : "TextSecondary"); } Mini("CMU", brush, $"CMU 200: {_name.Text}{(W.Running ? ", measuring" : "")}");
    }
}

/// <summary>The input of the analyzer: connector, level setting and attenuation.</summary>
public sealed class InputCard : SideCard
{
    private Fields _f = null!; private TextBlock _state = null!, _range = null!; private PowerNote _limit = null!; /// <summary>The level setting of the last measurement.</summary>
    private string Now => W.Connected && W.InputNow is { } n && !double.IsNaN(n.Level) ? $"{Units.F(n.Level, "0.#")} dBm" : ""; private ValueBox _manual = null!; private FrameworkElement _row = null!; private ComboBox _con = null!; private Grid _levels = null!; /// <summary>The wideband power meter has one fixed range: it does not use the level setting.</summary>
    private bool Wide => W.Page is PowerPage && !Ui.PowerBurst && Ui.Power.Mode == PowerMode.Wideband; /// <summary>The settings of the level are visible (tests).</summary>
    public bool HasLevels => _levels.IsVisible;
    public static readonly (RxAttenuation, string)[] Attenuations = [(RxAttenuation.LowNoise, "Low noise"), (RxAttenuation.Normal, "Normal"), (RxAttenuation.LowDistortion, "Low distortion")];
    public InputCard(MainWindow w) : base(w, "\uE896", "input") => Rebuild();
    protected override FrameworkElement Make()
    {
        _f = new(W.Changed); _con = _f.List(() => [.. RfConnectors.Inputs(W.Info).Where(q => q.Item1 == Ui.Input.Connector || !(W.Page is ResponsePage && q.Item1 == Ui.Generator.Output))], () => Ui.Input.Connector, v => { if (v == "RF4" && !MainWindow.Ask(W, "RF 4 IN is the most sensitive input. More than +13 dBm (20 mW) destroys it, and it measures only up to 0 dBm.\n\nIs the signal weak enough?")) { W.Dispatcher.BeginInvoke(_f.Refresh); return; } Ui.Input.Connector = v; }, "Connector", "input connector"); _f.Also(() => _con.ToolTip = RfConnectors.InputTip(W.Info, "Connector with the signal that is measured." + (W.Page is ResponsePage ? "\nThe connector of the generator is not in the list: the device is between two different connectors." : "")));
        var auto = _f.List(() => [(true, "Automatic", Now), (false, "Fixed", "")], () => Ui.Input.AutoLevel, v => { Ui.Input.AutoLevel = v; if (!v && W.InputNow is { } n && !double.IsNaN(n.Level)) Ui.Input.Level = n.Level; }, "Automatic: the program chooses the lowest level setting without overload, so the noise is as low as possible.\nFixed: your own value, for a signal that comes and goes.", "input level"); _manual = _f.Value("dBm", () => Ui.Input.Level, v => Ui.Input.Level = v, -130, 90, "The highest level that is expected at the connector, behind the external loss. Too low: overload, and the levels are wrong. Too high: more noise.\nThe power meters and the I/Q recorder cannot use the lowest values; they then take the lowest one that they have.", "input level", 5, 86, () => { var q = W.Info?.Connectors.Find(c => c.IsInput && c.Name == Ui.Input.Connector); return (-100 + Ui.Input.Loss, (q?.Hi ?? 33) + Ui.Input.Loss); }, () => { var q = W.Info?.Connectors.Find(c => c.IsInput && c.Name == Ui.Input.Connector); double most = RfLimits.Highest(Ui.Input.Connector, W.Info) + Ui.Input.Loss, hi = (q?.Hi ?? 33) + Ui.Input.Loss; return Eng.RangeText(-100 + Ui.Input.Loss, Math.Min(most, hi), "dBm") + $" at {Ui.Input.Connector}" + (hi > most + .1 ? $"; up to {Eng.Bound(hi, "dBm")} only for short peaks, with an average below {Eng.Bound(most, "dBm")}" : ""); }); _row = Dialogs.Beside(auto, _manual);
        var att = _f.Combo(Attenuations, () => Ui.Input.Attenuation, v => Ui.Input.Attenuation = v, "Low noise: 10 dB less noise, for weak signals.\nLow distortion: 10 dB more room before the receiver makes its own harmonics and intermodulation.", "input attenuation"); var loss = _f.Value("dB", () => Ui.Input.Loss, v => Ui.Input.Loss = v, -50, 90, "Loss of an attenuator or cable before the input: all levels are corrected for it. For a loss that depends on the frequency use Calibration, External loss.", "external loss", 5);
        _state = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold }; _range = UiKit.Colored("", "TextSecondary", 12.5); var line = new DockPanel { Margin = new Thickness(0, 6, 0, 0) }; DockPanel.SetDock(_state, Dock.Right); _state.Margin = new Thickness(8, 0, 0, 0); _state.VerticalAlignment = VerticalAlignment.Top; line.Children.Add(_state); line.Children.Add(_range); _limit = new();
        _levels = UiBuild.Rows(("Highest level", _row), ("Attenuator", att)); return UiBuild.Card("Input", UiBuild.Stack(UiBuild.Rows(("Connector", _con)), new Border { Child = _limit, Margin = new Thickness(0, 0, 0, 4) }, _levels, UiBuild.Rows(("External loss", loss)), line), "\uE896").Help("input");
    }
    public override void Refresh()
    {
        _f.Refresh(); _levels.Visibility = Wide ? Visibility.Collapsed : Visibility.Visible; _manual.Visibility = Ui.Input.AutoLevel ? Visibility.Collapsed : Visibility.Visible; var n = W.InputNow; bool over = n?.State.HasFlag(InputState.Overload) == true, on = W.Connected && n != null; bool much = W.TooMuch; over |= much; _state.Text = !on ? "" : much ? "Too much power" : over ? "Overload" : "Level OK"; _state.SetResourceReference(TextBlock.ForegroundProperty, over ? "ErrorBrush" : "OnBrush");
        bool rear = Ui.Input.RxPath is not (IqPath.Bypass or IqPath.BypassWithOutput); _range.Text = rear ? $"The signal comes from the rear: {Routing.Name(Routing.Receiver, Ui.Input.RxPath)} (page Connections)." : Wide ? "The wideband power meter has one fixed range: no level setting." : RfConnectors.Measured(W.Info, Ui.Input.Connector); _limit.Text = rear ? "" : RfConnectors.Highest(W.Info, Ui.Input.Connector); _range.SetResourceReference(TextBlock.ForegroundProperty, rear ? "WarningBrush" : "TextSecondary"); Mini(Ui.Input.Connector, !on ? "TextDimmed" : over ? "ErrorBrush" : "OnBrush", $"Input {Ui.Input.Connector}: {(on ? over ? "overload" : "set to " + Now : "nothing measured yet")}");
    }
}

/// <summary>What the cards of the two generators share.</summary>
internal static class GeneratorParts
{
    /// <summary>A size of a step with minus and plus.</summary>
    public static FrameworkElement Steps(Action<int> step, ValueBox size) { var up = UiKit.IconButton("\uE710", "One step up", () => step(1)); var dn = UiKit.IconButton("\uE738", "One step down", () => step(-1)); size.Width = size.MinWidth = 74; var d = new DockPanel(); foreach (var e in new FrameworkElement[] { up, dn }) { DockPanel.SetDock(e, Dock.Right); d.Children.Add(e); } d.Children.Add(size); return d; }
    /// <summary>A button that starts and stops: a triangle, or a square on green.</summary>
    public static void Look(System.Windows.Controls.Primitives.ToggleButton b, bool on, bool words = false) { b.IsChecked = on; b.Tag = on ? "\uE71A" : "\uE768"; if (words) b.Content = on ? "Stop" : "Start"; }
}

/// <summary>The second signal generator (option B95 or B96): its own settings. The modulation is that of the first one.</summary>
public sealed class Generator2Card : SideCard
{
    private Fields _f = null!; private System.Windows.Controls.Primitives.ToggleButton _on = null!; public System.Windows.Controls.Primitives.ToggleButton OnButton => _on; private TextBlock _more = null!, _range = null!; private PowerNote _limit = null!; private double _fStep = 1e6, _lStep = 1; private Core.Instrument.GeneratorSettings G => Ui.Generator;
    public Generator2Card(MainWindow w) : base(w, "\uE898", "second generator") => Rebuild();
    protected override FrameworkElement Make()
    {
        _on = UiKit.Toggle("\uE768", "Starts or stops generator 2 (Shift+F4)", G.AuxOn, W.Generator2On, "Start", "ModeToggle").Help("generator2 on"); _on.Margin = new Thickness(0); _f = new(W.ApplyGenerator); const string help = "second generator";
        var con = _f.List(() => RfConnectors.Outputs(Range), () => G.AuxOutput, v => { if (!W.Fits(g => g.AuxOutput = v)) { W.Dispatcher.BeginInvoke(_f.Refresh); return; } G.AuxLevel = Math.Clamp(G.AuxLevel, Math.Ceiling(Range().Lo), Math.Floor(Range().Hi)); }, "Connector", help); _f.Also(() => con.ToolTip = RfConnectors.OutputTip(W.Info, "Connector with the signal of generator 2. At the connector of generator 1 the two signals are added: a two-tone signal without a combiner.", Range)); _limit = new();
        var fr = _f.Value("Hz", () => G.AuxFrequency, v => G.AuxFrequency = CheckFrequency(v), 350e6, 2.2e9, "Frequency of generator 2, in steps of 2.5 kHz. Between these three bands it cannot make a signal.", help, 10, text: () => { var b = Cmu.AuxBands.Select(q => $"{q.Lo / 1e6:0} … {q.Hi / 1e6:0} MHz").ToArray(); return $"{string.Join(", ", b[..^1])} or {b[^1]}"; }); var lv = _f.Value("dBm", () => G.AuxLevel, v => G.AuxLevel = CheckLevel(v), -250, 60, "Level at the output of generator 2 after the external loss, in steps of 1 dB", help, 5, limits: () => (Math.Ceiling(Range().Lo), Math.Floor(Range().Hi)), text: () => $"{Eng.RangeText(Math.Ceiling(Range().Lo), Math.Floor(Range().Hi), "dBm")} at {G.AuxOutput}{(G.Lower > 0 ? " with this modulation" : "")}"); var loss = _f.Value("dB", () => G.AuxLoss, v => G.AuxLoss = v, -50, 90, "Loss of a cable or attenuator behind the output of generator 2: it gives more, so the level is correct behind it", "external loss", 5);
        void F(int n) { G.AuxFrequency = Next(G.AuxFrequency, n * _fStep); W.ApplyGenerator(); } void L(int n) { G.AuxLevel = Math.Clamp(Math.Round(G.AuxLevel + n * _lStep), Math.Ceiling(Range().Lo), Math.Floor(Range().Hi)); W.ApplyGenerator(); }
        var fs = UiKit.Value("Hz", () => _fStep, v => _fStep = Math.Max(2500, Math.Round(v / 2500) * 2500), 2500, 1e9, "Size of a step of the frequency, for the buttons with minus and plus; a multiple of 2.5 kHz"); var ls = UiKit.Value("dB", () => _lStep, v => _lStep = Math.Max(1, Math.Round(v)), 1, 50, "Size of a step of the level, for the buttons with minus and plus; whole dB"); _more = UiKit.Colored("", "TextSecondary", 12.5); _more.Margin = new Thickness(0, 6, 0, 0); _range = UiKit.Colored("", "TextSecondary", 12.5);
        return UiBuild.Card("Generator 2", UiBuild.Stack(UiBuild.Rows(("Output", con), ("Frequency", fr), ("Step", GeneratorParts.Steps(F, fs)), ("Level", lv), ("Step", GeneratorParts.Steps(L, ls)), ("External loss", loss)), _more, _range, _limit), "\uE898", _on).Help("second generator");
    }
    /// <summary>The levels at the chosen output with the present modulation and external loss.</summary>
    public (double Lo, double Hi) Range() => Range(G.AuxOutput); public (double Lo, double Hi) Range(string connector) { var (lo, hi) = Cmu.AuxRange(connector, RfLimits.Sensitive(W.Info)); double less = G.Lower + G.AuxLoss; return (lo - less, hi - less); }
    private double CheckLevel(double v) { v = Math.Round(v); var (lo, hi) = Range(); if (v < lo - .001 || v > hi + .001) throw new ArgumentException($"{v:0} dBm is out of range: generator 2 gives {Levels.Range(lo, hi)} at {G.AuxOutput}{(G.Lower > 0 ? " with this modulation" : "")}"); return v; }
    /// <summary>The nearest frequency that generator 2 can make; outside its three bands an error.</summary>
    public static double CheckFrequency(double v) { v = Math.Round(v / 2500) * 2500; if (!Cmu.AuxBands.Any(b => v >= b.Lo && v <= b.Hi)) throw new ArgumentException($"Generator 2 cannot make {Eng.Neat(v, "Hz", 7)}: it has 350 to 550, 700 to 1100 and 1400 to 2200 MHz"); return v; }
    /// <summary>One step further; between the bands it goes to the nearest end of the next band.</summary>
    public static double Next(double f, double step) { double v = Math.Round((f + step) / 2500) * 2500; if (Cmu.AuxBands.Any(b => v >= b.Lo && v <= b.Hi)) return v; return step > 0 ? Cmu.AuxBands.Select(b => b.Lo).Where(q => q > f).DefaultIfEmpty(Cmu.AuxBands[^1].Hi).Min() : Cmu.AuxBands.Select(b => b.Hi).Where(q => q < f).DefaultIfEmpty(Cmu.AuxBands[0].Lo).Max(); }
    public override void Refresh()
    {
        _f.Refresh(); bool on = G.AuxOn && W.Connected; GeneratorParts.Look(_on, G.AuxOn, true); _on.IsEnabled = W.Connected; _more.Text = $"{(on ? "On" : "Off")}, {G.AuxModText}{(on && G.On && G.AuxOutput == G.Output ? "; two tones with generator 1" : "")}"; _more.SetResourceReference(TextBlock.ForegroundProperty, on ? "OnBrush" : "TextSecondary"); var (lo, hi) = Range(); _range.Text = $"{Pages.UnitPage.Label(G.AuxOutput)} gives {Levels.Range(lo, hi)}."; _limit.Text = RfConnectors.FromOutside(G.AuxOutput, W.Info);
        Mini(G.AuxOutput + "\n(2)", on ? "OnBrush" : "TextDimmed", $"Generator 2 {(on ? "on" : "off")}: {Eng.Neat(G.AuxFrequency, "Hz", 8)}, {G.AuxLevel:0} dBm at {G.AuxOutput}, {G.AuxModText}");
    }
}

/// <summary>The main settings of the signal generator.</summary>
public sealed class GeneratorCard : SideCard
{
    private Fields _f = null!; private System.Windows.Controls.Primitives.ToggleButton _on = null!; public System.Windows.Controls.Primitives.ToggleButton OnButton => _on; private TextBlock _more = null!, _range = null!; private PowerNote _limit = null!; private double _fStep = 1e6, _lStep = 1;
    public GeneratorCard(MainWindow w) : base(w, "\uE898", "generator") => Rebuild();
    protected override FrameworkElement Make()
    {
        _on = UiKit.Toggle("\uE768", $"Starts or stops {W.Generator1.ToLowerInvariant()} (F4)", Ui.Generator.On, W.GeneratorOn, "Start", "ModeToggle").Help("generator on"); _on.Margin = new Thickness(0); _f = new(W.ApplyGenerator); ValueBox fr = _f.Value("Hz", () => Ui.Generator.Frequency, v => Ui.Generator.Frequency = Math.Round(v, 1), 100e3, 2.7e9, "Frequency of the generator. The unit sets it in steps of 0.1 Hz.", "generator frequency", 11), lv = _f.Value("dBm", () => Ui.Generator.Level, v => Ui.Generator.Level = CheckLevel(v), -200, 60, "Level at the output, after the external loss", "generator level", 5, limits: Range, text: () => $"{Eng.RangeText(Range().Lo, Range().Hi, "dBm")} at {Ui.Generator.Output}{(Ui.Generator.Lower > 0 ? " with this modulation" : "")}");
        FrameworkElement Steps(Action<int> step, ValueBox size) => GeneratorParts.Steps(n => { step(n); W.ApplyGenerator(); }, size);
        var fs = UiKit.Value("Hz", () => _fStep, v => _fStep = v, .1, 1e9, "Size of a step of the frequency, for the buttons with minus and plus"); var ls = UiKit.Value("dB", () => _lStep, v => _lStep = v, .1, 50, "Size of a step of the level, for the buttons with minus and plus"); double Limit(double v, double a, double b) => Math.Clamp(v, a, b); var con = _f.List(() => [.. RfConnectors.Outputs(Range).Where(q => q.Item1 == Ui.Generator.Output || !(W.Page is ResponsePage && q.Item1 == Ui.Input.Connector))], () => Ui.Generator.Output, v => { if (!W.Fits(g => g.Output = v)) { W.Dispatcher.BeginInvoke(_f.Refresh); return; } Ui.Generator.Level = Math.Clamp(Ui.Generator.Level, Range().Lo, Range().Hi); }, "Connector", "generator output"); _f.Also(() => con.ToolTip = RfConnectors.OutputTip(W.Info, "Connector with the signal of the generator." + (W.Page is ResponsePage ? "\nThe connector of the input is not in the list: the device is between two different connectors." : ""), Range)); _limit = new(); var loss = _f.Value("dB", () => Ui.Generator.Loss, v => Ui.Generator.Loss = v, -50, 90, "Loss of a cable or attenuator behind the output: the generator gives more, so the level is correct behind it", "external loss", 5);
        _more = UiKit.Colored("", "TextSecondary", 12.5); _more.Margin = new Thickness(0, 6, 0, 0); _range = UiKit.Colored("", "TextSecondary", 12.5);
        return UiBuild.Card(W.Generator1, UiBuild.Stack(UiBuild.Rows(("Output", con), ("Frequency", fr), ("Step", Steps(n => Ui.Generator.Frequency = Limit(Ui.Generator.Frequency + n * _fStep, 100e3, 2.7e9), fs)), ("Level", lv), ("Step", Steps(n => Ui.Generator.Level = Limit(Ui.Generator.Level + n * _lStep, Range().Lo, Range().Hi), ls)), ("External loss", loss)), _more, _range, _limit), "\uE898", _on).Help("generator");
    }
    public (double Lo, double Hi) Range() => Range(Ui.Generator.Output); public (double Lo, double Hi) Range(string output) { var g = Ui.Generator; var (lo, hi) = RfConnectors.Gives(W.Info, output); double less = g.Lower + g.Loss + LowRange.Weak(g.Frequency); return (lo - less, hi - less); }
    /// <summary>The levels without modulation, as the frequency response uses them; with the loss tables of the cables between two frequencies.</summary>
    public (double Lo, double Hi) Plain(double f1, double f2) { var r = RfConnectors.Gives(W.Info, Ui.Generator.Output); var s = Ui.Setup(); double a = double.MaxValue, b = double.MinValue; for (int i = 0; i <= 8; i++) { double l = s.Extra(Ui.Generator.Output, f1 + (f2 - f1) * i / 8); (a, b) = (Math.Min(a, l), Math.Max(b, l)); } return (r.Lo - b, r.Hi - a); }
    private double CheckLevel(double v) { var (lo, hi) = Range(); if (v < lo - .001 || v > hi + .001) throw new ArgumentException($"{v:0.##} dBm is out of range: {Ui.Generator.Output} gives {Levels.Range(lo, hi)}{(Ui.Generator.Modulation is Modulation.Off or Modulation.Fm ? "" : " with this modulation")}"); return v; }
    public override void Refresh()
    {
        _f.Refresh(); var g = Ui.Generator; GeneratorParts.Look(_on, g.On, true); _on.IsEnabled = W.Connected; var (lo, hi) = Range(); bool on = g.On && W.Connected, sweep = W.Running && W.Job == Job.Response; _more.Text = sweep ? "Used by the frequency response now" : $"{(on ? "On" : "Off")}, {g.ModText}"; _more.SetResourceReference(TextBlock.ForegroundProperty, on || sweep ? "OnBrush" : "TextSecondary"); bool rear = g.TxPath is not (IqPath.Bypass or IqPath.BypassWithOutput); _range.Text = rear ? $"The signal comes from the rear: {Routing.Name(Routing.Transmitter, g.TxPath)} (page Connections)." : $"{Pages.UnitPage.Label(g.Output)} gives {Levels.Range(lo, hi)}."; _limit.Text = RfConnectors.FromOutside(g.Output, W.Info); _range.SetResourceReference(TextBlock.ForegroundProperty, rear ? "WarningBrush" : "TextSecondary"); Mini(g.Output, on || sweep ? "OnBrush" : "TextDimmed", $"{W.Generator1} {(on ? "on" : "off")}: {Eng.Neat(g.Frequency, "Hz", 8)}, {g.Level:0.##} dBm at {g.Output}, {g.ModText}");
    }
}
