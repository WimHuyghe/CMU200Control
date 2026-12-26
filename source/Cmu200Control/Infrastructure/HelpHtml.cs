// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Cmu200.App.Controls;

namespace Cmu200.App.Infrastructure;

/// <summary>The chapter "Reference" of the help file: all pages of "What's this?" with every button, field and menu item. It is made from the same texts, so the two can never differ.</summary>
public static partial class HelpHtml
{
    public const string BodyMark = "<!--REFERENCE-->", NavMark = "<!--REFERENCE NAV-->";
    /// <summary>The help file with the reference in it.</summary>
    public static string Complete(string html) => html.Replace(NavMark, Nav()).Replace(BodyMark, Reference());
    public static string Id(HelpTopic t) => "ref-" + Regex.Replace(t.Keys[0], "[^a-z0-9]+", "-");
    private static string E(string s) => WebUtility.HtmlEncode(s);
    /// <summary>A text with **bold** and [[links]].</summary>
    private static string Rich(string s)
    {
        var b = new StringBuilder(); foreach (var (text, bold, link) in HelpTopics.Parts(s)) { string t = E(text).Replace("\n", "<br>"); if (bold) t = $"<b>{t}</b>"; b.Append(link != null ? $"<a href=\"#{Id(link)}\">{t}</a>" : t); } return b.ToString();
    }
    private static string Icon(string i)
    {
        if (i.Length == 0) return ""; if (i[0] != '@') return $"<span class=\"ic\">&#x{(int)i[0]:X4};</span>"; var b = new StringBuilder("<svg class=\"ic\" viewBox=\"0 0 16 16\">"); foreach (var (d, s, f) in DrawnIcons.Shapes(i[1..])) b.Append($"<path d=\"{d}\" opacity=\"{s.ToString(System.Globalization.CultureInfo.InvariantCulture)}\" {(f ? "fill=\"currentColor\"" : "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\" stroke-linejoin=\"round\"")}/>"); return b.Append("</svg>").ToString();
    }
    private static string Nav() { var b = new StringBuilder(); foreach (var g in HelpTopics.All.GroupBy(t => t.Group)) b.Append($"<a class=\"sub\" href=\"#refgroup-{Regex.Replace(g.Key.ToLowerInvariant(), "[^a-z0-9]+", "-")}\">{E(g.Key)}</a>\n"); return b.ToString(); }
    public static string Reference()
    {
        var b = new StringBuilder(); foreach (var g in HelpTopics.All.GroupBy(t => t.Group))
        {
            b.Append($"<h3 class=\"rg\" id=\"refgroup-{Regex.Replace(g.Key.ToLowerInvariant(), "[^a-z0-9]+", "-")}\">{E(g.Key)}</h3>\n<p class=\"toc\">{string.Join(" · ", g.Select(t => $"<a href=\"#{Id(t)}\">{E(t.Title)}</a>"))}</p>\n"); foreach (var t in g) Topic(b, t);
        }
        return b.ToString();
    }
    private static void Topic(StringBuilder b, HelpTopic t)
    {
        b.Append($"<details class=\"topic\" id=\"{Id(t)}\"><summary>{E(t.Title)}</summary>\n"); string open = ""; void Close(string next = "") { if (open == next) return; if (open.Length > 0) b.Append($"</{open}>\n"); open = next; if (next.Length > 0) b.Append($"<{next}>\n"); }
        foreach (var (kind, text) in HelpTopics.Blocks(t)) switch (kind)
        {
            case 'h': Close(); b.Append($"<h4>{Rich(text)}</h4>\n"); break;
            case 'b': Close("ul"); b.Append($"<li>{Rich(text)}</li>\n"); break;
            case 'n': Close("ol"); b.Append($"<li>{Rich(text)}</li>\n"); break;
            case 'T' or 't': Close("table"); b.Append("<tr>").Append(string.Concat(text.Split('\u0001').Select(c => kind == 'T' ? $"<th>{Rich(c)}</th>" : $"<td>{Rich(c)}</td>"))).Append("</tr>\n"); break;
            default: Close(); b.Append($"<p>{Rich(text)}</p>\n"); break;
        }
        Close(); foreach (var (head, items) in Sections(HelpParts.Stored(t)))
        {
            b.Append($"<h4>{E(head)}</h4>\n<table class=\"parts\">\n"); foreach (var i in items) { string n = E(i.Name); if (HelpTopics.Find(i.Topic) is { } own) n = $"<a href=\"#{Id(own)}\">{(n.Length > 0 ? n : E(own.Title))}</a>"; b.Append($"<tr><td class=\"i\">{Icon(i.Icon)}</td><td class=\"n\">{n}</td><td>{E(i.Text).Replace("\n", "<br>")}</td></tr>\n"); }
            b.Append("</table>\n");
        }
        b.Append("</details>\n");
    }
    /// <summary>The parts of a component under the headings of the help.</summary>
    public static IEnumerable<(string Head, List<HelpItem> Items)> Sections(IReadOnlyList<HelpItem> all)
    {
        foreach (var (head, kinds) in new[] { ("The boxes of this page", "box"), ("Results", "value"), ("Buttons", "button switch"), ("Settings", "field list check text"), ("Table", "table"), ("Right mouse button", "menu") }) if (all.Where(i => kinds.Split(' ').Contains(i.Kind)).ToList() is { Count: > 0 } l) yield return (head, l);
    }
}
