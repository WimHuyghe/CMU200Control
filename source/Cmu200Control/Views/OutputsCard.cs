// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Windows;
using System.Windows.Controls;
using Cmu200.App.Controls;
using Cmu200.App.Infrastructure;
using Cmu200.App.Model;
using Cmu200.App.Pages;
using Cmu200.Core.Measure;

namespace Cmu200.App.Views;

/// <summary>An audio output that follows a measurement: what it follows and which voltage belongs to it. Used on the page Audio and beside the spectrum and the power meter.</summary>
public static class Following
{
    /// <summary>Everything that an output can follow. A choice of a page that is not open is only there when it is the present one.</summary>
    public static List<((FollowedLevel What, int Marker) Value, string Text, string More)> Choices(MainWindow w, AudioOutput now, bool spectrum = true, bool power = true)
    {
        var l = new List<((FollowedLevel, int), string, string)>(); bool s = spectrum || !now.FollowsPower, p = power || now.FollowsPower; if (s) { l.Add(((FollowedLevel.Peak, 0), "Highest level", "")); l.Add(((FollowedLevel.PeakFrequency, 0), "Peak frequency", "")); foreach (var m in w.Ui.Markers) l.Add(((FollowedLevel.Marker, m.Number), $"Level at {w.Ui.NameOf(m)}", "")); foreach (var m in w.Ui.Markers) l.Add(((FollowedLevel.MarkerFrequency, m.Number), $"Frequency of {w.Ui.NameOf(m)}", "")); }
        if (p) { l.Add(((FollowedLevel.Power, 0), "Power", "")); if (now.Followed == FollowedLevel.PowerFrequency || w.Ui.Power.Mode == PowerMode.Tracking) l.Add(((FollowedLevel.PowerFrequency, 0), "Frequency", w.Ui.Power.Mode == PowerMode.Tracking ? "" : "only when measured \"With frequency\"")); } return l;
    }
    public static (FollowedLevel What, int Marker) Of(AudioOutput o) => (o.Followed, o.FollowsMarker ? o.Marker : 0);
    public static void Set(AudioOutput o, (FollowedLevel What, int Marker) v) => (o.Followed, o.Marker) = (v.What, v.Marker > 0 ? v.Marker : o.Marker);

    /// <summary>The scale: which voltage belongs to the low and to the high end.</summary>
    public static FrameworkElement Scale(MainWindow w, Fields f, Func<AudioOutput> o)
    {
        static Visibility Vis(bool on) => on ? Visibility.Visible : Visibility.Collapsed; ValueBox V(string unit, Func<double> g, Action<double> s, double lo, double hi, string tip, int digits = 4) => f.Value(unit, g, s, lo, hi, tip, "audio source", digits);
        Grid Pair(string name, ValueBox a, ValueBox b) { var g = new Grid { Margin = new Thickness(0, 3, 0, 3) }; foreach (var width in new[] { new GridLength(66), new GridLength(1, GridUnitType.Star), GridLength.Auto, new GridLength(74) }) g.ColumnDefinitions.Add(new() { Width = width }); var l = UiKit.Colored(name, "TextSecondary", 13); var t = UiKit.Colored("gives", "TextSecondary", 12.5); l.VerticalAlignment = t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(6, 0, 6, 0); a.MinWidth = b.MinWidth = 56; Grid.SetColumn(a, 1); Grid.SetColumn(t, 2); Grid.SetColumn(b, 3); foreach (var e in new UIElement[] { l, a, t, b }) g.Children.Add(e); return g; }
        ValueBox Low() => V("V", () => o().FromVolts, v => o().FromVolts = v, 0, 5, "Voltage at the low end of the scale"); ValueBox High() => V("V", () => o().ToVolts, v => o().ToVolts = v, 0, 5, "Voltage at the high end of the scale"); const string lo = "This value and everything below it gives the voltage beside it", hi = "This value and everything above it gives the voltage beside it";
        var level = UiBuild.Stack(Pair("Low end", V("dBm", () => o().FromDbm, v => o().FromDbm = v, -200, 60, lo), Low()), Pair("High end", V("dBm", () => o().ToDbm, v => o().ToDbm = v, -200, 60, hi), High())); void Own(double a, double b) { if (a == 0 && b == 0) b = 1; (o().FromHz, o().ToHz) = (a, b); } ValueBox fa = V("Hz", () => w.ScaleOf(o()).Lo, v => Own(v, w.ScaleOf(o()).Hi), 0, 2.7e9, lo, 8), fb = V("Hz", () => w.ScaleOf(o()).Hi, v => Own(w.ScaleOf(o()).Lo, v), 0, 2.7e9, hi, 8);
        var whole = f.Check("The scale is the range that is measured", () => o().WholeSpan, v => { if (v) (o().FromHz, o().ToHz) = (0, 0); else { var (a, b) = w.ScaleOf(o()); Own(a, b); } }, "The low end is the start frequency of the spectrum, the high end the stop frequency. For the power meter: the bandwidth around its frequency.", "audio source"); var frequency = UiBuild.Stack(Pair("Low end", fa, Low()), Pair("High end", fb, High()), whole.Top(2));
        f.Also(() => { bool hz = o().FollowsFrequency; level.Visibility = Vis(!hz); frequency.Visibility = Vis(hz); fa.IsEnabled = fb.IsEnabled = !o().WholeSpan; }); return UiBuild.Stack(level, frequency);
    }
    /// <summary>What the output gives at this moment.</summary>
    public static string Now(MainWindow w, AudioOutput o)
    {
        double p = w.Followed(o); if (!double.IsNaN(p)) return $"Now {Eng.Neat(o.UsedVolts, "V", 4)} for {(o.FollowsFrequency ? Eng.Neat(p, "Hz", 8) : $"{Units.F(p, "0.0")} dBm")}"; return o.Followed == FollowedLevel.PowerFrequency && (w.Ui.Power.Mode != PowerMode.Tracking || w.Ui.PowerBurst) ? "There is no frequency to follow: choose \"With frequency\" on the page Power." : $"There is nothing to follow yet: measure the {(o.FollowsPower ? "power" : "spectrum")}.";
    }
}

/// <summary>The audio outputs (option B41) beside the spectrum and the power meter: a DC voltage that follows a measured level or frequency.</summary>
public sealed class OutputsCard : SideCard
{
    private Fields _f = null!; private readonly TextBlock[] _now = new TextBlock[2]; private static readonly (FollowedLevel What, int Marker) Off = ((FollowedLevel)(-1), 0), Own = ((FollowedLevel)(-2), 0);
    public OutputsCard(MainWindow w) : base(w, "\uE767", "audio follow") => Rebuild();
    protected override FrameworkElement Make()
    {
        _f = new(W.ApplyAudio); var all = new List<UIElement>(); for (int n = 0; n < 2; n++)
        {
            int k = n; AudioOutput O() => Ui.Audio.Ch[k].Out; bool Follows() => O() is { On: true, Source: AudioSource.Follow }; var what = _f.List(() => { bool power = W.Tab == 3; var o = O(); List<((FollowedLevel What, int Marker) Value, string Text, string More)> l = [(Off, "Off", ""), .. Following.Choices(W, Follows() ? o : new AudioOutput { Followed = power ? FollowedLevel.Power : FollowedLevel.Peak }, !power, power)]; if (o is { On: true, Source: not AudioSource.Follow }) l.Add((Own, "Signal of page Audio", "")); return l; },
                () => !O().On ? Off : O().Source != AudioSource.Follow ? Own : Following.Of(O()), v => { var o = O(); if (v == Own) return; if (v == Off) { o.On = false; return; } Following.Set(o, v); (o.Source, o.On) = (AudioSource.Follow, true); }, $"{AudioPage.OutNames[n]} gives a DC voltage of 0 to 5 V that follows this level or frequency while it is measured: for a recorder, a meter or a control circuit.\nIts other signals (tones, a fixed voltage, a demodulated tone) are on the page Audio.", "audio follow");
            var scale = Following.Scale(W, _f, O).Top(2); _now[n] = UiKit.Colored("", "TextSecondary", 12.5); _now[n].Margin = new Thickness(0, 3, 0, n == 0 ? 8 : 0); _f.Also(() => scale.Visibility = Follows() ? Visibility.Visible : Visibility.Collapsed); all.AddRange([UiBuild.Rows((AudioPage.OutNames[n], what)), scale, _now[n]]);
        }
        return UiBuild.Card("Audio outputs", UiBuild.Stack([.. all]), "\uE767").Help("audio follow");
    }
    public override void Refresh()
    {
        _f.Refresh(); bool any = false; var tip = new List<string>(); for (int n = 0; n < 2; n++) { var o = Ui.Audio.Ch[n].Out; bool silent = n == 0 && o.On && Ui.Generator is { On: true, IsLive: true }; string t = !o.On ? "" : silent ? "Silent while generator 1 makes FM from AUX 1" : o.Source == AudioSource.Follow ? Following.Now(W, o) : Routing.Output(o); any |= o.On; _now[n].Text = t; _now[n].Visibility = t.Length > 0 ? Visibility.Visible : Visibility.Collapsed; _now[n].SetResourceReference(TextBlock.ForegroundProperty, silent || o is { On: true, Source: AudioSource.Follow } && double.IsNaN(W.Followed(o)) ? "WarningBrush" : "TextSecondary"); tip.Add($"{AudioPage.OutNames[n]}: {(o.On ? t : "off")}"); }
        Mini("AF", any && W.Connected ? "OnBrush" : "TextDimmed", "Audio outputs\n" + string.Join("\n", tip));
    }
}
