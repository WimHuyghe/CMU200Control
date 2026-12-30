// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Windows.Controls;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.App.Model;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>The spectrum below 10 MHz, which the program makes from I/Q records.</summary>
public static partial class SelfTest
{
    private static async Task Low(MainWindow w, bool real)
    {
        var u = w.Ui; string Hz(double f) => Eng.Neat(f, "Hz", 5); double Mean(double lo, double hi) => 10 * Math.Log10(w.Data.X.Zip(w.Data.Y).Where(p => p.First > lo && p.First < hi).Average(p => Math.Pow(10, p.Second / 10)));
        async Task<double> Rate() { w.Run(true); await Task.Delay(1500); int n = w.Data.History.Count; var t = System.Diagnostics.Stopwatch.StartNew(); await Task.Delay(3000); double r = (w.Data.History.Count - n) / t.Elapsed.TotalSeconds; w.Run(false); await Wait(() => !w.Running); return r; }
        string Points() => string.Join(" ", All<TextBlock>(w).Select(b => b.Text).Where(s => s.Contains("for one spectrum")));
        if (real)
        {
            // only when something outside of this program changes the level of a signal at the input by 20 dB or more every few seconds
            if (Environment.GetEnvironmentVariable("CMU200_CHANGES") is { Length: > 0 } where) await Part("A changing signal and statistics with the unit", async () =>
            {
                w.GeneratorOn(false); w.Generator2On(false); w.Tab = 0; var was = u.Sweep.Copy(); var (input, auto, persist, last) = (u.Input.Connector, u.Input.AutoLevel, u.Persistence, u.Averages); (u.Persistence, u.Averages, u.Sweep.AutoRbw, u.Sweep.AutoDetector, u.Input.AutoLevel) = (true, 0, true, true, true);
                foreach (string c in where.Split('+')) foreach (var (a, b) in new[] { (100e3, 2.7e9), (10e6, 2.7e9) })
                {
                    u.Input.Connector = c; u.Sweep.Set(a, b); w.RefreshAll(); w.Changed(); w.Data.ResetStatistics(); w.Run(true); await Wait(() => w.Data.Stats.Count >= 2 && w.Data.X.Length > 0 && w.Data.X[0] == a, 15000); int n = Math.Min(w.Data.Persistence.Traces, w.Data.Stats.Count), from = n, changes = 0; bool lost = false; var seen = new SortedSet<double>(); double level = w.Data.Spectrum!.Level, high = -200, low = 200; var t = System.Diagnostics.Stopwatch.StartNew();
                    while (t.ElapsedMilliseconds < 32000) { int k = Math.Min(w.Data.Persistence.Traces, w.Data.Stats.Count); if (k < n) lost = true; n = k; double l = w.Data.Spectrum!.Level; if (l != level) { changes++; level = l; } seen.Add(l); if (w.Data.Ready == 1 && w.Data.Y.Length > 0) { double top = w.Data.Y.Max(); high = Math.Max(high, top); low = Math.Min(low, top); } await Task.Delay(15); }
                    w.Run(false); await Wait(() => !w.Running); Check($"{c}, {Hz(a)} to {Hz(b)}: the level setting follows and nothing is cleared", !lost && changes >= 2 && n > from + 4 && w.Data.Stats.Max!.Max() >= high - .01, $"{from} to {n} spectra, {changes} changes between {string.Join(", ", seen.Select(q => F(q, "0")))} dBm; highest level of a spectrum {F(low)} to {F(high)} dBm, maximum {F(w.Data.Stats.Max!.Max())} dBm");
                }
                (u.Input.Connector, u.Input.AutoLevel, u.Persistence, u.Averages, u.Sweep) = (input, auto, persist, last, was); w.Changed(); w.RefreshAll();
            });
            await Part("Level setting and statistics with the unit", async () =>
            {
                // only receiving: the level setting is changed by hand, as the automatic level does it with a signal
                w.GeneratorOn(false); w.Generator2On(false); w.Tab = 0; var was = u.Sweep.Copy(); var (input, level, auto, persist, last) = (u.Input.Connector, u.Input.Level, u.Input.AutoLevel, u.Persistence, u.Averages); (u.Persistence, u.Averages, u.Sweep.AutoRbw, u.Sweep.AutoDetector, u.Input.AutoLevel) = (true, 0, true, true, false);
                foreach (var (c, a, b, one, two) in new[] { ("RF2", 100e3, 2.7e9, -20.0, 5.0), ("RF4", 10e6, 2.7e9, -40, -10), ("RF4", 100e3, 10e6, -40, -5) })
                {
                    (u.Input.Connector, u.Input.Level) = (c, one); u.Sweep.Set(a, b); if (b < 1e8) (u.Sweep.AutoRbw, u.Sweep.Rbw) = (false, 1e3); w.RefreshAll(); w.Changed(); w.Data.ResetStatistics(); w.Run(true); await Wait(() => w.Data.Stats.Count >= 2 && w.Data.Spectrum?.Level == one, 15000); int n = w.Data.Persistence.Traces, from = n; bool lost = false; var seen = new SortedSet<double>();
                    foreach (double l in new[] { two, one }) { u.Input.Level = l; w.Changed(); int then = n; var t = System.Diagnostics.Stopwatch.StartNew(); while (t.ElapsedMilliseconds < 12000 && !(n >= then + 2 && w.Data.Spectrum!.Level == l && w.Data.Ready == 1)) { int k = Math.Min(w.Data.Persistence.Traces, w.Data.Stats.Count); if (k < n) lost = true; n = k; seen.Add(w.Data.Spectrum!.Level); await Task.Delay(15); } }
                    w.Run(false); await Wait(() => !w.Running); Check($"{c}, {Hz(a)} to {Hz(b)}: nothing is cleared", !lost && n >= from + 4 && seen.Contains(two), $"{from} to {n} spectra, level settings {string.Join(", ", seen.Select(q => F(q, "0")))} dBm");
                }
                (u.Input.Connector, u.Input.Level, u.Input.AutoLevel, u.Persistence, u.Averages, u.Sweep) = (input, level, auto, persist, last, was); w.Changed(); w.RefreshAll();
            });
            await Part("From 100 kHz with the unit", async () =>
            {
                // only receiving: the generators stay off
                w.GeneratorOn(false); w.Generator2On(false); w.Tab = 0; var was = u.Sweep.Copy(); string input = u.Input.Connector; void Lines(string what) { var d = w.Data.Spectrum!; double floor = SpectrumAnalysis.Floor(d.Y); var l = SpectrumAnalysis.Peaks(d.X, d.Y, 6, floor + 12, 12); Note($"{what}: {Points()}; RBW {Hz(d.Rbw)}, {d.Detector}, level setting {F(d.Level)} dBm, {d.State}, floor {F(floor, "0.0")}, highest {F(d.Y.Max(), "0.0")} dBm; lines: {string.Join(", ", l.Select(p => $"{Hz(p.X)} {F(p.Y, "0")}"))}"); }
                foreach (var (a, b, rbw) in new[] { (100e3, 10e6, 0.0), (100e3, 10e6, 1e3), (100e3, 10e6, 1e4), (150e3, 30e6, 9e3), (100e3, 2.7e9, 0), (7e6, 7.2e6, 0), (1e6, 1.01e6, 20) })
                {
                    u.Sweep.Set(a, b); (u.Sweep.AutoRbw, u.Sweep.Rbw) = (rbw == 0, rbw > 0 ? rbw : u.Sweep.Rbw); w.RefreshAll(); w.Changed(); await Once(w, () => w.Data.Spectrum, 20000); var t = System.Diagnostics.Stopwatch.StartNew(); await Once(w, () => w.Data.Spectrum, 20000); var d = w.Data.Spectrum!; Check($"{Hz(a)} to {Hz(b)}, {(rbw > 0 ? Hz(rbw) : "automatic")}", d.X[0] == a && Math.Abs(d.X[^1] - b) < 2 && d.Y.All(double.IsFinite) && !d.State.HasFlag(InputState.Overload), $"{t.ElapsedMilliseconds} ms, expected {F(1000 * u.Sweep.Seconds, "0")} ms"); Lines("  "); if (a == 100e3 && rbw is 0 or 1e4) await Look(w, $"pic_unit_low_{b / 1e6:0}_{rbw:0}");
                }
                u.Sweep.Set(5e6, 60e6); (u.Sweep.AutoRbw, u.Sweep.Rbw, u.Sweep.AutoDetector, u.Sweep.Detector) = (false, 1e4, false, Detector.Rms); w.Changed(); await Once(w, () => w.Data.Spectrum, 20000); double below = Mean(7e6, 9.8e6), above = Mean(10.3e6, 13e6); Check("the noise is the same on both sides of 10 MHz", Math.Abs(below - above) < 2, $"{F(below, "0.0")} and {F(above, "0.0")} dBm in 10 kHz; the table says {F(ReceiverNoise.Density(input) + 40.3, "0.0")}");
                (u.Sweep.AutoRbw, u.Sweep.AutoDetector) = (true, true); u.Sweep.Set(100e3, 10e6); w.Changed(); double r = await Rate(); Check("spectra per second, 100 kHz to 10 MHz", r > 2, F(r, "0.0")); u.Sweep.Set(7e6, 7.2e6); w.Changed(); r = await Rate(); Check("spectra per second, 7.0 to 7.2 MHz", r > 5, F(r, "0.0")); u.Sweep.Set(100e6, 200e6); w.Changed(); r = await Rate(); Check("and above 10 MHz as before", r > 10, F(r, "0.0")); u.Sweep = was; w.Changed(); w.RefreshAll();
            });
            return;
        }
        await Part("Statistics at another level setting", async () =>
        {
            // a spectrum that is drawn part by part, while the automatic level goes up and down: nothing of the statistics may get lost
            Connected(w, SimDut.Cable); w.Tab = 0; (u.Persistence, u.ShowMax, u.Averages, u.Sweep.AutoRbw, u.Sweep.AutoDetector) = (true, true, 0, true, true); (u.Generator.Frequency, u.Generator.Level, u.Generator.Modulation) = (900e6, -30, Modulation.Off); w.ApplyGenerator(); w.GeneratorOn(true);
            foreach (var (a, b) in new[] { (10e6, 2.7e9), (100e3, 2.7e9) })
            {
                u.Generator.Level = -30; w.ApplyGenerator(); u.Sweep.Set(a, b); w.NewPages(); w.Changed(); w.Data.ResetStatistics(); w.Run(true); await Wait(() => w.Data.Stats.Count >= 3, 15000); double low = w.Data.Spectrum!.Level; int least = w.Data.Persistence.Traces, n = least; bool lost = false; var levels = new SortedSet<double> { low };
                async Task Go(double dbm, Func<bool> done) { u.Generator.Level = dbm; w.ApplyGenerator(); var t = System.Diagnostics.Stopwatch.StartNew(); while (t.ElapsedMilliseconds < 20000 && !done()) { int k = Math.Min(w.Data.Persistence.Traces, w.Data.Stats.Count); if (k < n) lost = true; n = k; levels.Add(w.Data.Spectrum!.Level); await Task.Delay(20); } }
                await Go(5, () => w.Data.PlannedStop is double.NaN && w.Data.Ready == 1 && w.Data.Spectrum!.Level > low + 5 && n > least + 2); double up = w.Data.Spectrum!.Level; int then = n; await Go(-30, () => w.Data.PlannedStop is double.NaN && w.Data.Ready == 1 && w.Data.Spectrum!.Level < up - 5 && n > then + 2); w.Run(false); await Wait(() => !w.Running);
                Check($"nothing is cleared, {Eng.Neat(a, "Hz", 3)} to {Eng.Neat(b, "Hz", 3)}", !lost && up > low + 5 && n > then && w.Data.Stats.Max!.Max() > -5, $"{n} spectra, level settings {string.Join(", ", levels.Select(q => F(q, "0")))} dBm, maximum {F(w.Data.Stats.Max!.Max())} dBm");
            }
            u.Sweep.Rbw = 1e5; u.Sweep.Set(100e6, 200e6); w.Changed(); await Once(w, () => w.Data.Spectrum); await Once(w, () => w.Data.Spectrum); Check("another span clears them", w.Data.Persistence.Traces <= 2 && w.Data.Stats.Count <= 2, $"{w.Data.Persistence.Traces}");
            w.GeneratorOn(false); (u.Persistence, u.ShowMax, u.Generator.Frequency, u.Generator.Level) = (false, false, 1e9, -30); w.ApplyGenerator(); u.Sweep.Set(990e6, 1010e6); w.NewPages(); w.Changed(); w.RefreshAll();
        });
        await Part("From 100 kHz", async () =>
        {
            Connected(w, SimDut.Antenna); w.GeneratorOn(false); w.Tab = 0; w.NewPages(); u.Limits.Clear(); (u.Sweep.AutoRbw, u.Sweep.AutoDetector, u.Threshold, u.Excursion) = (true, true, -200, 6); var p = w.View<SpectrumPage>(0); w.RefreshAll(); await Task.Delay(300);
            var start = All<ValueBox>((System.Windows.FrameworkElement)w.Content).First(b => b.IsVisible && b.About.StartsWith("First frequency")); start.Focus(); start.Text = "20 kHz"; await RealKey(w, System.Windows.Input.Key.Enter); Check("20 kHz is not possible", MainWindow.LastMessage.Contains("100 kHz"), MainWindow.LastMessage); start.Text = "150 kHz"; await RealKey(w, System.Windows.Input.Key.Enter); Check("the field takes 150 kHz", u.Sweep.Start == 150e3, Hz(u.Sweep.Start)); u.Sweep.Set(100e3, 30e6); w.Changed(); w.RefreshAll(); await Once(w, () => w.Data.Spectrum); var d = w.Data.Spectrum!; Check("the spectrum starts at 100 kHz", d.X[0] == 100e3 && d.X[^1] == 30e6 && d.Y.All(double.IsFinite), Points()); double On(double f) => w.Data.X.Zip(w.Data.Y).Where(q => Math.Abs(q.First - f) < 1e5).Max(q => q.Second);
            Check("stations below 10 MHz", On(6.155e6) is > -78 and < -53 /* a short record sees one moment of the modulation */ && On(621e3) is > -70 and < -46 && On(4.8e6) < -80, $"{F(On(621e3))}, {F(On(6.155e6))}, noise {F(On(4.8e6))} dBm"); u.LogX = true; w.NewPages(); p = w.View<SpectrumPage>(0); w.RefreshAll(); await Task.Delay(300); await Look(w, "pic_low"); u.LogX = false; w.NewPages(); p = w.View<SpectrumPage>(0);
            string[] Of() { var c = All<ComboBox>(w).First(q => q.IsVisible && $"{q.ToolTip}".StartsWith("Resolution bandwidth")); return [.. c.Items.Cast<object>().Select(q => $"{q}")]; } var l = Of(); Check("9 kHz for emissions, and nothing below what is possible", l.Any(q => q.StartsWith("9 kHz")) && !l.Any(q => q.StartsWith("100 Hz")), string.Join(" | ", l)); u.Sweep.Set(7e6, 7.01e6); w.RefreshAll(); l = Of(); Check("the narrowest filter there is 20 Hz", l.Any(q => q.StartsWith("20 Hz")) && !l.Any(q => q.StartsWith("10 Hz"))); u.Sweep.Set(100e6, 101e6); w.RefreshAll(); Check("no 9 kHz above 30 MHz", !Of().Any(q => q.StartsWith("9 kHz")));
            p.Widen(LowRange.Widest); Check("the full span", u.Sweep.Start == 100e3 && u.Sweep.Stop == 2.7e9); w.Changed(); w.RefreshAll(); await Once(w, () => w.Data.Spectrum, 20000); Check("records and sweeps in one spectrum", w.Data.X[0] == 100e3 && Math.Abs(w.Data.X[^1] - 2.7e9) < 2 && Points().Contains("below 10 MHz and 5 sweeps") && w.Data.Y.All(double.IsFinite), Points()); var step = w.Data.X.Zip(w.Data.X.Skip(1)).Select(q => q.Second - q.First).ToArray(); Check("all points at equal distances", step.Max() / step.Min() < 1.0001); await Look(w, "pic_low_full"); p.Widen(2.69e9); Check("10 MHz to 2.7 GHz is in the list too", u.Sweep.Start == 10e6 && u.Sweep.Stop == 2.7e9);
            u.Sweep.Set(100e3, 1.1e6); p.Half(-1); Check("the lower end is told", u.Sweep.Start == 100e3 && MainWindow.LastMessage.Contains("lower end"), MainWindow.LastMessage); p.Tune(150e3, 1e6); Check("a center near the end makes the span smaller", u.Sweep.Start == 100e3 && u.Sweep.Stop == 200e3); u.Sweep.Set(100e3, 10e6); w.Changed(); w.RefreshAll(); int n = w.Data.History.Count; double r = await Rate(); Check("it goes on by itself, and the page Time gets every spectrum", r > 1 && w.Data.History.Count > n, $"{F(r)} per second");
            // limits of a LISN
            u.RangeTables = RangeTable.Examples(); var t = u.RangeTables.Single(q => q.Name.StartsWith("Mains")); Check("the limits of a LISN", p.AddLimits(t), MainWindow.LastMessage); p.FitTo(t); Check("the spectrum fits them", u.Sweep.Start == 150e3 && u.Sweep.Stop == 30e6 && u.Sweep.UsedRbw == 9e3 && u.Sweep.UsedDetector == Detector.Peak, $"{Hz(u.Sweep.Start)} to {Hz(u.Sweep.Stop)}, {Hz(u.Sweep.UsedRbw)}, {u.Sweep.UsedDetector}"); await Task.Delay(300); w.RefreshAll(); await Once(w, () => w.Data.Spectrum); Check("limit at 150 kHz, 1 MHz and 10 MHz", new[] { (150e3, 66), (1e6, 56), (10e6, 60) }.All(q => u.Limits.Any(m => Math.Abs(m.At(q.Item1) - (q.Item2 - 106.99)) < .02)), string.Join("; ", u.Limits.Select(m => $"{m.Name}: {F(m.At(150e3))}, {F(m.At(1e6))}, {F(m.At(1e7))}"))); u.LogX = true; w.NewPages(); p = w.View<SpectrumPage>(0); w.RefreshAll(); await Task.Delay(300); await Look(w, "pic_low_lisn"); u.LogX = false; u.Limits.Clear();
            // a transmitter for the short wave
            Connected(w, SimDut.Cable); (u.Generator.Frequency, u.Generator.Level, u.Generator.Modulation) = (7.05e6, 0, Modulation.Off); w.ApplyGenerator(); w.GeneratorOn(true); (u.Sweep.AutoRbw, u.Sweep.AutoDetector) = (true, true); u.Sweep.Set(100e3, 100e6); w.NewPages(); p = w.View<SpectrumPage>(0); w.Changed(); await Once(w, () => w.Data.Spectrum); u.HarmonicCount = 4; await p.MeasureHarmonics(); Check("harmonics of 7.05 MHz", p.HarmonicList.Count >= 3 && Math.Abs(p.HarmonicList[0].Frequency - 7.05e6) < 300, string.Join(", ", p.HarmonicList.Select(q => $"{F(q.Frequency / 1e6)} MHz {F(q.Dbc)} dBc")));
            w.GeneratorOn(false); (u.Generator.Frequency, u.Generator.Level) = (1e9, -30); w.ApplyGenerator(); u.Sweep.Set(990e6, 1010e6); u.Sweep.Rbw = 1e5; w.NewPages(); w.Changed(); w.RefreshAll();
        });
    }
}
