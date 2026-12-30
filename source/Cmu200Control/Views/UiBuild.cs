// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>Helpers to build the panels in code with the styles of the application.</summary>
public static class UiBuild
{
    /// <summary>The icon in front of the title of a card (accent color, as in the author's other applications).</summary>
    public static TextBlock TitleIcon(string glyph)
    {
        var t = new TextBlock { Text = glyph, FontSize = 15, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        t.FontFamily = (FontFamily)Application.Current.FindResource("IconFont");
        t.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
        return t;
    }

    /// <summary>A card with a title (optional icon glyph) and small icon buttons at the right of the title.</summary>
    public static Border Card(string title, UIElement content, string? glyph = null, params UIElement[] headerButtons)
    {
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        if (headerButtons.Length > 0)
        {
            var bp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -4, -6, -4) };
            foreach (var b in headerButtons) bp.Children.Add(b);
            DockPanel.SetDock(bp, Dock.Right);
            head.Children.Add(bp);
        }
        if (glyph != null) { var ic = TitleIcon(glyph); DockPanel.SetDock(ic, Dock.Left); head.Children.Add(ic); }
        head.Children.Add(new TextBlock { Text = title, Style = (Style)Application.Current.FindResource("CardTitle") });
        var sp = new StackPanel();
        sp.Children.Add(head);
        sp.Children.Add(content);
        var card = new Border { Style = (Style)Application.Current.FindResource("Card"), Padding = new Thickness(12, 10, 12, 12), Margin = new Thickness(8, 8, 8, 0), Child = sp }; card.SetValue(CardTitleProperty, (title, glyph ?? "\uE8B7", title)); return card;
    }
    /// <summary>A card whose content takes the height that is left.</summary>
    public static Border Fill(string title, FrameworkElement body, string glyph, params UIElement[] tools) { var c = Card(title, new Grid(), glyph, tools); var sp = (StackPanel)c.Child; var head = (FrameworkElement)sp.Children[0]; sp.Children.Clear(); var d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(body); c.Child = d; return c; }
    private static readonly DependencyProperty CardTitleProperty = DependencyProperty.RegisterAttached("CardTitle", typeof((string Title, string Glyph, string Short)), typeof(UiBuild), new PropertyMetadata(("", "\uE8B7", "")));
    /// <summary>The title, the icon and the short name of a card.</summary>
    public static (string Title, string Glyph, string Short) TitleOf(DependencyObject card) { var (t, g, s) = ((string Title, string Glyph, string Short))card.GetValue(CardTitleProperty); if (t.Length == 0 && card is Border { Child: Border inner }) return TitleOf(inner); return (t, g, SmallNames.GetValueOrDefault(t, s.Split(" (")[0])); }
    /// <summary>Names that fit under the icon of the minimized panel, for the cards with a longer title.</summary>
    private static readonly Dictionary<string, string> SmallNames = new() { ["Followed in time"] = "Followed", ["Signal record"] = "Record", ["Power meter"] = "Power", ["Reference and limits"] = "Limits", ["Frequency response"] = "Response", ["Calibration of the response"] = "Calibrate", ["Audio measurement"] = "Audio", ["Audio outputs"] = "Audio out", ["Digital modulation"] = "Digital" };
    /// <summary>The name of a card in the minimized strip, where there is room for about nine letters in a line.</summary>
    public static T Short<T>(this T card, string name) where T : FrameworkElement { var (t, g, _) = TitleOf(card); card.SetValue(CardTitleProperty, (t, g, name)); return card; }

    /// <summary>Small borderless icon button (card headers, list headers).</summary>
    public static Button Icon(string glyph, string tip, Action click)
    {
        var b = new Button { Tag = glyph, ToolTip = tip, Style = (Style)Application.Current.FindResource("GhostButton") };
        b.Click += (_, _) => click();
        return b;
    }

    public static TextBlock Label(string text, double width = 0)
    {
        var t = new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("ParamLabel") };
        if (width > 0) t.Width = width;
        return t;
    }

    public static TextBlock Text(string text = "", bool secondary = false, double size = 0)
    {
        var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        if (secondary) t.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
        else t.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        if (size > 0) t.FontSize = size;
        return t;
    }

    /// <summary>A label / control row in a two column grid.</summary>
    public static Grid Rows(params (string Label, FrameworkElement Control)[] rows)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto), MinWidth = 110 });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < rows.Length; i++)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var (label, ctl) = rows[i];
            if (label.Length > 0)
            {
                var l = Label(label);
                Grid.SetRow(l, i);
                g.Children.Add(l);
            }
            ctl.Margin = new Thickness(0, 2, 0, 2);
            Grid.SetRow(ctl, i);
            Grid.SetColumn(ctl, label.Length > 0 ? 1 : 0);
            if (label.Length == 0) Grid.SetColumnSpan(ctl, 2);
            g.Children.Add(ctl);
        }
        return g;
    }

    public static TextBox TextBox(Func<string> get, Action<string> set, bool multiline = false)
    {
        var tb = new TextBox { Text = get(), Style = (Style)Application.Current.FindResource("PlainTextBox") };
        if (multiline) { tb.AcceptsReturn = true; tb.TextWrapping = TextWrapping.Wrap; tb.MinHeight = 60; tb.VerticalContentAlignment = VerticalAlignment.Top; tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; }
        tb.TextChanged += (_, _) => set(tb.Text);
        return tb;
    }

    public static ComboBox Combo<T>(IEnumerable<(T Value, string Text)> items, Func<T> get, Action<T> set)
    {
        var list = items.ToList();
        var cb = new ComboBox { MinHeight = 28 };
        foreach (var (_, t) in list) cb.Items.Add(t);
        var cur = get();
        cb.SelectedIndex = Math.Max(0, list.FindIndex(x => EqualityComparer<T>.Default.Equals(x.Value, cur)));
        cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex >= 0) set(list[cb.SelectedIndex].Value); };
        return cb;
    }

    public static CheckBox Check(string text, Func<bool> get, Action<bool> set, string? tip = null)
    {
        var c = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, IsChecked = get(), Margin = new Thickness(0, 3, 0, 3), ToolTip = tip };
        c.Checked += (_, _) => set(true);
        c.Unchecked += (_, _) => set(false);
        return c;
    }

    public static Button Button(string text, string? glyph, Action click, string? tip = null, string style = "ModeButton")
    {
        var b = new Button { Content = text, Tag = glyph, ToolTip = tip, Style = (Style)Application.Current.FindResource(style), Margin = new Thickness(0, 0, 6, 6) };
        if (glyph == null) b.ContentTemplate = null;
        b.Click += (_, _) => click();
        return b;
    }

    public static WrapPanel Wrap(params UIElement[] items)
    {
        var w = new WrapPanel();
        foreach (var i in items) w.Children.Add(i);
        return w;
    }

    public static StackPanel Stack(params UIElement[] items)
    {
        var s = new StackPanel();
        foreach (var i in items) s.Children.Add(i);
        return s;
    }

    /// <summary>A line on top, and an element that takes the height that is left.</summary>
    public static DockPanel Side(FrameworkElement top, FrameworkElement rest) { var d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(rest); return d; }

    public static Ellipse Dot() => new() { Style = (Style)Application.Current.FindResource("StatusDot"), Margin = new Thickness(0, 0, 8, 0) };

    /// <summary>A themed modal window around content.</summary>
    public static Window Window(Window? owner, string title, UIElement content, double width = 640, double height = double.NaN, bool resize = true)
    {
        var w = new Window
        {
            Title = title, Content = content, Width = width, ShowInTaskbar = false,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen, Owner = owner,
            ResizeMode = resize ? ResizeMode.CanResize : ResizeMode.NoResize,
        };
        if (double.IsNaN(height)) w.SizeToContent = SizeToContent.Height; else w.Height = height;
        w.SetResourceReference(System.Windows.Window.BackgroundProperty, "AppBackground");
        w.SetResourceReference(System.Windows.Window.ForegroundProperty, "TextPrimary");
        return w;
    }

    public static DataGrid Table(bool autoColumns = false)
    {
        var g = new DataGrid
        {
            AutoGenerateColumns = autoColumns, IsReadOnly = true, HeadersVisibility = DataGridHeadersVisibility.Column, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            CanUserAddRows = false, SelectionMode = DataGridSelectionMode.Extended, BorderThickness = new Thickness(1),
        };
        g.SetResourceReference(Control.BackgroundProperty, "PanelBackground");
        g.SetResourceReference(Control.BorderBrushProperty, "CardBorder");
        g.SetResourceReference(DataGrid.HorizontalGridLinesBrushProperty, "CardBorder");
        // selected rows: white text on the accent color, also when the table does not have the focus (e.g. while typing in a search box)
        var cell = new Style(typeof(DataGridCell), Application.Current.TryFindResource(typeof(DataGridCell)) as Style);
        var selected = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("AccentBrush")));
        selected.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("AccentBrush")));
        selected.Setters.Add(new Setter(Control.ForegroundProperty, System.Windows.Media.Brushes.White));
        cell.Triggers.Add(selected);
        g.CellStyle = cell;
        return g;
    }

    /// <summary>The smallest width of a column in which the header and these texts are complete.</summary>
    public static double Room(string header, params IEnumerable<string> texts)
    {
        var t = new TextBlock { Text = header, FontSize = 14, FontWeight = FontWeights.SemiBold, FontFamily = Application.Current.MainWindow?.FontFamily ?? SystemFonts.MessageFontFamily }; double Of() { t.Measure(new Size(double.PositiveInfinity, 100)); return t.DesiredSize.Width; } double w = Of(); t.FontWeight = FontWeights.Normal; foreach (string x in texts) { t.Text = x; w = Math.Max(w, Of()); } return Math.Ceiling(w) + 26; /* 5 px before the text and the room for the arrow of the sort order */
    }
    /// <summary>A label with its field, which stay together when a row wraps.</summary>
    public static StackPanel Together(params UIElement[] parts) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var e in parts) p.Children.Add(e); return p; }
    public static DataGridTextColumn Col(string header, string path, string? format = null, double width = double.NaN)
    {
        var b = new System.Windows.Data.Binding(path);
        if (format != null) { b.StringFormat = format; b.ConverterCulture = CultureInfo.InvariantCulture; }
        var c = new DataGridTextColumn { Header = header, Binding = b };
        if (!double.IsNaN(width)) c.Width = width;
        return c;
    }

    /// <summary>Copies a data grid as tab separated text (numbers unchanged).</summary>
    public static void CopyGrid(DataGrid g)
    {
        g.SelectAllCells();
        g.ClipboardCopyMode = DataGridClipboardCopyMode.IncludeHeader;
        ApplicationCommands.Copy.Execute(null, g);
        g.UnselectAllCells();
    }
}
