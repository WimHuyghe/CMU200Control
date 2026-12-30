// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using Cmu200.App.Infrastructure;
using Cmu200.App.Views;
using Cmu200.Core.Data;
using Cmu200.Core.Measure;

namespace Cmu200.App.Model;

/// <summary>Plays the spectra of the memory again, at their own speed or faster. All pages get them as if they were measured now: markers, maximum, average, persistence and limit lines work on them.</summary>
public sealed class Replay
{
    public static readonly double[] Speeds = [.2, .5, 1, 2, 5, 10, 20, 50, 100, 500, 1000]; private readonly MainWindow _w; private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(40) }; private readonly Stopwatch _clock = new(); private int _next; private DateTime _from; private MainWindow.Activity? _activity;
    /// <summary>Most spectra in one turn of the clock; more than that cannot be calculated in time, and then it plays slower.</summary>
    private const int Most = 60;
    public Replay(MainWindow w) { _w = w; _timer.Tick += (_, _) => Turn(); } public bool Playing => _timer.IsEnabled; /// <summary>The spectrum that was played last.</summary>
    public DateTime? At { get; private set; } /// <summary>Called after every step.</summary>
    public Action? Changed { get; set; }
    /// <summary>Starts at a spectrum of the memory; from the start when it is the last one.</summary>
    public bool Play(int from)
    {
        var h = _w.Data.History; if (h.Count < 2) { MainWindow.Say("There is nothing to play: measure on this page, or open a recording", true); return false; } if (_w.Busy is { } other) { MainWindow.Say($"Wait until this is ready, or stop it: {other.What}", true); return false; } if (_w.Running) _w.Run(false); _next = from >= h.Count - 1 || from < 0 ? 0 : from; if (_next == 0) _w.Data.ResetStatistics(); _from = h[_next].Time; _activity = _w.Begin(_w.Data.Recorded.Length > 0 ? $"Playing {_w.Data.Recorded}" : "Playing the spectra in the memory", Pause); _clock.Restart(); _timer.Start(); Turn(); return true;
    }
    public void Pause() { if (!Playing) return; _timer.Stop(); _clock.Stop(); _activity?.Dispose(); _activity = null; Changed?.Invoke(); }
    /// <summary>Another speed: goes on from here.</summary>
    public void Again() { if (!Playing || At is not { } at) return; _from = at; _clock.Restart(); }
    private void Turn()
    {
        var h = _w.Data.History; if (_next >= h.Count) { Pause(); return; } var to = _from.AddSeconds(_clock.Elapsed.TotalSeconds * _w.Ui.ReplaySpeed); int n = 0; var budget = Stopwatch.StartNew(); while (_next < h.Count && h[_next].Time <= to && n < Most && (n == 0 || budget.ElapsedMilliseconds < 60)) { _w.Data.Replay(h[_next]); At = h[_next].Time; _next++; n++; }
        if (n > 0 && _next < h.Count && h[_next].Time <= to) { _from = At!.Value; _clock.Restart(); } /* a pause in the recording of more than 2 seconds is not waited for */ else if (n == 0 && _next < h.Count && _next > 0 && (h[_next].Time - to).TotalSeconds > 2 * _w.Ui.ReplaySpeed && (h[_next].Time - h[_next - 1].Time).TotalSeconds > 3 * Math.Max(.7, _w.Data.SpectrumTime)) { _from = h[_next].Time; _clock.Restart(); }
        if (n == 0) return; _activity?.Report((double)_next / h.Count); _w.Touch(); _w.TouchResults(); Changed?.Invoke(); if (_next >= h.Count) Pause();
    }
    // ------------------------------------------------------------------ files
    /// <summary>Writes the memory in a file, beside the measurement.</summary>
    public static async Task<bool> Save(MainWindow w, string file)
    {
        RecordedSpectrum[] l = [.. w.Data.History.Select(m => new RecordedSpectrum(m.Time, m.X, m.Y, m.Rbw, m.Peak))]; if (l.Length == 0) return false; var i = w.Ui.Input; string info = $"{AppInfo.Name} {AppInfo.VersionText}; input {Pages.UnitPage.Label(i.Connector)}, {Views.InputCard.Attenuations.First(a => a.Item1 == i.Attenuation).Item2.ToLowerInvariant()}{(i.Loss != 0 ? $", loss {Controls.Units.F(i.Loss, "0.##")} dB" : "")}"; MainWindow.Say($"Saving {l.Length} spectra…"); try { await Task.Run(() => { string part = file + ".part"; using (var f = File.Create(part)) Recording.Write(f, l, info); File.Move(part, file, true); }); MainWindow.Say($"Saved: {Path.GetFileName(file)}, {l.Length} spectra, {Controls.Units.F(new FileInfo(file).Length / 1048576.0, "0.0")} MB"); return true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException) { MainWindow.Warn(w, e.Message); return false; }
    }
    public static async Task<bool> Open(MainWindow w, string file)
    {
        MainWindow.Say($"Opening {Path.GetFileName(file)}…"); try { long most = Live.MostPoints; string info = ""; var l = await Task.Run(() => { using var f = File.OpenRead(file); return Recording.Read(f, out info, most); }); if (w.Running) w.Run(false); w.Replay.Pause(); w.Data.Load(l.Select(m => new Moment(m.Time, m.X, m.Y, m.Rbw, m.Peak)), Path.GetFileNameWithoutExtension(file)); w.Data.Replay(w.Data.History[^1]); w.Tab = 1; w.Touch(); w.TouchResults(); MainWindow.Say($"Opened: {Path.GetFileName(file)}, {l.Count} spectra of {l[0].Time:yyyy-MM-dd HH:mm:ss} to {l[^1].Time:HH:mm:ss}. {info}"); return true; }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException) { MainWindow.Warn(w, e.Message); return false; }
    }
}
