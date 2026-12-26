// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Model;

/// <summary>What is shown at every choice of an RF connector: its range and the highest power, for the connected unit with its options.</summary>
public static class RfConnectors
{
    public static readonly string[] In = ["RF1", "RF2", "RF4"], Out = ["RF1", "RF2", "RF3"];
    private static ConnectorRange? Find(CmuInfo? i, string c, bool input) => i?.Connectors.Find(q => q.IsInput == input && q.Name == c);
    /// <summary>The levels that an input can measure, up to the highest power that it can stand.</summary>
    public static (double Lo, double Hi) Measures(CmuInfo? i, string c) { var r = Find(i, c, true); double most = RfLimits.Highest(c, i); return (r?.Lo ?? c switch { "RF1" => -40, "RF4" => -77, _ => -54 }, Math.Min(r?.Hi ?? most, most)); }
    /// <summary>The levels that generator 1 can give at an output, without modulation and external loss.</summary>
    public static (double Lo, double Hi) Gives(CmuInfo? i, string c) { var r = Find(i, c, false); return (r?.Lo ?? (c == "RF3" ? -90 : -137), r?.Hi ?? c switch { "RF1" => -27, "RF2" => -10, _ => 13 }); }
    private static string Up(double dbm) => $"up to {(dbm > 0 ? "+" : "")}{Controls.Units.F(dbm, "0.#")} dBm";

    // ------------------------------------------------------------------ the lists
    public static List<(string, string, string)> Inputs(CmuInfo? i) => [.. In.Select(c => (c, UnitPage.Label(c), RfLimits.Short(c, i)))];
    public static List<(string, string, string)> Outputs(CmuInfo? i) => [.. Out.Select(c => (c, UnitPage.Label(c), Up(Gives(i, c).Hi)))];
    public static List<(string, string, string)> Outputs(Func<string, (double Lo, double Hi)> range) => [.. Out.Select(c => (c, UnitPage.Label(c), Up(range(c).Hi)[6..]))]; // the card is narrow: without "up to"
    public static string InputTip(CmuInfo? i, string first) => $"{first} {(RfLimits.Known(i) ? "This unit" : "Not connected: the options are not known")}:\n" + string.Join("\n", In.Select(c => $"{UnitPage.Label(c)}: {Levels.Range(Measures(i, c).Lo, Measures(i, c).Hi)}. Highest power {RfLimits.Text(c, i)}."));
    public static string OutputTip(CmuInfo? i, string first, Func<string, (double Lo, double Hi)>? range = null) => $"{first} {(RfLimits.Known(i) ? "This unit" : "Not connected: the options are not known")}:\n" + string.Join("\n", Out.Select(c => $"{UnitPage.Label(c)}: {Levels.Range((range ?? (q => Gives(i, q)))(c).Lo, (range ?? (q => Gives(i, q)))(c).Hi)}. {FromOutside(c, i)}."));

    // ------------------------------------------------------------------ the lines below a choice
    public static string Measured(CmuInfo? i, string c) => $"Measures {Levels.Range(Measures(i, c).Lo, Measures(i, c).Hi)}.";
    public static string Highest(CmuInfo? i, string c) => $"Highest power: {RfLimits.Text(c, i)}";
    /// <summary>What may come in at an output.</summary>
    public static string FromOutside(string c, CmuInfo? i) => c == "RF3" ? "Only an output: never connect a signal here" : $"A signal from outside: at most {RfLimits.Power(c, i)}";
}

/// <summary>A line with a warning sign: the highest power at a connector.</summary>
public sealed class PowerNote : DockPanel
{
    private readonly TextBlock _t = UiKit.Colored("", "TextPrimary", 12.5, true);
    public PowerNote(double top = 3)
    {
        Margin = new Thickness(0, top, 0, 0); var s = new TextBlock { Text = "\uE7BA", FontSize = 12.5, Margin = new Thickness(0, 2, 6, 0), VerticalAlignment = VerticalAlignment.Top }; s.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont"); s.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush"); SetDock(s, Dock.Left); Children.Add(s); Children.Add(_t);
    }
    public string Text { get => _t.Text; set { if (_t.Text != value) _t.Text = value; Visibility = value.Length > 0 ? Visibility.Visible : Visibility.Collapsed; } }
}
