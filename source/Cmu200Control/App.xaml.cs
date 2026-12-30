// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Comm;
using Cmu200.Core.Instrument;

namespace Cmu200.App;

public partial class App : Application
{
    public static Exception? LastCrash; public static bool Testing;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        TaskScheduler.UnobservedTaskException += (_, a) => { Log.Crash(a.Exception); a.SetObserved(); };
        var culture = (CultureInfo)CultureInfo.CurrentCulture.Clone(); culture.NumberFormat.NumberDecimalSeparator = "."; culture.NumberFormat.NumberGroupSeparator = ",";
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = culture;
        ClickHelp.Wire(); Fields.NoWheel(); Views.MainWindow.KeepKeyboard(); Views.ResultTable.DeleteKey(); Cmu.BusLog = Log.Bus;

        // Developer options (never touch the real settings):
        //   Cmu200Control.exe --selftest <report> [--hw 20] [--only a,b]   all functions with the simulator; with --hw the unit at that address; --noise "command": a noise source at RF 2, the command gets on or off; --source file.csv: its spectrum measured before, a device is connected now
        //   Cmu200Control.exe --shots <folder> [--light] [--only a,b]      pictures for the help file
        //   Cmu200Control.exe --help-files <folder>                        the complete help file with its pictures, for the documentation on the web
        //   Cmu200Control.exe --sim                                        starts with the simulator
        if (Option(e.Args, "--selftest") is { } report) { Testing = true; _ = SelfTest.RunAsync(this, report, Option(e.Args, "--hw"), Option(e.Args, "--only") ?? "", Option(e.Args, "--noise"), Option(e.Args, "--source")); return; }
        if (Option(e.Args, "--help-files") is { } web) { CopyHelp(web); Shutdown(); return; }
        if (Option(e.Args, "--shots") is { } folder) { Testing = true; _ = HelpShots.RunAsync(this, folder, !e.Args.Contains("--light"), Option(e.Args, "--only") ?? ""); return; }

        var ui = UiState.Load(AppPaths.SettingsFile, out var message); bool sim = e.Args.Contains("--sim");
        if (sim) ui.Connection = new() { Backend = GpibBackend.Simulator, Address = 20 };
        ThemeManager.Apply(ui.Dark); Log.LogBus = ui.LogBus; Core.Instrument.Cmu.OldError = e => Log.Info("The unit still had an error of an earlier command: " + e); Log.Info($"{AppInfo.Name} {AppInfo.VersionText} started");
        var w = new MainWindow(ui, TraceStore.Load(Path.Combine(AppPaths.SettingsDir, "curves.json"))); MainWindow = w; w.Show(); if ((message ?? ui.Repaired) is { } told) Views.MainWindow.Say(told, true);
        var files = e.Args.Where(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a)).ToList(); if (files.Count > 0) w.OpenFiles(files); if (sim && !ui.ConnectAtStart) _ = w.Connect();
    }
    private static void CopyHelp(string to)
    {
        string from = Path.GetDirectoryName(EmbeddedFiles.HelpFile)!; foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories)) { string t = Path.Combine(to, Path.GetRelativePath(from, f)); Directory.CreateDirectory(Path.GetDirectoryName(t)!); File.Copy(f, t, true); }
    }
    public static string? Option(string[] a, string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    protected override void OnExit(ExitEventArgs e) { Log.Flush(); base.OnExit(e); }

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Crash(e.Exception); Log.Error("Unexpected error: " + e.Exception.Message); LastCrash = e.Exception; e.Handled = true; if (Testing) return;
        var msg = $"Unexpected error:\n\n{e.Exception.Message}\n\nDetails were written to logs\\error.log";
        try { ThemedMessageBox.Show(msg, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning); } catch { MessageBox.Show(msg, AppInfo.Name, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
