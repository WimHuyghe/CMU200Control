// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Pages;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>How the limits of a range table must be read: what every unit means, how a limit gets its height in the plot, and what the unit can and cannot do for EMI work. With a small converter between the units.</summary>
public sealed class LimitsReading
{
    private static LimitsReading? _open; public static LimitsReading? Now => _open; private readonly MainWindow _w; private readonly TextBlock _own = UiKit.Rich("", 13), _result = UiKit.Rich("", 13); private readonly Fields _f; public Window Window { get; }
    /// <summary>The value to convert, its unit, the distance (m) and the antenna factor (dB/m).</summary>
    public double Value { get; private set; } = 40; public LimitKind Kind { get; private set; } = LimitKind.Field; public double Distance { get; private set; } = 3; public double Factor { get; private set; }
    public string Result { get; private set; } = ""; public string Example => string.Concat(_own.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text));
    private LimitsReading(MainWindow w, Window owner)
    {
        _w = w; const string help = "reading limits"; _f = new(Look); var s = new StackPanel(); TextBlock Head(string t) { var h = new TextBlock { Text = t, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, s.Children.Count == 0 ? 0 : 16, 0, 5) }; h.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); return h; } void Lines(params string[] l) { foreach (string t in l) { var d = new DockPanel { Margin = new Thickness(0, 0, 0, 5) }; var dot = UiKit.Colored("•", "TextSecondary", 13); dot.Margin = new Thickness(2, 0, 8, 0); dot.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(dot, Dock.Left); d.Children.Add(dot); d.Children.Add(UiKit.Rich(t, 13)); s.Children.Add(d); } }
        // ------------------------------------------------------------ the units
        s.Children.Add(Head("What the units mean")); var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = new GridLength(260) }); int row = 0; void Row(string a, string b, string c, bool head = false) { g.RowDefinitions.Add(new() { Height = GridLength.Auto }); int k = 0; foreach (string t in new[] { a, b, c }) { var q = UiKit.Rich(k == 0 || head ? $"**{t}**" : t, 13, head); q.Margin = new Thickness(0, 2, 16, 3); Grid.SetRow(q, row); Grid.SetColumn(q, k++); g.Children.Add(q); } row++; }
        Row("Limits in", "Meaning", "Height in the plot (dBm)", true); Row("dBm", "Power at the connector: the device is connected with a cable", "the limit itself"); Row("dBc", "So far below the carrier", "limit + level of the carrier"); Row("dBµV", "Voltage at the input, for example from a LISN", "limit − 107"); Row("dBµV/m", "Field strength at a distance, received with an antenna", "limit − antenna factor − 107"); Row("dBm e.r.p., e.i.r.p.", "Power that the device radiates, received with an antenna. E.r.p. is 2.15 dB lower than e.i.r.p.", "limit − loss of the way through the air + gain of the antenna"); s.Children.Add(g);
        s.Children.Add(UiKit.Rich("A limit in dBµV/m is never a level at the input: 40 dBµV/m is not +40 dBm (10 W), but about −75 dBm with a dipole at 100 MHz. The **antenna factor** is the difference between the field (dBµV/m) and the voltage that the antenna gives (dBµV). It is in the papers of the antenna, for every frequency.", 13).Top(6)); s.Children.Add(_own.Top(6));
        // ------------------------------------------------------------ converter
        s.Children.Add(Head("Convert a level")); var value = _f.Value("", () => Value, v => Value = v, -300, 300, "The level to convert", help, 5); var kind = _f.Combo(new[] { LimitKind.Dbm, LimitKind.Microvolt, LimitKind.Field, LimitKind.Erp, LimitKind.Eirp }.Select(k => (k, RangeTable.KindText(k))), () => Kind, v => Kind = v, "The unit of this level", help); var far = _f.Value("m", () => Distance, v => Distance = v, .1, 1000, "Distance between the device and the antenna", help, 4); var af = _f.Value("dB/m", () => Factor, v => Factor = v, -60, 100, "Antenna factor at the frequency of the level. With a cable: its loss in dB may be added here.", help, 4);
        value.Width = far.Width = 90; af.Width = 100; kind.Width = 130; TextBlock L(string t) { var l = UiKit.Colored(t, "TextSecondary", 13); l.VerticalAlignment = VerticalAlignment.Center; l.Margin = new Thickness(14, 0, 6, 0); return l; } kind.Margin = new Thickness(6, 0, 0, 0); s.Children.Add(UiBuild.Together(value, kind, L("Distance"), far, L("Antenna factor"), af)); s.Children.Add(_result.Top(6));
        // ------------------------------------------------------------ reading the result
        s.Children.Add(Head("How to read the result"));
        Lines("**Up to 1 GHz** the EMI limits are for the quasi-peak detector. The unit has none, so the peak detector is used. It hardly ever reads less: a device that stays below the line with peak will do so with quasi-peak too. A line **above** the limit is not always wrong: a pulse that comes now and then reads much less with quasi-peak.",
            "**Above 1 GHz** the limit is an average, with a filter of 1 MHz. RMS comes close to it and reads the same or a little more. The peak may be 20 dB higher.", "Keep **6 dB or more** below the limit. A test house already counts with an uncertainty of 5 to 6 dB; at home, with reflections from walls, floor and cables, 10 dB is normal.",
            "A limit belongs to one resolution bandwidth and one detector. The button **Fit the spectrum** sets them; the wizard measures every range with its own.", "Below about 50 MHz a distance of 3 m is less than half a wavelength: there the calculation for another distance is only an estimate.");
        // ------------------------------------------------------------ the unit
        s.Children.Add(Head("What the CMU 200 cannot do for EMI work"));
        Lines("It measures up to **2.7 GHz**. For a clock above 500 MHz the rules ask for more than 2.7 GHz (FCC: up to 5 GHz, and above a clock of 1 GHz up to its 5th harmonic).", "**Below 10 MHz** the unit cannot sweep: the program makes the spectrum from I/Q records and corrects the level. That is less exact than above 10 MHz, mostly below 500 kHz.", "It has **no quasi-peak and no CISPR average detector**. Up to 30 MHz the program has the right filter of 9 kHz; above that it is 100 kHz in place of 120 kHz. Pulses with a wide spectrum read 1.6 dB less with 100 kHz than with 120 kHz.",
            "It has **no preselector**: all signals of the antenna arrive at the mixer together. A strong transmitter in the neighborhood can make lines that do not exist. \"Check the lines\" in the table Peaks finds them.", $"**Noise**: at RF 2 it is about {N("RF2")} dBm in 100 kHz with the peak detector, at RF 4 IN about {N("RF4")} dBm, at RF 1 about {N("RF1")} dBm. With a dipole antenna the limits of class B at 3 m come within 6 dB of the noise of RF 2 from about 140 MHz, and disappear in it above some 370 MHz: use RF 4 IN, or a preamplifier. **RF 4 IN** stands {RfLimits.Text("RF4", w.Info)}.",
            "It looks at every frequency only for a **short moment**. Something that comes now and then is missed in one spectrum: let Max hold run for some minutes.", "There is no shielded room, turntable or antenna mast around it: radio stations are in the spectrum too, and the level depends on the direction.");
        s.Children.Add(Head("A useful check before the real test"));
        Lines("Measure with the device **switched off** and keep that curve. What is not there any more is from the device; the rest is the neighborhood.", "Same place, same cables, same antenna for every measurement. **Before and after** a change can be compared much better than one absolute value.", "Turn the device, move its cables, and use the antenna horizontal and vertical, with Max hold.", "**Near-field probes and current clamps** find the source of a line, but their levels cannot be compared with these limits.",
            "Protect the input: begin with an attenuator, and use a pulse limiter after a LISN (switching it can give pulses of many volts). Type the loss at External loss.", "A good result here is no proof: only an accredited measurement counts.");
        Window = Dialogs.Make(owner, "How to read limits", new Grid(), 800, 760, true); var body = new DockPanel(); var foot = Dialogs.Footer(Window); DockPanel.SetDock(foot, Dock.Bottom); body.Children.Add(foot); body.Children.Add(UiKit.Side(s, false, false, 12)); ((Border)Window.Content).Child = body; body.Help(help); Window.Closed += (_, _) => { if (_open == this) _open = null; }; Look();
    }
    private static string N(string connector) => Units.F(Math.Round(ReceiverNoise.Highest(connector, 1e5, Core.Instrument.Detector.Peak)), "0");
    public static void Open(MainWindow w, Window owner) { if (_open != null) { _open.Look(); _open.Window.Activate(); return; } _open = new(w, owner); _open.Window.Show(); }
    /// <summary>Converts another level (tests).</summary>
    public void Convert(double value, LimitKind kind, double distance, double factor) { (Value, Kind, Distance, Factor) = (value, kind, distance, factor); _f.Refresh(); Look(); }
    private void Look()
    {
        var t = _w.Ui.RangeNow; var r = t.Ranges.FirstOrDefault(q => q.Enabled && q.HasLimit); var (f, level) = _w.Spectrum.CarrierOf(t); string sum = r != null && t.Missing().Length == 0 && !(t.Mask && double.IsNaN(f)) ? LimitPlace.Sum(t, t.Mask ? f + r.Stop : r.Stop, r.LimitEnd, level) : ""; UiKit.SetRich(_own, sum.Length > 0 && sum.Contains('=') ? $"In your table \"{t.Name}\": {char.ToLowerInvariant(sum[0])}{sum[1..]}." : ""); _own.Visibility = _own.Inlines.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        double air = 20 * Math.Log10(Distance) - RangeTable.FieldOfPower, dbm = Kind switch { LimitKind.Dbm => Value, LimitKind.Microvolt => Value - RangeTable.Microvolts, LimitKind.Field => Value - Factor - RangeTable.Microvolts, LimitKind.Erp => Value + RangeTable.Dipole - air - Factor - RangeTable.Microvolts, _ => Value - air - Factor - RangeTable.Microvolts }, volt = dbm + RangeTable.Microvolts, field = volt + Factor, eirp = field + air; string S(double v) => Units.F(v, "0.0").Replace('-', '−'); string V(double db, string per) => Eng.Neat(Math.Pow(10, db / 20) * 1e-6, "V", 3) + per;
        Result = $"At the input: {S(dbm)} dBm = {S(volt)} dBµV = {V(volt, "")}\nField at {Eng.Neat(Distance, "m", 4)}: {S(field)} dBµV/m = {V(field, "/m")}\nRadiated, in free space: {S(eirp)} dBm e.i.r.p. = {S(eirp - RangeTable.Dipole)} dBm e.r.p."; UiKit.SetRich(_result, Result);
    }
}
