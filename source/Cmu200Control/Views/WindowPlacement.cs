// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;

namespace Cmu200.App.Views;

/// <summary>Remembers and restores the position of the always-on-top windows, and keeps windows inside the work area.</summary>
public static class WindowPlacement
{
    public static void Restore(Window w, double[]? b)
    {
        if (b is not { Length: 4 } || b[2] < w.MinWidth || b[3] < w.MinHeight) return;
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!screen.IntersectsWith(new Rect(b[0] + 40, b[1], Math.Max(1, b[2] - 80), 30))) return;
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Left = b[0]; w.Top = b[1]; w.Width = b[2]; w.Height = b[3];
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    /// <summary>Moves (and if needed shrinks) a window so that it lies inside the work area of the monitor it is on.</summary>
    public static void KeepOnScreen(Window w)
    {
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            if (hwnd == IntPtr.Zero) return;
            var info = new MONITORINFO { Size = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
            if (!GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref info)) return;
            var src = PresentationSource.FromVisual(w);
            var m = src?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
            var tl = m.Transform(new Point(info.Work.Left, info.Work.Top));
            var br = m.Transform(new Point(info.Work.Right, info.Work.Bottom));
            double maxH = br.Y - tl.Y, maxW = br.X - tl.X;
            if (w.Height > maxH) w.Height = Math.Max(w.MinHeight, maxH);
            if (w.Width > maxW) w.Width = Math.Max(w.MinWidth, maxW);
            if (w.Top + w.Height > br.Y) w.Top = Math.Max(tl.Y, br.Y - w.Height);
            if (w.Left + w.Width > br.X) w.Left = Math.Max(tl.X, br.X - w.Width);
            if (w.Top < tl.Y) w.Top = tl.Y;
            if (w.Left < tl.X) w.Left = tl.X;
        }
        catch { /* only placement */ }
    }

    public static double[] Save(Window w, double extraHeight = 0)
    {
        var r = w.WindowState == WindowState.Normal ? new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight) : w.RestoreBounds;
        return new[] { r.Left, r.Top, r.Width, r.Height - extraHeight };
    }
}
