// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Pages;

/// <summary>What the connected unit is, what is built in, the settings that were found in it, its own tests and its hard disk.</summary>
public sealed class UnitPage : TabView
{
    private readonly ResultTable _opt = new(12, 80, 90) { EmptyText = "Connect the unit: its options are read then" }, _found = new(12, 210) { EmptyText = "Connect the unit: all its settings are read then" }; private readonly TextBlock _id = UiBuild.Text(); private int _list; private readonly SelfTests _self; private readonly UnitDisk _disk; private readonly TextBlock _clock = UiKit.Colored("", "TextPrimary", 13.5), _clockOff = UiKit.Colored("", "TextSecondary", 12.5); private readonly Button _setClock; private readonly System.Windows.Threading.DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(.5) }; private string _clockOf = ""; /* how much later than the computer, in seconds */ private double _off = double.NaN; private System.Windows.Controls.Primitives.ToggleButton[] _views = []; private readonly ContentControl _lower = new() { Focusable = false };
    public override bool HasPanel => false;
    public UnitPage(MainWindow w) : base(w)
    {
        _id.FontSize = 14; _id.LineHeight = 22; var again = UiKit.IconButton("\uE72C", "Read temperature, reference and ranges again", async () => { await W.Do(m => { m.Unit.Status(); m.ReadRanges(); }, "Read again"); _clockOf = ""; W.RefreshCards(); Refresh(); }).Help("unit"); _setClock = UiBuild.Button("Set to PC time", "\uE823", () => _ = SetClock(), "Gives the clock of the unit the date and the time of this computer. The unit writes them in its files and on its prints.").Help("unit clock"); _clock.VerticalAlignment = VerticalAlignment.Center; var clockRow = Dialogs.Beside(_clock, _setClock); var a = UiBuild.Card("Unit", UiBuild.Stack(_id, Dialogs.Caption("Clock of the unit"), clockRow, _clockOff), "\uE839", again).Help("unit"); _tick.Tick += (_, _) => Clock(); IsVisibleChanged += (_, _) => { if (IsVisible) _tick.Start(); else _tick.Stop(); };
        _self = new(W); _disk = new(W); _lower.Content = _opt; StackPanel choice; var o = UiBuild.Fill("Details", _lower, "\uE74C", choice = PlotTools.Choice(0, View, ("For this program", "Only the options that matter for general measurements"), ("All options", "Also the options for mobile radio tests"), ("Settings found", "The settings that the unit had when the program connected"), ("Self-tests", "Tests of the hardware of the unit: supply voltages, clocks, levels and memories of all boards"), ("Hard disk", "The files on the hard disk of the unit: copy them to or from the computer"))).Help("options"); _views = [.. choice.Children.OfType<System.Windows.Controls.Primitives.ToggleButton>()];
        a.Margin = new Thickness(0); a.VerticalAlignment = VerticalAlignment.Top; o.Margin = new Thickness(0); var g = new Grid { Margin = new Thickness(0, 0, 8, 0) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star), MinWidth = 340, MaxWidth = 460 }); g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(2.8, GridUnitType.Star) }); Grid.SetColumn(o, 2); g.Children.Add(a); g.Children.Add(o); Content = g;
    }
    /// <summary>What the card Details shows: 0 and 1 the options, 2 the settings that were found, 3 the self-tests, 4 the hard disk.</summary>
    public void View(int i) { _list = i; for (int k = 0; k < _views.Length; k++) _views[k].IsChecked = k == i; _lower.Content = i switch { 4 => _disk, 3 => _self, 2 => _found, _ => _opt }; Refresh(); } public SelfTests Self => _self; public UnitDisk Disk => _disk; public string ClockText => $"{_clock.Text} {_clockOff.Text}"; /// <summary>The difference with the computer in seconds.</summary>
    public double ClockOff => _off;
    public override void Refresh()
    {
        var i = W.Connected ? W.Info : null; _id.Text = i == null ? "Not connected" : $"{i.Model}, serial number {i.Serial}\nFirmware {i.Firmware}\n{i.Interface}\nTemperature inside: {(double.IsNaN(i.Temperature) ? "–" : $"{i.Temperature:0} °C")}{(i.Temperature > 55 ? " (warm: check the fan and the room around it)" : "")}\n{i.OvenText}";
        bool _all = _list == 1; var l = i == null ? [] : i.Options.Where(o => (_all || o.ForRf) && o.Installed).Concat(i.Options.Where(o => (_all || o.ForRf) && !o.Installed)).ToList(); _opt.Set(["Option", "State", "What it is"], [.. l.Select(o => new[] { o.Code, o.Installed ? "built in" : "not built in", o.Name + (o.State.Length > 0 && o.State is not ("available" or "enabled" or "B12" or "B11") ? $" ({o.State})" : "") + (o.Meaning.Length > 0 ? ". " + o.Meaning : "") })], [.. l.Select(o => o.Installed ? "TextPrimary" : "TextDimmed")]);
        _found.Set(["Command", "Setting"], W.Engine.Found is { } f && i != null ? [.. f.Select(p => new[] { p.Key switch { "*TX" => "Generator running", "*AUX" => "Second generator running", "*LIST" => "List has its default values", "*AF0" => "AF OUT running", "*AF1" => "AUX 2 running", var k when k.StartsWith("A:") => k[2..] + " (audio)", var k => k }, p.Value })] : []); if (_list == 3) _self.Refresh(); if (_list == 4) _disk.Refresh(); ReadClock();
    }
    /// <summary>The clock is asked one time; after that it runs along with the one of the computer.</summary>
    private async void ReadClock() { string s = W.Connected ? W.Info?.Serial ?? "" : ""; if (s != _clockOf) { _clockOf = s; _off = double.NaN; if (s.Length > 0) try { _off = await W.Engine.Run(m => (m.Unit.Now() - DateTime.Now).TotalSeconds); } catch (CmuException e) { MainWindow.Say(e.Message, true); } } Clock(); }
    private void Clock()
    {
        bool on = W.Connected && !double.IsNaN(_off); _setClock.IsEnabled = on && W.Busy == null; _clock.Text = on ? DateTime.Now.AddSeconds(_off).ToString("yyyy-MM-dd   HH:mm:ss") : W.Connected ? "Not read" : "–"; double a = Math.Abs(_off); _clockOff.Text = !on ? "" : a < 2 ? "Same as the computer" : $"{(a < 120 ? $"{a:0} s" : a < 7200 ? $"{a / 60:0} min" : a < 172800 ? $"{a / 3600:0} h" : $"{a / 86400:0} days")} {(_off > 0 ? "ahead of" : "behind")} the computer"; _clockOff.SetResourceReference(TextBlock.ForegroundProperty, on && a >= 60 ? "WarningBrush" : "TextSecondary");
    }
    public async Task SetClock() { try { var (u, off) = await W.Engine.Run(m => m.Unit.SetClock()); _off = off; MainWindow.Say($"The clock of the unit is set: {u:yyyy-MM-dd HH:mm:ss}"); } catch (CmuException e) { MainWindow.Say(e.Message, true); } Clock(); }
    /// <summary>The range of a connector; an input only up to the highest power that it can stand.</summary>
    public static string Range(ConnectorRange c, CmuInfo? i) => Levels.Range(c.Lo, c.IsInput ? Math.Min(c.Hi, RfLimits.Highest(c.Name, i)) : c.Hi); public static string Label(string c) => c switch { "RF1" => "RF 1", "RF2" => "RF 2", "RF3" => "RF 3 OUT", _ => "RF 4 IN" };
    public override void Show() { }
    public override TileData[] Results() { var i = W.Connected ? W.Info : null; return i == null ? [new("Unit", "–", "", "not connected", Help: "unit")] : [new("Unit", i.Serial, "", i.Model + ", " + i.Firmware, Help: "unit"), new("Temperature", double.IsNaN(i.Temperature) ? "–" : $"{i.Temperature:0}", "°C", "inside the unit", Help: "unit"), new("Reference", i.ReferenceLocked ? "Locked" : "Not locked", "", i.ReferenceExternal ? "external" : i.OvenText, i.ReferenceLocked ? "OnBrush" : "ErrorBrush", "reference"), new("Options", $"{i.Options.Count(o => o.Installed && o.ForRf)}", "", $"useful here, {i.Options.Count(o => o.Installed)} in total", Help: "options"), .. _self.Tile() is { } t ? new[] { t } : []]; }
}
