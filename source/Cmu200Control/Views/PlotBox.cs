// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>
/// A card with a plot: title and a line of numbers at the left, the buttons of the plot at the right. The last button takes the plot out of the main window:
/// it then has a window of its own, that can be made as large as another screen, and goes back when that window is closed. Buttons for which there is no room are behind "…".
/// </summary>
public sealed class PlotBox : Border
{
    /// <summary>The plots that have their own window now.</summary>
    public static readonly List<PlotBox> Outside = [];
    private readonly TextBlock _title, _sub; private readonly ContentControl _host = new() { Focusable = false }; private readonly DockPanel _all = new(), _head; private readonly UIElement[] _items; private readonly double[] _width; private readonly Button _more, _out; private readonly StackPanel _rest = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4, 6, 4) }; private readonly Popup _pop; private readonly string _key; private Window? _window;
    public StackPanel Tools { get; } = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(6, -3, -5, -3) };
    public string Title { get => _title.Text; set { if (_title.Text == value) return; _title.Text = value; if (_window != null) _window.Title = $"{value} – {AppInfo.Name}"; Fit(); } }
    /// <summary>Room for the text behind the title; too little room would leave only a dot.</summary>
    public double SubRoom => _sub.IsVisible && _sub.Text.Length > 0 ? _sub.ActualWidth : double.MaxValue;
    public string Sub { get => _sub.Text; set { if (_sub.Text != value) { _sub.Text = value; _sub.ToolTip = value.Length > 0 ? value : null; } } }
    public object? Body { get => _host.Content; set { if (!ReferenceEquals(_host.Content, value)) _host.Content = value; } }
    /// <summary>All buttons of the plot, also those behind "…".</summary>
    public IEnumerable<UIElement> AllTools => [.. _items, _out];
    public bool IsOutside => _window != null; public Window? Window => _window;
    /// <summary>The page that this plot belongs to, while it has its own window.</summary>
    public TabView? Page { get; private set; }

    public PlotBox(string title, string help, FrameworkElement body, params UIElement[] tools)
    {
        Style = UiKit.Style("Card"); Padding = new Thickness(10, 8, 10, 10); Margin = new Thickness(0); this.Help(help); MinWidth = 0; _key = help; _items = tools; _width = new double[tools.Length];
        _title = new TextBlock { Text = title, Style = UiKit.Style("CardTitle"), VerticalAlignment = VerticalAlignment.Center }; _sub = new TextBlock { FontSize = 12.5, Margin = new Thickness(12, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }; _sub.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
        _pop = new Popup { Child = new Border { Style = UiKit.Style("Card"), Padding = new Thickness(0), Child = _rest }, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true }; _more = UiKit.IconButton("\uE712", "More buttons", () => { _pop.PlacementTarget = _more; _pop.IsOpen = true; }); _more.Visibility = Visibility.Collapsed; _pop.Closed += (_, _) => Fit();
        _out = UiKit.IconButton("\uE8A7", "Own window: takes this plot out of the main window, so it can be as large as you like, also on another screen", () => { if (IsOutside) Dock(); else Undock(); }).Help("own window"); foreach (var t in tools) Tools.Children.Add(t); Tools.Children.Add(_more); Tools.Children.Add(_out);
        _head = new DockPanel { Margin = new Thickness(0, 0, 0, 6), MinHeight = 28 }; DockPanel.SetDock(Tools, System.Windows.Controls.Dock.Right); DockPanel.SetDock(_title, System.Windows.Controls.Dock.Left); _head.Children.Add(Tools); _head.Children.Add(_title); _head.Children.Add(_sub); _head.SizeChanged += (_, _) => Fit(); Tools.SizeChanged += (_, _) => Fit(); _title.SizeChanged += (_, _) => Fit();
        DockPanel.SetDock(_head, System.Windows.Controls.Dock.Top); _all.Children.Add(_head); _all.Children.Add(_host); Child = _all; Body = body; Loaded += (_, _) => _out.Visibility = IsOutside || Window.GetWindow(this) is MainWindow ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Shows as many buttons as there is room for; the others go behind "…".</summary>
    public void Fit()
    {
        double room = _head.ActualWidth; if (room < 10 || _pop.IsOpen) return; bool Off(int i) => _items[i].Visibility == Visibility.Collapsed; double Wide(int i) => Off(i) ? 0 : _width[i]; for (int i = 0; i < _items.Length; i++) if (!Off(i) && (_width[i] == 0 || ReferenceEquals(((FrameworkElement)_items[i]).Parent, Tools))) { _items[i].Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); _width[i] = _items[i].DesiredSize.Width; }
        _out.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); _title.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); double one = _out.DesiredSize.Width, left = room - 10 - one - _title.DesiredSize.Width; int n = _items.Length; double all = 0; for (int i = 0; i < n; i++) all += Wide(i); if (all > left) { left -= one; all = 0; n = 0; while (n < _items.Length && all + Wide(n) <= left) all += Wide(n++); }
        _sub.Visibility = left - all < 100 ? Visibility.Collapsed : Visibility.Visible; int now = Tools.Children.Count - 2; if (n == now) return; while (Tools.Children.Count - 2 > n) { var e = Tools.Children[Tools.Children.Count - 3]; Tools.Children.Remove(e); _rest.Children.Insert(0, e); } while (Tools.Children.Count - 2 < n) { var e = _rest.Children[0]; _rest.Children.Remove(e); Tools.Children.Insert(Tools.Children.Count - 2, e); } _more.Visibility = n < _items.Length ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Takes the plot with all its buttons out of the main window.</summary>
    public void Undock()
    {
        if (_window != null) { _window.Activate(); return; } if (Window.GetWindow(this) is not MainWindow main) return; DependencyObject? d = this; while (d != null && d is not TabView) d = System.Windows.Media.VisualTreeHelper.GetParent(d); Page = d as TabView;
        var back = UiBuild.Button("Put it back", "\uE73F", Dock); back.Margin = new Thickness(0, 10, 0, 0); back.HorizontalAlignment = HorizontalAlignment.Center; var text = UiKit.Colored($"“{Title}” has its own window", "TextSecondary", 13.5); text.TextAlignment = TextAlignment.Center; var note = UiBuild.Stack(text, back); note.VerticalAlignment = VerticalAlignment.Center; Child = note;
        double n = 40 + 30 * Outside.Count; _window = new Window { Title = $"{Title} – {AppInfo.Name}", Icon = main.Icon, Width = 1100, Height = 760, MinWidth = 420, MinHeight = 300, WindowStartupLocation = WindowStartupLocation.Manual, Left = (double.IsFinite(main.Left) ? main.Left : 0) + n, Top = (double.IsFinite(main.Top) ? main.Top : 0) + n, ShowActivated = !App.Testing, Content = new Border { Style = UiKit.Style("Card"), Padding = Padding, Margin = new Thickness(8), Child = _all }.Help(_key) };
        _window.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty, "AppBackground"); _window.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty, "TextPrimary"); _window.PreviewKeyDown += main.OnKey; _window.PreviewMouseDown += MainWindow.Release; double[]? at = main.Ui.Plots.GetValueOrDefault(_key);
        _window.SourceInitialized += (s, _) => { var w = (Window)s!; WindowPlacement.Restore(w, at?.Take(4).ToArray()); WindowPlacement.KeepOnScreen(w); if (at is { Length: 5 } && at[4] > 0) w.WindowState = WindowState.Maximized; }; _window.Closing += (_, _) => Remember(main); _window.Closed += (_, _) => Back(main);
        _out.Tag = "\uE73F"; _out.ToolTip = "Puts the plot back in the main window (or close this window)"; Outside.Add(this); _window.Show(); main.Touch(); if (!App.Testing) Front(_window);
    }
    /// <summary>Brings the new window in front and gives it the keyboard. The click on the button still runs and gives the focus back to the main window at its end, so this is done after it.</summary>
    private static void Front(Window w)
    {
        void Now() { if (!w.IsVisible) return; if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Topmost = true; w.Activate(); w.Topmost = false; w.Focus(); } Now(); w.Dispatcher.BeginInvoke(Now, System.Windows.Threading.DispatcherPriority.Input); w.Dispatcher.BeginInvoke(Now, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }
    private void Remember(MainWindow main) { if (_window == null || _window.WindowState == WindowState.Minimized) return; main.Ui.Plots[_key] = [.. WindowPlacement.Save(_window), _window.WindowState == WindowState.Maximized ? 1 : 0]; main.SaveSoon(); }
    private void Back(MainWindow main) { if (_window == null) return; ((Border)_window.Content).Child = null; _window = null; Child = _all; Outside.Remove(this); Page = null; _out.Tag = "\uE8A7"; _out.ToolTip = "Own window: takes this plot out of the main window, so it can be as large as you like, also on another screen"; main.Touch(); }
    /// <summary>Puts the plot back in its page.</summary>
    public void Dock() => _window?.Close();
    /// <summary>The box around a plot.</summary>
    public static PlotBox? Of(DependencyObject? d) { while (d != null && d is not PlotBox) d = System.Windows.Media.VisualTreeHelper.GetParent(d); return d as PlotBox; }
    public static void DockAll() { foreach (var b in Outside.ToArray()) b.Dock(); }
}

/// <summary>
/// The button "Follow in time" of a plot with the time along the x axis: green while the newest side is always in the plot, white after the user chose a moment, or zoomed or scrolled in time (then that part stands still).
/// </summary>
public sealed class FollowTool
{
    private readonly Func<bool> _on; private readonly string _tip; private UIElement? _instead; public Button Button { get; }
    public FollowTool(string tip, Func<bool> on, Action follow, Action hold) { _on = on; _tip = tip; Button = DrawnIcons.Button("follow", tip, () => { if (_on()) hold(); else follow(); Look(); }).Help("follow time"); Look(); }
    /// <summary>Follows the time now.</summary>
    public bool On => _on();
    public void Look() { bool on = _on(); Button.SetResourceReference(Control.ForegroundProperty, on ? "OnBrush" : "TextPrimary"); Button.ToolTip = _tip + (on ? "\nGreen: it follows now. A click lets the plot stand still." : "\nWhite: a moment was chosen, or a part of the time was zoomed in on. A click lets it follow again."); }
    /// <summary>Auto X of the same plot: only one of the two is shown.</summary>
    public UIElement? Instead { get => _instead; set { _instead = value; Shown = true; } }
    /// <summary>Off for a plot that shows something without time now: then Auto X is there.</summary>
    public bool Shown { set { Button.Visibility = value ? Visibility.Visible : Visibility.Collapsed; if (_instead != null) _instead.Visibility = value ? Visibility.Collapsed : Visibility.Visible; } }
}

/// <summary>The buttons that plots share.</summary>
public static class PlotTools
{
    public const string FitGlyph = "\uE9A6", HoldGlyph = "\uE72E", LimitsGlyph = "\uE9E9", ExportGlyph = "\uE74E", OpenGlyph = "\uE8E5", RulerGlyph = "\uED5E", LegendGlyph = "\uE8FD";

    public const string FollowText = "Follow in time";
    /// <summary>The button "Follow in time" of a plot against time.</summary>
    public static FollowTool Follow(MultiPlot p, string what = "newest value", Func<bool>? also = null, Action? first = null)
    {
        var t = new FollowTool($"{FollowText}: the {what} is always at the right and the time axis scrolls along. The vertical scale is not changed.", () => p.FollowsX && also?.Invoke() != false, () => { first?.Invoke(); p.FollowTime(); }, () => p.SetAuto(false, p.AutoY)); p.ViewChanged += t.Look; p.FixedChanged += t.Look; return t;
    }

    /// <summary>Fit, automatic y scale, limits and ruler of a plot with curves. In a plot against time the button "Follow in time" stands in the place of Auto X: it is the same thing.</summary>
    public static UIElement[] Curves(MultiPlot p, FollowTool? follow = null)
    {
        var x = DrawnIcons.Toggle("auto x", "Auto X: the x axis follows the data. Zooming or scrolling with the mouse switches it off.", p.AutoX, on => p.SetAuto(on, p.AutoY)); x.Help("scale button"); var y = DrawnIcons.Toggle("auto y", "Auto Y: the y axes follow the data. Off: the scale is held.", p.AutoY, on => p.SetAuto(p.AutoX, on)); y.Help("scale button"); var back = UiKit.IconButton("\uE7A7", "Previous view: undo the last zoom or scroll", p.Back); back.IsEnabled = p.CanGoBack; p.ViewChanged += () => (x.IsChecked, y.IsChecked, back.IsEnabled) = (p.AutoX, p.AutoY, p.CanGoBack); Button? lim = null;
        lim = LimitsButton(p); Button? leg = null; leg = UiKit.IconButton(LegendGlyph, "Legend: position and background", () => LegendOptions.For(p.PlotName).OpenMenu(leg));
        var (cur, lev) = Cursors(p); p.ViewChanged += () => (cur.IsChecked, lev.IsChecked) = (p.CursorsOn, p.LevelsOn);
        if (follow != null) follow.Instead = x; return [UiKit.IconButton(FitGlyph, "Fit all: scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.", p.FitAll), .. follow != null ? new UIElement[] { follow.Button } : [], x, y, back, lim, UiKit.Toggle(RulerGlyph, "Ruler: a line that follows the mouse and shows the values of the curves", false, p.SetRuler), cur, lev, leg];
    }
    /// <summary>The same buttons for a plot without curves: fit, automatic scales and limits.</summary>
    public static UIElement[] Plane(IPlane p, bool colors)
    {
        var x = DrawnIcons.Toggle("auto x", "Auto X: the x axis follows the data. Zooming or scrolling with the mouse switches it off.", p.AutoX, on => p.SetAuto(on, p.AutoY)); x.Help("scale button"); Button? b = null; b = UiKit.IconButton(LimitsGlyph, "", () => PlaneLimits(p, b!)).Help("scale manual"); void Look() { x.IsChecked = p.AutoX; Fixed(b, p.Fixed.Any(v => v != null), "Axis limits: type the minimum and maximum of every axis" + (colors ? ", and the lowest and highest color" : "")); } p.ViewChanged += Look; Look();
        return [UiKit.IconButton(FitGlyph, "Fit all: scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.", p.Fit), x, AutoY(p), b];
    }
    public static ToggleButton AutoY(IPlane p) { var y = DrawnIcons.Toggle("auto y", "Auto Y: the y axes follow the data. Off: the scale is held.", p.AutoY, on => p.SetAuto(p.AutoX, on)); y.Help("scale button"); p.ViewChanged += () => y.IsChecked = p.AutoY; return y; }
    private static void PlaneLimits(IPlane p, UIElement at)
    {
        var g = new StackPanel { Margin = new Thickness(12) }; for (int k = 0; k < p.Scales.Length; k++) { int s = k; g.Children.Add(new TextBlock { Text = p.Scales[s].Title, Style = UiKit.Style("CardTitle"), Margin = new Thickness(0, k > 0 ? 10 : 0, 0, 6) }); g.Children.Add(UiBuild.Rows(("Maximum", End(p.Scales[s].Unit, () => p.Ends(s).Hi, () => p.Fixed[2 * s + 1] != null, v => p.Fix(s, false, v))), ("Minimum", End(p.Scales[s].Unit, () => p.Ends(s).Lo, () => p.Fixed[2 * s] != null, v => p.Fix(s, true, v))))); } Pop(at, g);
    }
    /// <summary>The button of the axis limits: green as long as a limit is fixed, so nobody wonders why an axis does not follow the data.</summary>
    public static Button LimitsButton(MultiPlot p)
    {
        Button? b = null; b = UiKit.IconButton(LimitsGlyph, "", () => PlotNavBar.OpenLimits(p, b!)).Help("scale manual"); void Look() => Fixed(b, p.HasFixedLimits, "Axis limits: type the minimum and maximum of every axis"); p.FixedChanged += Look; Look(); return b;
    }
    /// <summary>The look of a button for limits: green when at least one of them is fixed.</summary>
    public static void Fixed(Button b, bool on, string tip) { b.SetResourceReference(Control.ForegroundProperty, on ? "OnBrush" : "TextPrimary"); b.ToolTip = tip + (on ? "\nGreen: at least one limit is fixed. The pin beside a limit gives it free, and so does Fit all." : ""); }

    /// <summary>The buttons of the vertical and the horizontal cursors.</summary>
    public static (ToggleButton Vertical, ToggleButton Horizontal) Cursors(MultiPlot p) =>
        (DrawnIcons.Toggle("cursors x", "Cursors A and B: two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.", p.CursorsOn, p.SetCursors).Help("cursors"),
         DrawnIcons.Toggle("cursors y", "Cursors C and D: two horizontal lines that can be dragged; shows their values and the difference. Off removes them.", p.LevelsOn, p.SetLevels).Help("cursors"));

    /// <summary>The last small window that was opened, for the pictures of the help.</summary>
    public static Border? LimitsBox { get; private set; }
    /// <summary>A small window with the two ends of a scale. Each has a pin: fixed, or following the data.</summary>
    public static void Limits(UIElement at, string title, string unit, Func<bool, double> now, Func<bool, bool> isFixed, Action<bool, double?> set)
    {
        var g = new StackPanel { Margin = new Thickness(12) }; g.Children.Add(new TextBlock { Text = title, Style = UiKit.Style("CardTitle"), Margin = new Thickness(0, 0, 0, 6) }); FrameworkElement Limit(bool low) => End(unit, () => now(low), () => isFixed(low), v => set(low, v));
        g.Children.Add(UiBuild.Rows(("Maximum", Limit(false)), ("Minimum", Limit(true)))); Pop(at, g);
    }
    /// <summary>One end of a scale with its pin.</summary>
    private static FrameworkElement End(string unit, Func<double> now, Func<bool> isFixed, Action<double?> set)
    {
        double v = now(); ToggleButton? pin = null; ValueBox? box = null; box = UiKit.Value(unit, () => isFixed() ? v : now(), x => { v = x; set(x); pin!.IsChecked = true; }, -1e12, 1e12); pin = UiKit.Toggle("\uE718", "Fixed: this limit stays. Off: it follows the data.", isFixed(), on => { v = now(); set(on ? v : null); box.Refresh(); }); return Dialogs.Beside(box, pin);
    }
    private static void Pop(UIElement at, UIElement g)
    {
        new Popup { Child = LimitsBox = new Border { Style = UiKit.Style("Card"), Child = g }, PlacementTarget = at, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true, IsOpen = true };
    }

    /// <summary>One button for the numbers and the picture of a plot: clipboard or file.</summary>
    public static Button Export(string name, Func<string> csv, Func<BitmapSource>? picture)
    {
        Button? b = null;
        b = UiKit.IconButton(ExportGlyph, "Copy or save the numbers (CSV) or the picture", () =>
        {
            var m = new ContextMenu { PlacementTarget = b, Placement = PlacementMode.Bottom }; void Add(string t, string glyph, Action a) { var i = new MenuItem { Header = t, Icon = UiKit.Glyph(glyph, 14) }; i.Click += (_, _) => { try { a(); } catch (Exception ex) { MainWindow.Warn(b, ex.Message); } }; m.Items.Add(i); }
            Add("Copy data to clipboard", "\uE8C8", () => { string s = csv(); if (s.Length == 0) MainWindow.Say("There is no data yet"); else { PlotKit.CopyText(s); MainWindow.Say($"{name}: data copied to the clipboard"); } }); Add("Export data as CSV…", "\uE9F9", () => SaveText(b, csv(), name));
            if (picture != null) { m.Items.Add(new Separator()); Add("Copy picture to clipboard", "\uE8B9", () => { Clipboard.SetImage(picture()); MainWindow.Say($"{name}: picture copied to the clipboard"); }); Add("Save picture as PNG…", "\uEB9F", () => SavePicture(b, picture(), name)); }
            m.IsOpen = true;
        }).Help("export results (csv)");
        return b;
    }

    public static string FileName(string s) => new([.. s.Select(c => Path.GetInvalidFileNameChars().Contains(c) || c == ' ' ? '_' : c)]);
    public static bool SaveText(DependencyObject? at, string text, string name)
    {
        if (text.Length == 0) { MainWindow.Say("There is no data yet"); return false; }
        var d = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", FileName = $"{FileName(name)}_{DateTime.Now:yyyy-MM-dd_HHmmss}.csv", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, at == null ? null : Window.GetWindow(at)) != true) return false;
        File.WriteAllText(d.FileName, text, new UTF8Encoding(true)); MainWindow.Say("Saved: " + d.FileName); return true;
    }
    public static void SavePicture(DependencyObject? at, BitmapSource p, string name) { var d = new SaveFileDialog { Filter = "PNG picture (*.png)|*.png", FileName = $"{FileName(name)}_{DateTime.Now:yyyy-MM-dd_HHmmss}.png", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, at == null ? null : Window.GetWindow(at)) != true) return; PlotKit.SavePng(p, d.FileName); MainWindow.Say("Saved: " + d.FileName); }
    /// <summary>The picture of any element as it is on the screen.</summary>
    public static BitmapSource Picture(FrameworkElement e)
    {
        double w = Math.Max(10, e.ActualWidth), h = Math.Max(10, e.ActualHeight); var v = new System.Windows.Media.DrawingVisual(); using (var dc = v.RenderOpen()) { dc.DrawRectangle(UiKit.Brush("PanelBackground"), null, new Rect(0, 0, w, h)); dc.DrawRectangle(new System.Windows.Media.VisualBrush(e) { Stretch = System.Windows.Media.Stretch.None }, null, new Rect(0, 0, w, h)); }
        var r = new RenderTargetBitmap((int)(w * 2), (int)(h * 2), 192, 192, System.Windows.Media.PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
    }

    /// <summary>Files with curves come in the list beside the plot, so this button is at the plots that can show them.</summary>
    public static Button OpenCurves(MainWindow w) => UiKit.IconButton(OpenGlyph, "Open curves from CSV or Touchstone files; they can also be dropped on the window", () => Dialogs.Try(w, w.List.Open)).Help("open curves");
    /// <param name="w">Given for a plot that can show stored curves: then it has the button that opens them.</param>
    public static UIElement[] ForCurves(MultiPlot p, string name, MainWindow? w = null, FollowTool? follow = null) => [.. Curves(p, follow), .. w == null ? [] : new UIElement[] { OpenCurves(w) }, Export(name, () => Csv(p), () => p.RenderImage(1400, 800))];

    /// <summary>The curves of a plot in columns; curves with the same x share it.</summary>
    public static string Csv(MultiPlot p)
    {
        var h = new List<string>(); var c = new List<IReadOnlyList<double>>(); double[]? x = null; double? t0 = null; if (p.Curves.Count == 0) return "";
        foreach (var k in p.Curves.Where(k => k.Lo == null && !k.Across)) { if (x == null || !ReferenceEquals(x, k.X)) { x = k.X; if (p.DateX) { t0 ??= p.Curves.Where(q => q.X.Length > 0).Min(q => q.X[0]); h.Add($"Seconds since {DateTime.FromOADate(t0.Value):yyyy-MM-dd HH:mm:ss.fff}"); c.Add([.. k.X.Select(v => Math.Round((v - t0.Value) * 86400, 4))]); } else { h.Add(p.XUnit.Length > 0 ? $"{p.XTitle} ({p.XUnit})" : p.XTitle); c.Add(k.X); } } h.Add(k.Unit.Length > 0 ? $"{k.Name} ({k.Unit})" : k.Name); c.Add(k.Shift == 0 ? k.Y : [.. k.Y.Select(v => v - k.Shift)]); }
        return Columns(h, c);
    }

    /// <summary>CSV text: numbers in scientific notation with a decimal point; shorter columns end with empty cells.</summary>
    public static string Columns(IReadOnlyList<string> heads, IReadOnlyList<IReadOnlyList<double>> cols)
    {
        var b = new StringBuilder(); static string Q(string s) => s.Contains(',') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; b.AppendJoin(',', heads.Select(Q)).Append("\r\n"); int n = cols.Count == 0 ? 0 : cols.Max(c => c.Count);
        for (int i = 0; i < n; i++) { for (int k = 0; k < cols.Count; k++) { if (k > 0) b.Append(','); if (i < cols[k].Count) b.Append(Eng.Sci(cols[k][i])); } b.Append("\r\n"); } return b.ToString();
    }

    /// <summary>Two or three views of the same thing in one box: buttons of which one is on.</summary>
    public static StackPanel Choice(int now, Action<int> set, params (string Text, string Tip)[] items)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }; var all = new List<ToggleButton>();
        for (int i = 0; i < items.Length; i++) { int k = i; var b = new ToggleButton { Content = items[i].Text, ToolTip = items[i].Tip, Style = UiKit.Style("ViewToggle"), IsChecked = i == now, Margin = new Thickness(0, 0, 4, 0) }; b.Click += (_, _) => { foreach (var o in all) o.IsChecked = ReferenceEquals(o, b); set(k); }; all.Add(b); sp.Children.Add(b); }
        return sp;
    }
}

/// <summary>A result in large type: caption, value with unit, and what it means below.</summary>
public sealed class Tile : Border
{
    private readonly TextBlock _cap = new() { FontSize = 12.5, FontWeight = FontWeights.SemiBold }, _val = new() { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Bottom }, _unit = new() { FontSize = 14, Margin = new Thickness(6, 0, 0, 3), VerticalAlignment = VerticalAlignment.Bottom }, _sub = new() { FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
    public string Value => _val.Text; public string Caption => _cap.Text; public string Sub => _sub.Text;
    public Tile(string caption, string tip)
    {
        Style = UiKit.Style("Card"); Padding = new Thickness(12, 7, 10, 8); Margin = new Thickness(0, 0, 8, 0); ToolTip = tip; _cap.Text = caption; _val.FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("NumberFont"); this.Help("summary");
        _cap.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush"); _val.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); _unit.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); _sub.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
        var v = new StackPanel { Orientation = Orientation.Horizontal, Height = 36 }; v.Children.Add(_val); v.Children.Add(_unit);
        // a narrow window makes the text smaller, it never cuts off a value or its unit (only a very long line below ends with ...)
        Viewbox Fit(UIElement e, double height) => new() { Child = e, Height = height, Stretch = System.Windows.Media.Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom };
        var s = new StackPanel(); s.Children.Add(Fit(_cap, 17)); s.Children.Add(Fit(v, 36)); s.Children.Add(Fit(_sub, 17)); Child = s;
        SizeChanged += (_, e) => _sub.MaxWidth = Math.Max(20, (e.NewSize.Width - 24) * 1.55);
    }
    public void Set(string value, string unit, string sub, string brush = "TextPrimary", string? caption = null)
    {
        if (caption != null && _cap.Text != caption) _cap.Text = caption; _val.FontSize = value.Length <= 7 ? 27 : value.Length <= 10 ? 22 : value.Length <= 13 ? 18.5 : 16; if (_val.Text != value) _val.Text = value; if (_unit.Text != unit) _unit.Text = unit; if (_sub.Text != sub) { _sub.Text = sub; _sub.ToolTip = sub.Length > 0 ? sub : null; } _val.SetResourceReference(TextBlock.ForegroundProperty, brush);
    }
    public void Alarm(bool on) => SetResourceReference(BorderBrushProperty, on ? "ErrorBrush" : "CardBorder");
}
