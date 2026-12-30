// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;

namespace Cmu200.App.Pages;

/// <summary>The memory of the page Signal: the box with the strip of all records under the plots, and the card with its length. The box can be made higher or lower, and can have its own window.</summary>
public sealed class SignalKept
{
    public static readonly double[] Times = [10, 20, 30, 60, 120, 300, 600, 1200, 1800]; private readonly MainWindow _w; private readonly Fields _f; private readonly TextBlock _count = UiKit.Colored("", "TextSecondary", 12.5); private int _over = -1; private bool _small;
    public PlotBox Bar { get; } public Border Card { get; } public RecordStrip Strip { get; } = new(); private SignalMemory M => _w.Data.Memory; private UiState Ui => _w.Ui; public IReadOnlyList<Button> Buttons { get; } public void Refresh() => _f.Refresh();
    public SignalKept(MainWindow w)
    {
        _w = w; Button B(string glyph, string tip, Action a) => UiKit.IconButton(glyph, tip, a).Help("signal memory"); Buttons = [B("\uE892", "The oldest record (Home)", () => Go(0)), B("\uE76B", "Previous record (Ctrl + left arrow key; with Shift too: 10 records)", () => Step(-1)), B("\uE76C", "Next record (Ctrl + right arrow key; with Shift too: 10 records)", () => Step(1)), B("\uE893", "Back to the newest record (End)", () => Go(int.MaxValue))];
        Strip.ToolTip = "The records of the memory, the newest one at the right: each column is the spectrum of one record in colors, the highest frequency at the top.\nClick or drag: shows that record in all plots. While a measurement runs, this stops it.\nMouse wheel: one record back or further."; Strip.Help("signal memory"); Strip.Picked += Go; Strip.Stepped += Step; Strip.Over += i => { _over = i; Texts(); };
        Bar = new PlotBox("Records", "signal memory", Strip, [.. Buttons, PlotTools.Export("Records", Csv, () => PlotTools.Picture(Strip))]);
        _f = new(() => { M.Forget(Ui.SignalMemory); w.SaveSoon(); w.Touch(); }); var clear = UiKit.IconButton("\uE74D", "Clear the memory", () => { M.Clear(); w.Touch(); }).Help("signal memory"); _count.Margin = new Thickness(0, 6, 0, 0); _count.TextWrapping = TextWrapping.Wrap;
        Card = UiBuild.Card("Memory", UiBuild.Stack(UiBuild.Rows(("Time window", _f.List(() => [(0.0, "Off", ""), .. Times.Append(Ui.SignalMemory).Where(t => t > 0).Distinct().Order().Select(t => (t, Length(t), About(t)))], () => Ui.SignalMemory, v => Ui.SignalMemory = v, "How many seconds of records stay in memory, to look at them again after Stop: in the strip under the plots, or with Ctrl and the arrow keys. Older ones are removed.\nIn gray: about how many records that are with the present settings. A record of 8192 samples needs 64 kB.", "signal memory"))), _count), "\uE81C", clear).Help("signal memory");
    }
    private static string Length(double s) => s < 60 ? $"{s:0} s" : $"{s / 60:0.#} min";
    /// <summary>Time from one record to the next one: measured with the records that have the present settings, or the usual time of the unit. A pause between two of them does not count.</summary>
    private double Every
    {
        get
        {
            var l = M.All; double rate = Ui.Signal.IqFilter.SampleRate; var t = new List<double>(); if (!Ui.OnlySignals) for (int i = l.Count - 1; i > 0 && t.Count < 20 && l[i].Samples == Ui.Signal.Samples && l[i - 1].Samples == Ui.Signal.Samples && Math.Abs(l[i].SampleRate / rate - 1) < .01; i--) t.Add((l[i].Time - l[i - 1].Time).TotalSeconds);
            t.Sort(); return t.Count > 3 && t[t.Count / 2] > 0 ? t[t.Count / 2] : Usual(Ui.Signal.Samples);
        }
    }
    /// <summary>The time (s) that the unit needs to measure and to send a record over GPIB, as measured: 36 ms for 512 samples, 73 ms for 2048, 235 ms for 8192 and 920 ms for 32768. Half of it is its own work, the other half is the transfer.</summary>
    public static double Usual(int samples) => .02 + 27.5e-6 * samples;
    /// <summary>The gray number of the chosen time.</summary>
    public string Estimate => About(Ui.SignalMemory);
    private string About(double s) { double n = s / Every, p = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(Math.Max(1, n))) - 1)); n = Math.Max(1, Math.Round(n / p) * p); double mb = n * (8.0 * Ui.Signal.Samples + 4 * KeptRecord.Rows + 300) / 1048576, most = SignalMemory.Most / 1048576.0; return mb > most ? $"full at ≈ {n * most / mb:0}" : $"≈ {n:0} records"; }
    /// <summary>Shows a record of the memory in all plots; the last one = the newest again. A measurement that runs is stopped.</summary>
    public void Go(int i) { if (M.All.Count == 0) return; if (_w.Running) _w.Run(false); _w.Data.ShowKept(i); _w.Touch(); _w.TouchResults(); Show(); }
    public void Step(int n) { if (M.All.Count > 0) Go(Math.Max(0, M.Index + n)); }
    public bool Key(KeyEventArgs e)
    {
        if (M.All.Count == 0 || Ui.SignalMemory <= 0) return false; bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control); int n = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1; switch (e.Key) { case System.Windows.Input.Key.Left when ctrl: Step(-n); return true; case System.Windows.Input.Key.Right when ctrl: Step(n); return true; case System.Windows.Input.Key.Home: Go(0); return true; case System.Windows.Input.Key.End: Go(int.MaxValue); return true; default: return false; }
    }
    /// <summary>In a very low window the plots need all the room.</summary>
    public void Fit(double height) { bool small = height is > 0 and < 380; if (small == _small) return; _small = small; Show(); }
    /// <summary>The box came or went: the page gives it its room.</summary>
    public event Action? Placed; private string _about = ""; private long _told;
    public void Show()
    {
        bool on = Ui.SignalMemory > 0 && !_small; if ((Bar.Visibility == Visibility.Visible) != on) { Bar.Visibility = on ? Visibility.Visible : Visibility.Collapsed; Placed?.Invoke(); } if (Ui.SignalMemory <= 0 && Bar.IsOutside) Bar.Dock();
        // the gray numbers of the time window follow the real speed of the records
        string about = About(Ui.SignalMemory); if (about != _about && Environment.TickCount64 - _told > 900) { (_about, _told) = (about, Environment.TickCount64); _f.Refresh(); } var l = M.All; if (on || Bar.IsOutside) Strip.Set(l, M.Chosen == null ? -1 : M.Index, Ui.Colors); for (int i = 0; i < 4; i++) Buttons[i].IsEnabled = l.Count > 1 && (i < 2 ? M.Index > 0 : M.Chosen != null); Texts();
        _count.Text = Ui.SignalMemory <= 0 ? "No records are kept." : l.Count == 0 ? "" : $"{l.Count} record{(l.Count == 1 ? "" : "s")}, {Eng.Duration((l[^1].Time - l[0].Time).TotalSeconds)}, {M.Bytes / 1048576.0:0.0} MB{(M.Full ? ". The memory is full: fewer samples or a shorter time" : "")}"; _count.Visibility = _count.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    private void Texts()
    {
        var l = M.All; int i = _over >= 0 && _over < l.Count ? _over : M.Index; if (i < 0 || i >= l.Count) { Bar.Sub = "none yet"; return; } var k = l[i]; double ago = (l[^1].Time - k.Time).TotalSeconds; Bar.Sub = $"Record {i + 1} of {l.Count}   •   {k.Time:HH:mm:ss.fff}{(i == l.Count - 1 ? ", newest" : $", −{Eng.Duration(ago)}")}   •   {Levels.Text(k.Average, Ui.Unit)}, {k.Kind}";
    }
    /// <summary>The text above the strip, for the self test.</summary>
    public string Words => Bar.Sub;
    /// <summary>One line for each record.</summary>
    public string Csv() { static string N(double v) => v.ToString("0.#########E+00", System.Globalization.CultureInfo.InvariantCulture); return M.All.Count == 0 ? "" : "Record,Time,Center (Hz),Sample rate (Hz),Samples,Average (dBm),Peak (dBm),Kind\r\n" + string.Concat(M.All.Select((k, i) => $"{i + 1},{k.Time:yyyy-MM-dd HH:mm:ss.fff},{N(k.Center)},{N(k.SampleRate)},{k.Samples},{N(k.Average)},{N(k.Peak)},{k.Kind.Replace(',', ' ')}\r\n")); }
}
