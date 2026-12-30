// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>A box for a value with a unit: shows "88 mA", accepts "50m", "50 mA", "0.05 A". A number without a letter is in the unit itself. Enter applies, Esc reverts. The tooltip starts with the range.</summary>
public sealed class ValueBox : TextBox
{
    private readonly Func<double> _get;
    private readonly Func<double, Task> _set;
    private readonly double _min, _max; private string _tipNow = "";
    /// <summary>What the value is, for the tooltip.</summary>
    public string About { get; set; } = "";
    /// <summary>For a range that depends on other settings, for example on the connector. Null: the fixed range.</summary>
    public Func<(double Lo, double Hi)>? Limits { get; set; }
    /// <summary>For a range that is not simply from one value to another.</summary>
    public Func<string>? LimitsText { get; set; }
    public (double Lo, double Hi) Allowed => Limits?.Invoke() ?? (_min, _max);
    /// <summary>The range as text, as in the tooltip.</summary>
    public string RangeText { get { var (a, b) = Allowed; return LimitsText?.Invoke() ?? Eng.RangeText(a, b, Unit); } }
    /// <summary>The tooltip: the range is the first line. It is made again when the range has changed.</summary>
    public void Explain() { var (a, b) = Allowed; string t = Eng.FieldTip(RangeText, About, Unit, a, b, EnterText); if (t != _tipNow || ToolTip == null) ToolTip = _tipNow = t; }
    private const string EnterText = "Enter applies, Esc cancels.";
    private readonly int _digits;
    private readonly Func<string> _unit;
    public string Unit => _unit();
    /// <summary>Leaving the box does not apply the value (settings of the instrument); otherwise it does (settings of the application).</summary>
    public bool EnterOnly { get; init; }
    /// <summary>The user typed something that is not applied yet.</summary>
    public bool IsModified => Text.Trim() != Show(_get());
    /// <summary>Error messages of a refused value.</summary>
    public static Action<string>? Report { get; set; }

    public ValueBox(string unit, Func<double> get, Func<double, Task> set, double min, double max, int digits = 5) : this(() => unit, get, set, min, max, digits) { }

    /// <summary>With a unit that can change (the setpoint: A or W).</summary>
    public ValueBox(Func<string> unit, Func<double> get, Func<double, Task> set, double min, double max, int digits = 5)
    {
        (_unit, _get, _set, _min, _max, _digits) = (unit, get, set, min, max, digits);
        Style = (Style)Application.Current.FindResource("ParamBox");
        MinWidth = 92; if (App.Testing) Entry.All.Add(new(this, () => Unit, () => Allowed, Read)); ToolTipService.SetShowOnDisabled(this, true); ToolTipOpening += (_, _) => Explain();
        Refresh();
        GotKeyboardFocus += (_, _) => SelectAll();
        PreviewMouseLeftButtonDown += (_, e) => { if (!IsKeyboardFocusWithin) { Focus(); e.Handled = true; } };
        LostKeyboardFocus += async (_, _) =>
        {
            if (!EnterOnly) { await ApplyAsync(); return; }
            // a value of the instrument: only Enter applies it, as in the author's other applications
            if (Text.Trim() != Show(_get())) { Report?.Invoke($"{Text.Trim()} was not applied: press Enter to apply a value."); Refresh(true); }
        };
        PreviewKeyDown += async (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; await ApplyAsync(); SelectAll(); }
            else if (e.Key == Key.Escape) { e.Handled = true; Refresh(true); MainWindow.Free(); }
        };
    }

    /// <summary>When it is not empty: this text stands for <see cref="NoValue"/>, which means "no value".</summary>
    public string Unknown { get; set; } = ""; /// <summary>The number for "no value": 0, or NaN where 0 is a normal value.</summary>
    public double NoValue { get; set; }
    private string Show(double v) => Unknown.Length > 0 && v.Equals(NoValue) ? Unknown : Eng.Neat(v, Unit, _digits); // 0 is shown in the unit itself, as a number without a letter is read

    /// <summary>Shows the present value (not while the user types).</summary>
    public void Refresh(bool force = false)
    {
        if (IsKeyboardFocusWithin && !force && Text != _last) return; // the user is typing; a box that only has the focus follows the value
        string t = Show(_get()); if (t != Text) { bool all = Text.Length > 0 && SelectionLength == Text.Length; Put(t); if (all) SelectAll(); }
        ClearValue(BorderBrushProperty); Explain();
    }

    private string _last = ""; private void Put(string t) => Text = _last = t;

    /// <summary>What a typed text means here: the value, or why it is refused.</summary>
    public (double? Value, string Error) Read(string text)
    {
        string t = text.Trim(); if (Unknown.Length > 0 && (t.Length == 0 || t is "-" or "–" or "−" || t.Equals(Unknown, StringComparison.OrdinalIgnoreCase))) return (NoValue, ""); if (!Eng.TryParseUnit(t, Unit, out double v)) return (null, Eng.NotValue(t, Unit));
        var (lo, hi) = Allowed; return v < lo * (1 - Math.Sign(lo) * 1e-9) - 1e-15 || v > hi * (1 + Math.Sign(hi) * 1e-9) + 1e-15 ? (null, $"{Eng.Bound(v, Unit)} is out of range: {RangeText}.{Eng.Meant(t, Unit, lo, hi, _get())}") : (v, "");
    }
    /// <returns>False when the text was refused.</returns>
    public async Task<bool> ApplyAsync()
    {
        string shown = Show(_get());
        if (Text.Trim() == shown) return true;
        var (v, error) = Read(Text); if (v is { } ok) return await SetAsync(ok); Fail(error); return false;
    }

    private async Task<bool> SetAsync(double v)
    {
        try { await _set(v); ClearValue(BorderBrushProperty); }
        catch (Exception ex) { Fail(ex.Message); return false; }
        Put(Show(_get())); return true;
    }

    /// <summary>Sets a value as if it was typed (step buttons, tests).</summary>
    public async Task EnterAsync(string text) { Text = text; await ApplyAsync(); }

    private void Fail(string message)
    {
        SetResourceReference(BorderBrushProperty, "ErrorBrush");
        Report?.Invoke(message);
        Put(Show(_get()));
    }
}

/// <summary>Every box for a number that was made, only while the program tests itself: the test checks that all of them read a number in the same way.</summary>
public sealed record Entry(FrameworkElement Box, Func<string> Unit, Func<(double Lo, double Hi)> Range, Func<string, (double? Value, string Error)> Read) { public static readonly List<Entry> All = []; }

/// <summary>Small helpers for the views.</summary>
public static class UiKit
{
    public static ValueBox Value(string unit, Func<double> get, Func<double, Task> set, double min, double max, string tip = "", int digits = 5)
    { var b = new ValueBox(unit, get, set, min, max, digits) { About = tip }; b.Explain(); return b; }

    public static ValueBox Value(string unit, Func<double> get, Action<double> set, double min, double max, string tip = "", int digits = 5)
        => Value(unit, get, v => { set(v); return Task.CompletedTask; }, min, max, tip, digits);

    public static Style Style(string key) => (Style)Application.Current.FindResource(key);

    /// <summary>Two low arrow buttons above each other, beside a value box: they take only 22 px of its width.</summary>
    public static StackPanel UpDown(Action up, Action down, string upTip, string downTip)
    {
        var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Width = 22 }; foreach (var (glyph, a, tip) in new[] { ("\uE70E", up, upTip), ("\uE70D", down, downTip) }) { var t = new TextBlock { Text = glyph, FontSize = 9, FontFamily = (FontFamily)Application.Current.FindResource("IconFont") }; t.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); var b = new System.Windows.Controls.Primitives.RepeatButton { Style = Style("GhostButton"), ContentTemplate = null, Content = t, Padding = new Thickness(0), Height = 14, MinHeight = 0, MinWidth = 0, ToolTip = tip, Delay = 600, Interval = 250 }; System.Windows.Automation.AutomationProperties.SetName(b, tip); b.Click += (_, _) => a(); s.Children.Add(b); } return s;
    }
    /// <summary>A field with an arrow at each side: lower at the left, higher at the right, as on the axis of the plot. Holding a button goes on.</summary>
    public static DockPanel Sides(FrameworkElement main, Action lower, Action higher, string lowerTip, string higherTip, string help)
    {
        var d = new DockPanel(); foreach (var (glyph, a, tip, side) in new[] { ("\uE76B", lower, lowerTip, Dock.Left), ("\uE76C", higher, higherTip, Dock.Right) }) { var t = new TextBlock { Text = glyph, FontSize = 12, FontFamily = (FontFamily)Application.Current.FindResource("IconFont") }; t.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary"); var b = new System.Windows.Controls.Primitives.RepeatButton { Style = Style("GhostButton"), ContentTemplate = null, Content = t, Padding = new Thickness(0), Width = 20, Height = 28, MinHeight = 0, MinWidth = 0, ToolTip = tip, Delay = 600, Interval = 250, Margin = side == Dock.Left ? new Thickness(0, 0, 2, 0) : new Thickness(2, 0, 0, 0) }; System.Windows.Automation.AutomationProperties.SetName(b, tip.Split('\n')[0]); b.Help(help); b.Click += (_, _) => a(); DockPanel.SetDock(b, side); d.Children.Add(b); } d.Children.Add(main); return d;
    }
    public static Button IconButton(string glyph, string tip, Action click, string? text = null, string style = "GhostButton")
    {
        var b = new Button { Tag = glyph, Content = text, ToolTip = tip, Style = Style(style) };
        b.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>A button with symbol and text, below other content.</summary>
    public static Button Button2(string text, string glyph, string tip, Action? click)
    {
        var b = new Button { Content = text, Tag = glyph, ToolTip = tip, Style = Style("ModeButton"), Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        if (click != null) b.Click += (_, _) => click();
        return b;
    }

    public static ToggleButton Toggle(string glyph, string tip, bool on, Action<bool> click, string? text = null, string style = "GhostToggle")
    {
        var b = new ToggleButton { Tag = glyph, Content = text, ToolTip = tip, IsChecked = on, Style = Style(style) };
        if (style != "GhostToggle") b.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
        b.Click += (_, _) => click(b.IsChecked == true);
        return b;
    }

    public static Border Box(params UIElement[] items)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var i in items) sp.Children.Add(i);
        return new Border { Style = Style("ToolbarBox"), Margin = new Thickness(0, 0, 6, 4), Padding = new Thickness(4, 2, 4, 2), Child = sp };
    }

    public static System.Windows.Shapes.Rectangle Separator() => new() { Style = Style("ToolbarSeparator") };
    public static TextBlock Caption(string text) => new() { Text = text, Style = Style("BannerCaption") };

    public static TextBlock Glyph(string glyph, double size = 15, string brush = "AccentBrush")
    {
        var t = new TextBlock { Text = glyph, FontSize = size, FontFamily = (FontFamily)Application.Current.FindResource("IconFont"), VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static TextBlock Colored(string text, string brush, double size = 0, bool bold = false)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        if (size > 0) t.FontSize = size;
        if (bold) t.FontWeight = FontWeights.SemiBold;
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    /// <summary>
    /// A scrollable side panel with the slim scroll bar (6 px): always in the middle of its own strip with 2 px at both sides, between the cards and the next element.
    /// Without scroll bar the gap is as wide as between the cards (8 px).
    /// </summary>
    /// <param name="cards">The content is a stack of cards: their own right margin is taken away, the strip of the bar is the gap.</param>
    /// <param name="atWindowEdge">The panel is at the right side of the main window: it uses the 6 px margin of the window too.</param>
    /// <param name="inCard">The panel is in a card with this padding at the right: the bar is between the content and the border of the card.</param>
    /// <param name="left">Moves the content to the left (a panel beside another one that already has the gap).</param>
    /// <summary>A border that can be moved, in the gap between two rows or columns of a grid (<paramref name="gap"/> is the number of that gap). The share of the first part is remembered; a double click gives the share of the start again.</summary>
    public static GridSplitter Splitter(Grid g, int gap, bool rows, Func<double> share, Action<double> set, double start = .5)
    {
        void Now() { double p = Math.Clamp(share(), .05, .95); var (a, b) = (new GridLength(p, GridUnitType.Star), new GridLength(1 - p, GridUnitType.Star)); if (rows) (g.RowDefinitions[gap - 1].Height, g.RowDefinitions[gap + 1].Height) = (a, b); else (g.ColumnDefinitions[gap - 1].Width, g.ColumnDefinitions[gap + 1].Width) = (a, b); }
        var s = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Background = System.Windows.Media.Brushes.Transparent, Focusable = false, ResizeDirection = rows ? GridResizeDirection.Rows : GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext, ToolTip = $"Drag: another {(rows ? "height" : "width")}. Double click: the sizes of the start" }; ToolTipService.SetInitialShowDelay(s, 900);
        if (rows) { Grid.SetRow(s, gap); Grid.SetColumnSpan(s, Math.Max(1, g.ColumnDefinitions.Count)); } else { Grid.SetColumn(s, gap); Grid.SetRowSpan(s, Math.Max(1, g.RowDefinitions.Count)); } s.DragCompleted += (_, _) => { g.UpdateLayout(); double a = rows ? g.RowDefinitions[gap - 1].ActualHeight : g.ColumnDefinitions[gap - 1].ActualWidth, b = rows ? g.RowDefinitions[gap + 1].ActualHeight : g.ColumnDefinitions[gap + 1].ActualWidth; if (a + b > 0) set(a / (a + b)); };
        s.MouseDoubleClick += (_, e) => { set(start); Now(); e.Handled = true; }; Now(); g.Children.Add(s); return s;
    }
    /// <summary>The same for a first row with a height in pixels, which stays when the window changes: a box with a number above a plot.</summary>
    public static GridSplitter TopSplitter(Grid g, Func<double> height, Action<double> set, double start)
    {
        void Now() => g.RowDefinitions[0].Height = new GridLength(height()); var s = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Background = System.Windows.Media.Brushes.Transparent, Focusable = false, ResizeDirection = GridResizeDirection.Rows, ResizeBehavior = GridResizeBehavior.PreviousAndNext, ToolTip = "Drag: another height. Double click: the size of the start" }; ToolTipService.SetInitialShowDelay(s, 900); Grid.SetRow(s, 1);
        s.DragCompleted += (_, _) => { g.UpdateLayout(); set(g.RowDefinitions[0].ActualHeight); }; s.MouseDoubleClick += (_, e) => { set(start); Now(); e.Handled = true; }; Now(); g.Children.Add(s); return s;
    }
    /// <summary>The border above a last row with a height in pixels.</summary>
    public static GridSplitter BottomSplitter(Grid g, int gap, Action<double> set, double start)
    {
        var s = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Background = System.Windows.Media.Brushes.Transparent, Focusable = false, ResizeDirection = GridResizeDirection.Rows, ResizeBehavior = GridResizeBehavior.PreviousAndNext, ToolTip = "Drag: another height. Double click: the size of the start" }; ToolTipService.SetInitialShowDelay(s, 900); Grid.SetRow(s, gap);
        s.DragCompleted += (_, _) => { g.UpdateLayout(); set(g.RowDefinitions[gap + 1].ActualHeight); }; s.MouseDoubleClick += (_, e) => { set(start); e.Handled = true; }; g.Children.Add(s); return s;
    }
    /// <summary>A click on the only selected line of a list takes the selection away. With Ctrl or Shift, and for a double click, the list works as always.</summary>
    public static ListBox ClickAgainClears(ListBox list)
    {
        list.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount != 1 || System.Windows.Input.Keyboard.Modifiers != System.Windows.Input.ModifierKeys.None || list.SelectedItems.Count != 1) return; var d = e.OriginalSource as DependencyObject; while (d != null && d is not (ListBoxItem or System.Windows.Controls.Primitives.ButtonBase)) d = d is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            if (d is ListBoxItem { IsSelected: true } i) { list.UnselectAll(); i.Focus(); e.Handled = true; }
        }; return list;
    }
    public static ScrollViewer Side(FrameworkElement content, bool cards = true, bool atWindowEdge = false, double inCard = 0, double left = 0)
    {
        var m = content.Margin;
        content.Margin = new Thickness(m.Left - left, m.Top, m.Right - (cards ? 8 : 0), m.Bottom);
        return new ScrollViewer
        {
            Style = Style("SideScrollViewer"), Content = content, Focusable = false, Tag = inCard > 0 ? inCard : 8.0,
            Margin = new Thickness(0, 0, atWindowEdge ? -6 : -inCard, 0),
        };
    }

    public static Brush HexBrush(string hex) => (Brush)new BrushConverter().ConvertFromString(PlotKit.ForTheme(hex))!;
    public static Brush Brush(string key) => (Brush)Application.Current.FindResource(key);

    /// <summary>A chip: rounded label with a colored border.</summary>
    public static (Border Box, TextBlock Text) Chip(string text, string brush, string? tip = null)
    {
        var t = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        var b = new Border { Style = Style("ChipBorder"), Child = t, ToolTip = tip, Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(8, 1, 8, 2) };
        b.SetResourceReference(Border.BorderBrushProperty, brush);
        return (b, t);
    }

    public static void SetChip((Border Box, TextBlock Text) chip, string text, string brush)
    {
        chip.Text.Text = text;
        chip.Text.SetResourceReference(TextBlock.ForegroundProperty, brush);
        chip.Box.SetResourceReference(Border.BorderBrushProperty, brush);
    }

    /// <summary>Text with **bold** parts.</summary>
    public static TextBlock Rich(string text, double size = 13.5, bool secondary = false)
    {
        var t = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = size, LineHeight = size * 1.5 };
        t.SetResourceReference(TextBlock.ForegroundProperty, secondary ? "TextSecondary" : "TextPrimary");
        SetRich(t, text);
        return t;
    }
    /// <summary>New text with **bold** parts for a text from <see cref="Rich"/> (setting Text would show the asterisks).</summary>
    public static void SetRich(TextBlock t, string text)
    {
        t.Inlines.Clear();
        var parts = text.Split("**");
        for (int i = 0; i < parts.Length; i++) if (parts[i].Length > 0) t.Inlines.Add(new Run(parts[i]) { FontWeight = i % 2 == 1 ? FontWeights.SemiBold : FontWeights.Normal });
    }
}

/// <summary>The navigation buttons that every plot has: fit, automatic scales, zoom, scroll, previous view, axis limits, ruler, cursors, legend, grid.</summary>
public sealed class PlotNavBar
{
    private readonly MultiPlot _p;
    private readonly ToggleButton _autoX, _autoY, _ruler, _cursors, _levels;
    private readonly Button _back, _limits;
    public Border[] Boxes { get; }

    public PlotNavBar(MultiPlot plot, string legendName, Func<bool> grid, Action<bool> setGrid, Action<bool, bool>? autoChanged = null)
    {
        _p = plot;
        _autoX = DrawnIcons.Toggle("auto x", "Auto X: the x axis always shows all data. Zooming or scrolling with the mouse switches it off.", plot.AutoX, on => { _p.SetAuto(on, _p.AutoY); autoChanged?.Invoke(_p.AutoX, _p.AutoY); });
        _autoY = DrawnIcons.Toggle("auto y", "Auto Y: the y axes are scaled to the visible data. Zooming or scrolling with the mouse switches it off.", plot.AutoY, on => { _p.SetAuto(_p.AutoX, on); autoChanged?.Invoke(_p.AutoX, _p.AutoY); });
        _back = UiKit.IconButton("", "Previous view: undo the last zoom or scroll", _p.Back);
        _limits = PlotTools.LimitsButton(_p);
        _ruler = UiKit.Toggle("", "Ruler: a vertical line that follows the mouse and shows the values of all curves", false, _p.SetRuler);
        (_cursors, _levels) = PlotTools.Cursors(_p);
        Button? leg = null;
        leg = UiKit.IconButton("", "Legend: position and background", () => LegendOptions.For(legendName).OpenMenu(leg));
        Boxes =
        [
            UiKit.Box(UiKit.IconButton("", "Fit all: scales both axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.", _p.FitAll), _autoX, _autoY, _back, _limits),
            UiKit.Box(UiKit.IconButton("", "Zoom in (both axes). Mouse: wheel, Ctrl = x only, Shift = y only; middle drag = rectangle", () => _p.Zoom(0.6, 0.6)),
                      UiKit.IconButton("", "Zoom out (both axes)", () => _p.Zoom(1 / 0.6, 1 / 0.6)),
                      UiKit.IconButton("", "Scroll left. Mouse: left drag", () => _p.Pan(-0.25, 0)), UiKit.IconButton("", "Scroll right", () => _p.Pan(0.25, 0)),
                      UiKit.IconButton("", "Scroll up", () => _p.Pan(0, 0.2)), UiKit.IconButton("", "Scroll down", () => _p.Pan(0, -0.2))),
            UiKit.Box(_ruler, _cursors, _levels, leg, UiKit.Toggle("", "Grid lines", grid(), on => { setGrid(on); _p.ShowGrid = on; _p.Redraw(); })),
        ];
        _p.ViewChanged += Update;
        Update();
    }

    public void Update()
    {
        (_autoX.IsChecked, _autoY.IsChecked, _back.IsEnabled, _cursors.IsChecked, _levels.IsChecked, _ruler.IsChecked) = (_p.AutoX, _p.AutoY, _p.CanGoBack, _p.CursorsOn, _p.LevelsOn, _p.RulerOn);
    }

    /// <summary>The list with the limits of all axes.</summary>
    public static Popup OpenLimits(MultiPlot _p, UIElement _limits)
    {
        var g = new Grid { Margin = new Thickness(12) };
        foreach (var w in new[] { 150.0, 152, 152 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
        void Put(UIElement e, int r, int c) { while (g.RowDefinitions.Count <= r) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetRow(e, r); Grid.SetColumn(e, c); g.Children.Add(e); }
        Put(new TextBlock { Text = "Axis limits", Style = UiKit.Style("CardTitle"), Margin = new Thickness(0, 0, 0, 6) }, 0, 0);
        Put(UiKit.Colored("Minimum", "TextSecondary", 12), 0, 1); Put(UiKit.Colored("Maximum", "TextSecondary", 12), 0, 2);
        int row = 1;
        // a typed limit stays; the other side of the axis still follows the data
        FrameworkElement Limit(string key, string unit, bool low, double now)
        {
            var d = new DockPanel { Margin = new Thickness(0, 2, 6, 2) }; ToggleButton? pin = null; double v = now;
            var box = UiKit.Value(unit, () => v, x => { v = x; _p.SetPin(key, low, x); pin!.IsChecked = true; }, -1e12, 1e12, digits: 7); box.Width = 108;
            pin = UiKit.Toggle("\uE718", "Fixed: this limit stays. Off: it follows the data.", (low ? _p.Pin(key).Lo : _p.Pin(key).Hi) != null, on => _p.SetPin(key, low, on ? v : null)); DockPanel.SetDock(pin, Dock.Right); d.Children.Add(pin); d.Children.Add(box); return d;
        }
        foreach (var l in _p.GetLimits())
        {
            Put(new TextBlock { Text = l.Title, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, row, 0);
            Put(Limit(l.Key, l.Unit, true, l.Lo), row, 1); Put(Limit(l.Key, l.Unit, false, l.Hi), row, 2);
            row++;
        }
        var box = new Border { Style = UiKit.Style("Card"), Child = g };
        var pop = new Popup { Child = box, PlacementTarget = _limits, Placement = PlacementMode.Bottom, StaysOpen = false, AllowsTransparency = true };
        pop.IsOpen = true; return pop;
    }
}
