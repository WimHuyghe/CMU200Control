// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Cmu200.App.Infrastructure;

/// <summary>
/// Shows the file dialogs: a dialog opens in the folder where the last file was stored or opened (one folder for the images, CSV exports, traces and trends,
/// so a series of files of a test setup does not need the navigation to the folder every time; the set-ups have a folder of their own).
/// The folders are kept in the settings folder, so they are remembered in the next session too. A folder that no longer exists is not used.
/// </summary>
public static class FileDialogs
{
    public const string Files = "files", Setup = "setup";

    private static readonly Dictionary<string, string> _folders = new();
    private static bool _loaded;
    private static string StoreFile => Path.Combine(AppPaths.SettingsDir, "dialog-folders.txt");

    private static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            if (!File.Exists(StoreFile)) return;
            foreach (var line in File.ReadAllLines(StoreFile))
            {
                int i = line.IndexOf('=');
                if (i > 0) _folders[line[..i]] = line[(i + 1)..];
            }
        }
        catch { /* not important: the dialogs start in their default folder */ }
    }

    /// <summary>The folder a dialog of the group starts in (null: none remembered, or it no longer exists).</summary>
    public static string? LastFolder(string group)
    {
        Load();
        return _folders.TryGetValue(group, out var f) && Directory.Exists(f) ? f : null;
    }

    /// <summary>Remembers the folder of a file of the group.</summary>
    public static void Remember(string group, string fileName)
    {
        try
        {
            var dir = Path.GetDirectoryName(Path.GetFullPath(fileName));
            if (string.IsNullOrEmpty(dir)) return;
            Load();
            if (_folders.TryGetValue(group, out var old) && old == dir) return;
            _folders[group] = dir;
            File.WriteAllLines(StoreFile, _folders.Select(kv => $"{kv.Key}={kv.Value}"));
        }
        catch { /* not important */ }
    }

    /// <summary>Shows the dialog in the last folder of the group (the InitialDirectory that was set is the default for the first time) and remembers the folder of the chosen file(s).</summary>
    public static bool? Show(FileDialog dlg, Window? owner, string group = Files)
    {
        if (LastFolder(group) is { } last) dlg.InitialDirectory = last;
        bool? ok = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
        if (ok == true && dlg.FileName.Length > 0) Remember(group, dlg.FileName);
        return ok;
    }
}
