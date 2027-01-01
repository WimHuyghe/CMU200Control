// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Views;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.App.Pages;

/// <summary>The card "Sound" of the page Signal: the AM, FM or PM of a record on the loudspeaker of the PC, or as a WAV file.</summary>
public sealed class SoundCard
{
    private readonly MainWindow _w; private readonly Fields _f; private readonly TextBlock _text = UiKit.Colored("", "TextSecondary", 12.5); private readonly System.Windows.Controls.Primitives.ToggleButton _go; private SoundOut? _out; private IqRecord? _played; private UiState Ui => _w.Ui; public Border Card { get; } public bool Playing => _out != null; private bool All => Ui.SoundAll;
    private const double Shortest = .01;
    public SoundCard(MainWindow w)
    {
        _w = w; _f = new(() => { w.SaveSoon(); Again(); }); _go = UiKit.Toggle("\uE768", "Plays the modulation of the record on the loudspeaker of the PC: AM, FM or PM, as chosen at \"Audio from\", with the filter \"Audio up to\"", false, _ => Toggle(), "Play", "ModeToggle").Help("sound"); _go.MinWidth = 92; _go.Margin = new Thickness(0, 0, 6, 0); var row = UiBuild.Rows(("Play", _f.Combo([(false, "This record, repeated"), (true, "The kept records")], () => Ui.SoundAll, v => Ui.SoundAll = v, "This record, repeated: a steady tone or noise sounds as it is. While the unit measures, the sound follows the newest record.\nThe kept records: all records of the memory with this frequency and bandwidth, one after the other. Speech is chopped, because the unit measures nothing while it sends a record to the PC.", "sound")), ("Volume", _f.Value("%", () => Ui.SoundVolume, v => { Ui.SoundVolume = v; if (_out != null) _out.Volume = v / 100; }, 0, 100, "0 to 100 %. The loudest part of the sound always has the same level, so a small deviation is as loud as a large one.", "sound", 3)));
        var line = UiBuild.Wrap(_go, UiKit.Box(UiKit.IconButton("\uE74E", "Save the sound as a WAV file (48 kHz, 16 bit)", Save))); line.Margin = new Thickness(0, 8, 0, 0); _text.Margin = new Thickness(0, 6, 0, 0); Card = UiBuild.Card("Sound", UiBuild.Stack(row, line, _text), "\uE767").Help("sound"); w.Closed += (_, _) => Stop(); Show();
    }
    public void Refresh() => _f.Refresh();
    /// <summary>The records that make the sound; a word about it when there are none.</summary>
    private List<IqRecord> Records(out string problem)
    {
        problem = ""; if (_w.Data.Signal is not { } s) { problem = "Press Run first, or open a record."; return []; } var now = s.Whole; var l = All ? _w.Data.Memory.All.Where(k => k.Center == now.Center && k.SampleRate == now.SampleRate).Select(k => k.Record).ToList() : [now]; if (l.Count == 0) l = [now]; if (!All && now.Length / now.SampleRate < Shortest) problem = $"This record is only {Eng.Neat(now.Length / now.SampleRate, "s", 3)} long. For a sound choose the filter of 50 kHz and 8192 samples or more (at least 10 ms)."; return l;
    }
    private double Least => Ui.AudioKind switch { IqAnalysis.Kind.Fm => 300, IqAnalysis.Kind.Am => 3, _ => .1 };
    private short[] Make(List<IqRecord> l) { var parts = l.Select(r => SoundMaker.Audio(r, Ui.AudioKind, Ui.AudioLimit)).ToList(); return SoundMaker.Samples(All ? SoundMaker.Join(parts) : SoundMaker.Loop(parts[0]), Least); }
    public void Toggle() { if (_out != null) Stop(); else Play(); }
    private void Play()
    {
        var l = Records(out string bad); if (bad.Length > 0) { MainWindow.Say(bad, true); return; } try { var s = Make(l); var o = new SoundOut(s, !All, Ui.SoundVolume / 100); o.Ended += () => _w.Dispatcher.BeginInvoke(() => { if (_out == o) Stop(); }); _out = o; _played = _w.Data.Signal?.Whole; } catch (InvalidOperationException e) { MainWindow.Say(e.Message, true); } Show();
    }
    public void Stop() { _out?.Dispose(); _out = null; _played = null; Show(); }
    /// <summary>Another setting: the sound that plays changes with it.</summary>
    private void Again() { if (_out == null) return; var l = Records(out string bad); if (bad.Length > 0) { Stop(); return; } _out.Change(Make(l), !All); }
    /// <summary>A new record is on the screen: a repeated sound follows it.</summary>
    public void Follow() { if (_out != null && !All && _w.Data.Signal?.Whole is { } r && !ReferenceEquals(r, _played)) { _played = r; Again(); } Show(); }
    /// <summary>The filter or the demodulator was changed.</summary>
    public void Changed() => Again();
    private void Show()
    {
        bool on = _out != null; _go.IsChecked = on; (_go.Content, _go.Tag) = on ? ("Stop", "\uE71A") : ("Play", "\uE768"); var s = _w.Data.Signal?.Whole; string t = s == null ? "" : All ? $"{_w.Data.Memory.All.Count(k => k.Center == s.Center && k.SampleRate == s.SampleRate)} records, {Eng.Neat(_w.Data.Memory.All.Where(k => k.Center == s.Center && k.SampleRate == s.SampleRate).Sum(k => k.Samples / k.SampleRate), "s", 3)} together" : $"{Ui.AudioKind.ToString().ToUpperInvariant()}, {Eng.Neat(s.Length / s.SampleRate, "s", 3)} long{(s.Length / s.SampleRate < Shortest ? ": too short for a sound" : "")}"; if (_text.Text != t) _text.Text = t; _text.Visibility = t.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    private void Save()
    {
        var l = Records(out string bad); if (l.Count == 0 || bad.Length > 0) { MainWindow.Say(bad.Length > 0 ? bad : "There is no record yet", true); return; } var d = new Microsoft.Win32.SaveFileDialog { Filter = "Sound (*.wav)|*.wav", InitialDirectory = AppPaths.DataDir, FileName = $"Sound_{l[0].Time:yyyyMMdd_HHmmss}.wav" }; if (FileDialogs.Show(d, _w) != true) return; Dialogs.Try(Card, () => { File.WriteAllBytes(d.FileName, File_(l)); MainWindow.Say("Saved: " + d.FileName); });
    }
    /// <summary>The file: one record is repeated until it is three seconds long.</summary>
    public byte[] File_(List<IqRecord>? l = null) { var s = Make(l ?? Records(out _)); if (!All && s.Length > 0) s = [.. Enumerable.Repeat(s, (int)Math.Ceiling(3.0 * SoundMaker.Rate / s.Length)).SelectMany(v => v)]; return SoundMaker.Wav(s); }
}
