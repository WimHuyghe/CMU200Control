// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Cmu200.App.Views;

namespace Cmu200.App.Infrastructure;

/// <summary>One page of explanation.</summary>
public sealed class HelpTopic
{
    public string Group = ""; public string Title { get; set; } = ""; public List<string> Keys = [], Lines = [];
    public override string ToString() => Title;
}

/// <summary>The explanations of HelpTopics.txt.</summary>
public static class HelpTopics
{
    private static readonly Dictionary<string, HelpTopic> ByKey = []; private static List<HelpTopic>? _all;
    public static List<HelpTopic> All { get { Load(); return _all!; } }
    public static string Normalize(string k) => string.Join(' ', k.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    public static HelpTopic? Find(string? key) { Load(); return key != null && ByKey.TryGetValue(Normalize(key), out var t) ? t : null; }

    /// <summary>The explanations of the items in the right-click menus.</summary>
    public static Dictionary<string, string> Menus { get { Load(); return MenuTexts; } }
    /// <summary>The explanations of the results in large type at the top.</summary>
    public static Dictionary<string, string> Values { get { Load(); return ValueTexts; } }
    /// <summary>What a button does besides its tooltip, for "page / name" or only the name.</summary>
    public static Dictionary<string, string> Buttons { get { Load(); return ButtonTexts; } }
    private static readonly Dictionary<string, string> MenuTexts = [], ValueTexts = [], ButtonTexts = [];

    /// <summary>A text in pieces: **bold**, and links to other pages: [[key]] shows the title of that page, [[key|text]] an own text.</summary>
    public static IEnumerable<(string Text, bool Bold, HelpTopic? Link)> Parts(string s)
    {
        bool bold = false; int i = 0; while (i < s.Length)
        {
            int b = s.IndexOf("**", i, StringComparison.Ordinal), l = s.IndexOf("[[", i, StringComparison.Ordinal), n = b < 0 ? l : l < 0 ? b : Math.Min(b, l); if (n < 0) { yield return (s[i..], bold, null); yield break; } if (n > i) yield return (s[i..n], bold, null); if (n == b) { bold = !bold; i = n + 2; continue; }
            int e = s.IndexOf("]]", n, StringComparison.Ordinal); if (e < 0) { yield return (s[n..], bold, null); yield break; } var p = s[(n + 2)..e].Split('|'); var t = Find(p[0]); yield return (p.Length > 1 ? p[1] : t?.Title ?? p[0], bold, t); i = e + 2;
        }
    }
    /// <summary>The lines of a page as blocks: h = heading, b = bullet, n = numbered step, T = head of a table and t = its rows (cells divided by U+0001), p = paragraph.</summary>
    public static List<(char Kind, string Text)> Blocks(HelpTopic t)
    {
        var lines = t.Lines.ToList(); if (t.Keys.Any(k => k.StartsWith("plot:"))) { lines.Add(""); lines.AddRange(Find("_plot footer")?.Lines ?? []); } var r = new List<(char, string)>(); string para = ""; bool table = false; void Flush() { if (para.Length > 0) r.Add(('p', para)); para = ""; }
        foreach (string l in lines)
        {
            if (l.StartsWith('|')) { Flush(); r.Add((table ? 't' : 'T', string.Join('\u0001', System.Text.RegularExpressions.Regex.Split(l.Trim().Trim('|'), @"\|(?![^\[\]]*\]\])").Select(c => c.Trim())))); table = true; continue; } table = false;
            if (l.StartsWith("## ")) { Flush(); r.Add(('h', l[3..])); } else if (l.StartsWith("- ")) { Flush(); r.Add(('b', l[2..])); } else if (l.Length > 2 && char.IsDigit(l[0]) && l.IndexOf(". ") is 1 or 2 && l[..l.IndexOf(". ")].All(char.IsDigit)) { Flush(); r.Add(('n', l[(l.IndexOf(". ") + 2)..])); } else if (l.Trim().Length == 0) Flush(); else para += (para.Length > 0 ? " " : "") + l.Trim();
        }
        Flush(); return r;
    }

    private static void Load()
    {
        if (_all != null) return; _all = [];
        using var s = typeof(HelpTopics).Assembly.GetManifestResourceStream("Help/HelpTopics.txt"); if (s == null) return;
        string group = ""; HelpTopic? cur = null;
        foreach (var raw in new System.IO.StreamReader(s, Encoding.UTF8).ReadToEnd().Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.TrimEnd();
            if (line.StartsWith("%%%")) { group = line[3..].Trim(); continue; }
            if (line.StartsWith("===")) { cur = new HelpTopic { Group = group }; foreach (var k in line[3..].Split('|')) { string n = Normalize(k); if (n.Length > 0) { cur.Keys.Add(n); ByKey[n] = cur; } } if (!cur.Keys[0].StartsWith('_')) _all.Add(cur); continue; }
            if (cur == null) continue; if (cur.Keys[0] is "_menus" or "_values" or "_buttons") { if (line.Split(" = ", 2) is [var item, var text]) (cur.Keys[0] switch { "_menus" => MenuTexts, "_values" => ValueTexts, _ => ButtonTexts })[Normalize(item)] = text; continue; }
            if (line.StartsWith("# ") && cur.Title.Length == 0) { cur.Title = line[2..].Trim(); continue; }
            cur.Lines.Add(line);
        }
        foreach (var t in ByKey.Values) { while (t.Lines.Count > 0 && t.Lines[^1].Length == 0) t.Lines.RemoveAt(t.Lines.Count - 1); while (t.Lines.Count > 0 && t.Lines[0].Length == 0) t.Lines.RemoveAt(0); }
    }
}

/// <summary>"What's this?": after the button is pressed, a click on any part of the window opens its page of explanation instead of doing something.</summary>
public static class ClickHelp
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached("Key", typeof(string), typeof(ClickHelp), new PropertyMetadata(null));
    public static string? GetKey(DependencyObject o) => (string?)o.GetValue(KeyProperty);
    public static void SetKey(DependencyObject o, string? v) => o.SetValue(KeyProperty, v);
    public static T Help<T>(this T o, string key) where T : DependencyObject { SetKey(o, key); return o; }

    public static bool Active { get; private set; }
    public static event Action? Changed;
    private static bool _wired;

    public static void Wire()
    {
        if (_wired) return; _wired = true;
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseDownEvent, new MouseButtonEventHandler(OnMouse), true);
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewMouseUpEvent, new MouseButtonEventHandler((_, e) => { if (_swallow) { _swallow = false; e.Handled = true; } }), true);
        EventManager.RegisterClassHandler(typeof(Window), UIElement.PreviewKeyDownEvent, new KeyEventHandler((_, e) => { if (Active && e.Key == Key.Escape) { Set(false); e.Handled = true; } }), true);
    }

    public static void Set(bool on)
    {
        if (Active == on) return; Active = on; Mouse.OverrideCursor = on ? Cursors.Help : null; Changed?.Invoke();
    }

    private static bool _swallow;
    private static void OnMouse(object sender, MouseButtonEventArgs e)
    {
        if (!Active || e.OriginalSource is not DependencyObject d) return;
        e.Handled = true; _swallow = true; var window = (Window)sender; var (topic, at) = Hit(d); Set(false);
        if (topic == null) return;
        window.Dispatcher.BeginInvoke(() => HelpWindow.Open(window, topic, at, HelpParts.At(d)));
    }

    public static HelpTopic? FindAt(DependencyObject? d) => Hit(d).Topic;
    /// <summary>The page of explanation for a place in a window, and the element that it belongs to.</summary>
    public static (HelpTopic? Topic, DependencyObject? At) Hit(DependencyObject? d)
    {
        for (; d != null; d = (d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : null) ?? LogicalTreeHelper.GetParent(d))
        {
            if (HelpTopics.Find(GetKey(d)) is { } t) return (t, d);
        }
        return (null, null);
    }
}
