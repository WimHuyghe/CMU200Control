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

/// <summary>The second signal generator (option B95 or B96). Output, frequency, level and external loss are in its card in the panel at the left; here is the rest, and what it shares with the first one.</summary>
public sealed class Generator2Page : TabView
{
    private readonly Fields _f; private double _distance = 1e6; private readonly TextBlock _mod = Note(), _pair = Note(); private readonly ResultTable _ranges = new(12, 80, 130) { WidestLast = 250 }, _bands = new(12, 170) { WidestLast = 400 }, _who = new(12, 170, 90) { WidestLast = 140 };
    private static TextBlock Note() { var t = UiKit.Colored("", "TextSecondary", 12.5); t.Margin = new Thickness(0, 6, 0, 0); return t; } private GeneratorSettings G => Ui.Generator;

    public Generator2Page(MainWindow w) : base(w)
    {
        _f = new(Refresh); var open = UiBuild.Button("Open Generator 1", "\uE8A7", () => W.Tab = MainWindow.GeneratorTab, "The modulation is set on the page Generator 1, for both generators"); open.Margin = new Thickness(0, 8, 0, 0); open.HorizontalAlignment = HorizontalAlignment.Left; _mod.Margin = new Thickness(0);
        var card1 = UiBuild.Card("Modulation: from generator 1", UiBuild.Stack(_mod, open), "\uE9D2").Help("tab:generator2");
        var set = UiBuild.Button("Set generator 2", "\uE73E", TwoTones, "Gives generator 2 the output and the level of generator 1, and this distance in frequency. It does not start a generator."); set.Margin = new Thickness(0, 8, 0, 0); set.HorizontalAlignment = HorizontalAlignment.Left;
        var card2 = UiBuild.Card("Two tones", UiBuild.Stack(UiBuild.Rows(("Distance", _f.Value("Hz", () => _distance, v => _distance = v, -1.85e9, 1.85e9, "Frequency of generator 2 above that of generator 1; minus is below it", "two tones", 9))), set, _pair), "\uE8AB").Help("two tones");
        var card3 = UiBuild.Card("Levels and frequencies", UiBuild.Stack(_ranges, _bands.Top(8)), "\uE9F5").Help("second generator"); var card4 = UiBuild.Card("Which setting is for which generator", _who, "\uE8EC").Help("tab:generator2");
        var a = new StackPanel(); var b = new StackPanel(); foreach (var (p, c) in new[] { (a, card1), (a, card2), (b, card4), (b, card3) }) { c.Margin = new Thickness(0, p.Children.Count == 0 ? 0 : 8, 0, 0); p.Children.Add(c); } var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new GridLength(2, GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(8) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(3, GridUnitType.Star) }); Grid.SetColumn(b, 2); g.Children.Add(a); g.Children.Add(b); g.Margin = new Thickness(0, 0, 8, 0); Content = UiKit.Side(g);
        _who.Set(["Setting", "Generator 1", "Generator 2"], [["Start and stop, output", "own", "own"], ["Frequency, level, external loss", "own", "own"], ["AM, DSB, SSB", "yes", "as generator 1"], ["FM, FM stereo", "yes", "no, off during FM"], ["Hopping, pulses", "yes", "no"], ["List", "yes", "no, off during a list"], ["Modulation filter, low spur mode", "yes", "no"], ["I/Q and IF connectors", "yes", "no"], ["Reference frequency, calibration", "yes", "yes"]]);
    }
    /// <summary>The settings of generator 2 for a two-tone signal with generator 1.</summary>
    public void TwoTones()
    {
        double f; try { f = Generator2Card.CheckFrequency(G.Frequency + _distance); } catch (ArgumentException e) { MainWindow.Say(e.Message, true); return; } var (lo, hi) = W.Generator2Card.Range(G.Output); double level = Math.Round(G.Level); bool fits = level >= lo - .001 && level <= hi + .001; if (!fits) level = Math.Clamp(level, Math.Ceiling(lo), Math.Floor(hi));
        if (!W.Fits(g => (g.AuxOutput, g.AuxFrequency, g.AuxLevel) = (g.Output, f, level))) return; W.ApplyGenerator(); MainWindow.Say($"Generator 2: {Eng.Neat(f, "Hz", 8)}, {Units.F(level, "0")} dBm at {G.AuxOutput}{(fits ? "" : $". The level of generator 1 is not possible: generator 2 has {Levels.Range(lo, hi)} here")}{(G.AuxOn ? "" : ". Start it with its button")}", !fits);
    }
    public double Distance { get => _distance; set { _distance = value; Refresh(); } }
    public override void Refresh()
    {
        _f.Refresh(); _mod.Text = G.IsFm ? $"Generator 1 makes {G.ModText}. Generator 2 cannot work with FM." : G.Modulation == Modulation.Off ? "None: an unmodulated carrier. When generator 1 gets AM, DSB or SSB, generator 2 has it too." : $"{G.AuxModText}: the same as generator 1{(G.Pulses || G.Hopping ? ", without its pulses and hopping" : "")}."; _mod.SetResourceReference(TextBlock.ForegroundProperty, G.IsFm ? "WarningBrush" : "TextPrimary");
        bool same = G.Output == G.AuxOutput; double d = G.AuxFrequency - G.Frequency; _pair.Text = same ? $"Now: both at {UnitPage.Label(G.Output)}, {Eng.Neat(Math.Abs(d), "Hz", 7)} apart. The signals are added in the unit; no combiner is needed." : $"Now: generator 1 at {UnitPage.Label(G.Output)}, generator 2 at {UnitPage.Label(G.AuxOutput)}. For example the second one as the oscillator of a mixer.";
        (string, string)[] con = [("RF3", "Highest level"), ("RF2", "Not above −14 dBm"), ("RF1", "Not together with generator 1 at RF 3 OUT")]; _ranges.Set(["Output", G.Lower > 0 || G.AuxLoss != 0 ? "Level now" : "Level", "Remark"], [.. con.Select(c => { var (lo, hi) = W.Generator2Card.Range(c.Item1); return new[] { UnitPage.Label(c.Item1), Levels.Range(lo, hi), c.Item1 == "RF3" && G.Output == "RF1" ? "Not together with generator 1 at RF 1" : c.Item2 }; })], [.. con.Select(c => c.Item1 == G.AuxOutput ? "AccentBrush" : null)]);
        _bands.Set(["Frequencies", "Steps"], [.. Cmu.AuxBands.Select(b => new[] { $"{b.Lo / 1e6:0} to {b.Hi / 1e6:0} MHz", "2.5 kHz; the level in steps of 1 dB" })], [.. Cmu.AuxBands.Select(b => G.AuxFrequency >= b.Lo && G.AuxFrequency <= b.Hi ? "AccentBrush" : null)]);
    }
    public override void Show() { }
    public override TileData[] Results() { var (f, u) = SpectrumPage.Split(G.AuxFrequency, 10); var (l, lu) = Levels.Split(G.AuxLevel, LevelUnit.Dbm); bool on = G.AuxOn && W.Connected; double d = G.AuxFrequency - G.Frequency; var (df, du) = SpectrumPage.Split(d, 8); return [new("Generator 2", on ? "On" : "Off", "", G.AuxModText, on ? "OnBrush" : "TextPrimary", "second generator"), new("Frequency", f, u, "", Help: "second generator"), new("Level", l, lu, $"{G.AuxOutput}; {Levels.Text(G.AuxLevel, LevelUnit.Volt)}, {Levels.Text(G.AuxLevel, LevelUnit.Watt)}", Help: "second generator"), new("From generator 1", df.Replace('-', '−'), du, $"{Units.F(G.AuxLevel - G.Level, "0.##")} dB in level", Help: "two tones")]; }
}
