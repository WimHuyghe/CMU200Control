// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>The GPIB interface and the address of the unit.</summary>
public static class ConnectionWindow
{
    public static Window Make(MainWindow w)
    {
        var c = w.Ui.Connection; var f = new Fields(() => { w.SaveSoon(); w.RefreshCards(); }); string[] ports = [.. SerialAdapter.Ports()]; if (c.ComPort.Length == 0 && ports.Length == 1) c.ComPort = ports[0]; var kind = f.Combo(Enum.GetValues<GpibBackend>().Select(b => (b, GpibFactory.BackendName(b))), () => c.Backend, v => { c.Backend = v; f!.Refresh(); }, "", "connection"); ValueBox N(Func<double> g, Action<double> s, double lo, double hi, string tip) => f.Value("", g, s, lo, hi, tip, "connection", 6, 90).LeftSide(); TextBox T(Func<string> g, Action<string> s) => UiBuild.TextBox(g, v => { s(v.Trim()); w.SaveSoon(); w.RefreshCards(); });
        var board = UiBuild.Rows(("Interface number", N(() => c.Board, v => c.Board = (int)v, 0, 20, "0 for GPIB0; see the settings of the VISA library"))); var com = UiBuild.Rows(("COM port", f.Combo([.. ports.Append(c.ComPort).Where(p => p.Length > 0).Distinct().Select(p => (p, ports.Contains(p) ? p : p + " (not there)")), .. ports.Length == 0 && c.ComPort.Length == 0 ? new[] { ("", "This computer has none") } : []], () => c.ComPort, v => c.ComPort = v, "The COM port of this computer with the cable. A USB adapter has the number that Windows gave it.", "connection"))); var lan = UiBuild.Rows(("Host or IP address", T(() => c.Host, v => c.Host = v)), ("Port", N(() => c.Port, v => c.Port = (int)v, 1, 65535, "1234 from the factory"))); var adr = UiBuild.Rows(("Address of the CMU", N(() => c.Address, v => c.Address = (int)v, 0, 30, "Primary address: MENU SELECT, Setup, Remote; 20 from the factory"))); var found = UiKit.Colored("", "TextSecondary", 13); found.Margin = new Thickness(0, 4, 0, 0); void V(FrameworkElement e, bool on) => e.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        f.Also(() => { V(board, c.Backend is GpibBackend.Visa or GpibBackend.Ni488); V(com, c.Backend is GpibBackend.PrologixUsb or GpibBackend.Serial); V(lan, c.Backend == GpibBackend.PrologixLan); V(adr, c.Backend is not (GpibBackend.Simulator or GpibBackend.Serial)); }); var search = UiBuild.Button("Search", "\uE721", () => { }, "Lists the addresses in use at this interface; nothing is sent to the instruments").Help("connection"); search.Click += async (_, _) => { search.IsEnabled = false; found.Text = "Searching…"; try { var l = await Task.Run(() => { using var a = GpibFactory.Create(c); a.Open(); return a.FindListeners().Distinct().Order().ToList(); }); found.Text = l.Count == 0 ? "No instruments found" : "Addresses in use: " + string.Join(", ", l) + (l.Contains(c.Address) ? $". Address {c.Address} answers." : $". Nothing at address {c.Address}."); } catch (Exception e) when (e is GpibException or CmuException or DllNotFoundException or IOException or InvalidOperationException) { found.Text = e.Message; } finally { search.IsEnabled = true; } }; search.HorizontalAlignment = HorizontalAlignment.Left; search.Margin = new Thickness(0, 8, 0, 0); f.Also(() => V(search, c.Backend is not (GpibBackend.Simulator or GpibBackend.Serial)));
        var note = UiKit.Colored("", "TextSecondary", 12.5); f.Also(() => note.Text = c.Backend switch { GpibBackend.Simulator => "Everything works without a unit. What is connected to the simulated unit is set in the card CMU 200 in the panel at the left.", GpibBackend.Serial => "The cable goes to COM 1 of the unit. It must be a null-modem cable with the control lines: 2–3, 3–2, 5–5, 7–8, 8–7, 4–6 and 6–4. With only the pins 2, 3 and 5 the unit does not answer.\nThe baud rate is found by itself. While connected the unit works at 115200 baud, and afterwards it gets its own setting back. GPIB is faster: use it for quick spectra.", _ => "Keysight or Agilent 82357B: install the Keysight IO Libraries Suite and choose VISA. The CMU 200 needs secondary addressing; that works with VISA and NI-488.2, and with a Prologix controller of recent firmware." }); note.Margin = new Thickness(0, 12, 0, 0); bool on = w.Engine.State != LinkState.Off; var body = UiBuild.Stack(UiBuild.Rows(("Interface", kind)), board, com, lan, adr, search, found, note); body.IsEnabled = !on; var all = UiBuild.Stack(body); if (on) all.Children.Insert(0, UiKit.Colored("Disconnect first to change the connection.", "WarningBrush", 13)); Window d = null!; var go = Dialogs.Default(on ? "Disconnect" : "Connect", async () => { d.Close(); if (on) await w.Disconnect(); else await w.Connect(); }); d = Dialogs.Make(w, "Connection", all, 480); all.Children.Add(Dialogs.Footer(d, go)); return d;
    }
    public static void Open(MainWindow w) => Make(w).ShowDialog();
}

/// <summary>Settings of the program itself.</summary>
public static class SettingsWindow
{
    public static Window Make(MainWindow w)
    {
        var u = w.Ui; var f = new Fields(w.SaveSoon); Button Folder(string t, string dir) { var b = UiBuild.Button(t, "\uE8B7", () => MainWindow.OpenFolder(dir), dir); return b; }
        var a = UiBuild.Card("Connection", UiBuild.Stack(f.Check("Connect when the program starts", () => u.ConnectAtStart, v => u.ConnectAtStart = v, "", "settings"), f.Check("Screen of the unit on while connected", () => u.ShowDisplay, v => { u.ShowDisplay = v; if (w.Connected) _ = w.Do(m => m.Unit.ShowDisplay(v)); }, "During remote control the unit shows its own screen Remote. Off: the screen is dark.\nThe screen is always switched on when the program disconnects or closes.", "settings"), f.Check("Write all commands in the log", () => u.LogBus, v => u.LogBus = Log.LogBus = v, "For finding faults: every command and answer with the time", "settings")), "\uE703");
        var q0 = UiBuild.Card("Measurement", UiBuild.Stack(f.Check("Ask before another page stops it", () => u.AskToStop, v => u.AskToStop = v, "The unit does one kind of measurement at a time. On: when you open a page that needs another one, while a spectrum, the power, the audio signals or a frequency response is being measured, the program asks if it may stop that.\nOff: the other page opens at once.", "settings")), "\uE768");
        var b = UiBuild.Card("Files", UiBuild.Stack(UiKit.Colored("The program is portable: everything it writes is in folders beside the exe.", "TextSecondary", 12.5), UiBuild.Wrap(Folder("Settings", AppPaths.SettingsDir), Folder("Data", AppPaths.DataDir), Folder("Logs", AppPaths.LogDir)).Top(8)), "\uE8B7"); var reset = UiBuild.Button("Start values", "\uE777", () => { if (!MainWindow.Ask(w, "All settings, calibrations, markers and limit lines go back to their start values. The stored curves and the connection stay.\n\nContinue?")) return; var n = new UiState { Connection = u.Connection, SimulatedDut = u.SimulatedDut, Dark = u.Dark }; w.UseSetup(n); MainWindow.Say("All settings have their start values"); }, "All settings, calibrations and choices as after the first start"); var c = UiBuild.Card("Reset", reset.LeftSide(), "\uE777"); foreach (var q in new[] { a, q0, b, c }) q.Margin = new Thickness(0, 0, 0, 8); var s = UiBuild.Stack(a, q0, b, c); var d = Dialogs.Make(w, "Settings", s, 470); s.Children.Add(Dialogs.Footer(d)); return d;
    }
    public static void Open(MainWindow w) => Make(w).ShowDialog();
}

/// <summary>A text box with pairs of a frequency and a value, one pair on each line.</summary>
public sealed class PointsBox : ContentControl
{
    private readonly TextBox _t = new() { AcceptsReturn = true, AcceptsTab = false, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, TextWrapping = TextWrapping.NoWrap, VerticalContentAlignment = VerticalAlignment.Top, FontSize = 13.5 }; private readonly TextBlock _say = UiKit.Colored("", "TextSecondary", 12.5); private bool _busy; private readonly string _unit; public event Action<double[], double[]>? Changed;
    public PointsBox(string unit, double height) { _unit = unit; Focusable = false; System.Windows.Automation.AutomationProperties.SetName(_t, "Table"); _t.Style = UiKit.Style("PlainTextBox"); _t.Height = height; _t.FontFamily = (FontFamily)Application.Current.FindResource("NumberFont"); _t.ToolTip = $"One point on each line: frequency and {unit}, for example\n100 MHz   0.35\n2.7 GHz   1.8\nA table from a spreadsheet can be pasted; a number without unit is in Hz."; _say.Margin = new Thickness(0, 3, 0, 0); Content = UiBuild.Stack(_t, _say); _t.TextChanged += (_, _) => { if (_busy) return; if (Read(_t.Text, out var x, out var y, out string bad)) { _say.Text = $"{x.Length} points"; _say.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); Changed?.Invoke(x, y); } else { _say.Text = bad; _say.SetResourceReference(TextBlock.ForegroundProperty, "WarningBrush"); } }; }
    public void Set(double[] x, double[] y) { _busy = true; _t.Text = string.Join("\r\n", x.Zip(y, (a, b) => $"{Eng.Neat(a, "Hz", 9)}\t{b.ToString("0.###", CultureInfo.InvariantCulture)}")); _busy = false; _say.Text = x.Length > 0 ? $"{x.Length} points" : "One point on each line, for example: 100 MHz 9.5"; _say.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); }
    public static bool Read(string text, out double[] x, out double[] y, out string bad)
    {
        var l = new List<(double X, double Y)>(); bad = ""; int n = 0; (x, y) = ([], []); foreach (string raw in text.Split('\n')) { n++; string s = raw.Trim().Replace('−', '-'); if (s.Length == 0 || s[0] is '#' or '!') continue; var m = System.Text.RegularExpressions.Regex.Match(s, @"^([-+]?[\d.]+(?:[eE][-+]?\d+)?)\s*([kKMG]?)(?:[Hh][Zz])?[\s,;]+([-+]?[\d.]+(?:[eE][-+]?\d+)?)\s*(?:dBm|dB)?\s*$"); if (!m.Success || !double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double f) || !double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)) { if (n == 1 && l.Count == 0 && char.IsLetter(s[0])) continue; bad = $"Line {n} is not a frequency with a value: {(s.Length > 24 ? s[..24] + "…" : s)}"; return false; } f *= m.Groups[2].Value switch { "k" or "K" => 1e3, "M" => 1e6, "G" => 1e9, _ => 1 }; l.Add((f, v)); }
        if (l.Count == 0) { bad = "No points yet"; return false; } l = [.. l.OrderBy(p => p.X).DistinctBy(p => p.X)]; (x, y) = ([.. l.Select(p => p.X)], [.. l.Select(p => p.Y)]); return true;
    }
}

/// <summary>Curves that are calculated from others.</summary>
public static class MathsWindow
{
    private static Window? _w;
    public static Window Make(MainWindow w)
    {
        var u = w.Ui; var kind = w.Page is Pages.ResponsePage ? TraceKind.Response : TraceKind.Spectrum; var table = new ResultTable(12, 120, 200) { EmptyText = "The plus adds a calculated curve", Height = 150 }; MathCurve? Now() => table.Selected >= 0 && table.Selected < u.Maths.Count ? u.Maths[table.Selected] : null; void After() { Show(); w.Touch(); w.SaveSoon(); } List<(string, string)> Names(bool none) => [.. none ? new[] { ("", "nothing (only the offset)") } : [], ("live", kind == TraceKind.Spectrum ? "Live spectrum" : "Live curve"), .. kind == TraceKind.Spectrum ? new[] { ("average", "Average of the live spectra") } : [], .. w.Traces.Where(t => t.Kind == kind).Select(t => (t.Name, t.Name))];
        // a curve with itself gives nothing useful, so each list leaves out the curve of the other one; a curve that is not there any more stays visible with a remark
        List<(string, string, string)> Free(bool none, string now, string other) { var l = Names(none).Where(q => q.Item1 == now || q.Item1 != other).Select(q => (q.Item1, q.Item2, "")).ToList(); if (!l.Any(q => q.Item1 == now)) l.Add((now, now == "average" ? "Average of the live spectra" : now, now == "average" ? "only on Spectrum" : "not on this page")); return l; }
        string Of(string n) => n switch { "live" => "live", "average" => "average", _ => n }; void Show() => table.Set(["Name", "Calculation", "Shown"], [.. u.Maths.Select(m => new[] { m.Name, m.B.Length == 0 ? $"{Of(m.A)} {(m.Offset < 0 ? "−" : "+")} {Math.Abs(m.Offset):0.##} dB" : $"{SpectrumAnalysis.Maths[Math.Clamp(m.Op, 0, SpectrumAnalysis.Maths.Length - 1)].Name.Replace("A", Of(m.A)).Replace("B", Of(m.B))}{(m.Offset != 0 ? $" {(m.Offset < 0 ? "−" : "+")} {Math.Abs(m.Offset):0.##} dB" : "")}", m.Visible ? "yes" : "no" })]);
        var edit = new ContentControl { Focusable = false, MinHeight = 210 }; void Edit()
        {
            if (Now() is not { } m) { edit.Content = UiKit.Colored(u.Maths.Count == 0 ? "" : "Select a curve in the table to change it.", "TextSecondary", 13); return; } var f = new Fields(After); var name = UiBuild.TextBox(() => m.Name, v => { m.Name = v; After(); }); var color = MainWindow.Swatches(c => { m.Color = c; After(); Edit(); }, m.Color);
            var how = UiBuild.Rows(("Calculation", f.Combo(SpectrumAnalysis.Maths.Select((q, i) => (i, q.Name)), () => m.Op, v => m.Op = v, "Sum and difference of the power work with watts, not with dB: they are right for signals that are not related to each other, for example noise.", "maths"))); f.Also(() => how.Visibility = m.B.Length > 0 ? Visibility.Visible : Visibility.Collapsed);
            edit.Content = UiBuild.Stack(UiBuild.Rows(("Name", name), ("Curve A", f.List(() => Free(false, m.A, m.B), () => m.A, v => m.A = v, "The first curve", "maths")), ("Curve B", f.List(() => Free(true, m.B, m.A), () => m.B, v => m.B = v, "The second curve. Without one only the offset is added to curve A.", "maths"))), how, UiBuild.Rows(("Offset", f.Value("dB", () => m.Offset, v => m.Offset = v, -300, 300, "Added to the result", "maths")), ("Color", color), ("", f.Check("Show in the plot", () => m.Visible, v => m.Visible = v, "", "maths"))));
        }
        table.Picked += _ => Edit(); table.Remove = i => { if (i >= u.Maths.Count) return false; u.Maths.RemoveAt(i); After(); return true; }; var tools = UiBuild.Wrap(UiKit.Box(UiKit.IconButton("\uE710", "New calculated curve", () => { u.Maths.Add(new MathCurve { Name = $"Math {u.Maths.Count + 1}", B = w.Traces.FirstOrDefault(t => t.Kind == kind)?.Name ?? "", Color = MainWindow.Palette[(2 + u.Maths.Count) % MainWindow.Palette.Length] }); After(); table.Select(u.Maths.Count - 1); Edit(); }), UiKit.IconButton("\uE74D", "Remove the selected curve (Delete)", () => { if (!table.Delete()) MainWindow.Say("Select a curve in the table first", true); }))); Show(); if (u.Maths.Count > 0) table.Select(0); Edit(); var s = UiBuild.Stack(tools, table, edit.Top(10)); var d = Dialogs.Make(w, "Calculate with curves", s, 560); s.Children.Add(Dialogs.Footer(d)); s.Help("maths"); return d;
    }
    public static void Open(MainWindow w) { if (_w != null) { _w.Activate(); return; } _w = Make(w); _w.Closed += (_, _) => _w = null; _w.Show(); }
}

/// <summary>Name, line and data of a stored curve.</summary>
public static class PropertiesWindow
{
    public static Window Make(MainWindow w, Trace t)
    {
        void After() { w.List.Rebuild(); w.Touch(); w.SaveSoon(); } var f = new Fields(After); double off = 0; var name = UiBuild.TextBox(() => t.Name, v => { foreach (var m in w.Ui.Maths) { if (m.A == t.Name) m.A = v; if (m.B == t.Name) m.B = v; } t.Name = v; After(); }); var color = new ContentControl { Focusable = false }; void Colors() => color.Content = MainWindow.Swatches(c => { t.Color = c; After(); Colors(); }, t.Color); Colors();
        var add = UiBuild.Button("Add", "\uE710", () => { t.Y = [.. t.Y.Select(v => v + off)]; if (off != 0) t.Notes["Offset"] = $"{(double.TryParse(t.Notes.GetValueOrDefault("Offset", "0").Split(' ')[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double o) ? o + off : off):0.###} {t.YUnit}"; After(); MainWindow.Say($"{off:0.###} {t.YUnit} added to {t.Name}"); }, "Adds the offset to all values of this curve"); add.Margin = new Thickness(6, 0, 0, 0); var rows = UiBuild.Rows(("Name", name), ("Color", color), ("Line", f.Combo([(0, "Solid"), (1, "Dashed"), (2, "Dotted"), (3, "Short dashes")], () => t.Pattern, v => t.Pattern = v, "", "properties")), ("Width", f.Value("", () => t.Width, v => t.Width = (float)v, .5, 8, "Width of the line in pixels", "properties")), ("Offset", Dialogs.Beside(UiKit.Value(t.YUnit, () => off, v => off = v, -1e6, 1e6, "A number to add to all values"), add))); var note = UiBuild.TextBox(() => t.Note, v => { t.Note = v; After(); }, true); note.MaxHeight = 150; note.ToolTip = "Your own notes about this curve: they are shown when the mouse is on it in the list, and they are saved with it in the CSV file"; note.Help("properties");
        var info = new List<(string, string)> { ("Measured", t.Time.ToString("yyyy-MM-dd HH:mm:ss")), ("Points", $"{t.X.Length}") }; if (t.X.Length > 1) info.Add((t.XTitle, $"{Eng.Neat(t.X[0], t.XUnit, 7)} to {Eng.Neat(t.X[^1], t.XUnit, 7)}")); if (t.Rbw > 0) info.Add(("Resolution bandwidth", Eng.Neat(t.Rbw, "Hz", 3))); info.AddRange(t.Notes.Select(n => (n.Key, n.Value))); var data = UiBuild.Rows([.. info.Select(i => (i.Item1, (FrameworkElement)UiBuild.Text(i.Item2)))]); var s = UiBuild.Stack(rows, Dialogs.Caption("Notes"), note, Dialogs.Caption("Data of the measurement"), data); var d = Dialogs.Make(w, "Properties", s, 460); s.Children.Add(Dialogs.Footer(d)); s.Help("properties"); return d;
    }
    public static void Open(MainWindow w, Trace t) => Make(w, t).ShowDialog();
}

/// <summary>A limit line: name, points, upper or lower.</summary>
public static class LimitsWindow
{
    public static Window Make(MainWindow w, LimitLine l)
    {
        void After() { w.Touch(); w.TouchResults(); w.SaveSoon(); } var f = new Fields(After); double shift = 3; var pts = new PointsBox("level in dBm", 190); pts.Set(l.F, l.Level); pts.Changed += (x, y) => { (l.F, l.Level) = (x, y); After(); }; var move = Dialogs.Beside(UiKit.Value("dB", () => shift, v => shift = v, -300, 300, "Moves the whole line up; negative = down"), UiBuild.Button("Move", "\uE74A", () => { l.Level = [.. l.Level.Select(v => v + shift)]; pts.Set(l.F, l.Level); After(); }, "Adds this to all levels").With(b => b.Margin = new Thickness(6, 0, 0, 0)));
        var s = UiBuild.Stack(UiBuild.Rows(("Name", UiBuild.TextBox(() => l.Name, v => { l.Name = v; After(); })), ("Kind", f.Combo([(true, "Upper: the spectrum must stay below"), (false, "Lower: the spectrum must stay above")], () => l.Upper, v => l.Upper = v, "", "limits")), ("", f.Check("Sound when the limit is passed", () => l.Beep, v => l.Beep = v, "", "limits"))), l.Carrier is { } at ? f.Check("Goes along with the carrier", () => at.Follow, v => at.Follow = v, $"The limits of this line are against a carrier. On: after every spectrum the line is placed again{(at.Mask ? " around the frequency" : "")}{(at.Mask && at.Relative ? " and" : "")}{(at.Relative ? " at the level" : "")} of the strongest signal. While this window is open the line stands still.", "limits").Top(6) : new StackPanel(), Dialogs.Caption("Points of the line (frequency, dBm)"), pts, UiBuild.Rows(("Move all by", move)).Top(8)); var d = Dialogs.Make(w, "Limit line", s, 440); s.Children.Add(Dialogs.Footer(d)); s.Help("limits"); return d;
    }
    /// <summary>The line that is being changed: it does not move by itself meanwhile.</summary>
    public static LimitLine? Editing { get; private set; }
    public static void Open(MainWindow w, LimitLine l) { Editing = l; try { Make(w, l).ShowDialog(); } finally { Editing = null; } }
    /// <summary>A limit line around a stored curve: the highest level in every part, with some room.</summary>
    public static LimitLine From(Trace t, double room, bool upper, int points = 80)
    {
        int n = Math.Min(points, t.X.Length / 2); var x = new double[n]; var y = new double[n]; for (int i = 0; i < n; i++) { int a = Math.Max(0, (int)((i - .5) * t.X.Length / (n - 1.0))), b = Math.Min(t.X.Length, (int)((i + .5) * t.X.Length / (n - 1.0)) + 1); x[i] = t.X[0] + (t.X[^1] - t.X[0]) * i / (n - 1); var part = t.Y[a..b]; y[i] = Math.Round(upper ? part.Max() + room : part.Min() - room, 2); } return new LimitLine { Name = "Limit of " + t.Name, Upper = upper, F = x, Level = y };
    }
    public static void FromCurve(MainWindow w, Trace t) { var l = From(t, 3, true); w.Ui.Limits.Add(l); w.Ui.ShowLimits = true; w.RefreshCards(); w.Touch(); Open(w, l); }
}
