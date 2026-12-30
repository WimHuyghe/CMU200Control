// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;
using Microsoft.Win32;

namespace Cmu200.App.Views;

/// <summary>The hard disk in the unit: copies files to and from the computer, for example the screenshots that were made with the PRINT key.</summary>
public sealed class UnitDisk : ContentControl
{
    private readonly MainWindow W; private readonly ResultTable _list = new(9, 200, 90, 110, 150) { EmptyText = "", MarkTip = "This file is copied or deleted with the buttons above the list", WidestLast = 220 }; private readonly TextBlock _path = UiKit.Colored("", "TextPrimary", 13.5, true), _note = UiKit.Colored("", "TextSecondary", 12.5); private readonly Button _up, _again, _get, _put, _new, _del, _print, _all;
    private string _dir = Cmu.PrintFolder, _read = ""; private List<UnitFile> _files = []; private readonly HashSet<string> _marked = new(StringComparer.OrdinalIgnoreCase); private int _turn; private bool _busy;
    /// <summary>The unit needs the files outside this folder itself.</summary>
    private const string Own = @"\USERDATA"; private bool Vital => !(_dir + "\\").StartsWith(Own + "\\", StringComparison.OrdinalIgnoreCase);
    public string Folder => _dir; public IReadOnlyList<UnitFile> Files => _files; public ResultTable List => _list; public bool Reading => _busy;
    public UnitDisk(MainWindow w)
    {
        W = w; Focusable = false; _list.Group = i => i < _files.Count && _files[i].IsFolder ? 0 : 1; /* folders first */ _up = UiKit.IconButton("\uE74A", "One folder up", () => _ = Open(Above(_dir))); _print = UiKit.IconButton("\uE91B", "The folder with the screenshots: here the unit stores its print files", () => _ = Open(Cmu.PrintFolder)); _again = UiKit.IconButton("\uE72C", "Read the folder again", () => _ = Open(_dir));
        _get = UiKit.IconButton("\uE896", "Copy to the computer: the files with a check mark, or the selected one", () => _ = Get()); _put = UiKit.IconButton("\uE898", "Copy files of the computer to this folder of the unit.\nFiles can also be dropped on the list.", () => { var d = new OpenFileDialog { Multiselect = true, Title = "Copy to the unit, folder " + _dir, Filter = "All files (*.*)|*.*", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, Window.GetWindow(this)) == true) _ = Put(d.FileNames); });
        _new = UiKit.IconButton("\uE8F4", "New folder", NewFolder); _del = UiKit.IconButton("\uE74D", "Delete the files with a check mark, or the selected file or empty folder (Delete)", () => _ = Delete()); _all = UiKit.IconButton("\uE762", "Check marks for all files, or for none", () => { var f = _files.Where(q => !q.IsFolder).Select(q => q.Name).ToArray(); if (f.All(_marked.Contains)) _marked.Clear(); else _marked.UnionWith(f); Show(); });
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) }; foreach (var g in new UIElement[][] { [_up, _print, _again], [_get, _put], [_new, _del], [_all] }) { var b = UiKit.Box(g); b.Margin = new Thickness(0, 0, 8, 0); bar.Children.Add(b); } _path.VerticalAlignment = VerticalAlignment.Center; _path.Margin = new Thickness(4, 0, 0, 0); bar.Children.Add(_path);
        _note.Margin = new Thickness(4, 0, 0, 6); var d = new DockPanel { Background = System.Windows.Media.Brushes.Transparent, AllowDrop = true }; DockPanel.SetDock(bar, Dock.Top); DockPanel.SetDock(_note, Dock.Top); d.Children.Add(bar); d.Children.Add(_note); d.Children.Add(_list); Content = d; this.Help("unit disk");
        d.DragOver += (_, e) => { e.Effects = Ready && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; }; d.Drop += (_, e) => { e.Handled = true; if (Ready && e.Data.GetData(DataFormats.FileDrop) is string[] f) _ = Put([.. f.Where(File.Exists)]); };
        _list.Checked += (i, on) => { if (i >= _files.Count) return; if (on) _marked.Add(_files[i].Name); else _marked.Remove(_files[i].Name); Look(); }; _list.Picked += _ => Look(); _list.Remove = row => { _ = Delete(); return false; }; _list.Opened += i => { if (i >= _files.Count) return; if (_files[i].IsFolder) _ = Open(_dir.TrimEnd('\\') + "\\" + _files[i].Name); else _ = Get([_files[i]]); }; Show();
    }
    private bool Ready => W.Connected && W.Busy == null && !_busy;
    private static string Above(string dir) { int i = dir.TrimEnd('\\').LastIndexOf('\\'); return i <= 0 ? @"\" : dir[..i]; }
    /// <summary>What the buttons work on: the files with a check mark, otherwise the selected line.</summary>
    private List<UnitFile> Chosen => _files.Where(f => !f.IsFolder && _marked.Contains(f.Name)).ToList() is { Count: > 0 } l ? l : _list.Selected >= 0 && _list.Selected < _files.Count ? [_files[_list.Selected]] : [];
    /// <summary>The folder is read when the list is opened the first time with this unit.</summary>
    public void Refresh() { string s = W.Connected ? W.Info?.Serial ?? "" : ""; if (s != _read) { _read = s; _files = []; _marked.Clear(); if (s.Length > 0) _ = First(); } Show(); }
    private async Task First() { if (!await Open(Cmu.PrintFolder, true) && !await Open(Own, true)) await Open(@"\"); }
    private void Look()
    {
        bool on = Ready; var c = Chosen; _up.IsEnabled = on && _dir != @"\"; _again.IsEnabled = _print.IsEnabled = _put.IsEnabled = _new.IsEnabled = on; _get.IsEnabled = on && c.Any(f => !f.IsFolder); _del.IsEnabled = on && c.Count > 0; _all.IsEnabled = _files.Any(f => !f.IsFolder);
        _note.Text = !W.Connected ? "Connect the unit: its hard disk is read then" : Vital && _dir != @"\" ? "The unit needs the files in this folder itself. Without them it may not start any more: do not change them without a copy." : "The disk of the unit only takes names of 8 letters and an extension of 3; longer names are made shorter."; _note.SetResourceReference(TextBlock.ForegroundProperty, W.Connected && Vital && _dir != @"\" ? "WarningBrush" : "TextSecondary");
    }
    private void Show()
    {
        _path.Text = W.Connected ? _dir : ""; _list.EmptyText = !W.Connected ? "" : _busy ? "Reading…" : "This folder is empty"; _list.Set(["Name", "Kind", "Size", "Date"], [.. _files.Select(f => new[] { f.Name, f.IsFolder ? "folder" : Kind(f.Name), f.IsFolder || f.Size < 0 ? "" : Size(f.Size), f.Time?.ToString("yyyy-MM-dd HH:mm:ss") ?? "" })], [.. _files.Select(f => f.IsFolder ? "AccentBrush" : "TextPrimary")], [.. _files.Select(f => new RowMark(_marked.Contains(f.Name), "", f.Name, f.IsFolder))]); Look();
    }
    public static string Size(long n) => n < 1024 ? $"{n} bytes" : n < 1 << 20 ? $"{Units.F(n / 1024.0, "0.0")} kB" : $"{Units.F(n / 1048576.0, "0.0")} MB";
    private static string Kind(string name) => Path.GetExtension(name).ToUpperInvariant() switch { ".WMF" or ".BMP" or ".PCX" or ".GIF" or ".PNG" => "picture", ".SAV" => "settings", ".LOG" or ".TXT" => "text", ".EXE" or ".DLL" or ".BIN" or ".HEX" => "program", _ => "file" };
    /// <summary>Reads a folder: first the names, then the sizes one by one, so a folder with many files is there at once.</summary>
    public async Task<bool> Open(string dir, bool quiet = false)
    {
        if (!W.Connected || W.Busy != null) return false; int turn = ++_turn; _busy = true; Show(); try
        {
            var l = await W.Engine.Run(m => m.Unit.InFolder(dir, u => u.List())); if (turn != _turn) return true; _dir = dir; _files = l; _marked.Clear(); _list.Select(-1); _busy = false; Show();
            for (int i = 0; i < _files.Count; i += 8) { int a = i, b = Math.Min(i + 8, l.Count); if (l[a..b].All(f => f.IsFolder)) continue; var part = await W.Engine.Run(m => m.Unit.InFolder(dir, u => l[a..b].Select(f => f.IsFolder ? f : u.Describe(f.Name)).ToList())); if (turn != _turn) return true; for (int k = a; k < b; k++) _files[k] = part[k - a]; Show(); }
            return true;
        }
        catch (CmuException e) { if (turn == _turn) { _busy = false; if (!quiet) MainWindow.Say(e.Message, true); Show(); } return false; }
    }
    /// <summary>One copy or delete action after another, with the progress at the top of the window.</summary>
    private async Task<bool> Work(string what, int n, Func<int, CancellationToken, Task> one)
    {
        using var stop = new CancellationTokenSource(); using (var a = W.Begin(what, stop.Cancel)) { Look(); try { for (int i = 0; i < n; i++) { if (stop.IsCancellationRequested) { MainWindow.Say($"{what}: stopped after {i} of {n}"); return false; } a.Report((double)i / n); await one(i, stop.Token); } return true; } catch (CmuException e) { MainWindow.Say(e.Message, true); return false; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { MainWindow.Say(e.Message, true); return false; } finally { a.Dispose(); Look(); } }
    }
    private async Task Get(List<UnitFile>? files = null)
    {
        var l = (files ?? Chosen).Where(f => !f.IsFolder).ToList(); if (l.Count == 0 || !Ready) return; string to; if (l.Count == 1) { var d = new SaveFileDialog { Title = "Copy to the computer", FileName = l[0].Name, Filter = "All files (*.*)|*.*", InitialDirectory = AppPaths.DataDir }; if (FileDialogs.Show(d, Window.GetWindow(this)) != true) return; await Get(l, Path.GetDirectoryName(d.FileName)!, Path.GetFileName(d.FileName)); return; }
        var q = new OpenFolderDialog { Title = $"Copy {l.Count} files to this folder", InitialDirectory = FileDialogs.LastFolder(FileDialogs.Files) ?? AppPaths.DataDir }; if (q.ShowDialog(Window.GetWindow(this)) != true) return; to = q.FolderName; var there = l.Where(f => File.Exists(Path.Combine(to, f.Name))).ToList(); if (there.Count > 0 && !MainWindow.Ask(this, $"{(there.Count == 1 ? $"The file {there[0].Name} is" : $"{there.Count} of these files are")} already in the folder {to}.\n\nReplace?")) return; FileDialogs.Remember(FileDialogs.Files, Path.Combine(to, l[0].Name)); await Get(l, to);
    }
    /// <summary>Copies files of the open folder to a folder of the computer.</summary>
    public async Task<bool> Get(List<UnitFile> l, string to, string? name = null)
    {
        string dir = _dir; long all = 0; bool ok = await Work("Copy to the computer", l.Count, async (i, _) => { var b = await W.Engine.Run(m => m.Unit.InFolder(dir, u => u.ReadFile(l[i].Name))); all += b.Length; string path = Path.Combine(to, name ?? l[i].Name); await File.WriteAllBytesAsync(path, b); if (l[i].Time is { } t) File.SetLastWriteTime(path, t); }); if (ok) { _marked.Clear(); Show(); MainWindow.Say(l.Count == 1 ? $"Saved: {Path.Combine(to, name ?? l[0].Name)}" : $"{l.Count} files, {Size(all)}, copied to {to}"); } return ok;
    }
    /// <summary>The names on the unit for files of the computer: at most 8 letters and 3, and no two the same.</summary>
    public static string[] Names(IReadOnlyList<string> paths, IEnumerable<string> there)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var old = new HashSet<string>(there, StringComparer.OrdinalIgnoreCase); var r = new string[paths.Count]; for (int i = 0; i < r.Length; i++) { string own = Path.GetFileName(paths[i]), s = Cmu.ShortName(own); bool same = s.Equals(own, StringComparison.OrdinalIgnoreCase); for (int k = 1; used.Contains(s) || !same && old.Contains(s); k++) { string a = Path.GetFileNameWithoutExtension(Cmu.ShortName(own)), end = "_" + k; s = a[..Math.Min(a.Length, 8 - end.Length)] + end + Path.GetExtension(Cmu.ShortName(own)); } used.Add(s); r[i] = s; } return r;
    }
    /// <summary>Copies files of the computer to the open folder.</summary>
    public async Task<bool> Put(string[] paths)
    {
        if (paths.Length == 0 || !Ready) return false; var names = Names(paths, _files.Select(f => f.Name)); if (_files.FirstOrDefault(f => f.IsFolder && names.Contains(f.Name, StringComparer.OrdinalIgnoreCase)) is { } folder) { MainWindow.Say($"{folder.Name} is a folder on the unit", true); return false; } var again = names.Where(n => _files.Any(f => f.Name.Equals(n, StringComparison.OrdinalIgnoreCase))).ToArray();
        string ask = (Vital ? $"The folder {_dir} belongs to the software of the unit. With a wrong file there the unit may not start any more.\n\n" : "") + (again.Length > 0 ? $"{(again.Length == 1 ? $"The file {again[0]} is" : $"{string.Join(", ", again.Take(6))}{(again.Length > 6 ? " …" : "")} are")} already on the unit and will be replaced; the old contents cannot be brought back.\n\n" : ""); if (ask.Length > 0 && !MainWindow.Ask(this, ask + $"Copy {(paths.Length == 1 ? names[0] : paths.Length + " files")} to the unit?")) return false; string dir = _dir;
        bool ok = await Work("Copy to the unit", paths.Length, async (i, _) =>
        {
            var b = await File.ReadAllBytesAsync(paths[i]); await W.Engine.Run(m => m.Unit.InFolder(dir, u => { u.WriteFile(names[i], b); long n = u.Describe(names[i]).Size; if (n != b.Length) throw new CmuException($"{names[i]} did not arrive completely: {n} of {b.Length} bytes. Is the disk of the unit full?"); return true; }));
        }); if (ok) MainWindow.Say(paths.Length == 1 ? $"{Path.GetFileName(paths[0])} is on the unit: {_dir.TrimEnd('\\')}\\{names[0]}" : $"{paths.Length} files copied to {_dir} of the unit"); await Open(_dir); return ok;
    }
    private void NewFolder()
    {
        var t = new TextBox { MaxLength = 12, Style = UiKit.Style("PlainTextBox") }; var bad = UiKit.Colored("", "WarningBrush", 12.5); Window d = null!; async void Make() { string n = t.Text.Trim().ToUpperInvariant(); if (!Cmu.GoodName(n)) { bad.Text = "At most 8 letters and digits, no spaces"; return; } d.Close(); await MakeFolder(n); } var body = UiBuild.Stack(UiBuild.Rows(("Name", t)), bad.Top(4)); d = Dialogs.Make(W, "New folder in " + _dir, body, 380); body.Children.Add(Dialogs.Footer(d, Dialogs.Default("Make", Make))); d.Loaded += (_, _) => t.Focus(); d.ShowDialog();
    }
    public async Task<bool> MakeFolder(string name) { string dir = _dir; try { await W.Engine.Run(m => m.Unit.InFolder(dir, u => { u.MakeFolder(name); return true; })); } catch (CmuException e) { MainWindow.Say(e.Message, true); return false; } await Open(dir); return true; }
    private async Task Delete() { var l = Chosen; if (l.Count > 0 && Ready) await Delete(l); }
    /// <summary>Deletes files or an empty folder, after a question: the unit has no waste bin.</summary>
    public async Task<bool> Delete(List<UnitFile> l)
    {
        string what = l.Count == 1 ? (l[0].IsFolder ? "the folder " : "the file ") + l[0].Name : $"{l.Count} files ({string.Join(", ", l.Take(6).Select(f => f.Name))}{(l.Count > 6 ? " …" : "")})"; if (!MainWindow.Ask(this, $"Delete {what} from the disk of the unit, folder {_dir}?\n\nThis cannot be undone: the unit has no waste bin.{(Vital ? "\n\nThis folder belongs to the software of the unit. Without this file the unit may not start any more." : "")}")) return false; string dir = _dir;
        bool ok = await Work("Delete", l.Count, async (i, _) => await W.Engine.Run(m => m.Unit.InFolder(dir, u => { if (l[i].IsFolder) u.DeleteFolder(l[i].Name); else u.DeleteFile(l[i].Name); return true; }))); if (ok) MainWindow.Say(l.Count == 1 ? $"{l[0].Name} is deleted from the unit" : $"{l.Count} files are deleted from the unit"); await Open(dir); return ok;
    }
    public string Csv() => _files.Count == 0 ? "" : _list.Csv();
}
