// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Pages;

/// <summary>All connectors at the front and at the rear: what they do now and what they can do, and the choice of the signals at the rear.</summary>
public sealed class ConnectionsPage : TabView
{
    private readonly ResultTable _con = new(12, 104, 60, 120, 130, 130) { EmptyText = "Connect the unit: the ranges of its connectors are read then", WidestLast = 260 }; private readonly TextBlock _ref = UiKit.Colored("", "TextSecondary", 12.5), _rx = UiKit.Colored("", "TextSecondary", 12.5), _tx = UiKit.Colored("", "TextSecondary", 12.5); private readonly Fields _f, _g, _r; private bool _rear; private List<ConnectorRow> _rows = []; private readonly FrameworkElement _iq, _pic; private readonly StackPanel _side; private readonly Canvas _panel = new() { Width = 860, Height = 128 }; private string _drawn = "";
    public override bool HasPanel => false; public ResultTable Table => _con;
    public ConnectionsPage(MainWindow w) : base(w)
    {
        _f = new(); async void Reference() { bool ok = await W.Do(m => m.Unit.SetReference(Ui.ExternalReference, Ui.ReferenceHz), Ui.ExternalReference ? "External reference at REF IN" : "Internal reference"); if (!ok) { Ui.ExternalReference = W.Info?.ReferenceExternal == true; _f.Refresh(); } else if (W.Info?.ReferenceLocked == false) MainWindow.Say("The unit is not locked to the reference: check the signal at REF IN", true); W.RefreshCards(); W.SaveSoon(); Refresh(); }
        var rf = _f.Combo([(false, "Internal"), (true, "External, at REF IN")], () => Ui.ExternalReference, v => { Ui.ExternalReference = v; Reference(); }, "The reference oscillator that all frequencies come from. An external one with 10 MHz from a GPS receiver or rubidium standard gives the most accurate frequencies.", "reference"); var hz = _f.Value("Hz", () => Ui.ReferenceHz, v => { Ui.ReferenceHz = v; if (Ui.ExternalReference) Reference(); }, 10e3, 52e6, "Frequency of the signal at REF IN; normally 10 MHz", "reference", 9); _f.Also(() => hz.IsEnabled = Ui.ExternalReference); _ref.Margin = new Thickness(0, 6, 0, 0);
        _g = new(() => { W.ApplyGenerator(); Refresh(); }); _r = new(() => { W.Changed(); Refresh(); }); _rx.Margin = _tx.Margin = new Thickness(0, 4, 0, 0);
        var clock = _g.Combo(Enumerable.Range(1, 32).Select(n => (n, $"{Eng.Neat(40e6 / n, "Hz", 5)}  (40 MHz / {n})")), () => Ui.Generator.ClockDivider, v => Ui.Generator.ClockDivider = v, "Frequency of the clock", "clock output", 220); _g.Also(() => clock.IsEnabled = Ui.Generator.ClockOn);
        _iq = UiBuild.Stack(Dialogs.Caption("I/Q and IF connectors"), UiBuild.Rows(("Receiver", _r.Combo(Routing.Receiver, () => Ui.Input.RxPath, v => Ui.Input.RxPath = v, "Where the signal of the receiver comes from, and where it also goes to (option B17)", "iq interface"))), _rx, UiBuild.Rows(("Generator", _g.Combo(Routing.Transmitter, () => Ui.Generator.TxPath, v => Ui.Generator.TxPath = v, "Where the signal of the generator comes from, and where it also goes to (option B17)", "iq interface"))).Top(8), _tx);
        var b = UiBuild.Card("Signal routing at the rear", UiBuild.Stack(Dialogs.Caption("Reference frequency").Top(0), UiBuild.Rows(("Reference", rf), ("REF IN", hz)), _ref, Dialogs.Caption("REF OUT 2"), UiBuild.Rows(("Clock", Dialogs.Beside(_g.Check("On", () => Ui.Generator.ClockOn, v => Ui.Generator.ClockOn = v, "A digital clock at the connector REF OUT 2, for example for a logic circuit", "clock output"), clock))), _iq), "\uE8AB").Help("routing");
        _pic = new Viewbox { Child = _panel, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) }; var body = new DockPanel(); DockPanel.SetDock(_pic, Dock.Top); body.Children.Add(_pic); body.Children.Add(_con); var c = UiBuild.Fill("Connectors", body, "\uE95B", _side = PlotTools.Choice(0, i => ShowRear(i == 1), ("Front", "The connectors at the front"), ("Rear", "The connectors at the rear"))).Help("connectors"); _con.Opened += i => { if (i < _rows.Count && _rows[i].Page is >= 0 and var p && p != MainWindow.ConnectTab) W.Tab = p; }; _con.ToolTip = "Double click: opens the page with the settings of the connector";
        b.Margin = new Thickness(0, 0, 8, 0); b.VerticalAlignment = VerticalAlignment.Top; c.Margin = new Thickness(0); var g = new Grid { Margin = new Thickness(0, 0, 8, 0) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star), MinWidth = 350, MaxWidth = 520 }); g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(2.4, GridUnitType.Star) });
        var left = UiKit.Side(new Grid { Children = { b } }, false); Grid.SetColumnSpan(left, 2); Grid.SetColumn(c, 2); g.Children.Add(left); g.Children.Add(c); Content = g;
    }
    public override void Refresh()
    {
        _f.Refresh(); _g.Refresh(); _r.Refresh(); var i = W.Connected ? W.Info : null; _ref.Text = i == null ? "" : i.ReferenceLocked ? $"Locked. {(i.ReferenceExternal ? $"External, {Eng.Neat(i.ReferenceFrequency, "Hz", 8)}" : "The 10 MHz of this unit are at REF OUT 1, for other instruments.")}" : "NOT locked: the frequencies are wrong. Check the signal at REF IN."; _ref.SetResourceReference(TextBlock.ForegroundProperty, i is { ReferenceLocked: false } ? "ErrorBrush" : "TextSecondary");
        _iq.Visibility = W.HasIq ? Visibility.Visible : Visibility.Collapsed; foreach (var (t, p, text) in new[] { (_rx, Ui.Input.RxPath, Routing.ReceiverText(Ui.Input.RxPath)), (_tx, Ui.Generator.TxPath, Routing.TransmitterText(Ui.Generator.TxPath)) }) { t.Text = text; t.SetResourceReference(TextBlock.ForegroundProperty, p is IqPath.Bypass or IqPath.BypassWithOutput ? "TextSecondary" : "WarningBrush"); }
        Show();
    }
    /// <summary>What the connectors do now; it changes with every setting.</summary>
    private void Connectors() { var i = W.Connected ? W.Info : null; _rows = i == null ? [] : _rear ? Routing.Rear(W, i) : Routing.Front(W, i); _con.Set(["Connector", "", "Now", "Range", "Highest input", "What it can do"], [.. _rows.Select(r => new[] { r.Name, r.Way, r.Now, r.Range, r.Most, r.Can })], [.. _rows.Select(r => r.Now is "–" or "off" ? r.Page < 0 ? "TextDimmed" : "TextSecondary" : "TextPrimary")]); }
    /// <summary>The connectors at the front, with the ones in use in color.</summary>
    private void Draw()
    {
        string audio = $"{Ui.Audio.Ch[0].Out.On}{Ui.Audio.Ch[1].Out.On}{Routing.Listens(W, 0)}{Routing.Listens(W, 1)}{W.HasAudioTab}"; string key = $"{ThemeManager.IsDark} {RfLimits.Short("RF1", W.Info)} {audio} {Ui.Input.Connector} {Ui.Generator.Output} {Ui.Generator.On} {Ui.Generator.AuxOn} {Ui.Generator.AuxOutput} {W.HasSecond}"; if (key == _drawn) return; _drawn = key; _panel.Children.Clear(); void T(string s, double x, double y, double size, string brush, bool bold = false) { var t = new TextBlock { Text = s, FontSize = size, Width = 130, TextAlignment = TextAlignment.Center, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal }; t.SetResourceReference(TextBlock.ForegroundProperty, brush); Canvas.SetLeft(t, x - 65); Canvas.SetTop(t, y); _panel.Children.Add(t); }
        void O(double x, double y, double r, Brush? fill, string stroke, double w) { var e = new Ellipse { Width = 2 * r, Height = 2 * r, Fill = fill, StrokeThickness = w }; e.SetResourceReference(Shape.StrokeProperty, stroke); Canvas.SetLeft(e, x - r); Canvas.SetTop(e, y - r); _panel.Children.Add(e); } string[] n = ["RF4", "RF3", "RF2", "RF1"]; string[] text = ["RF 4 IN", "RF 3 OUT", "RF 2", "RF 1"]; for (int i = 0; i < 4; i++) { double x = 62 + 128 * i; bool inp = Ui.Input.Connector == n[i], outp = Ui.Generator.Output == n[i], aux = Ui.Generator.AuxOn && Ui.Generator.AuxOutput == n[i]; string c = inp ? "AccentBrush" : outp || aux ? "WarningBrush" : "TextDimmed"; T(text[i], x, 0, 13, "TextPrimary", true); T(RfLimits.Short(n[i], W.Info), x, 101, 12, "TextSecondary"); O(x, 52, 27, UiKit.HexBrush("#5B616B"), c, inp || outp || aux ? 3.5 : 1.5); O(x, 52, 17, UiKit.HexBrush("#C9CDD3"), "TextDimmed", 1); O(x, 52, 4.5, UiKit.HexBrush("#D9A441"), "TextDimmed", .8); T(string.Join(" + ", new[] { inp ? "input" : "", outp ? W.HasSecond ? "gen. 1" : "generator" : "", aux ? "gen. 2" : "" }.Where(s => s.Length > 0)), x, 84, 12.5, c); }
        for (int k = 0; k < 4; k++) { int m = k / 2; bool output = k % 2 == 0, on = W.HasAudioTab && (output ? Ui.Audio.Ch[m].Out.On : Routing.Listens(W, m)); string c = on ? output ? "WarningBrush" : "AccentBrush" : "TextDimmed"; double x = 566 + 80 * k; T(new[] { "AF OUT", "AF IN", "AUX 2", "AUX 1" }[k], x, 0, 13, W.HasAudioTab ? "TextPrimary" : "TextDimmed", true); if (W.HasAudioTab) T(output ? "output only" : "max. 30 V", x, 101, 12, "TextSecondary"); O(x, 52, 17, UiKit.HexBrush("#C9CDD3"), c, on ? 3.5 : 1.5); O(x, 52, 9, UiKit.HexBrush("#F1F3F5"), "TextDimmed", .8); O(x, 52, 3, UiKit.HexBrush("#D9A441"), "TextDimmed", .8); T(on ? output ? "output on" : "input" : "", x, 84, 12.5, c); }
    }
    /// <summary>The connectors at the rear or at the front.</summary>
    public void ShowRear(bool on) { _rear = on; for (int i = 0; i < 2; i++) ((System.Windows.Controls.Primitives.ToggleButton)_side.Children[i]).IsChecked = i == 1 == on; _pic.Visibility = on ? Visibility.Collapsed : Visibility.Visible; _con.Select(-1); Refresh(); }
    public override void Show() { Draw(); Connectors(); }
    public override TileData[] Results()
    {
        var i = W.Connected ? W.Info : null; if (i == null) return [new("Connections", "–", "", "not connected", Help: "connectors")]; var g = Ui.Generator; bool rear = Ui.Input.RxPath is not (IqPath.Bypass or IqPath.BypassWithOutput); string Level(bool on, double dbm) => on ? $"on, {Units.F(dbm, "0.##")} dBm" : "off"; string On(bool on) => on ? "OnBrush" : "TextPrimary";
        return [new("Input", rear ? "Rear" : UnitPage.Label(Ui.Input.Connector), "", rear ? Routing.Name(Routing.Receiver, Ui.Input.RxPath) : "highest " + RfLimits.Power(Ui.Input.Connector, i), Help: "input connector"), new(W.Generator1, UnitPage.Label(g.Output), "", Level(g.On, g.Level), On(g.On), "generator output"), .. W.HasSecond ? new[] { new TileData("Generator 2", UnitPage.Label(g.AuxOutput), "", Level(g.AuxOn, g.AuxLevel), On(g.AuxOn), "second generator") } : [],
            new("Reference", i.ReferenceLocked ? "Locked" : "Not locked", "", i.ReferenceExternal ? $"external, {Eng.Neat(i.ReferenceFrequency, "Hz", 8)}" : "of this unit", i.ReferenceLocked ? "OnBrush" : "ErrorBrush", "reference"), new("REF OUT 2", g.ClockOn ? Eng.Neat(40e6 / g.ClockDivider, "Hz", 5) : "Off", "", "clock", On(g.ClockOn), "clock output"), .. i.HasAudio ? new[] { new TileData("AF OUT", Ui.Audio.Ch[0].Out.On ? "On" : "Off", "", Routing.Output(Ui.Audio.Ch[0].Out), On(Ui.Audio.Ch[0].Out.On), "audio output") } : []];
    }
}
