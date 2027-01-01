// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using Cmu200.App.Controls;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.App.Views;
using Cmu200.App.Wizards;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Infrastructure;

/// <summary>The tests of radios, live FM, sound of a record and the stability of an oscillator.</summary>
public static partial class SelfTest
{
    private static async Task Radio(MainWindow w, bool real)
    {
        var u = w.Ui; string Png(string n) => Path.ChangeExtension(_report, null) + "_" + n + ".png"; void Take(Guide g, string n) { g.Window.UpdateLayout(); PlotKit.SavePng(HelpShots.Render(g.Window), Png(n)); }
        // the rows of the table with the results; the file has a normal minus and commas
        IEnumerable<string[]> Cells(Guide g) { foreach (string row in Rows(g.Window)) { Note("  " + row); var c = System.Text.RegularExpressions.Regex.Matches(row, "(?:^|,)(?:\"([^\"]*)\"|([^,]*))").Select(m => m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).ToArray(); if (c.Length > 1) yield return c; } }
        // a wizard with its pages one after the other; the last page is looked at with every choice of its plot
        async Task<Dictionary<string, string>> Lead(string key, Dictionary<string, double> set, int plots, string n) { u.Wizards[key] = set; var g = Catalog.Start(w, key); g.Window.WindowState = WindowState.Normal; (g.Window.Left, g.Window.Top, g.Window.Width, g.Window.Height) = (20, 20, 1400, 860); await Task.Delay(300); Take(g, n + "_1"); for (int i = 1; i < g.Steps; i++) { g.Go(i); Check($"{key}: page {i + 1} opens", g.Step == i, MainWindow.LastMessage); if (g.Step != i) break; await g.RunPage(); await Task.Delay(200); Take(g, $"{n}_{i + 1}"); } for (int k = 1; k < plots; k++) { set["plot"] = k; g.Go(g.Steps - 2); g.Go(g.Steps - 1); await Task.Delay(200); Take(g, $"{n}_plot{k}"); } var r = new Dictionary<string, string>(); foreach (var c in Cells(g)) r[c[0]] = c[1]; g.Window.Close(); return r; }
        double First(string s) { var m = System.Text.RegularExpressions.Regex.Match(s.Replace("−", "-"), "-?[0-9]+(\\.[0-9]+)?"); return m.Success ? double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture) : double.NaN; } string Of(Dictionary<string, string> d, string k) => d.GetValueOrDefault(k, "");
        if (!real) await Part("FM transceiver", async () =>
        {
            try
            {
                var r = await Lead("transceiver", new() { ["transmit"] = SimCmu.RadioChannel }, 4, "transceiver"); Check("power of 4.8 W", Math.Abs(First(Of(r, "Transmitter: power")) - 4.8) < .4, Of(r, "Transmitter: power")); Check("frequency error 214 Hz", Math.Abs(First(Of(r, "Transmitter: frequency error")) - 214) < 8, Of(r, "Transmitter: frequency error")); Check("microphone level about 10 mV", First(Of(r, "Transmitter: microphone level")) is > 8 and < 13, Of(r, "Transmitter: microphone level")); Check("highest deviation near 4.5 kHz", First(Of(r, "Transmitter: highest deviation")) is > 4.2 and < 5.2, Of(r, "Transmitter: highest deviation"));
                Check("sensitivity −119 dBm", Math.Abs(First(Of(r, "Receiver: sensitivity")) + 119) < 2, Of(r, "Receiver: sensitivity")); Check("squelch opens at −116 dBm", Of(r, "Receiver: squelch").Contains("opens at -11"), Of(r, "Receiver: squelch")); Check("hum and noise", First(Of(r, "Transmitter: hum and noise")) is < -40 and > -70, Of(r, "Transmitter: hum and noise"));
                // too much power for the connector must stop the wizard
                u.Wizards["transceiver"] = new() { ["transmit"] = 433.5e6, ["power"] = 47, ["att"] = 10 }; var g = Catalog.Start(w, "transceiver"); g.Go(1); Check("not with 37 dBm at RF 2", g.Step == 0); g.Window.Close(); u.Wizards.Remove("transceiver");
            }
            finally { u.Wizards.Remove("transceiver"); }
        });
        if (!real) await Part("FM broadcast receiver", async () => { u.Generator.Output = "RF2"; var r = await Lead("fm receiver", [], 3, "tuner"); Check("separation 41 dB", Math.Abs(First(Of(r, "Separation at 1 kHz")) - 41) < 2.5, Of(r, "Separation at 1 kHz")); Check("pilot −52 dB", Math.Abs(First(Of(r, "Rest of the pilot tone")) + 52) < 2.5, Of(r, "Rest of the pilot tone")); Check("mono has less noise than stereo", First(Of(r, "Signal to noise, mono")) > First(Of(r, "Signal to noise, stereo")) + 5, $"{Of(r, "Signal to noise, mono")}, {Of(r, "Signal to noise, stereo")}"); Check("flat without the de-emphasis", First(Of(r, "Frequency response")) > -1.2, Of(r, "Frequency response")); u.Wizards.Remove("fm receiver"); });
        if (!real) await Part("Selectivity", async () => { u.Generator.Output = "RF2"; foreach (int method in new[] { 1, 2 }) { var clock = System.Diagnostics.Stopwatch.StartNew(); var r = await Lead("selectivity", new() { ["method"] = method, ["if"] = method == 2 ? 21.4e6 : 0 }, 2, "selectivity" + method); Note($"method {method}: {clock.Elapsed.TotalSeconds:0} s"); string near = Of(r, "Selectivity +25 kHz"); Check($"method {method}: 25 kHz, at the limit of the unit", First(near.Replace(">", "")) is > 40 and < 58, near); Check($"method {method}: blocking", First(Of(r, "Blocking +5 MHz").Replace(">", "")) > 60, Of(r, "Blocking +5 MHz")); if (method == 2) Check("the image frequency is found", First(Of(r, "Image frequency -42.8 MHz").Replace(">", "")) is > 55 and < 72, Of(r, "Image frequency -42.8 MHz")); }
            // RF 3 OUT does not go as low as the other outputs
            { u.Generator.Output = "RF3"; u.Wizards["selectivity"] = new() { ["method"] = 1 }; var g = Catalog.Start(w, "selectivity"); g.Go(1); await g.RunPage(count: 2); g.Go(2); Check("with RF 3 OUT too", g.Step == 2, MainWindow.LastMessage); g.Window.Close(); u.Generator.Output = "RF2"; } u.Wizards.Remove("selectivity"); });
        await Part("Stability", async () =>
        {
            string was = u.Input.Connector; u.Wizards["stability"] = new() { ["frequency"] = 10e6, ["seconds"] = 60 }; if (!real) u.Input.Connector = "RF2"; var g = Catalog.Start(w, "stability"); g.Window.WindowState = WindowState.Normal; (g.Window.Left, g.Window.Top, g.Window.Width, g.Window.Height) = (20, 20, 1400, 860); await Task.Delay(300); Take(g, "stability_1"); g.Go(1); if (real) { Note("needs an oscillator at the input: not measured"); g.Window.Close(); return; }
            var run = g.RunPage(); await Task.Delay(9000); Take(g, "stability_2"); w.Busy?.Stop(); await run; await Task.Delay(300); g.Go(2); Check("a stopped measurement can be used", g.Step == 2, MainWindow.LastMessage); foreach (int k in new[] { 0, 1, 2 }) { u.Wizards["stability"]["plot"] = k; g.Go(1); g.Go(2); await Task.Delay(200); Take(g, $"stability_plot{k}"); } var r = new Dictionary<string, string>(); foreach (var c in Cells(g)) r[c[0]] = c[1]; double e = First(Of(r, "Frequency error")); Check("error between −1.1 ppm and 0", Of(r, "Frequency error").Contains("ppb") && e is < 0 and > -1200, Of(r, "Frequency error")); Check("phase never lost", !r.ContainsKey("Phase lost"), Of(r, "Phase lost")); g.Window.Close(); u.Wizards.Remove("stability"); u.Input.Connector = was;
        });
        // without a radio: only whether the unit takes all commands, with the cable from RF 3 OUT and small levels
        if (real && _only.Contains("Radio commands", StringComparison.OrdinalIgnoreCase)) await Part("Radio commands", async () =>
        {
            async Task Try(string what, Func<Meters, MeasureSetup, string> a)
            {
                string r = await w.Engine.Run(m => { var s = u.Setup(); (s.Generator.Output, s.Generator.Loss, s.Generator.AuxOn, s.Generator.ListOn, s.Generator.On) = ("RF3", 0, false, false, false); (s.Input.Connector, s.Input.AutoLevel) = ("RF2", true); m.Unit.Error(); string t; var c = System.Diagnostics.Stopwatch.StartNew(); try { t = a(m, s); } catch (CmuException e) { t = "message: " + e.Message; } return $"{t} ({c.Elapsed.TotalSeconds:0.0} s)|{m.Unit.Error()}"; }); var p = r.Split('|'); Check(what, p[1].Length == 0, p[0] + (p[1].Length > 0 ? " ERROR " + p[1] : ""));
            }
            var no = CancellationToken.None; var radio = new RadioSetup { Transmit = 433.5e6, Receive = 433.5e6 }; string P(SelectivityPoint q) => $"{q.Offset:0} Hz: {q.Db:0.0} dB, more {q.More}"; string A(AudioValues q) => $"{q.Rms * 1e6:0} µV";
            foreach (string map in new[] { "MONO", "LEFT", "RIGHt" }) await Try("stereo " + map, (m, s) => { var q = m.Stereo(s, 98e6, -47, map, 1000, 67.5e3, 6750, new() { Filter = 14 }, 1, no); return A(q.Left) + ", " + A(q.Right); }); await Try("only the pilot tone", (m, s) => { var q = m.Stereo(s, 98e6, -47, "MONO", 1000, 0, 6750, new() { Filter = 17 }, 1, no, 19000); return A(q.Left) + ", " + A(q.Right); }); await Try("noise with A weighting", (m, s) => A(m.Stereo(s, 98e6, -47, "MONO", 1000, 0, 0, new() { Filter = 14, Weighting = "A" }, 1, no).Left));
            await Try("the receiver does not answer", (m, s) => { m.Hears(s, radio, -60, no); return "?"; }); await Try("quieting", (m, s) => { var q = m.Quieting(s, radio, -60, -90, 20, _ => { }, no); return $"{q}"; }); await Try("two signals", (m, s) => P(m.Beside(s, radio, -90, 1, 20, 25e3, -40, no))); await Try("two signals, 5 MHz", (m, s) => P(m.Beside(s, radio, -90, 1, 20, -5e6, -40, no))); await Try("one signal", (m, s) => P(m.Alone(s, radio, -90, 12, 25e3, -40, no))); await Try("squelch", (m, s) => $"{m.Squelch(s, radio, -90, -70, .1, _ => { }, no)}");
            await Try("a transmitter that is off", (m, s) => { m.Carrier(s, 433.5e6, 2, no); return "carrier?"; });
            // the generator is the transmitter: 3 kHz with 1 kHz
            await Try("the transmitter test hears the generator", (m, s) => { m.Send(s, 433.5e6, -30, 3000, 1000); m.Carrier(s, 433.5e6, 2, no); var q = m.Fm(s, 433.5e6, FmFilter.Voice, 0, 1000, 2, no); var t = m.Fm(s, 433.5e6, FmFilter.Ccitt, 750e-6, 1000, 1, no); return $"{q.Peak:0} Hz, SINAD {q.Sinad:0.0} dB, offset {q.Offset:0.0} Hz, {q.Power:0.0} dBm; CCITT {t.Sinad:0.0} dB"; }); await Try("microphone level", (m, s) => $"{m.MicrophoneLevel(s, radio, 3000, no)}"); await w.Engine.Run(m => { m.Generate(u.Setup()); m.Unit.AudioOut(0, false, false, 1000, 0); return 0; });
        });
        await Part("Live FM", async () =>
        {
            if (w.Info?.HasLiveFm != true) { Note("this unit has no option K29"); return; } var g = u.Generator; var a = u.Audio; double f = 145.5125e6; var was = (g.Copy(), u.Signal.Center, u.Signal.Filter, u.Signal.Samples, u.AudioLimit, u.AudioKind, u.Views, u.SimulatedDut, u.Input.Connector); u.SimulatedDut = (int)SimDut.Cable; w.SimDutChanged(); (g.Output, u.Input.Connector) = ("RF3", "RF2"); (g.Frequency, g.Level, g.Modulation) = (f, -30, Modulation.FmLive); w.Tab = 6; w.RefreshAll(); await Task.Delay(300); PlotKit.SavePng(HelpShots.Render(w), Png("live")); foreach (var c in a.Ch) c.Out.On = false; var o = a.Ch[1].Out; (o.On, o.Source, o.Frequency, o.Level) = (true, AudioSource.Tone, 1000, .1); w.ApplyAudio(); w.GeneratorOn(true); await Task.Delay(1500);
            (u.Signal.Center, u.Signal.Filter, u.Signal.Samples, u.AudioLimit, u.AudioKind) = (f, "NYQ F50K", 8192, 10e3, IqAnalysis.Kind.Fm); u.Views = [SignalView.Fm, SignalView.Audio, SignalView.Spectrum, SignalView.Level]; w.Tab = 2; w.Changed(); w.RefreshAll(); await Once(w, () => w.Data.Signal); await Once(w, () => w.Data.Signal); var d = w.Data.Signal!.Demod(IqAnalysis.Kind.Fm); Check("0.1 V at AUX 1 gives 2.8 kHz", (d.Plus - d.Minus) / 2 is > 2500 and < 3200, $"{(d.Plus - d.Minus) / 2:0} Hz, SINAD {d.Sinad:0.0} dB"); Check("the tone is 1 kHz", Math.Abs(d.Rate - 1000) < 30, $"{d.Rate:0} Hz");
            // the other audio connectors while the sound at AUX 1 modulates
            Note("AF IN with 400 Hz, 100 mV from AF OUT: " + await w.Engine.Run(m => { m.Unit.AudioOut(0, true, false, 400, .1); Thread.Sleep(400); var x = m.Ear(new AudioInput(), 400, 0); var y = m.Unit.ReadAudio(1); m.Unit.AudioOut(0, false, false, 400, 0); return $"{x.RmsBand * 1000:0.000} mV; AUX 1: {y.Rms}"; })); await Once(w, () => w.Data.Signal); d = w.Data.Signal!.Demod(IqAnalysis.Kind.Fm); Check("still 2.8 kHz after a look at AF IN", (d.Plus - d.Minus) / 2 is > 2500 and < 3200, $"{(d.Plus - d.Minus) / 2:0} Hz");
            var s = w.View<SignalPage>(2).Sound; SoundOut.Silent = true; s.Toggle(); await Task.Delay(700); Check("the record plays", s.Playing, MainWindow.LastMessage); s.Card.BringIntoView(); await Task.Delay(200); PlotKit.SavePng(HelpShots.Render(w), Png("sound")); s.Toggle(); Check("and stops", !s.Playing); u.SoundAll = false; byte[] wav = s.File_(); Check("a WAV file of 3 s", wav.Length is > 280000 and < 310000, $"{wav.Length}"); File.WriteAllBytes(Path.ChangeExtension(_report, null) + ".wav", wav);
            // a setting that works the other way around: generator 2 cannot run now
            g.AuxOn = false; w.Generator2On(true); await Task.Delay(300); Check("generator 2 is refused", !g.AuxOn, MainWindow.LastMessage); w.GeneratorOn(false); await Task.Delay(500); Check("no live FM any more", await w.Engine.Run(m => m.Unit.LiveOn ? "on" : "off") == "off");
            async Task<double> Volts(string when, bool set) { double v = await w.Engine.Run(m => { if (set) m.Unit.AudioOut(0, true, false, 400, .1); Thread.Sleep(400); return m.Ear(new AudioInput(), 400, 0).RmsBand; }); Note($"AF IN {when}: {v * 1000:0.000} mV"); return v; }
            if (await Volts("without live FM", true) > .05) { w.GeneratorOn(true); await Task.Delay(1200); Check("AF OUT is silent with live FM", await Volts("with live FM", false) < .001); w.GeneratorOn(false); await Task.Delay(500); Check("AF OUT comes back after live FM", await Volts("after live FM", false) > .05); } else Note("no cable from AF OUT to AF IN"); await w.Engine.Run(m => { m.Unit.AudioOut(0, false, false, 400, 0); return 0; });
            o.On = false; w.ApplyAudio(); g.Modulation = Modulation.Off; w.ApplyGenerator(); await Task.Delay(400); Check("no error in the unit", await w.Engine.Run(m => m.Unit.Error() ?? "") is { Length: 0 }); u.Signal.Samples = 512; u.Signal.Filter = "NYQ F2M"; w.Changed(); await Once(w, () => w.Data.Signal); await Once(w, () => w.Data.Signal); s.Toggle(); Check("a record of 0.1 ms is refused", !s.Playing && MainWindow.LastMessage.Contains("long"), MainWindow.LastMessage);
            (g.Output, g.Frequency, g.Level, g.Modulation) = (was.Item1.Output, was.Item1.Frequency, was.Item1.Level, was.Item1.Modulation); (_, u.Signal.Center, u.Signal.Filter, u.Signal.Samples, u.AudioLimit, u.AudioKind, u.Views, u.SimulatedDut, u.Input.Connector) = was; w.SimDutChanged(); w.ApplyGenerator(); w.Changed(); w.RefreshAll();
        });
    }
}
