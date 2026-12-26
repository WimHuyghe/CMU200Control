// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Cmu200.App.Views;
using Path = System.Windows.Shapes.Path;

namespace Cmu200.App.Controls;

/// <summary>Icons that the icon font does not have, drawn on 16 x 16 in the color of the button. The five of the statistics belong together: a low and a high curve, with the part that is meant in full strength.</summary>
public static class DrawnIcons
{
    private const string High = "M1,14 C5,14 5,2 8,2 C11,2 11,14 15,14", Middle = "M1,14 C5,14 5,5.5 8,5.5 C11,5.5 11,14 15,14", Low = "M1,14 C5,14 5,9.5 8,9.5 C11,9.5 11,14 15,14";
    private static readonly Dictionary<string, (string Data, double Strength, bool Fill)[]> All = new()
    {
        ["now"] = [(High, 1, false)],
        ["min"] = [(High, .38, false), (Low, 1, false)],
        ["max"] = [(Low, .38, false), (High, 1, false)],
        ["average"] = [(High, .38, false), (Low, .38, false), (Middle, 1, false)],
        ["envelope"] = [("M1,14 C5,14 5,2 8,2 C11,2 11,14 15,14 C11,14 11,9.5 8,9.5 C5,9.5 5,14 1,14 Z", .75, true), (High, 1, false), (Low, 1, false)],
        // the same band, brighter where the level is most of the time
        ["persistence"] = [("M1,14 C5,14 5,2 8,2 C11,2 11,14 15,14 C11,14 11,9.5 8,9.5 C5,9.5 5,14 1,14 Z", .32, true), ("M1,14 C5,14 5,3.9 8,3.9 C11,3.9 11,14 15,14 C11,14 11,7.6 8,7.6 C5,7.6 5,14 1,14 Z", .5, true), (Middle, 1, false)],
        ["peaks"] = [("M1,15 C5.5,15 6,8 8,8 C10,8 10.5,15 15,15", 1, false), ("M4.6,1 L11.4,1 L8,5.6 Z", 1, true)],
        // lines at the distances of a logarithmic axis
        ["log x"] = [("M1.5,1 V11 M7,1 V11 M10.5,1 V11 M13,1 V11 M15,1 V11", 1, false), ("M1,14.5 H15", 1, false)],
        ["log y"] = [("M5,14.5 H15 M5,9 H15 M5,5.5 H15 M5,3 H15 M5,1 H15", 1, false), ("M1.5,1 V15", 1, false)],
        ["auto x"] = [("M1,2 V14 M15,2 V14", 1, false), ("M4,8 H12 M6.3,5.4 L3.7,8 L6.3,10.6 M9.7,5.4 L12.3,8 L9.7,10.6", 1, false)],
        ["auto y"] = [("M2,1 H14 M2,15 H14", 1, false), ("M8,4 V12 M5.4,6.3 L8,3.7 L10.6,6.3 M5.4,9.7 L8,12.3 L10.6,9.7", 1, false)],
        // an arrow to the newest side at the right
        ["follow"] = [("M14.6,2 V14", 1, false), ("M1.4,8 H11.2 M7.6,4.3 L11.4,8 L7.6,11.7", 1, false)],
        // the same curve with two vertical or two horizontal lines
        ["cursors x"] = [("M1,13 C5,13 6,3 8,3 C10,3 11,13 15,13", .42, false), ("M4.5,1 V15 M11.5,1 V15", 1, false)],
        ["cursors y"] = [("M1,13 C5,13 6,3 8,3 C10,3 11,13 15,13", .42, false), ("M1,5.5 H15 M1,11 H15", 1, false)],
        ["stack"] = [("M1,15 H5 L8,10.5 L11,15 H15", 1, false), ("M1,10 H5 L8,5.5 L11,10 H15", .7, false), ("M1,5 H5 L8,.8 L11,5 H15", .45, false)],
        ["smooth"] = [("M.8,8 L2.6,3 L4,10 L5.6,4 L7,9.5 L8.4,2.5 L10,11 L11.6,5 L13,10 L15.2,4", .42, false), ("M.8,11 C4.5,11 5,5.5 8,5.5 C11,5.5 11.5,11 15.2,11", 1, false)],
    };
    /// <summary>The lines of an icon, for the help file.</summary>
    public static IEnumerable<(string Data, double Strength, bool Fill)> Shapes(string name) => All[name];
    public static FrameworkElement Make(string name)
    {
        var c = new Canvas { Width = 16, Height = 16, SnapsToDevicePixels = false, Tag = name }; foreach (var (d, s, f) in All[name])
        {
            var p = new Path { Data = Geometry.Parse(d), Opacity = s, StrokeThickness = f ? 0 : 1.5, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }; var b = new Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = RelativeSource.Self };
            p.SetBinding(f ? Shape.FillProperty : Shape.StrokeProperty, b); c.Children.Add(p);
        }
        return c;
    }
    /// <summary>A toolbar button with a drawn icon; the tooltip starts with its name.</summary>
    public static ToggleButton Toggle(string icon, string tip, bool on, Action<bool> click) { var b = UiKit.Toggle("", tip, on, click); b.ContentTemplate = null; b.Content = Make(icon); System.Windows.Automation.AutomationProperties.SetName(b, tip.Split(':')[0]); return b; }
    public static Button Button(string icon, string tip, Action click) { var b = UiKit.IconButton("", tip, click); b.ContentTemplate = null; b.Content = Make(icon); System.Windows.Automation.AutomationProperties.SetName(b, tip.Split(':')[0]); return b; }
    /// <summary>An icon in place of a caption before a box with a number.</summary>
    public static FrameworkElement Label(string icon, string tip) { var i = Make(icon); i.Margin = new Thickness(6, 0, 6, 0); i.VerticalAlignment = VerticalAlignment.Center; var b = new Border { Child = i, Background = Brushes.Transparent, ToolTip = tip }; b.SetResourceReference(TextElement.ForegroundProperty, "TextSecondary"); return b; }
}
