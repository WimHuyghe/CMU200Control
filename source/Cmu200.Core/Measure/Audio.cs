// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Measure;

/// <summary>What is measured with the audio generator and analyzer (option B41).</summary>
public enum AudioMode { Values, Sweep, Multitone, Harmonics }
/// <summary>What an audio output gives. The last two are controlled by a measurement of the RF part.</summary>
public enum AudioSource { Tone, Dc, Follow, Demodulated }
/// <summary>The measured level or frequency that an output follows.</summary>
public enum FollowedLevel { Peak, Marker, Power, PeakFrequency, MarkerFrequency, PowerFrequency }
public enum AudioSweepKind { Frequency, Level, RfLevel }

/// <summary>One of the two outputs: AF OUT or AUX 2.</summary>
public sealed class AudioOutput
{
    public bool On { get; set; } public AudioSource Source { get; set; } public double Frequency { get; set; } = 1000; /// <summary>Volts r.m.s.</summary>
    public double Level { get; set; } = .1; public double Volts { get; set; } = 1;
    /// <summary>A measured level as a voltage: <see cref="FromDbm"/> gives <see cref="FromVolts"/>, <see cref="ToDbm"/> gives <see cref="ToVolts"/>.</summary>
    public FollowedLevel Followed { get; set; } public int Marker { get; set; } = 1; public double FromDbm { get; set; } = -100; public double ToDbm { get; set; } public double FromVolts { get; set; } public double ToVolts { get; set; } = 5;
    /// <summary>The same for a frequency; both 0 = from the start to the stop frequency of the spectrum, or the bandwidth of the power meter.</summary>
    public double FromHz { get; set; } public double ToHz { get; set; } public bool FollowsFrequency => Followed is FollowedLevel.PeakFrequency or FollowedLevel.MarkerFrequency or FollowedLevel.PowerFrequency; public bool FollowsPower => Followed is FollowedLevel.Power or FollowedLevel.PowerFrequency; public bool FollowsMarker => Followed is FollowedLevel.Marker or FollowedLevel.MarkerFrequency; public bool WholeSpan => FromHz == 0 && ToHz == 0;
    /// <summary>The demodulated tone: this deviation (Hz), depth (%) or phase (rad) gives 1 V.</summary>
    public double FmPerVolt { get; set; } = 10e3; public double AmPerVolt { get; set; } = 100; public double PmPerVolt { get; set; } = 1;
    /// <summary>What the measurement asks for at this moment.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public double NowVolts { get; set; } [System.Text.Json.Serialization.JsonIgnore] public double NowFrequency { get; set; } = 1000;
    public bool IsDc => Source is AudioSource.Dc or AudioSource.Follow; public double UsedVolts => Source switch { AudioSource.Tone => Level, AudioSource.Dc => Volts, _ => NowVolts }; public double UsedFrequency => Source == AudioSource.Demodulated ? NowFrequency : Frequency; public bool ByMeasurement => Source is AudioSource.Follow or AudioSource.Demodulated;
    /// <summary>What comes out: the settings that count for the chosen source.</summary>
    private object Signal => Source switch { AudioSource.Tone => (Frequency, Level), AudioSource.Dc => Volts, AudioSource.Follow => (Followed, Marker, FromDbm, ToDbm, FromVolts, ToVolts, FromHz, ToHz), _ => (FmPerVolt, AmPerVolt, PmPerVolt) };
    public bool Gives(AudioOutput o) => Source == o.Source && Signal.Equals(o.Signal);
    /// <summary>The signal of another output. On or off stays as it is, and so do the settings of the sources that are not chosen.</summary>
    public void Take(AudioOutput o)
    {
        Source = o.Source; switch (Source)
        {
            case AudioSource.Tone: (Frequency, Level) = (o.Frequency, o.Level); break; case AudioSource.Dc: Volts = o.Volts; break;
            case AudioSource.Follow: (Followed, Marker, FromDbm, ToDbm, FromVolts, ToVolts, FromHz, ToHz) = (o.Followed, o.Marker, o.FromDbm, o.ToDbm, o.FromVolts, o.ToVolts, o.FromHz, o.ToHz); break;
            default: (FmPerVolt, AmPerVolt, PmPerVolt) = (o.FmPerVolt, o.AmPerVolt, o.PmPerVolt); break;
        }
    }
    /// <summary>The voltage for a measured value, between the two ends of the scale.</summary>
    public double VoltsFor(double value, double lo, double hi) => double.IsNaN(value) || !(hi != lo) ? FromVolts : FromVolts + Math.Clamp((value - lo) / (hi - lo), 0, 1) * (ToVolts - FromVolts);
}
/// <summary>One of the two inputs: AF IN or AUX 1.</summary>
public sealed class AudioInput
{
    public bool On { get; set; } = true; public bool AutoLevel { get; set; } = true; public double Level { get; set; } = 1; public bool Dc { get; set; } /// <summary>Number of the band-pass filter, see <see cref="AudioFilters.All"/>.</summary>
    public int Filter { get; set; } = 16; public string Weighting { get; set; } = "OFF"; /// <summary>The tone that is taken away for the distortion: the frequency of the output, or a fixed one.</summary>
    public bool ToneFromOutput { get; set; } = true; public double Tone { get; set; } = 1000; public double BandCenter { get; set; } = 1000; public double BandWidth { get; set; } = 200; public bool BandAtTone { get; set; } = true; /// <summary>The lowest frequency that is expected: a low one makes the measurement slower.</summary>
    public double Lowest { get; set; } = 100;
}
/// <summary>One of the 20 tones of the multitone measurement, with its limits.</summary>
public sealed class AudioTone { public bool On { get; set; } = true; public double Frequency { get; set; } = 1000; public double Level { get; set; } = .01; public double Lower { get; set; } = double.NaN; public double Upper { get; set; } = double.NaN; }
/// <summary>An output together with the input that belongs to it.</summary>
public sealed class AudioChannel
{
    public AudioOutput Out { get; set; } = new(); public AudioInput In { get; set; } = new(); public List<AudioTone> Tones { get; set; } = DefaultTones(); public bool SameLevel { get; set; } = true; /// <summary>With the same level for all tones: the level of all tones together.</summary>
    public double TotalLevel { get; set; } = .2; /// <summary>The results are relative to this tone; 0 = to a fixed level, −1 = to the level of the output, which gives the gain.</summary>
    public int Reference { get; set; } = 6; public double ReferenceLevel { get; set; } = .1; public double Lead { get; set; } = .014; public double HarmonicFrequency { get; set; } = 1000; public double HarmonicLevel { get; set; } = .1; public bool[] Harmonics { get; set; } = [true, true, true, true, true, true, true, true];
    public static List<AudioTone> DefaultTones() => [.. Enumerable.Range(0, 20).Select(i => new AudioTone { Frequency = i < 19 ? 300 + 140 * i : 3000 })];
    /// <summary>The unit always has 20 tones; a shorter list is filled with tones that are off.</summary>
    public void Check() { while (Tones.Count < 20) Tones.Add(new() { On = false }); if (Tones.Count > 20) Tones.RemoveRange(20, Tones.Count - 20); if (Harmonics.Length != 8) Harmonics = [true, true, true, true, true, true, true, true]; Reference = Math.Clamp(Reference, -1, 20); if (AudioFilters.Of(In.Filter) is { } f && In.Dc && !f.WithDc) In.Filter = 17; }
    public AudioChannel Copy() { var c = (AudioChannel)MemberwiseClone(); var j = System.Text.Json.JsonSerializer.Deserialize<AudioChannel>(System.Text.Json.JsonSerializer.Serialize(this, Json), Json)!; (c.Out, c.In, c.Tones, c.Harmonics) = (j.Out, j.In, j.Tones, j.Harmonics); (c.Out.NowVolts, c.Out.NowFrequency) = (Out.NowVolts, Out.NowFrequency); return c; }
    /// <summary>The same tones, levels, references and settings of the input for another circuit, that keeps its own output.</summary>
    internal AudioChannel For(AudioChannel own) { var c = (AudioChannel)MemberwiseClone(); c.Out = own.Out; return c; }
    /// <summary>The level of a tone at the output, volts r.m.s.</summary>
    public double ToneVolts(int i) => SameLevel ? TotalLevel / Math.Max(1, Tones.Count(t => t.On)) : Tones[i].Level;
    private static readonly System.Text.Json.JsonSerializerOptions Json = new() { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };
}
/// <summary>A sweep with single tones: any number of points, over the whole frequency range.</summary>
public sealed class AudioSweepSettings
{
    public AudioSweepKind Kind { get; set; } public double Start { get; set; } = 20; public double Stop { get; set; } = 20000; public int Points { get; set; } = 31; public bool Log { get; set; } = true; public double Level { get; set; } = .1; public double Frequency { get; set; } = 1000; /// <summary>The level and the frequency of AUX 2 when each circuit has its own settings; 0 = the same as AF OUT.</summary>
    public double AuxLevel { get; set; } public double AuxFrequency { get; set; } public double LevelFrom { get; set; } = .01; public double LevelTo { get; set; } = 1; public double RfFrom { get; set; } = -120; public double RfTo { get; set; } = -60; /// <summary>Seconds that are added to the time that the unit itself needs, see <see cref="AudioSignal.SettleTime"/>.</summary>
    public double Settle { get; set; } /// <summary>The level behind the narrow filter at the tone, without noise and hum; otherwise in the whole band.</summary>
    public bool Narrow { get; set; }
    public AudioSweepSettings Copy() => (AudioSweepSettings)MemberwiseClone();
    /// <summary>How long every point takes about, with the time that the tone needs; <paramref name="inputs"/>: how many inputs are read.</summary>
    public double[] Times(int inputs) { double fWas = double.NaN, vWas = double.NaN; return [.. Grid().Select(x => { bool rf = Kind == AudioSweepKind.RfLevel; double f = Kind == AudioSweepKind.Frequency ? x : Frequency, v = Kind == AudioSweepKind.Level ? x : Level, t = inputs * .2 + Settle + (rf ? .15 : AudioSignal.SettleTime(f, v, fWas, vWas)); (fWas, vWas) = (f, v); return t; })]; }
    public double[] Grid() { int n = Math.Clamp(Points, 2, 1001); var (a, b, log) = Kind switch { AudioSweepKind.Frequency => (Start, Stop, Log), AudioSweepKind.Level => (LevelFrom, LevelTo, Log), _ => (RfFrom, RfTo, false) }; return [.. Enumerable.Range(0, n).Select(i => { double t = (double)i / (n - 1); double v = log ? a * Math.Pow(b / a, t) : a + t * (b - a); return Kind switch { AudioSweepKind.Frequency => Math.Round(v, 1), AudioSweepKind.Level => Math.Round(v, 6), _ => Math.Round(v, 1) }; })]; }
}
/// <summary>The part of a measurement that is done now.</summary>
/// <param name="What">For the user: what is measured now.</param><param name="From">Where this part starts in the whole measurement, 0 to 1.</param><param name="To">Where it ends.</param><param name="Seconds">How long the whole measurement takes, estimated; 0 = it has no end that is worth a bar.</param>
public sealed record Phase(string What, double From, double To, double Seconds);
public sealed class AudioSettings
{
    public AudioMode Mode { get; set; } /// <summary>0 = AF OUT with AF IN, 1 = AUX 2 with AUX 1, 2 = both. Only for the measurements that need an output.</summary>
    public int Channels { get; set; } /// <summary>With both circuits all settings are the same: those of the first circuit. Otherwise their results in dB cannot be compared.</summary>
    public bool SameForBoth { get; set; } = true; /// <summary>One set of settings is used for both circuits. The values against time can always read both inputs.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Linked => SameForBoth && (Channels == 2 || Mode == AudioMode.Values); /// <summary>The settings of a circuit, as they are used.</summary>
    public AudioChannel Of(int n) => Linked && n == 1 ? Ch[0].For(Ch[1]) : Ch[n]; /// <summary>The settings of an input, as they are used; whether it is measured is a setting of its own.</summary>
    public AudioInput InOf(int n) => Linked ? Ch[0].In : Ch[n].In; private bool AuxOwn(int n) => n == 1 && Channels == 2 && !SameForBoth;
    /// <summary>The level of an output in a sweep of the frequency, and the frequency of its tone in a sweep of the level.</summary>
    public double SweepLevel(int n) => AuxOwn(n) && Sweep.AuxLevel > 0 ? Sweep.AuxLevel : Sweep.Level; public double SweepTone(int n) => AuxOwn(n) && Sweep.AuxFrequency > 0 ? Sweep.AuxFrequency : Sweep.Frequency;
    public void SetSweepLevel(int n, double v) { if (AuxOwn(n)) Sweep.AuxLevel = v; else Sweep.Level = v; } public void SetSweepTone(int n, double v) { if (AuxOwn(n)) Sweep.AuxFrequency = v; else Sweep.Frequency = v; }
    /// <summary>How long every point of the sweep takes about.</summary>
    public double[] SweepTimes() => Sweep.Times(Enumerable.Range(0, 2).Count(Uses));
    /// <summary>The same settings for both circuits, or each its own. The sweep of AUX 2 then starts with the values of AF OUT.</summary>
    public void Share(bool on) { SameForBoth = on; if (on) return; if (Sweep.AuxLevel <= 0) Sweep.AuxLevel = Sweep.Level; if (Sweep.AuxFrequency <= 0) Sweep.AuxFrequency = Sweep.Frequency; }
    /// <summary>The two outputs give the same signal of their own: not one that a measurement gives them.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool OneSignal => Linked && (Mode == AudioMode.Values || Mode == AudioMode.Sweep && Sweep.Kind == AudioSweepKind.RfLevel);
    /// <summary>With the same settings for both, the outputs get the same signal. An output that is on never changes by this: when both are on with different signals, each keeps its own settings.</summary>
    /// <param name="from">The user changed this output: the other one gets the same signal, also when it is on.</param><param name="always">The user chose the same settings: an output that is on gives its signal to the other one, and with both on it is that of AF OUT.</param>
    /// <returns>false = the settings are not the same any more.</returns>
    public bool Join(int from = -1, bool always = false)
    {
        if (!OneSignal) return true; var (a, b) = (Ch[0].Out, Ch[1].Out); if (from < 0) { if (!always && a.On && b.On && !a.Gives(b)) { Share(false); return false; } from = b.On && !a.On ? 1 : 0; } Ch[1 - from].Out.Take(Ch[from].Out); return true;
    }
    public AudioChannel[] Ch { get; set; } = [new(), new()]; public AudioSweepSettings Sweep { get; set; } = new();
    /// <summary>The input is compared with what the output gives: a gain, a frequency response, or the harmonics of its tone. Then the input may not weigh the frequencies itself.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool Compares => Mode != AudioMode.Values && !(Mode == AudioMode.Sweep && Sweep.Kind == AudioSweepKind.RfLevel);
    /// <summary>The frequencies that the filter of this input must let through for a right result; NaN = every filter makes sense.</summary>
    public (double Lo, double Hi) Needs(int n)
    {
        if (!Compares) return (double.NaN, double.NaN); var c = Of(n); if (Mode == AudioMode.Harmonics) return (c.HarmonicFrequency, Math.Min(21000, c.HarmonicFrequency * (2 + Math.Max(0, Array.LastIndexOf(c.Harmonics, true)))));
        if (Mode == AudioMode.Sweep) return Sweep.Kind == AudioSweepKind.Frequency ? (Math.Min(Sweep.Start, Sweep.Stop), Math.Max(Sweep.Start, Sweep.Stop)) : (SweepTone(n), SweepTone(n)); var f = c.Tones.Where(t => t.On).Select(t => t.Frequency).ToList(); return f.Count == 0 ? (double.NaN, double.NaN) : (f.Min(), f.Max());
    }
    /// <summary>The filters that make sense for this input in the present measurement.</summary>
    public List<AudioFilter> Bands(int n) { var i = InOf(n); var (lo, hi) = Needs(n); return [.. AudioFilters.All.Where(f => (!i.Dc || f.WithDc) && !(f.Lo > lo) && !(f.Hi < hi))]; }
    /// <summary>The filter that is used: the chosen one, or the widest one when that would change the result.</summary>
    public int UsedFilter(int n) { var l = Bands(n); int k = InOf(n).Filter; return l.Any(f => f.Number == k) ? k : InOf(n).Dc ? 17 : 16; }
    /// <summary>The inputs as they are measured: with a filter that fits the measurement, and without a weighting when they are compared with an output.</summary>
    public AudioSettings AsUsed() { if (!Compares) return this; int[] f = [UsedFilter(0), UsedFilter(1)]; for (int n = 0; n < 2; n++) (Ch[n].In.Filter, Ch[n].In.Weighting) = (f[n], "OFF"); return this; }
    /// <summary>An input that is measured also measures the DC voltage.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool ReadsDc => Enumerable.Range(0, 2).Any(n => Uses(n) && InOf(n).Dc);
    public bool Uses(int n) => Mode == AudioMode.Values ? Ch[n].In.On : Channels == 2 || Channels == n; public AudioSettings Copy() { var a = (AudioSettings)MemberwiseClone(); a.Ch = [Ch[0].Copy(), Ch[1].Copy()]; a.Sweep = Sweep.Copy(); return a; }
    public void Check() { if (Ch is not { Length: 2 }) Ch = [new(), new()]; foreach (var c in Ch) c.Check(); Sweep ??= new(); if (!SameForBoth) Share(false); }
}

/// <summary>The 19 band-pass filters of the audio analyzer.</summary>
public sealed record AudioFilter(int Number, double Lo, double Hi) { /// <summary>With DC coupling only the filters that take the DC part away behind the converter are possible.</summary>
    public bool WithDc => Lo > 0; public string Text => $"{(Lo > 0 ? $"{Lo:0} Hz" : "0")} to {(Hi >= 1000 ? $"{Hi / 1000:0.##} kHz" : $"{Hi:0} Hz")}"; }
public static class AudioFilters
{
    public static readonly AudioFilter[] All = [new(1, 0, 250), new(2, 6, 250), new(3, 50, 250), new(4, 0, 3000), new(5, 6, 3000), new(6, 50, 3000), new(7, 300, 3000), new(8, 0, 4000), new(9, 6, 4000), new(10, 50, 4000), new(11, 300, 4000), new(12, 0, 15000), new(13, 6, 15000), new(14, 50, 15000), new(15, 300, 15000), new(16, 0, 21000), new(17, 6, 21000), new(18, 50, 21000), new(19, 500, 5000)];
    public static AudioFilter Of(int n) => All[Math.Clamp(n, 1, 19) - 1];
    public static readonly (string Code, string Name)[] Weightings = [("OFF", "None"), ("A", "A curve"), ("CCI", "CCITT (telephone)"), ("CME", "C-message (telephone)")];
}

/// <summary>What an input measured. Volts, percent, hertz, decibel; NaN = the unit gives no value.</summary>
public sealed record AudioValues(double Peak, double Rms, double Dc, double ThdN, double PeakBand, double RmsBand, double Frequency, double Sinad, double Thd);
/// <summary>One reading; an input that is not measured is null.</summary>
public sealed record AudioReading(DateTime Time, AudioValues? First, AudioValues? Second) { public AudioValues? this[int n] => n == 0 ? First : Second; }
/// <summary>Does the signal of the output come back at the input? None = nothing arrives; Poor = something arrives, but noise or distortion is almost as strong.</summary>
public enum ToneState { Good, None, Poor }
public static class AudioSignal
{
    /// <summary>With no tone at the input the unit still gives numbers that look like results: ratios of its own noise. Without a cable it was found to give a SINAD of 1 to 4 dB and a few microvolts behind the narrow filter, with a cable 36 dB and more, also at 1 mV.</summary>
    /// <param name="sent">Volts r.m.s. at the output.</param>
    public static ToneState Judge(AudioValues v, double sent) => v.RmsBand < 25e-6 && v.Sinad < 10 || v.Sinad < 5 && (v.RmsBand < sent / 300 || double.IsNaN(v.Frequency) && v.RmsBand < sent / 30) ? ToneState.None : v.Sinad < 5 ? ToneState.Poor : ToneState.Good;
    /// <summary>The same for up to 20 tones; levels in dB from 1 V. Without a cable they are between −100 and −135 dB.</summary>
    public static ToneState Judge(IEnumerable<double> dbv) { double[] l = [.. dbv.Where(v => !double.IsNaN(v)).Order()]; return l.Length == 0 || l[l.Length / 2] < -100 ? ToneState.None : ToneState.Good; }
    /// <summary>How long a tone needs before its distortion can be measured (found with a cable: another level or a low frequency takes 0.4 s, because of the coupling capacitors; the level itself is right much earlier).</summary>
    public static double SettleTime(double f, double v, double fWas, double vWas) => double.IsNaN(fWas) || v != vWas || f < 300 ? .4 : f < 1000 ? .2 : .15;
}
/// <summary>The 20 levels of the multitone measurement in dB from the reference; NaN = the tone is off, null = not measured or no tones arrived.</summary>
/// <param name="Volts">The levels at the input, volts r.m.s.</param>
public sealed record MultitoneData(DateTime Time, double[]?[] Db, double[]?[] Volts, ToneState[] State, AudioSettings With);
/// <summary>The harmonics 2 to 9 in dB from the tone, and the total distortion in dB; null = not measured or no tone arrived.</summary>
/// <param name="Tone">What the analyzer measured of the tone itself, before its harmonics.</param>
public sealed record HarmonicData(DateTime Time, double[]?[] Db, double[] Thd, AudioValues?[] Tone, ToneState[] State, AudioSettings With) { public static double Percent(double db) => 100 * Math.Pow(10, db / 20); }
/// <summary>A sweep that grows while it is measured.</summary>
public sealed class AudioSweepData
{
    public required double[] X; public required AudioSettings With; public DateTime Time = DateTime.Now; public int Done; public bool Complete; public readonly AudioValues?[][] V = [[], []]; /// <summary>The level of each output in every point; NaN = the output was not used.</summary>
    public readonly double[][] Out = [[], []];
    public AudioSweepData Copy() { var d = new AudioSweepData { X = X, With = With, Time = Time, Done = Done, Complete = Complete }; for (int n = 0; n < 2; n++) (d.V[n], d.Out[n]) = ([.. V[n]], [.. Out[n]]); return d; }
}
/// <summary>The test of the audio part with a cable: tones at several frequencies.</summary>
public sealed record AudioLoopData(int Circuit, List<(double F, AudioValues V)> Points)
{
    /// <summary>The level of the tones. Limits for a cable: 1 % distortion and noise, 5 % of the level (20 Hz to 20 kHz).</summary>
    public const double Volts = .5, MostDistortion = 1, MostDifference = 5;
    public ToneState State => Points.Count == 0 ? ToneState.None : AudioSignal.Judge(Points[0].V, Volts); public static bool Good(AudioValues v) => v.ThdN < MostDistortion && Math.Abs(v.Rms / Volts - 1) * 100 < MostDifference;
    public bool AllGood => Points.Count > 0 && Points.All(p => Good(p.V)); /// <summary>Only the multiples of 375 Hz are clean: the converters of the audio part do not run in step any more. Switching the unit off and on cured this.</summary>
    public bool OutOfStep => Points.Where(p => p.F % 375 == 0).All(p => p.V.ThdN < 5) && Points.Count(p => p.F % 375 != 0 && p.V.ThdN > 20) >= 3;
}
