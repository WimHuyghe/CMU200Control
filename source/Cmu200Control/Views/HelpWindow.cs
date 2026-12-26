// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>The explanations of "What's this?": the list of all pages (with search) at the left, the page at the right.</summary>
public sealed class HelpWindow : Window
{
    private static HelpWindow? _open;
    private readonly ListBox _list = new() { BorderThickness = new Thickness(0) };
    private readonly TextBox _search = new() { Style = UiKit.Style("PlainTextBox"), Margin = new Thickness(0, 0, 0, 8), ToolTip = "Type a word: only the pages that contain it are listed" };
    private readonly StackPanel _page = new() { Margin = new Thickness(4, 2, 8, 12) };
    private readonly ScrollViewer _scroll; private bool _filling;

    /// <summary>Opens the page of a topic.</summary>
    /// <param name="at">What was clicked: the page then also shows everything that is in that box now. Without it the list that was made with the program is used.</param><param name="item">The button or field itself.</param>
    public static HelpWindow Open(Window owner, HelpTopic topic, DependencyObject? at = null, HelpItem? item = null)
    {
        if (_open == null) { _open = new HelpWindow { Owner = owner.IsVisible ? owner : null }; _open.Closed += (_, _) => _open = null; _open.Show(); WindowPlacement.KeepOnScreen(_open); }
        _open._at = at; _open._item = item; _open._before.Clear(); _open.Select(topic); if (!App.Testing) _open.Activate(); return _open;
    }
    private DependencyObject? _at; private HelpItem? _item; private readonly Stack<(HelpTopic Topic, DependencyObject? At, HelpItem? Item)> _before = new(); private HelpTopic? _now; private readonly Button _back;
    /// <summary>Everything that the page says now, for the self test.</summary>
    public string PageText { get { var b = new System.Text.StringBuilder(); void Add(object? o) { if (o is TextBlock t) b.AppendLine(new System.Windows.Documents.TextRange(t.ContentStart, t.ContentEnd).Text); else if (o is DependencyObject d) foreach (var c in LogicalTreeHelper.GetChildren(d)) Add(c); } Add(_page); return b.ToString(); } }

    private HelpWindow()
    {
        Title = "What's this?"; Width = 1060; Height = 820; MinWidth = 560; MinHeight = 320; ShowInTaskbar = false; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "AppBackground"); SetResourceReference(ForegroundProperty, "TextPrimary");
        _list.Background = System.Windows.Media.Brushes.Transparent; ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled); _list.Margin = new Thickness(0, 0, -10, 0); var sv = new FrameworkElementFactory(typeof(ScrollViewer)); sv.SetValue(StyleProperty, UiKit.Style("SideScrollViewer")); sv.SetValue(TagProperty, 10.0); sv.SetValue(FocusableProperty, false); sv.SetValue(ScrollViewer.CanContentScrollProperty, false); sv.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter))); _list.Template = new ControlTemplate(typeof(ListBox)) { VisualTree = sv }; var it = new Style(typeof(ListBoxItem), TryFindResource(typeof(ListBoxItem)) as Style); it.Setters.Add(new Setter(MinHeightProperty, 30.0)); it.Setters.Add(new Setter(PaddingProperty, new Thickness(10, 4, 6, 4))); _list.ItemContainerStyle = it; var line = new FrameworkElementFactory(typeof(TextBlock)); line.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(HelpTopic.Title))); line.SetBinding(ToolTipProperty, new System.Windows.Data.Binding(nameof(HelpTopic.Title))); line.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis); _list.ItemTemplate = new DataTemplate(typeof(HelpTopic)) { VisualTree = line };
        var left = new DockPanel(); DockPanel.SetDock(_search, Dock.Top); left.Children.Add(_search); left.Children.Add(_list);
        var lb = new Border { Style = UiKit.Style("Card"), Padding = new Thickness(10), Margin = new Thickness(8, 8, 0, 8), Child = left };
        _back = UiKit.IconButton("\uE72B", "Back to the page before (Backspace)", Back, "Back"); _back.HorizontalAlignment = HorizontalAlignment.Left; _back.Margin = new Thickness(-4, 0, 0, 2); _scroll = UiKit.Side(_page, false, false, 14); var rb = new Border { Style = UiKit.Style("Card"), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(8), Child = UiBuild.Side(_back, _scroll) };
        var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(290) }); g.ColumnDefinitions.Add(new ColumnDefinition()); Grid.SetColumn(rb, 1); g.Children.Add(lb); g.Children.Add(rb); Content = g;
        _search.TextChanged += (_, _) => Fill(); _list.SelectionChanged += (_, _) => { if (!_filling && _list.SelectedItem is HelpTopic t) Go(t); }; PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); else if (e.Key == System.Windows.Input.Key.Back && !_search.IsKeyboardFocusWithin) { Back(); e.Handled = true; } };
        Fill();
    }

    private void Fill()
    {
        _filling = true; string q = _search.Text.Trim(); var now = _list.SelectedItem; string group = ""; _list.Items.Clear();
        foreach (var t in HelpTopics.All) if (q.Length == 0 || t.Title.Contains(q, StringComparison.CurrentCultureIgnoreCase) || t.Lines.Any(l => l.Contains(q, StringComparison.CurrentCultureIgnoreCase))) { if (t.Group != group) { group = t.Group; var h = UiKit.Colored(group, "AccentBrush", 13, true); h.TextTrimming = TextTrimming.CharacterEllipsis; h.TextWrapping = TextWrapping.NoWrap; _list.Items.Add(new ListBoxItem { Content = h, ContentTemplate = null, IsHitTestVisible = false, Focusable = false, Margin = new Thickness(0, _list.Items.Count > 0 ? 8 : 0, 0, 0) }); } _list.Items.Add(t); }
        if (now != null && _list.Items.Contains(now)) _list.SelectedItem = now; _filling = false;
    }

    private void Select(HelpTopic t) { if (!_list.Items.Contains(t)) _search.Text = ""; _filling = true; _list.SelectedItem = t; _filling = false; _list.ScrollIntoView(t); ShowPage(t); }
    /// <summary>Another page, from a link or from the list; the button with the arrow goes back.</summary>
    private void Go(HelpTopic t) { if (_now is { } n && !ReferenceEquals(n, t)) _before.Push((n, _at, _item)); (_at, _item) = (null, null); Select(t); }
    private void Back() { if (_before.Count == 0) return; (var t, _at, _item) = _before.Pop(); Select(t); }

    private static TextBlock Head(string text) { var h = UiKit.Colored(text, "AccentBrush", 15, true); h.Margin = new Thickness(0, 8, 0, 5); return h; }
    /// <summary>A text with **bold** parts and links to other pages.</summary>
    private TextBlock Rich(string text, double size = 14)
    {
        var t = UiKit.Rich("", size); foreach (var (s, bold, link) in HelpTopics.Parts(text))
        {
            Inline run = new Run(s) { FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal }; if (link != null) { var h = new Hyperlink(run) { TextDecorations = null, Focusable = false, ToolTip = "Opens the page “" + link.Title + "”" }; h.SetResourceReference(TextElement.ForegroundProperty, "AccentBrush"); h.Click += (_, _) => Go(link); run = h; } t.Inlines.Add(run);
        }
        return t;
    }
    private static new FrameworkElement? Icon(string i)
    {
        if (i.Length == 0) return null; if (i[0] != '@') return UiKit.Glyph(i, 15, "TextPrimary"); var b = new ContentControl { Content = DrawnIcons.Make(i[1..]), Focusable = false, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left }; b.SetResourceReference(ForegroundProperty, "TextPrimary"); return b;
    }
    /// <summary>The parts of a component: icon, name and what it does. The name is a link when the part has a page of its own.</summary>
    private Grid Parts(IReadOnlyList<HelpItem> items, HelpTopic page)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 6) }; bool icons = items.Any(i => i.Icon.Length > 0); g.ColumnDefinitions.Add(new() { Width = new GridLength(icons ? 30 : 4) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(190) }); g.ColumnDefinitions.Add(new());
        foreach (var i in items)
        {
            int r = g.RowDefinitions.Count; g.RowDefinitions.Add(new() { Height = GridLength.Auto }); void Put(FrameworkElement e, int c) { e.Margin = new Thickness(0, 5, c == 1 ? 14 : 0, 5); if (c < 2) e.VerticalAlignment = VerticalAlignment.Top; Grid.SetRow(e, r); Grid.SetColumn(e, c); g.Children.Add(e); }
            var line = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Top }; line.SetResourceReference(Border.BackgroundProperty, "CardBorder"); Grid.SetRow(line, r); Grid.SetColumnSpan(line, 3); g.Children.Add(line); if (Icon(i.Icon) is { } ic) Put(ic, 0);
            var own = HelpTopics.Find(i.Topic); if (ReferenceEquals(own, page)) own = null; Put(Rich(own != null ? $"[[{own.Keys[0]}|{(i.Name.Length > 0 ? i.Name : own.Title)}]]" : $"**{i.Name}**", 13.5), 1); var text = UiKit.Rich("", 13.5); text.Text = i.Text; Put(text, 2);
        }
        return g;
    }
    private Grid Table(IReadOnlyList<string[]> rows)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 12), HorizontalAlignment = HorizontalAlignment.Left }; int n = rows.Max(r => r.Length); for (int c = 0; c < n; c++) { double most = rows.Max(r => c < r.Length ? r[c].Length : 0); g.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Clamp(most, 8, 60), GridUnitType.Star) }); }
        for (int r = 0; r < rows.Count; r++) { g.RowDefinitions.Add(new() { Height = GridLength.Auto }); for (int c = 0; c < n; c++) { var t = Rich((r == 0 ? "**" : "") + (c < rows[r].Length ? rows[r][c] : "") + (r == 0 ? "**" : ""), 13); var b = new Border { Child = t, BorderThickness = new Thickness(c == 0 ? 1 : 0, r == 0 ? 1 : 0, 1, 1), Padding = new Thickness(8, 4, 8, 4) }; b.SetResourceReference(Border.BorderBrushProperty, "CardBorder"); if (r == 0) b.SetResourceReference(Border.BackgroundProperty, "HeaderBackground"); Grid.SetRow(b, r); Grid.SetColumn(b, c); g.Children.Add(b); } }
        return g;
    }

    private void ShowPage(HelpTopic t)
    {
        _now = t; _back.Visibility = _before.Count > 0 ? Visibility.Visible : Visibility.Collapsed; _page.Children.Clear(); _page.Children.Add(UiKit.Colored(t.Group, "TextSecondary", 12)); _page.Children.Add(new TextBlock { Text = t.Title, FontSize = 21, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        if (_item is { } it && (it.Name + it.Text).Length > 0) { var s = UiBuild.Stack(UiKit.Colored("What you clicked", "TextSecondary", 12), Parts([it with { Topic = "" }], t)); s.Children.OfType<Grid>().First().Margin = new Thickness(0, 2, 0, 0); var b = new Border { Child = s, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 10, 4), Margin = new Thickness(0, 0, 0, 10) }; b.SetResourceReference(Border.BorderBrushProperty, "AccentBrush"); _page.Children.Add(b); }
        var rows = new List<string[]>(); void End() { if (rows.Count > 0) _page.Children.Add(Table(rows)); rows = []; } int step = 0; foreach (var (kind, text) in HelpTopics.Blocks(t))
        {
            if (kind is 'T' or 't') { if (kind == 'T') End(); rows.Add(text.Split('\u0001')); continue; } End(); step = kind == 'n' ? step + 1 : 0;
            if (kind == 'h') _page.Children.Add(Head(text)); else if (kind is 'b' or 'n') { var d = new DockPanel { Margin = new Thickness(6, 0, 0, 6) }; var dot = new TextBlock { Text = kind == 'b' ? "•" : $"{step}.", Width = kind == 'b' ? 16 : 24, FontSize = 14 }; DockPanel.SetDock(dot, Dock.Left); d.Children.Add(dot); d.Children.Add(Rich(text)); _page.Children.Add(d); }
            else { var x = Rich(text); x.Margin = new Thickness(0, 0, 0, 9); _page.Children.Add(x); }
        }
        End(); var parts = HelpParts.Stored(t); string where = ""; if (_at != null) { var (root, title) = HelpParts.Component(_at); if (HelpParts.Of(root) is { Count: > 0 } live && (live.Count > 1 || _item == null)) (parts, where) = (live, title); }
        foreach (var (head, items) in HelpHtml.Sections(parts)) { _page.Children.Add(Head(where.Length > 0 ? $"{where}: {char.ToLower(head[0])}{head[1..]}" : head)); _page.Children.Add(Parts(items, t)); }
        // a button above a plot shows its own group; the rest of the plot is one click further
        for (var d = _at; d != null; d = (d is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(d) : null) ?? LogicalTreeHelper.GetParent(d)) if (d is PlotBox p) { if (ClickHelp.GetKey(p) is { } key && HelpTopics.Find(key) is { } q && !ReferenceEquals(q, t)) { var more = Rich($"More: [[{q.Keys[0]}|everything of the plot {p.Title}]], with all its buttons and the items of the right mouse button."); more.Margin = new Thickness(0, 8, 0, 6); _page.Children.Add(more); } break; }
        _scroll.ScrollToTop();
    }
}
