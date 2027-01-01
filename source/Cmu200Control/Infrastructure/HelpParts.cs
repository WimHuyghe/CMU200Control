// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Cmu200.App.Controls;
using Cmu200.App.Views;

namespace Cmu200.App.Infrastructure;

/// <summary>One button, field, choice or menu item of a component, as the help shows it.</summary>
/// <param name="Kind">button, switch, check, field, list, text, value, table, menu or box.</param>
/// <param name="Icon">A character of the icon font, "@name" of a drawn icon, or empty.</param>
/// <param name="Topic">The page of explanation of this item itself.</param>
public sealed record HelpItem(string Kind, string Icon, string Name, string Text, string Topic)
{
    public string Id => $"{(Kind is "switch" ? "button" : Kind)}|{Icon}|{(Name.Length > 0 ? Name : Text)}";
}

/// <summary>
/// The parts of a component, read from the window itself: so the help always has every button, field and menu item that is really there, with its name, icon, range and choices.
/// For a page that is opened from the list (nothing was clicked) and for the help file, the same list was stored when the program was built (HelpParts.txt).
/// </summary>
public static class HelpParts
{
    /// <summary>Everything in this element that can be used, in the order of the window.</summary>
    public static List<HelpItem> Of(DependencyObject root) { var l = new List<HelpItem>(); Walk(root, "", "", l); return Unique(l); }
    private static List<HelpItem> Of(DependencyObject d, string caption) { var l = new List<HelpItem>(); Walk(d, caption, "", l); return Unique(l); }
    private static List<HelpItem> Unique(IEnumerable<HelpItem> l) => [.. l.DistinctBy(i => i.Id)];
    /// <summary>The caption in front of a field: the text in the first column of the same row, or the short text just before it in a line.</summary>
    private static string Caption(Panel p, UIElement e, string now) => p is Grid g ? Caption(g, e, now) : p is StackPanel && e is ComboBox or TextBox && p.Children.IndexOf(e) is > 0 and var i && p.Children[i - 1] is TextBlock { Text: { Length: > 0 and < 20 } s } ? char.ToUpper(s[0]) + s[1..] : now;
    private static string Caption(Grid g, UIElement e, string now) => Grid.GetColumn(e) > 0 && g.Children.OfType<TextBlock>().FirstOrDefault(x => Grid.GetColumn(x) == 0 && Grid.GetRow(x) == Grid.GetRow(e)) is { } name ? name.Text : now;

    private static void Walk(object? o, string caption, string key, List<HelpItem> l)
    {
        if (o is not DependencyObject d || d is UIElement { Visibility: Visibility.Collapsed }) return; key = ClickHelp.GetKey(d) ?? key; if (d is ComboBox or TextBox or CheckBox && System.Windows.Automation.AutomationProperties.GetName(d) is { Length: > 0 } own) caption = own; /* a field without a text beside it */ string tip = (d as FrameworkElement)?.ToolTip as string ?? "";
        switch (d)
        {
            case PlotBox p: foreach (var t in p.AllTools) Walk(t, "", key, l); Walk(p.Body, "", key, l); break;
            case MultiPlot m: Menu(m.ShownMenu(), l); break;
            case MapPlot m: Menu(m.ShownMenu(), l); break;
            case ValueBox or ComboBox { IsEditable: true }: l.Add(new("field", "", caption, Short(tip) + Choices(d as ComboBox), key)); break;
            case ComboBox c: l.Add(new("list", "", caption, (Short(tip) + Choices(c)).Trim(), key)); break;
            case TextBox t: if (!t.IsReadOnly) l.Add(new("text", "", caption, More(key, caption, Short(tip)), key)); break;
            case CheckBox c: { string n = string.Concat(Texts(c.Content)); if (n.Length == 0) n = caption; l.Add(new("check", "", n, More(key, n, Short(tip)), key)); break; }
            case ButtonBase b: Button(b, tip, key, l); break;
            case Tile t: l.Add(new("value", "", t.Caption, Own(HelpTopics.Values, ClickHelp.GetKey(t) ?? key, t.Caption) is { Length: > 0 } v ? v : Short(tip), key)); break;
            case ResultTable t: if (t.Columns.Count > 0) l.Add(new("table", "", "Columns", string.Join(", ", t.Columns.Where(c => c.Length > 0)), key)); if (t.MenuTexts != null) Menu(t.MenuTexts(), l); break;
            case TraceList t: Menu(TraceList.MenuTexts, l); break;
            case Panel g and (Grid or StackPanel): foreach (UIElement e in g.Children) Walk(e, Caption(g, e, caption), key, l); break;
            default: foreach (var c in LogicalTreeHelper.GetChildren(d)) Walk(c, caption, key, l); break;
        }
    }
    private static IEnumerable<string> Texts(object? o) { if (o is string s) yield return s; else if (o is TextBlock t) yield return t.Text; else if (o is DependencyObject d) foreach (var c in LogicalTreeHelper.GetChildren(d)) foreach (string x in Texts(c)) yield return x; }
    private static void Button(ButtonBase b, string tip, string key, List<HelpItem> l)
    {
        string text = string.Concat(Texts(b.Content is Canvas ? null : b.Content)).Trim(), icon = b.Content is Canvas { Tag: string drawn } ? "@" + drawn : b.Tag as string is { Length: 1 } g ? g : ""; if (text.Length == 0 && tip.Length == 0) return; string s = Short(tip), name = text; if (text.Length == 1 && text[0] >= '\uE000') (name, icon) = ("", text);
        // "Name: what it does" is the form of most tooltips; otherwise the first words are the name
        if (name.Length == 0) { int i = s.IndexOf(": ", StringComparison.Ordinal), n = s.IndexOf('\n'); if (i is > 0 and < 48 && (n < 0 || i < n) && !s[..i].Contains(". ")) (name, s) = (s[..i], char.ToUpper(s[i + 2]) + s[(i + 3)..]); }
        if (name.Length == 0) { int n = s.IndexOf('\n'), p = s.IndexOf(". ", StringComparison.Ordinal); if (p > 0 && (n < 0 || p < n)) (name, s) = (s[..p], s[(p + 2)..]); else if (n > 0) (name, s) = (s[..n].TrimEnd('.'), s[(n + 1)..]); else (name, s) = (s, ""); }
        l.Add(new(b is ToggleButton ? "switch" : "button", icon, name, More(key, name, s), key));
    }
    /// <summary>The tooltip of a button, and what HelpTopics.txt tells besides it.</summary>
    private static string More(string key, string name, string tip) { string more = Own(HelpTopics.Buttons, key, name); return more.Length == 0 || tip.Contains(more) ? tip : tip.Length == 0 ? more : tip + "\n" + more; }
    /// <summary>The text for "page / name", or for the name on every page.</summary>
    public static string Own(Dictionary<string, string> texts, string key, string name) { string n = HelpTopics.Normalize(name); return texts.GetValueOrDefault($"{HelpTopics.Find(key)?.Keys.Select(k => k + " / " + n).FirstOrDefault(texts.ContainsKey)}", texts.GetValueOrDefault(n, "")); }
    private static string Choices(ComboBox? c) { if (c == null || c.Items.Count == 0) return ""; var l = c.Items.Cast<object>().Select(i => i is ComboBoxItem x ? string.Concat(Texts(x.Content)) : i.ToString() ?? "").Where(t => t.Length > 0).ToList(); return "\nChoices: " + (l.Count <= 14 ? string.Join(" · ", l) : string.Join(" · ", l.Take(6)) + " … " + l[^1]); }
    private static void Menu(IEnumerable<string> names, List<HelpItem> l) { foreach (string n in names) if (n is not ("-" or "") && MenuHelp(n) is var (name, text)) l.Add(new("menu", "", name, text, "")); }
    /// <summary>The explanation of an item of a right-click menu, from the list in HelpTopics.txt. Null when there is none (the self test looks for that).</summary>
    public static (string Name, string Text) MenuHelp(string item) { string n = item.Split("   ")[0].Trim(); return (n, HelpTopics.Menus.GetValueOrDefault(HelpTopics.Normalize(n), "")); }
    /// <summary>The part of a tooltip that explains: without the keys, and without the list of all letters, which has its own page.</summary>
    private static string Short(string tip) => string.Join("\n", tip.Split('\n').Where(t => t.Length > 0 && !t.StartsWith("   ") && !t.StartsWith("A number without a letter is") && !t.StartsWith("M and m are") && !t.StartsWith("The number is in ") && !t.StartsWith("Enter applies") && !t.StartsWith("Choose a value from the list, or type") && !t.StartsWith("Green: ") && !t.StartsWith("White: "))).Trim();

    // ------------------------------------------------------------ the component that belongs to a click
    /// <summary>The box, plot or bar around an element; the element itself when there is none.</summary>
    public static (DependencyObject Root, string Title) Component(DependencyObject at)
    {
        for (var d = at; d != null; d = Up(d)) { if (d is PlotBox p) return (p, p.Title); if (UiBuild.TitleOf(d).Title is { Length: > 0 } t) return (d, t); if (d is LowerBox) return (d, "The box under the plot"); if (d is Border b && Equals(b.Style, Application.Current.TryFindResource("ToolbarBox"))) return (d, ""); if (d is Window w) return w is MainWindow ? (at, "") : (w, w.Title); } return (at, "");
    }
    private static DependencyObject? Up(DependencyObject d) => (d is Visual ? VisualTreeHelper.GetParent(d) : null) ?? LogicalTreeHelper.GetParent(d);
    /// <summary>The button or field itself that is at this place.</summary>
    public static HelpItem? At(DependencyObject? d) { for (; d != null && d is not Window; d = Up(d)) if (d is ButtonBase or ComboBox or TextBox && d is not DataGridColumnHeader && (d as FrameworkElement)?.TemplatedParent is null) { string name = ""; for (DependencyObject? c = d, p = Up(d); p is not null and not Window && name.Length == 0; (c, p) = (p, Up(p))) if (p is Panel g and (Grid or StackPanel) && c is UIElement e && g.Children.Contains(e)) name = Caption(g, e, ""); return Of(d, name).FirstOrDefault(); } return null; }

    // ------------------------------------------------------------ the stored list
    private static Dictionary<string, List<HelpItem>>? _stored;
    public static List<HelpItem> Stored(HelpTopic t)
    {
        if (_stored == null) { _stored = []; List<HelpItem>? now = null; using var s = typeof(HelpParts).Assembly.GetManifestResourceStream("Help/HelpParts.txt"); if (s != null) foreach (string line in new StreamReader(s, Encoding.UTF8).ReadToEnd().Replace("\r", "").Split('\n')) { if (line.StartsWith("=== ")) _stored[line[4..]] = now = []; else if (line.Split('\t') is { Length: 5 } f) now?.Add(new(f[0], f[1], f[2], f[4].Replace("\\n", "\n"), f[3])); } }
        return Unique(t.Keys.SelectMany(k => _stored.GetValueOrDefault(k) ?? []));
    }

    /// <summary>Collects the parts of everything that has a page of explanation, while all pages, boxes and dialogs are shown one after the other.</summary>
    public sealed class Collector
    {
        private readonly SortedDictionary<string, List<HelpItem>> _all = new(StringComparer.Ordinal);
        private void Put(string key, IEnumerable<HelpItem> items) { key = HelpTopics.Normalize(key); if (HelpTopics.Find(key) == null) return; if (!_all.TryGetValue(key, out var l)) _all[key] = l = []; foreach (var i in items) if (Same(l, i) is var n and >= 0) l[n] = l[n] with { Text = Joined(l[n].Text, i.Text) }; else if (!l.Any(q => q.Id == i.Id)) l.Add(i with { Topic = HelpTopics.Find(i.Topic) is { } t && !t.Keys.Contains(key) ? t.Keys[0] : "" }); }
        // a list whose choices depend on another setting is found several times: it gets all its choices, and is told once
        private const string Choice = "\nChoices: "; private static string Head(string t) => t.Split(Choice)[0];
        private static int Same(List<HelpItem> l, HelpItem i) => i.Kind != "list" || i.Name.Length > 0 || !i.Text.Contains(Choice) ? -1 : l.FindIndex(q => q.Kind == i.Kind && q.Name.Length == 0 && q.Text.Contains(Choice) && Head(q.Text) == Head(i.Text));
        private static string Joined(string a, string b) { if (a.Contains('…') || b.Contains('…')) return a; var all = a.Split(Choice)[1].Split(" · ").Union(b.Split(Choice)[1].Split(" · ")); return Head(a) + Choice + string.Join(" · ", all); }
        /// <summary>A dialog or a page as a whole, under one key.</summary>
        public void Whole(DependencyObject root, string key) => Put(key, Of(root));
        /// <summary>The boxes of a page: their names, with a link to their own page.</summary>
        public void Boxes(string key, IEnumerable<DependencyObject> cards) => Put(key, cards.Where(c => c is not UIElement { Visibility: Visibility.Collapsed }).Select(c => { var (t, g, _) = UiBuild.TitleOf(c); return new HelpItem("box", g, c is PlotBox p ? p.Title : t, "", KeyIn(c)); }).Where(i => i.Name.Length > 0));
        private static string KeyIn(DependencyObject c) => ClickHelp.GetKey(c) ?? (c is Border { Child: { } i } ? ClickHelp.GetKey(i) : null) ?? "";
        /// <summary>Every element with a page of explanation: a box with all that is in it, a single button or field by itself.</summary>
        public void Visit(object? o, string caption = "")
        {
            if (o is not DependencyObject d || d is UIElement { Visibility: Visibility.Collapsed }) return; if (ClickHelp.GetKey(d) is { } k) Put(k, Of(d, caption)); if (d is PlotBox p) { foreach (var t in p.AllTools) Visit(t); Visit(p.Body); } else foreach (var c in LogicalTreeHelper.GetChildren(d)) Visit(c, d is Panel g and (Grid or StackPanel) && c is UIElement e ? Caption(g, e, caption) : caption);
        }
        public string Text() { var b = new StringBuilder("Made by the program itself (--shots folder --only parts): the buttons, fields and menus of every component, for the help.\nCMU 200 Control - Copyright (c) 2026 Wim Huyghe. Licensed under the MIT License, see the file LICENSE in the root of this project. SPDX-License-Identifier: MIT\n"); foreach (var (k, l) in _all) if (l.Count > 0) { b.Append("=== ").Append(k).Append('\n'); foreach (var i in l) b.AppendJoin('\t', i.Kind, i.Icon, i.Name.Replace('\t', ' ').Replace('\n', ' '), i.Topic, i.Text.Replace('\t', ' ').Replace("\n", "\\n")).Append('\n'); } return b.ToString(); }
    }
}
