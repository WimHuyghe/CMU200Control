// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows.Controls;
using Cmu200.App.Infrastructure;

namespace Cmu200.App.Views;

/// <summary>The setting "Analysis on": the results come from the whole curve, or only from the part that the plot shows. The same on the page Response and in the wizards.</summary>
public static class VisiblePart
{
    private const int Least = 5; private const string Label = "Analysis on";
    /// <summary>The line below the setting.</summary>
    public static TextBlock NoteText() { var n = UiKit.Colored("", "TextSecondary", 12.5); n.Margin = new System.Windows.Thickness(0, 0, 0, 8); return n; }
    /// <summary>The setting with its line: always the first one of the settings.</summary>
    public static System.Windows.FrameworkElement Setting(Fields f, Func<bool> get, Action<bool> set, TextBlock note) => UiBuild.Stack(UiBuild.Rows((Label, Box(f, get, set))), note);
    private static ComboBox Box(Fields f, Func<bool> get, Action<bool> set) => f.Combo([(false, "Full curve"), (true, "Visible part")], get, set, "Full curve: the results come from the whole curve, also when the plot shows only a part of it.\nVisible part: only what the plot shows now is analyzed. Zoom in or move the curve, and the results follow.", "analyzed part");
    /// <summary>First point, and the point after the last one, that are analyzed. Everything when the plot shows the whole curve, or fewer than five points.</summary>
    public static (int A, int B) Of(double[] x, bool on, (double Lo, double Hi)? zoom) { if (!on || zoom is not { } z) return (0, x.Length); var (a, b) = Seen(x, z); return b - a < Least ? (0, x.Length) : (a, b); }
    private static (int A, int B) Seen(double[] x, (double Lo, double Hi) z) { int a = Array.FindIndex(x, v => v >= z.Lo && v <= z.Hi); return a < 0 ? (0, 0) : (a, Array.FindLastIndex(x, v => v >= z.Lo && v <= z.Hi) + 1); }
    /// <summary>The line below the setting: which part it is, or why it is the whole curve. Empty for "Full curve".</summary>
    public static string Note(double[]? x, bool on, (double Lo, double Hi)? zoom, Func<double, string> text)
    {
        if (!on) return ""; var (a, b) = x is { Length: > 0 } && zoom is { } z ? Seen(x, z) : (0, x?.Length ?? 0); if (x is not { Length: > 0 } || b - a == x.Length) return "The plot shows the whole curve. Zoom in: then only the visible part is analyzed."; if (b - a < Least) return $"Only {b - a} point{(b - a == 1 ? " is" : "s are")} visible and the analysis needs {Least}: the whole curve is used."; return $"{text(Math.Min(x[a], x[b - 1]))} to {text(Math.Max(x[a], x[b - 1]))}, {b - a} of {x.Length} points";
    }
    public static void Tell(TextBlock t, string note) { t.Text = note; t.Visibility = note.Length > 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed; t.SetResourceReference(TextBlock.ForegroundProperty, note.StartsWith("Only") ? "WarningBrush" : "TextSecondary"); }
}
