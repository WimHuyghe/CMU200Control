// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>Boxes for settings that show the present value again when it was changed somewhere else.</summary>
public sealed class Fields(Action? changed = null)
{
    private readonly List<Action> _all = [], _also = []; private bool _busy;
    public void Refresh() { _busy = true; try { foreach (var a in _all) a(); } finally { _busy = false; } }
    /// <summary>What depends on the values, for example a box that is only used with one choice: done now, after every change and with every refresh.</summary>
    public void Also(Action a) { _all.Add(a); _also.Add(a); a(); }
    private void Set(Action a) { if (_busy) return; a(); foreach (var b in _also.ToArray()) b(); changed?.Invoke(); }
    /// <param name="limits">For a range that depends on other settings.</param><param name="text">For a range that is more than two ends.</param><param name="units">For a unit that can change; <paramref name="unit"/> is not used then.</param>
    public ValueBox Value(string unit, Func<double> get, Action<double> set, double min, double max, string tip = "", string help = "", int digits = 7, double width = 0, Func<(double, double)>? limits = null, Func<string>? text = null, Func<string>? units = null) { var b = units == null ? UiKit.Value(unit, get, v => Set(() => set(v)), min, max, tip, digits) : new ValueBox(units, get, v => { Set(() => set(v)); return Task.CompletedTask; }, min, max, digits) { About = tip }; (b.Limits, b.LimitsText) = (limits, text); if (limits != null || text != null) b.Explain(); if (help.Length > 0) b.Help(help); if (width > 0) b.Width = b.MinWidth = width; _all.Add(() => b.Refresh()); return b; }
    /// <summary>A text; as long as it is empty the hint is shown in gray.</summary>
    public Grid Text(Func<string> get, Action<string> set, Func<string> hint, string tip, string help)
    {
        var t = new TextBox { Text = get(), Style = (Style)Application.Current.FindResource("PlainTextBox"), ToolTip = tip }.Help(help); var h = UiKit.Colored("", "TextSecondary", 13); h.IsHitTestVisible = false; h.VerticalAlignment = VerticalAlignment.Center; h.Margin = new Thickness(11, 0, 0, 0); var g = new Grid(); g.Children.Add(t); g.Children.Add(h);
        void Hint() { h.Text = hint(); h.Visibility = t.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; } Hint(); t.TextChanged += (_, _) => { if (t.Text.Trim() != get()) Set(() => set(t.Text.Trim())); Hint(); }; t.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; MainWindow.Free(); } }; _all.Add(() => { if (t.Text.Trim() != get()) t.Text = get(); Hint(); }); return g;
    }
    public ComboBox Combo<T>(IEnumerable<(T Value, string Text)> items, Func<T> get, Action<T> set, string tip = "", string help = "", double width = 0)
    {
        var l = items.ToList(); var c = Compact(new ComboBox { MinHeight = 28 }); if (tip.Length > 0) c.ToolTip = tip; if (help.Length > 0) c.Help(help); if (width > 0) c.Width = width; foreach (var (_, t) in l) c.Items.Add(t); void Now() { int i = l.FindIndex(q => EqualityComparer<T>.Default.Equals(q.Value, get())); if (c.SelectedIndex != i) c.SelectedIndex = i; } Now(); c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && !_busy && !EqualityComparer<T>.Default.Equals(l[c.SelectedIndex].Value, get())) Set(() => set(l[c.SelectedIndex].Value)); }; _all.Add(Now); return c;
    }
    /// <summary>A closed drop-down list leaves the mouse wheel to the panel around it: turning the wheel to scroll the panel must never change a setting. An open list scrolls itself.</summary>
    public static void NoWheel() => EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewMouseWheelEvent, new System.Windows.Input.MouseWheelEventHandler((o, e) =>
    {
        if (o is not ComboBox { IsDropDownOpen: false } c || e.Handled) return; e.Handled = true; DependencyObject? p = VisualTreeHelper.GetParent(c); while (p != null && p is not UIElement) p = VisualTreeHelper.GetParent(p); (p as UIElement)?.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = c });
    }));
    /// <summary>Low lines without space between them, so that a click always hits one and a list of 20 fits without a scroll bar. When there is one, the lines end 2 px beside it.</summary>
    public static ComboBox Compact(ComboBox c)
    {
        var s = new Style(typeof(ComboBoxItem), Application.Current.TryFindResource(typeof(ComboBoxItem)) as Style); s.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 4, 8, 5))); s.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0)); s.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(4, 0, 4, 0))); c.ItemContainerStyle = s;
        c.DropDownOpened += (_, _) => c.Dispatcher.BeginInvoke(() => { if (c.Template?.FindName("PART_Popup", c) is not System.Windows.Controls.Primitives.Popup { Child: { } child }) return; ScrollViewer? Find(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var q = VisualTreeHelper.GetChild(o, i); if (q is ScrollViewer v || (v = Find(q)!) != null) return v; } return null; } if (Find(child) is { Content: FrameworkElement e } sv) e.Margin = new Thickness(0, 0, sv.ComputedVerticalScrollBarVisibility == Visibility.Visible ? ListGap : 0, 0); }, System.Windows.Threading.DispatcherPriority.Loaded); return c;
    }
    private const double ListGap = 4;
    /// <summary>A line of a drop-down list with something in gray behind it.</summary>
    public sealed record Line(string Text, string More) { public override string ToString() => Text; }
    private static DataTemplate? _line;
    private static DataTemplate LineTemplate()
    {
        if (_line != null) return _line; var d = new FrameworkElementFactory(typeof(DockPanel)); var more = new FrameworkElementFactory(typeof(TextBlock)); more.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(Line.More))); more.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis); more.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right); more.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 0, 0)); more.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); var text = new FrameworkElementFactory(typeof(TextBlock)); text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(Line.Text))); text.SetValue(DockPanel.DockProperty, Dock.Left); /* the name is always complete, the remark takes the room that is left */ d.AppendChild(text); d.AppendChild(more); more.Name = "More"; var none = new DataTrigger { Binding = new System.Windows.Data.Binding(nameof(Line.More)), Value = "" }; none.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "More")); _line = new DataTemplate { VisualTree = d }; _line.Triggers.Add(none); return _line;
    }
    /// <summary>A list whose lines depend on other settings; each line has a remark in gray, for example how long it takes.</summary>
    public ComboBox List<T>(Func<List<(T Value, string Text, string More)>> items, Func<T> get, Action<T> set, string tip = "", string help = "")
    {
        List<(T Value, string Text, string More)> l = []; bool own = false; var c = new ComboBox { MinHeight = 28, ItemTemplate = LineTemplate(), HorizontalContentAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 640 }; Compact(c); if (tip.Length > 0) c.ToolTip = tip; if (help.Length > 0) c.Help(help);
        void Now() { if (c.IsDropDownOpen) return; own = true; try { var n = items(); if (!n.SequenceEqual(l)) { l = n; c.Items.Clear(); foreach (var (_, t, m) in l) c.Items.Add(new Line(t, m)); } int i = l.FindIndex(q => EqualityComparer<T>.Default.Equals(q.Value, get())); if (c.SelectedIndex != i) c.SelectedIndex = i; } finally { own = false; } }
        Now(); c.SelectionChanged += (_, _) => { if (own || _busy || c.SelectedIndex < 0) return; var v = l[c.SelectedIndex].Value; if (!EqualityComparer<T>.Default.Equals(v, get())) Set(() => set(v)); }; c.DropDownClosed += (_, _) => Now(); _all.Add(Now); _also.Add(Now); /* the choices can depend on another field of the same card */ return c;
    }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, Func<bool>> Changed = [];
    /// <summary>The user typed something in this list that is not applied yet.</summary>
    public static bool Typed(ComboBox c) => Changed.TryGetValue(c, out var f) && f();
    /// <summary>A value with a list of usual values: choose one, or type any other one. Enter applies, Esc cancels.</summary>
    public ComboBox Choose(string unit, IEnumerable<(double Value, string Text)> usual, Func<double> get, Action<double> set, double min, double max, string tip, string help, int digits = 7)
    {
        var l = usual.ToList(); bool own = false; string last = ""; var c = new ComboBox { MinHeight = 28, IsEditable = true, IsTextSearchEnabled = false, MaxDropDownHeight = 640, HorizontalContentAlignment = HorizontalAlignment.Right, FontFamily = (FontFamily)Application.Current.FindResource("NumberFont"), ToolTip = Eng.FieldTip(Eng.RangeText(min, max, unit), tip, unit, min, max, "Choose a value from the list, or type one: Enter applies, Esc cancels.") }.Help(help); Compact(c); c.Loaded += (_, _) => { if (c.Template?.FindName("PART_EditableTextBox", c) is TextBox t) t.TextAlignment = TextAlignment.Right; }; foreach (var (_, t) in l) c.Items.Add(t); string Shown() => Eng.Neat(get(), unit, digits);
        Changed.Add(c, () => c.Text.Trim() != Shown() && c.Text != last); void Now(bool force) { if (c.IsDropDownOpen || !force && c.IsKeyboardFocusWithin && c.Text != last) return; own = true; try { int i = l.FindIndex(q => Math.Abs(q.Value - get()) <= Math.Abs(q.Value) * 1e-9); if (c.SelectedIndex != i) c.SelectedIndex = i; last = Shown(); if (c.Text != last) c.Text = last; } finally { own = false; } }
        if (App.Testing) Entry.All.Add(new(c, () => unit, () => (min, max), t => !Eng.TryParseUnit(t, unit, out double v) ? (null, Eng.NotValue(t, unit)) : v < min * (1 - 1e-9) || v > max * (1 + 1e-9) ? (null, $"{Eng.Bound(v, unit)} is out of range: {Eng.RangeText(min, max, unit)}.{Eng.Meant(t, unit, min, max, get())}") : (v, "")));
        void Take(double v) { if (v < min * (1 - 1e-9) || v > max * (1 + 1e-9)) ValueBox.Report?.Invoke($"{Eng.Bound(v, unit)} is out of range: {Eng.RangeText(min, max, unit)}.{Eng.Meant(c.Text, unit, min, max, get())}"); else if (v != get()) Set(() => set(v)); Now(true); }
        void Apply() { string t = c.Text.Trim(); if (t == Shown() || t == last) return; if (l.FindIndex(q => q.Text == t) is >= 0 and var k) Take(l[k].Value); else if (Eng.TryParseUnit(t, unit, out double v)) Take(v); else { ValueBox.Report?.Invoke(Eng.NotValue(t, unit)); Now(true); } }
        Now(true); c.SelectionChanged += (_, _) => { if (own || _busy || c.SelectedIndex < 0) return; double v = l[c.SelectedIndex].Value; c.Dispatcher.BeginInvoke(() => { if (c.IsDropDownOpen) c.IsDropDownOpen = false; Take(v); }); }; c.LostKeyboardFocus += (_, _) => { if (!c.IsKeyboardFocusWithin && !c.IsDropDownOpen) Apply(); };
        c.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && !c.IsDropDownOpen) { e.Handled = true; Apply(); (c.Template?.FindName("PART_EditableTextBox", c) as TextBox)?.SelectAll(); } else if (e.Key == System.Windows.Input.Key.Escape && !c.IsDropDownOpen) { e.Handled = true; Now(true); MainWindow.Free(); } }; _all.Add(() => Now(false)); return c;
    }
    public CheckBox Check(string text, Func<bool> get, Action<bool> set, string tip = "", string help = "") { var c = UiBuild.Check(text, get, v => { if (get() != v) Set(() => set(v)); }, tip.Length > 0 ? tip : null); if (help.Length > 0) c.Help(help); _all.Add(() => c.IsChecked = get()); return c; }
    public ToggleButton Toggle(string glyph, string tip, Func<bool> get, Action<bool> set, string help = "", string? text = null, string style = "GhostToggle") { var b = UiKit.Toggle(glyph, tip, get(), v => Set(() => set(v)), text, style); if (help.Length > 0) b.Help(help); _all.Add(() => b.IsChecked = get()); return b; }
    public ToggleButton Drawn(string icon, string tip, Func<bool> get, Action<bool> set, string help = "") { var b = Controls.DrawnIcons.Toggle(icon, tip, get(), v => Set(() => set(v))); if (help.Length > 0) b.Help(help); _all.Add(() => b.IsChecked = get()); return b; }
}

/// <summary>Parts that the dialogs share.</summary>
internal static class Dialogs
{
    public static Window Make(Window owner, string title, UIElement content, double w, double h = double.NaN, bool resize = false) { var d = UiBuild.Window(owner, title, new Border { Child = content, Background = System.Windows.Media.Brushes.Transparent, Padding = new Thickness(16, 14, 16, 14) }, w, h, resize); d.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) d.Close(); }; d.SourceInitialized += (_, _) => WindowPlacement.KeepOnScreen(d); if (resize) { d.MinWidth = Math.Min(w, 520); d.MinHeight = Math.Min(double.IsNaN(h) ? 300 : h, 320); } return d; }
    public static DockPanel Footer(Window w, params Button[] left) { var d = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false }; var c = new Button { Content = "Close", MinWidth = 90, IsCancel = true }; c.Click += (_, _) => w.Close(); DockPanel.SetDock(c, Dock.Right); d.Children.Add(c); foreach (var b in left) { b.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(b, Dock.Left); d.Children.Add(b); } return d; }
    public static Button Default(string text, Action a) { var b = new Button { Content = text, MinWidth = 90, IsDefault = true }; b.Click += (_, _) => a(); return b; }
    public static void Try(DependencyObject? at, Action a) { try { a(); } catch (Exception e) when (e is InvalidOperationException or IOException or FormatException or ArgumentException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or Core.Instrument.CmuException) { MainWindow.Warn(at, e.Message); } }
    public static T Top<T>(this T e, double top) where T : FrameworkElement { e.Margin = new Thickness(e.Margin.Left, top, e.Margin.Right, e.Margin.Bottom); return e; }
    public static T With<T>(this T e, Action<T> a) { a(e); return e; }
    public static T LeftSide<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
    /// <summary>Elements beside each other; the first one takes the room that is left.</summary>
    public static DockPanel Beside(FrameworkElement main, params FrameworkElement[] right) { var d = new DockPanel(); foreach (var e in right.Reverse()) { DockPanel.SetDock(e, Dock.Right); if (e.Margin.Left == 0) e.Margin = new Thickness(6, e.Margin.Top, e.Margin.Right, e.Margin.Bottom); d.Children.Add(e); } d.Children.Add(main); return d; }
    /// <summary>A small title inside a card.</summary>
    public static TextBlock Caption(string text) { var t = new TextBlock { Text = text, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 3) }; t.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary"); return t; }
}
