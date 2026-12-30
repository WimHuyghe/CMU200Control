// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;

namespace Cmu200.App.Infrastructure;

/// <summary>
/// Switches between dark and light mode: the WPF Fluent theme (Application.ThemeMode) styles the standard controls,
/// the Palette.*.xaml dictionaries hold the application specific colors.
/// </summary>
public static class ThemeManager
{
    public static bool IsDark { get; private set; } = true;
    public static event Action? ThemeChanged;

    private static readonly List<Action> _after = [];
    /// <summary>Something is drawn for white paper. The windows keep their colors: nothing of it is seen, because it is all done before the screen is drawn again.</summary>
    public static void OnPaper(Action draw, IEnumerable<Action?> after) { bool was = IsDark; IsDark = false; try { draw(); } finally { IsDark = was; foreach (var a in after) a?.Invoke(); foreach (var a in _after) a(); _after.Clear(); } }
    /// <summary>A plot that was drawn for paper, and must get the colors of the screen again.</summary>
    public static void AfterPaper(Action a) => _after.Add(a);

    public static void Apply(bool dark)
    {
        IsDark = dark;
        var app = Application.Current;
        if (app == null) return;

        app.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;

        var dicts = app.Resources.MergedDictionaries;
        var uri = new Uri($"pack://application:,,,/Cmu200Control;component/Themes/Palette.{(dark ? "Dark" : "Light")}.xaml");
        var palette = new ResourceDictionary { Source = uri };
        var old = dicts.FirstOrDefault(d => d.Source?.OriginalString.Contains("Palette.", StringComparison.OrdinalIgnoreCase) == true);
        if (old != null) dicts[dicts.IndexOf(old)] = palette;
        else dicts.Add(palette);

        ThemeChanged?.Invoke();
    }
}
