// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Cmu200.App.Infrastructure;
using ScottPlot;
using ScottPlot.WPF;
using SPColor = ScottPlot.Color;
using SPI = ScottPlot.Interactivity;
using SPR = ScottPlot.Interactivity.UserActionResponses;

namespace Cmu200.App.Controls;

/// <summary>Shared ScottPlot behavior of all plots: theme, mouse navigation (as in the author's other instrument applications), context menu.</summary>
public static class PlotKit
{
    public static SPColor Hex(string hex) => SPColor.FromHex(hex);

    public static string ReadingColor => ThemeManager.IsDark ? "#4DA3FF" : "#0A66C2";
    public static string MathColor => ThemeManager.IsDark ? "#F2A33A" : "#C2610A";
    public static string MeanColor => ThemeManager.IsDark ? "#7BD35B" : "#2E7D32";
    public static string LimitColor => ThemeManager.IsDark ? "#EF4444" : "#C62828";

    /// <summary>
    /// The span an axis shows when all values are equal: about one count of the instrument, so a constant reading is not blown up to quantization steps and a reading of exactly zero still gets a sensible scale.
    /// </summary>
    public static double ZeroSpan(string unit) => unit switch
    {
        "µm" or "λ" or "mm" or "mrad" or "" => 1e-3,
        _ => 0.1,
    };

    /// <summary>
    /// Autoscale limits for values between <paramref name="lo"/> and <paramref name="hi"/>: the data range plus a margin. Only when all values are
    /// (practically) equal the span is widened, relative to the value or to <see cref="ZeroSpan"/> – never to a fixed absolute span, so readings that
    /// vary a few fA around zero fill the plot.
    /// </summary>
    public static (double Lo, double Hi) AutoRange(double lo, double hi, string unit, double margin = 0.08)
    {
        if (!double.IsFinite(lo) || !double.IsFinite(hi)) return (-1, 1);
        if (hi < lo) (lo, hi) = (hi, lo);
        double c = (lo + hi) / 2, span = hi - lo;
        if (!(span > Math.Abs(c) * 1e-7))
        {
            span = Math.Max(Math.Abs(c) * 1e-4, ZeroSpan(unit));
            lo = c - span / 2; hi = c + span / 2;
        }
        return (lo - span * margin, hi + span * margin);
    }

    /// <summary>Base unit inside the brackets of an axis label ("I [A]" → "A", "σ [Ω per square]" → "Ω per square"), or "".</summary>
    public static string LabelUnit(string label)
    {
        int a = label.LastIndexOf('['), b = label.LastIndexOf(']');
        return a >= 0 && b > a ? label[(a + 1)..b] : "";
    }

    /// <summary>The SI prefix for an axis label unit: "Ω per square" and "Ω·cm" take a prefix on their first symbol.</summary>
    public static (double Factor, string Prefix) LabelPrefix(double magnitude, string labelUnit)
    {
        string head = labelUnit.Split(' ')[0];
        return Eng.AxisPrefix(magnitude, Eng.Prefixable(head) ? head : Eng.Prefixable(labelUnit) ? labelUnit : "");
    }

    /// <summary>Message in the middle of an empty plot, in the colors of the theme.</summary>
    public static void Note(Plot plot, string text)
    {
        bool dark = ThemeManager.IsDark;
        var a = plot.Add.Annotation(text, Alignment.MiddleCenter);
        a.LabelFontSize = 15;
        a.LabelFontColor = Hex(dark ? "#8C8C96" : "#6B6B75");
        a.LabelBackgroundColor = Hex("#00000000");
        a.LabelBorderColor = Hex("#00000000");
        a.LabelShadowColor = Hex("#00000000");
    }

    /// <summary>Colors of the theme for the plot: backgrounds, axes, grid, legend and the axis of every color scale (call it again after adding a color bar).</summary>
    public static void ApplyTheme(Plot plot)
    {
        bool dark = ThemeManager.IsDark;
        var fg = Hex(dark ? "#D6D6DC" : "#222222");
        plot.FigureBackground.Color = Hex(dark ? "#222227" : "#FFFFFF");
        plot.DataBackground.Color = Hex(dark ? "#1A1A1E" : "#FFFFFF");
        plot.Axes.Color(fg);
        // the color scale of a heat map has its own axis (ticks and labels), which Axes.Color does not reach
        foreach (var bar in plot.Axes.GetPanels().OfType<ScottPlot.Panels.ColorBar>())
        {
            var a = bar.Axis;
            a.Label.ForeColor = fg;
            a.TickLabelStyle.ForeColor = fg;
            a.MajorTickStyle.Color = fg;
            a.MinorTickStyle.Color = fg;
            a.FrameLineStyle.Color = fg;
        }
        plot.Grid.MajorLineColor = Hex(dark ? "#33333B" : "#E4E4EA");
        plot.Legend.BackgroundColor = Hex(dark ? "#2A2A31" : "#FAFAFA");
        plot.Legend.FontColor = fg;
        plot.Legend.OutlineColor = Hex(dark ? "#44444E" : "#CCCCCC");
    }

    // ------------------------------------------------------------------ the colors of the curves
    /// <summary>
    /// The colors for curves in every plot: 24 that are as different as possible and that can be named, in an order that gives the first ones the largest differences. Calculated, not guessed: the two that are nearest to each other are
    /// further apart than the nearest two of a usual list of 12. The first one is the color of the live curve.
    /// </summary>
    public static readonly string[] Colors = ["#4DA3FF", "#E17302", "#08C164", "#FF6DFE", "#FFED85", "#FC0561", "#1EF3FE", "#8F42FD", "#ADAFA6", "#8DFE01", "#FBC1F8", "#1E9A8F", "#936C54", "#B993ED", "#9C9507", "#1466FE", "#8DFEB0", "#B84C88", "#FEB174", "#6875AA", "#C805D2", "#088517", "#FA81A4", "#D4EFE9"];
    /// <summary>The same colors for the light theme.</summary>
    private static readonly string[] OnWhite = ["#0A66C2", "#F2560C", "#006E17", "#C309C4", "#907516", "#B4010C", "#489DB7", "#7609FE", "#6E6E78", "#39A80F", "#D76EAF", "#1C7573", "#783234", "#957DFD", "#574B06", "#0300EB", "#2F9E74", "#A3046A", "#BF7D2E", "#2D4975", "#5D0794", "#043719", "#E33561", "#93816F"];
    public static readonly string[] ColorNames = ["Blue", "Orange", "Green", "Magenta", "Yellow", "Red", "Cyan", "Violet", "Gray", "Lime", "Light pink", "Teal", "Brown", "Lavender", "Olive", "Royal blue", "Mint", "Rose", "Apricot", "Steel blue", "Purple", "Dark green", "Salmon", "Ice"];
    /// <summary>The color of a curve in a series, for example one curve for each level; after the last color the list starts again, with another <see cref="SeriesPattern"/>.</summary>
    public static string Series(int i) => Colors[i % Colors.Length]; public static LinePattern SeriesPattern(int i) => (i / Colors.Length % 3) switch { 1 => LinePattern.Dashed, 2 => LinePattern.Dotted, _ => LinePattern.Solid };

    /// <summary>
    /// Pairs of curve colors (dark mode, light mode): a curve drawn in one mode keeps its meaning after the switch (blue reference, red measurement,
    /// white / black live trace …).
    /// </summary>
    private static readonly (string Dark, string Light)[] ThemePairs =
    [
        ("#4DA3FF", "#0A66C2"), ("#7BD35B", "#2E7D32"), ("#F2A33A", "#C2610A"), ("#B48CF2", "#6A3FB5"), ("#EF5B5B", "#C62828"),
        ("#EF4444", "#C62828"), ("#FFD60A", "#B45309"), ("#8C8C96", "#6B6B75"), ("#D6D6DC", "#222222"), ("#FFFFFF", "#000000"),
        ("#F2C230", "#9A7400"), ("#2DD4BF", "#0F8B7E"), ("#E879F9", "#A21CAF"), ("#60A5FA", "#1D4ED8"), ("#93C5FD", "#2563EB"), ("#FB7185", "#BE123C"), ("#FACC15", "#A16207"),
        ("#34D399", "#047857"), ("#A3E635", "#4D7C0F"), ("#FDBA74", "#C2410C"), ("#86EFAC", "#15803D"), ("#F97316", "#9A3412"), ("#94A3B8", "#475569"), ("#22D3EE", "#0E7490"),
        .. Colors.Zip(OnWhite),
    ];

    /// <summary>The color for the current theme: a color of the other theme is replaced by its partner, any other color stays.</summary>
    /// <summary>Draws a plot on a part of another canvas, in pixels of the screen, without clearing what is around it.</summary>
    public static void DrawOn(Plot plot, SkiaSharp.SKCanvas canvas, float width, float height)
    {
        double scale = plot.ScaleFactor; var steps = plot.RenderManager.RenderActions.ToList(); plot.RenderManager.RenderActions.RemoveAll(a => a is ScottPlot.Rendering.RenderActions.ClearCanvas); int n = canvas.Save(); canvas.ClipRect(new(0, 0, width, height));
        try { plot.ScaleFactor = 1; plot.Render(canvas, new PixelRect(0, width, height, 0)); } finally { canvas.RestoreToCount(n); plot.ScaleFactor = scale; plot.RenderManager.RenderActions.Clear(); plot.RenderManager.RenderActions.AddRange(steps); }
    }
    public static string ForTheme(string hex)
    {
        if (string.IsNullOrEmpty(hex)) return hex;
        bool dark = ThemeManager.IsDark;
        foreach (var (d, l) in ThemePairs)
        {
            if (dark && string.Equals(hex, l, StringComparison.OrdinalIgnoreCase)) return d;
            if (!dark && string.Equals(hex, d, StringComparison.OrdinalIgnoreCase)) return l;
        }
        return hex;
    }

    /// <summary>After a switch of the theme: the colors of the theme and the text labels of a plot that is not drawn again from its data.</summary>
    public static void Retheme(WpfPlot control)
    {
        var p = control.Plot;
        ApplyTheme(p);
        var fg = Hex(ThemeManager.IsDark ? "#D6D6DC" : "#222222");
        foreach (var t in p.GetPlottables().OfType<ScottPlot.Plottables.Text>()) t.LabelFontColor = fg;
        control.Refresh();
    }

    /// <summary>Left-drag pan, right-drag zoom, wheel zoom, middle-drag zoom rectangle, middle click = fit (CTRL / SHIFT lock an axis).</summary>
    /// <summary>The fixed ends of the axes: x low and high, y low and high; null = as it is.</summary>
    public static void Hold(Plot p, double?[] ends) { var l = p.Axes.GetLimits(); double x0 = ends[0] ?? l.Left, x1 = ends[1] ?? l.Right, y0 = ends[2] ?? l.Bottom, y1 = ends[3] ?? l.Top; if (x1 > x0 && (ends[0] ?? ends[1]) != null) p.Axes.SetLimitsX(x0, x1); if (y1 > y0 && (ends[2] ?? ends[3]) != null) p.Axes.SetLimitsY(y0, y1); }
    public static void ConfigureMouse(WpfPlot control, Action fit, Action? userMoved = null)
    {
        var r = control.UserInputProcessor.UserActionResponses;
        r.Clear();
        r.Add(new SPR.MouseDragZoomRectangle(SPI.StandardMouseButtons.Middle) { SecondaryMouseButton = SPI.StandardMouseButtons.Left, SecondaryKey = SPI.StandardKeys.Alt });
        var pan = new SPR.MouseDragPan(SPI.StandardMouseButtons.Left);
        pan.KeysThatLockY.Clear(); pan.KeysThatLockY.Add(SPI.StandardKeys.Control);
        pan.KeysThatLockX.Clear(); pan.KeysThatLockX.Add(SPI.StandardKeys.Shift);
        r.Add(pan);
        var zoom = new SPR.MouseDragZoom(SPI.StandardMouseButtons.Right);
        zoom.KeysThatLockY.Clear(); zoom.KeysThatLockY.Add(SPI.StandardKeys.Control);
        zoom.KeysThatLockX.Clear(); zoom.KeysThatLockX.Add(SPI.StandardKeys.Shift);
        r.Add(zoom);
        r.Add(new SPR.MouseWheelZoom(SPI.StandardKeys.Shift, SPI.StandardKeys.Control));
        r.Add(new SPR.SingleClickContextMenu(SPI.StandardMouseButtons.Right));
        r.Add(new SPR.SingleClickResponse(SPI.StandardMouseButtons.Middle, (_, _) => control.Dispatcher.BeginInvoke(fit)));
        control.PreviewMouseWheel += (_, _) => { SyncModifiers(control); userMoved?.Invoke(); };
        System.Windows.Point down = default; // the mouse always moves a little during a click: only a real drag is another view
        control.PreviewMouseDown += (_, e) => { SyncModifiers(control); down = e.GetPosition(control); };
        control.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed && e.RightButton != MouseButtonState.Pressed && e.MiddleButton != MouseButtonState.Pressed) return;
            SyncModifiers(control); if ((e.GetPosition(control) - down).Length > 5) userMoved?.Invoke();
        };
    }

    /// <summary>ScottPlot only sees CTRL / SHIFT / ALT with keyboard focus: copy the real state on every mouse event.</summary>
    public static void SyncModifiers(WpfPlot control)
    {
        var ks = control.UserInputProcessor.KeyState;
        ks.Reset();
        var m = Keyboard.Modifiers;
        if (m.HasFlag(ModifierKeys.Control)) ks.Add(SPI.StandardKeys.Control);
        if (m.HasFlag(ModifierKeys.Shift)) ks.Add(SPI.StandardKeys.Shift);
        if (m.HasFlag(ModifierKeys.Alt)) ks.Add(SPI.StandardKeys.Alt);
    }

    // ============================================================================================== engineering units on an axis
    /// <summary>The prefix of an axis from its limits: the largest value shown decides (1.2 mV → mV, 10 kΩ → kΩ, 4 fA → fA).</summary>
    public static (double Factor, string Prefix) AxisScale(Plot plot, bool vertical, string unit)
    {
        var lim = plot.Axes.GetLimits();
        double a = vertical ? Math.Max(Math.Abs(lim.Top), Math.Abs(lim.Bottom)) : Math.Max(Math.Abs(lim.Left), Math.Abs(lim.Right));
        return Eng.AxisPrefix(a, unit);
    }

    /// <summary>Tick labels in the engineering unit of the values (fA, mV, GΩ …) instead of a scientific notation; the caller puts the prefix in the axis title.</summary>
    public static void EngineeringTicks(Plot plot, bool vertical, Func<string> unit)
    {
        var tg = new ScottPlot.TickGenerators.NumericAutomatic
        {
            LabelFormatter = v =>
            {
                var lim = plot.Axes.GetLimits();
                var (f, _) = AxisScale(plot, vertical, unit());
                double span = (vertical ? Math.Abs(lim.Top - lim.Bottom) : Math.Abs(lim.Right - lim.Left)) / f;
                int dec = span > 0 ? Math.Clamp((int)Math.Ceiling(-Math.Log10(span / 8)), 0, 9) : 3;
                double x = v / f;
                if (Math.Abs(x) < span * 1e-9) x = 0;                   // no "-0" at the zero line
                return x.ToString("0." + new string('#', dec + 1), Eng.Inv);
            },
        };
        if (vertical) plot.Axes.Left.TickGenerator = tg; else plot.Axes.Bottom.TickGenerator = tg;
    }

    /// <summary>
    /// A value in the engineering unit of an axis (factor <paramref name="fa"/>, prefix <paramref name="pa"/>), with the resolution of a displayed reading
    /// (<paramref name="template"/> "+00.0003", <paramref name="templateUnit"/> "pA": 0.1 fA steps → one decimal on a fA axis). Without a template: two
    /// decimals more than the ticks of an axis spanning <paramref name="span"/>.
    /// </summary>
    public static string InAxisUnit(double v, double fa, string pa, string unit, string? template, string? templateUnit, double span)
    {
        if (double.IsNaN(v)) return "—";
        int dec = -1;
        if (template != null && templateUnit != null)
        {
            var t = template.Trim().TrimStart('+', '−', '-');
            string prefix = templateUnit.EndsWith(unit, StringComparison.Ordinal) ? templateUnit[..^unit.Length] : "?";
            double fd = prefix switch { "f" => 1e-15, "p" => 1e-12, "n" => 1e-9, "µ" => 1e-6, "m" => 1e-3, "" => 1, "k" => 1e3, "M" => 1e6, "G" => 1e9, "T" => 1e12, "P" => 1e15, _ => double.NaN };
            int dot = t.IndexOf('.');
            if (!double.IsNaN(fd) && t.Length > 0 && t.All(c => char.IsDigit(c) || c == '.'))
                dec = Math.Max(0, (dot < 0 ? 0 : t.Length - dot - 1) + (int)Math.Round(Math.Log10(fa / fd)));
        }
        if (dec < 0)
        {
            double s = span / fa;
            dec = s > 0 ? Math.Clamp((int)Math.Ceiling(-Math.Log10(s / 8)) + 2, 0, 9) : 6;
        }
        double x = v / fa;
        return (x < 0 ? "−" : "+") + Math.Abs(x).ToString("F" + Math.Min(dec, 12), Eng.Inv) + " " + pa + unit;
    }

    /// <summary>Moving average over <paramref name="n"/> values (NaN skipped); only for the display.</summary>
    public static double[] Smooth(double[] v, int n)
    {
        if (n <= 1 || v.Length == 0) return v;
        var r = new double[v.Length];
        double sum = 0; var q = new Queue<double>();
        for (int i = 0; i < v.Length; i++)
        {
            if (!double.IsNaN(v[i])) { q.Enqueue(v[i]); sum += v[i]; }
            if (q.Count > n) sum -= q.Dequeue();
            r[i] = q.Count > 0 ? sum / q.Count : double.NaN;
        }
        return r;
    }

    /// <summary>Horizontal line (mean, σ, limit); the text goes into the legend (null: no legend entry).</summary>
    public static void AddLine(Plot plot, double y, string color, LinePattern pattern, string? legend)
    {
        var h = plot.Add.HorizontalLine(y);
        h.Color = Hex(color);
        h.LineWidth = 1.2f;
        h.LinePattern = pattern;
        h.EnableAutoscale = false;
        h.ExcludeFromLegend = legend == null;
        if (legend != null) h.LegendText = legend;
    }

    /// <summary>Vertical dashed ruler line at <paramref name="x"/>.</summary>
    public static void AddRuler(Plot plot, double x)
    {
        var vl = plot.Add.VerticalLine(x);
        vl.Color = Hex(ThemeManager.IsDark ? "#FFD60A" : "#B45309");
        vl.LineWidth = 1.2f;
        vl.LinePattern = LinePattern.Dashed;
        vl.ExcludeFromLegend = true;
    }

    /// <summary>For the self test: gets the text instead of the clipboard, which belongs to the user.</summary>
    internal static Action<string>? CopyTo;
    /// <summary>Puts tab separated text on the clipboard (paste into Excel).</summary>
    public static void CopyText(string text)
    {
        if (CopyTo != null) { CopyTo(text); return; }
        try { Clipboard.SetText(text); }
        catch (Exception ex) { Views.ThemedMessageBox.Show("Copy failed: " + ex.Message, AppInfo.ShortName, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>A number for the clipboard and CSV files: scientific notation, invariant culture (see <see cref="Eng.Sci"/>).</summary>
    public static string N(double v) => Eng.Sci(v);

    public static (int w, int h) ImageSize(FrameworkElement el)
    {
        var src = PresentationSource.FromVisual(el);
        double scale = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        return (Math.Max(400, (int)(el.ActualWidth * scale)), Math.Max(300, (int)(el.ActualHeight * scale)));
    }

    public static void SavePng(BitmapSource picture, string file)
    {
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(picture));
        using var f = File.Create(file); e.Save(f);
    }

    public static void SaveImage(WpfPlot control, string defaultName, Window? owner)
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save plot image", Filter = "PNG image|*.png|JPEG image|*.jpg|SVG vector image|*.svg|Bitmap|*.bmp",
            InitialDirectory = AppPaths.DataDir, FileName = $"{defaultName}_{DateTime.Now:yyyyMMdd_HHmmss}.png",
        };
        if (FileDialogs.Show(dlg, owner) != true) return;
        try
        {
            var (w, h) = ImageSize(control);
            var ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if (ext == ".svg") { control.Plot.SaveSvg(dlg.FileName, w, h); return; }
            if (ext is ".jpg" or ".jpeg") control.Plot.SaveJpeg(dlg.FileName, w, h, 95);
            else if (ext == ".bmp") control.Plot.SaveBmp(dlg.FileName, w, h);
            else control.Plot.SavePng(dlg.FileName, w, h);
        }
        catch (Exception ex) { Views.ThemedMessageBox.Show("Saving the image failed: " + ex.Message, AppInfo.ShortName, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    public static void CopyImage(WpfPlot control)
    {
        try
        {
            var (w, h) = ImageSize(control);
            var bytes = control.Plot.GetImageBytes(w, h, ImageFormat.Png);
            using var ms = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.StreamSource = ms; bmp.EndInit();
            Clipboard.SetImage(bmp);
        }
        catch (Exception ex) { Views.ThemedMessageBox.Show("Copy failed: " + ex.Message, AppInfo.ShortName, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>The names in the menu of a plot, "-" for a divider (for the self test).</summary>
    public static string[] MenuNames(WpfPlot control) => control.Menu is WpfPlotMenu m ? [.. m.ContextMenuItems.Select(i => i.IsSeparator ? "-" : i.Label)] : [];
    /// <summary>A divider line in the menu of a plot.</summary>
    public static readonly (string Text, Action Do) Divider = ("-", () => { });
    /// <summary>Context menu: image, copy, the caller's items in sections, help. Never two dividers after each other. The scales and the legend have buttons in the toolbar of the plot.</summary>
    public static void BuildMenu(WpfPlot control, string imageName, params (string Text, Action Do)[] items)
    {
        var menu = control.Menu;
        if (menu == null) return;
        menu.Clear();
        menu.Add("Save image…", _ => SaveImage(control, imageName, Window.GetWindow(control)));
        menu.Add("Copy image to clipboard", _ => CopyImage(control));
        bool line = true;
        foreach (var (text, act) in items) { if (text == Divider.Text) { line = true; continue; } if (line) menu.AddSeparator(); line = false; menu.Add(text, _ => act()); }
        menu.AddSeparator();
        menu.Add("Help: mouse navigation and zoom shortcuts…", _ => NavigationHelpWindow.ShowFor(Window.GetWindow(control)));
    }
}

/// <summary>Mouse and keyboard navigation of the plots (right-click menu of every plot).</summary>
public sealed class NavigationHelpWindow : Window
{
    private static NavigationHelpWindow? _open;

    public static void ShowFor(Window? owner)
    {
        if (_open != null) { _open.Activate(); return; }
        _open = new NavigationHelpWindow();
        if (owner is { IsLoaded: true }) _open.Owner = owner;
        _open.Closed += (_, _) => _open = null;
        _open.Show();
    }

    private NavigationHelpWindow()
    {
        Title = "Plot navigation";
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "AppBackground");
        SetResourceReference(ForegroundProperty, "TextPrimary");
        var rows = new (string, string)[]
        {
            ("Left mouse drag", "Scroll (pan) the plot. Ctrl + drag: horizontal only, Shift + drag: vertical only."),
            ("Right mouse drag", "Zoom around the point where the drag starts: drag right / up to zoom in, left / down to zoom out. Ctrl: horizontal only, Shift: vertical only."),
            ("Mouse wheel", "Zoom in / out at the pointer. Shift + wheel: vertical only, Ctrl + wheel: horizontal only."),
            ("Middle mouse drag, or Alt + left drag", "Zoom into a rectangle (select a region). Alt + left drag is for mice without a usable middle button."),
            ("Middle click", "Fit all: scales the axes one time to all data. Auto X and Auto Y stay as they are."),
            ("Right click", "This menu: save or copy the image, export CSV, copy the data to the clipboard (tab separated, for Excel), marker, fit all, legend position, this help."),
            ("Previous view", "Undo the last zoom or scroll: the ↶ button in the toolbar or the right-click menu."),
            ("Cursors A and B", "Right click ‘Cursor A here’, or the cursor button. Drag the lines with the left mouse button; the box shows the values at both, the difference and the slope. Click the button again, or right click ‘Remove cursor’, to remove them."),
            ("Own window", "The arrow at the top right of a plot gives it its own window, for example for another screen. Close that window to put it back."),
            ("Axis limits", "The ‘Axis limits’ button opens a list in which the minimum and maximum of every axis can be typed. A typed limit stays fixed (pin), the other one keeps following the data."),
            ("Click in the time plot", "Places the marker line and shows the stored spectrum of that moment. The line moves along with the spectra. Double click on the line, or the right mouse button: takes it away. Ctrl with the left and right arrow key goes to the previous and the next one (with Shift too: 10), Home and End to the first and the newest."),
        };
        var grid = new System.Windows.Controls.Grid { Margin = new Thickness(0, 6, 0, 0) };
        grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(500) });
        for (int i = 0; i < rows.Length; i++)
        {
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition());
            var k = new System.Windows.Controls.TextBlock { Text = rows[i].Item1, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 16, 4) };
            var v = new System.Windows.Controls.TextBlock { Text = rows[i].Item2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };
            System.Windows.Controls.Grid.SetRow(k, i); System.Windows.Controls.Grid.SetRow(v, i); System.Windows.Controls.Grid.SetColumn(v, 1);
            grid.Children.Add(k); grid.Children.Add(v);
        }
        var close = new System.Windows.Controls.Button { Content = "Close", Width = 90, IsDefault = true, IsCancel = true, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        close.Click += (_, _) => Close();
        var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new System.Windows.Controls.TextBlock { Text = "Plot navigation", FontSize = 18, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(grid);
        panel.Children.Add(close);
        Content = panel;
    }
}
