// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using SP = ScottPlot;

namespace Cmu200.App.Controls;

/// <summary>
/// Where the legend of a plot is shown (as in the HP 8970A and Keithley 196 applications). Top / Bottom / Right are outside of the plot area, so the legend never hides
/// data; the Inside... positions put it in a corner or at the upper / lower center of the plot, optionally without background.
/// </summary>
public enum PlotLegendPosition { Top, Bottom, Right, InsideUpperRight, Hidden, InsideUpperCenter, InsideLowerCenter, InsideLowerRight, InsideUpperLeft, InsideLowerLeft }

/// <summary>One entry of a plot legend: a short line sample in the color / line style of the trace, and its name.</summary>
public readonly record struct PlotLegendItem(string Text, string Color, bool Dashed = false, bool Dotted = false);

/// <summary>Legend that lives next to the plot (not inside it): a row above or below the plot, or a column at its right.</summary>
public sealed class PlotLegend : Border
{
    private readonly WrapPanel _row = new() { Orientation = Orientation.Horizontal };
    private readonly StackPanel _column = new() { Orientation = Orientation.Vertical };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, MaxWidth = 260 };
    private IReadOnlyList<PlotLegendItem> _items = Array.Empty<PlotLegendItem>();
    private PlotLegendPosition _position = PlotLegendPosition.Top;
    private bool _built;

    public PlotLegend()
    {
        SetResourceReference(BackgroundProperty, "PanelBackground");
        SetResourceReference(BorderBrushProperty, "CardBorder");
        Padding = new Thickness(8, 3, 8, 3);
        _scroll.Content = _column;
        Visibility = Visibility.Collapsed;
    }

    public void Set(IEnumerable<PlotLegendItem> items, PlotLegendPosition position)
    {
        var list = items.ToList();
        if (_built && position == _position && list.SequenceEqual(_items)) return;
        _items = list; _position = position; _built = true;
        _row.Children.Clear(); _column.Children.Clear();
        bool outside = _position is PlotLegendPosition.Top or PlotLegendPosition.Bottom or PlotLegendPosition.Right;
        if (!outside || _items.Count == 0) { Visibility = Visibility.Collapsed; Child = null; return; }
        bool vertical = _position == PlotLegendPosition.Right;
        foreach (var it in _items) (vertical ? (Panel)_column : _row).Children.Add(Entry(it, vertical));
        Child = vertical ? _scroll : _row;
        BorderThickness = _position switch { PlotLegendPosition.Top => new Thickness(0, 0, 0, 1), PlotLegendPosition.Bottom => new Thickness(0, 1, 0, 0), _ => new Thickness(1, 0, 0, 0) };
        DockPanel.SetDock(this, _position switch { PlotLegendPosition.Top => Dock.Top, PlotLegendPosition.Bottom => Dock.Bottom, _ => Dock.Right });
        Visibility = Visibility.Visible;
    }

    private static UIElement Entry(PlotLegendItem it, bool vertical)
    {
        Brush brush;
        try { brush = (Brush)new BrushConverter().ConvertFromString(it.Color)!; } catch { brush = Brushes.Gray; }
        var line = new Line { X1 = 0, X2 = 26, Y1 = 7, Y2 = 7, Stroke = brush, StrokeThickness = 2.4, Width = 26, Height = 14, VerticalAlignment = VerticalAlignment.Center };
        if (it.Dashed) line.StrokeDashArray = new DoubleCollection { 4, 2.5 };
        else if (it.Dotted) line.StrokeDashArray = new DoubleCollection { 1.2, 2 };
        var text = new TextBlock { Text = it.Text, FontSize = 12, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = it.Text };
        text.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        if (vertical) text.MaxWidth = 190;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 14, 1) };
        sp.Children.Add(line); sp.Children.Add(text);
        return sp;
    }
}

/// <summary>Saved legend choice of one plot.</summary>
public sealed class LegendSetting
{
    public PlotLegendPosition Position { get; set; } = LegendOptions.Usual;
    public bool Transparent { get; set; } = true;
}

/// <summary>The legend options of one plot (trend, data store, histogram: each its own, stored in the settings) and the Legend menu.</summary>
public sealed class LegendOptions
{
    private static readonly Dictionary<string, LegendOptions> All = new();

    /// <summary>The options of the plot with this name ("Trend", "DataStore", "Histogram").</summary>
    public static LegendOptions For(string plot)
    {
        lock (All)
        {
            if (!All.TryGetValue(plot, out var o)) All[plot] = o = new LegendOptions(plot);
            return o;
        }
    }

    /// <summary>Some plot changed its legend: the settings are saved.</summary>
    public static event Action<LegendOptions>? AnyChanged;

    private LegendOptions(string name) { Name = name; if (name == Intercept) _position = PlotLegendPosition.InsideUpperLeft; else if (name == Named) _position = PlotLegendPosition.Hidden; }
    /// <summary>The plots of the wizard for amplifiers: every curve has its name at its left end, and at the right the legend would be on the compression points. The legend button shows it.</summary>
    public const string Named = "Wizard level";
    /// <summary>The plot of the wizard for intermodulation: its result, the intercept point, is always in the upper right corner, so the legend starts at the left.</summary>
    public const string Intercept = "Wizard intercept";
    /// <summary>Where the legend is until the user chooses another place: in the upper right corner of the plot without a background, so it takes no room from the plot.</summary>
    public const PlotLegendPosition Usual = PlotLegendPosition.InsideUpperRight;

    /// <summary>The plots that apply their legend options (only these offer the legend menu).</summary>
    public static readonly HashSet<string> Used = [];

    public string Name { get; }
    private PlotLegendPosition _position = Usual;
    private bool _transparent = true;

    public PlotLegendPosition Position { get => _position; set { if (_position == value) return; _position = value; Changed?.Invoke(); AnyChanged?.Invoke(this); } }
    public bool Transparent { get => _transparent; set { if (_transparent == value) return; _transparent = value; Changed?.Invoke(); AnyChanged?.Invoke(this); } }

    /// <summary>Position or background of this plot changed: it redraws.</summary>
    public event Action? Changed;

    /// <summary>Shows the legend of a plot at the chosen place: inside the plot (ScottPlot legend) or next to it (<paramref name="outside"/>).</summary>
    public void Apply(SP.Plot p, PlotLegend? outside)
    {
        var items = new List<PlotLegendItem>();
        foreach (var pl in p.GetPlottables())
            foreach (var li in pl.LegendItems)
            {
                if (string.IsNullOrWhiteSpace(li.LabelText)) continue;
                var c = li.LineStyle.Color;
                if (c.A == 0) c = li.MarkerStyle.FillColor;
                var pat = li.LineStyle.Pattern;
                items.Add(new PlotLegendItem(li.LabelText, $"#{c.R:X2}{c.G:X2}{c.B:X2}", pat.Equals(SP.LinePattern.Dashed), pat.Equals(SP.LinePattern.Dotted)));
            }
        SP.Alignment? inside = _position switch
        {
            PlotLegendPosition.InsideUpperRight => SP.Alignment.UpperRight,
            PlotLegendPosition.InsideUpperLeft => SP.Alignment.UpperLeft,
            PlotLegendPosition.InsideUpperCenter => SP.Alignment.UpperCenter,
            PlotLegendPosition.InsideLowerLeft => SP.Alignment.LowerLeft,
            PlotLegendPosition.InsideLowerCenter => SP.Alignment.LowerCenter,
            PlotLegendPosition.InsideLowerRight => SP.Alignment.LowerRight,
            _ => null,
        };
        if (inside != null && items.Count > 0)
        {
            Inside(p, inside.Value, _transparent);
        }
        else p.HideLegend();
        outside?.Set(inside == null ? items : Array.Empty<PlotLegendItem>(), _position);
    }

    /// <summary>The legend in the plot itself.</summary>
    public static void Inside(SP.Plot p, SP.Alignment at, bool transparent)
    {
        p.ShowLegend(at); bool dark = Infrastructure.ThemeManager.IsDark; var none = SP.Colors.Transparent;
        (p.Legend.BackgroundColor, p.Legend.OutlineColor, p.Legend.ShadowColor) = transparent ? (none, none, none) : (PlotKit.Hex(dark ? "#2A2A31" : "#FAFAFA"), PlotKit.Hex(dark ? "#44444E" : "#CCCCCC"), SP.Colors.Black.WithAlpha(0.2));
    }

    /// <summary>The Legend menu (toolbar button: under it; right-click menu of a plot: at the mouse).</summary>
    public void OpenMenu(UIElement? target)
    {
        var menu = new ContextMenu();
        void Add(string text, PlotLegendPosition pos)
        {
            var mi = new MenuItem { Header = text, IsCheckable = true, IsChecked = Position == pos };
            mi.Click += (_, _) => Position = pos;
            menu.Items.Add(mi);
        }
        Add("Above the plot", PlotLegendPosition.Top);
        Add("Below the plot", PlotLegendPosition.Bottom);
        Add("At the right of the plot", PlotLegendPosition.Right);
        menu.Items.Add(new Separator());
        Add("Inside the plot: upper left", PlotLegendPosition.InsideUpperLeft);
        Add("Inside the plot: upper center", PlotLegendPosition.InsideUpperCenter);
        Add("Inside the plot: upper right", PlotLegendPosition.InsideUpperRight);
        Add("Inside the plot: lower left", PlotLegendPosition.InsideLowerLeft);
        Add("Inside the plot: lower center", PlotLegendPosition.InsideLowerCenter);
        Add("Inside the plot: lower right", PlotLegendPosition.InsideLowerRight);
        menu.Items.Add(new Separator());
        var tr = new MenuItem { Header = "Transparent background (inside the plot)", IsCheckable = true, IsChecked = Transparent };
        tr.Click += (_, _) => Transparent = !Transparent;
        menu.Items.Add(tr);
        Add("Hide the legend", PlotLegendPosition.Hidden);
        if (target != null) { menu.PlacementTarget = target; menu.Placement = PlacementMode.Bottom; }
        else menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }
}
