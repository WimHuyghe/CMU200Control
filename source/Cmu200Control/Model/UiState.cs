// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Cmu200.App.Controls;
using Cmu200.Core.Comm;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;
using Cmu200.Core.Measure;

namespace Cmu200.App.Model;

public sealed class AxisPin { public double? Lo { get; set; } public double? Hi { get; set; } }
public enum LevelUnit { Dbm, DbuV, DbmV, Watt, Volt }
/// <summary>Levels in the unit that the user wants; inside the program everything is in dBm (50 Ω).</summary>
public static class Levels
{
    public static readonly (LevelUnit U, string Name)[] All = [(LevelUnit.Dbm, "dBm"), (LevelUnit.DbuV, "dBµV"), (LevelUnit.DbmV, "dBmV"), (LevelUnit.Watt, "W"), (LevelUnit.Volt, "V")];
    public static string Unit(LevelUnit u) => All[(int)u].Name;
    public static bool Linear(LevelUnit u) => u is LevelUnit.Watt or LevelUnit.Volt;
    public static double To(double dbm, LevelUnit u) => u switch { LevelUnit.DbuV => dbm + 106.9897, LevelUnit.DbmV => dbm + 46.9897, LevelUnit.Watt => SpectrumAnalysis.Lin(dbm) * 1e-3, LevelUnit.Volt => SpectrumAnalysis.Volts(dbm), _ => dbm };
    public static double From(double v, LevelUnit u) => u switch { LevelUnit.DbuV => v - 106.9897, LevelUnit.DbmV => v - 46.9897, LevelUnit.Watt => SpectrumAnalysis.Log(v * 1e3), LevelUnit.Volt => SpectrumAnalysis.Log(v * v / 50 * 1e3), _ => v };
    public static double[] To(double[] dbm, LevelUnit u) => u == LevelUnit.Dbm ? dbm : [.. dbm.Select(v => To(v, u))];
    /// <summary>Number and unit for a large display.</summary>
    public static (string V, string U) Split(double dbm, LevelUnit u, int dec = 2) { if (double.IsNaN(dbm)) return ("–", ""); double v = To(dbm, u); if (!Linear(u)) return (Units.F(v, "0." + new string('0', dec)), Unit(u)); string s = Infrastructure.Eng.Format(v, Unit(u), 4); int i = s.LastIndexOf(' '); return i > 0 ? (s[..i], s[(i + 1)..]) : (s, ""); }
    /// <summary>A range with signs, for example −54 to +39 dBm.</summary>
    public static string Range(double lo, double hi) { static string S(double v) => (v > 0 ? "+" : "") + Controls.Units.F(v, "0.#"); return $"{S(lo)} to {S(hi)} dBm"; }
    public static string Text(double dbm, LevelUnit u, int dec = 2) { var (v, n) = Split(dbm, u, dec); return n.Length > 0 ? $"{v} {n}" : v; }
}

/// <summary>Levels of audio signals; inside the program they are in volts r.m.s.</summary>
public enum AudioUnit { Volt, Dbv, Dbu }
/// <summary>What the plot of the page Audio shows.</summary>
public enum AudioShow { Level, Peak, Band, Dc, Distortion, Sinad, Frequency, Gain }
public static class AudioLevels
{
    public static readonly (AudioUnit U, string Name)[] All = [(AudioUnit.Volt, "V"), (AudioUnit.Dbv, "dBV"), (AudioUnit.Dbu, "dBu")]; public static string Unit(AudioUnit u) => All[(int)u].Name;
    public static double To(double v, AudioUnit u) => u == AudioUnit.Volt ? v : v > 0 ? 20 * Math.Log10(v / (u == AudioUnit.Dbu ? .774597 : 1)) : double.NaN;
    /// <summary>The volts of a level in this unit.</summary>
    public static double From(double v, AudioUnit u) => u == AudioUnit.Volt ? v : Math.Pow(10, v / 20) * (u == AudioUnit.Dbu ? .774597 : 1);
    public static string Text(double v, AudioUnit u) => double.IsNaN(v) ? "–" : u == AudioUnit.Volt ? Infrastructure.Eng.Neat(v, "V", 4) : $"{Units.F(To(v, u), "0.00")} {Unit(u)}";
}

public enum MarkerKind { Normal, Delta, Noise, Width }
/// <summary>A marker on the spectrum. A marker that follows keeps at the highest point near it.</summary>
public sealed class Marker
{
    /// <summary>Stays the same when another marker is removed; 0 = not given yet.</summary>
    public int Number { get; set; } /// <summary>Empty = REF for the reference, the number for the others.</summary>
    public string Name { get; set; } = ""; public double F { get; set; } = 1e9; public MarkerKind Kind { get; set; } public bool Follow { get; set; } public double Down { get; set; } = 3; public string Color { get; set; } = "#FACC15"; /// <summary>Drawn in the plot. A marker that is not drawn is still measured.</summary>
    public bool Visible { get; set; } = true; /// <summary>The one that all differences belong to; there is exactly one.</summary>
    public bool Reference { get; set; }
}

/// <summary>What is followed. The last four are only for markers.</summary>
public enum FollowKind { PeakLevel, PeakFrequency, BandPower, Difference, Offset, NoiseDensity, Width }
/// <summary>A quantity of the spectra that is followed in time.</summary>
public sealed class Follow
{
    public FollowKind Kind { get; set; } /// <summary>The number of the marker that is followed; 0 = no marker.</summary>
    public int Marker { get; set; } /// <summary>NaN = the whole spectrum.</summary>
    public double F { get; set; } = double.NaN; public double Width { get; set; } = 1e6; public string Color { get; set; } = "#4DA3FF"; public bool Visible { get; set; } = true;
    [JsonIgnore] public List<double> Values { get; } = []; [JsonIgnore] public string DoneFor { get; set; } = "";
    /// <summary>The axis that a quantity belongs to.</summary>
    public static (string Group, string Title, string Unit) Axis(FollowKind k) => k switch { FollowKind.PeakFrequency => ("frequency", "Frequency", "Hz"), FollowKind.Difference => ("difference", "Difference", "dB"), FollowKind.Offset => ("offset", "Distance", "Hz"), FollowKind.NoiseDensity => ("density", "Noise density", "dBm/Hz"), FollowKind.Width => ("width", "Width", "Hz"), _ => ("level", "Level", "dBm") };
}
public enum SpectrumView { Markers, Peaks, Channels, Bandwidth, Harmonics, Limits }
public enum SignalView { Spectrum, Spectrogram, Level, IQ, Frequency, Phase, Constellation, Ccdf, Am, Fm, Pm, Audio, Pulses, Report, Symbols, Eye, EyeQ, Bits, Digital }
/// <summary>What the user knows about a digital signal, and where the table with the bits starts.</summary>
public sealed class DigitalSettings { public DigitalKind Kind { get; set; } public double Rate { get; set; } public SymbolFilter Filter { get; set; } public double RollOff { get; set; } = .35; public bool Differential { get; set; } public int Turn { get; set; } public bool Invert { get; set; } public int First { get; set; } public DigitalKnown Copy() => new() { Kind = Kind, Rate = Rate, Filter = Filter, RollOff = RollOff, Differential = Differential, Turn = Turn, Invert = Invert }; }
public enum ResponseShow { Gain, Level, ReturnLoss, Vswr, SeriesZ, ShuntZ }
/// <summary>What the curve can show depends on the measurement: |Z| is calculated from a transmission, return loss and VSWR from a reflection. The first one is shown after a change of the measurement.</summary>
public static class ResponseShows
{
    /// <summary>The frequency of the receiver decides what the values mean: a harmonic is no gain, and neither it nor a converted signal tells an impedance.</summary>
    private static string Name(ResponseSettings r) => Choices.Harmonic(r) switch { 2 => "2nd harmonic", 3 => "3rd harmonic", _ => Choices.Same(r) ? "Gain" : "Conversion" };
    private static readonly (ResponseShow, string)[] Bridge = [(ResponseShow.ReturnLoss, "Return loss"), (ResponseShow.Vswr, "VSWR"), (ResponseShow.Gain, "Reflection"), (ResponseShow.Level, "Level")],
        Through = [(ResponseShow.Gain, "Gain"), (ResponseShow.Level, "Level"), (ResponseShow.SeriesZ, "|Z| series"), (ResponseShow.ShuntZ, "|Z| shunt")];
    public static (ResponseShow Show, string Name)[] For(ResponseSettings r) => r.Job == ResponseJob.Reflection ? Bridge : CanFit(r) ? Through : [(ResponseShow.Gain, Name(r)), (ResponseShow.Level, "Level")];
    /// <summary>The name of a value, as in the list.</summary>
    public static string NameOf(ResponseSettings r, ResponseShow s) => For(r).FirstOrDefault(q => q.Show == s).Name ?? ""; /// <summary>An impedance follows only from a transmission at the frequency of the generator.</summary>
    public static bool CanFit(ResponseSettings r) => r.Job == ResponseJob.Transmission && Choices.Same(r);
    public static ResponseShow First(ResponseSettings r) => For(r)[0].Show; public static bool Fits(ResponseSettings r, ResponseShow show) => For(r).Any(q => q.Show == show);
}
/// <summary>Which unit made a stored measurement. Data of another unit, or of the simulator, is not used.</summary>
public static class ThisUnit { /// <summary>Serial number of the unit that is or was connected; empty before the first connection.</summary>
    public static string Serial { get; set; } = ""; public static bool Made(string unit) => unit.Length == 0 || Serial.Length == 0 || unit == Serial; }
/// <summary>A measured noise spectrum of the receiver itself, for one setting.</summary>
public sealed class NoiseFloor
{
    /// <summary>Serial number of the unit that measured it; empty = from an older version.</summary>
    public string Unit { get; set; } = ""; public string Connector { get; set; } = "RF2"; public RxAttenuation Attenuation { get; set; } public double Level { get; set; } public double Rbw { get; set; } public Detector Detector { get; set; } public DateTime Time { get; set; } /// <summary>Loss of cables and attenuators that was in use, in the middle of the range: the levels contain it.</summary>
    public double Loss { get; set; } public double[] X { get; set; } = []; public double[] Y { get; set; } = []; }
/// <summary>The calibration of an input below 10 MHz for one unit: so many dB are added to the numbers of the program.</summary>
public sealed class LowCal { public string Unit { get; set; } = ""; public string Connector { get; set; } = "RF2"; public string How { get; set; } = ""; public DateTime Time { get; set; } public double[] F { get; set; } = []; public double[] Db { get; set; } = []; }
/// <summary>A calculation with two curves; "live" is the present measurement.</summary>
public sealed class MathCurve { public string Name { get; set; } = "Math"; public string A { get; set; } = "live"; public string B { get; set; } = ""; public int Op { get; set; } public double Offset { get; set; } public string Color { get; set; } = "#E879F9"; public bool Visible { get; set; } = true; }
/// <summary>Calibration of the frequency response: what was received without the device under test.</summary>
public sealed class ResponseCal
{
    /// <summary>Serial number of the unit that measured it; empty = from an older version.</summary>
    public string Unit { get; set; } = ""; public string Input { get; set; } = "RF2"; public string Output { get; set; } = "RF3"; public DateTime Time { get; set; } public double[] X { get; set; } = []; public double[] Y { get; set; } = []; public double Level { get; set; } public string Kind { get; set; } = "thru";
    /// <summary>The same reference at other levels, on the same frequencies; empty = measured at one level.</summary>
    public List<LevelCurve> Others { get; set; } = []; /// <summary>What the external losses that were in use then added, in dB for every frequency; empty = not known.</summary>
    public double[] Tables { get; set; } = [];
    public double[] AllLevels() => [.. Others.Select(o => o.Level).Append(Level).Order()];
    /// <summary>Made by a version that corrects the levels below 10 MHz. An older reference cannot be used there.</summary>
    public bool Low { get; set; }
    /// <summary>Takes away what an older version measured below 10 MHz: without the corrections it does not belong to the present levels.</summary>
    public void Cut() { int n = Low ? 0 : X.Count(f => f < Core.Instrument.LowRange.Edge); if (n == 0) return; (X, Y, Tables, _fault) = (X[n..], Y[n..], Tables.Length == X.Length ? Tables[n..] : [], null); foreach (var o in Others) o.Y = o.Y[n..]; }
    private string? _fault;
    /// <summary>A direct connection gives nearly the same curve at every level. When it does not, something else was connected (or a contact failed) for a part of the levels: such a reference makes a gain or a loss that does not exist, so it is not used. Empty = good.</summary>
    public string Fault()
    {
        if (_fault != null) return _fault; _fault = ""; if (Others.Count == 0 || Kind == "load") return _fault; var l = Others.Select(o => (o.Level, o.Y)).Append((Level, Y)).OrderBy(o => o.Item1).ToArray(); for (int i = 1; i < l.Length && _fault.Length == 0; i++) if (Core.Dsp.ResponseAnalysis.Differ(X, l[i - 1].Item2, l[i - 1].Item1, l[i].Item2, l[i].Item1) is var d && d != 0) _fault = Change(d, l[i - 1].Item1, l[i].Item1); return _fault;
    }
    public static string Change(double d, double a, double b) => $"the signal changed by {Math.Abs(d):0} dB between {Controls.Units.F(a, "0.#")} and {Controls.Units.F(b, "0.#")} dBm";
    /// <summary>The reference in dB at a frequency, for a level: interpolated between the two nearest levels, outside of them the nearest one. NaN = this frequency was not calibrated.</summary>
    public double At(double f, double level = double.NaN)
    {
        if (X.Length == 0 || f < X[0] * .9999 || f > X[^1] * 1.0001) return double.NaN; double c = Math.Clamp(f, X[0], X[^1]); double V(double[] y) => Core.Dsp.ResponseAnalysis.Between(X, y, c); if (Others.Count == 0 || double.IsNaN(level)) return V(Y);
        double lo = double.NegativeInfinity, hi = double.PositiveInfinity, a = double.NaN, b = double.NaN; foreach (var (l, y) in Others.Select(o => (o.Level, o.Y)).Append((Level, Y))) { double v = V(y); if (double.IsNaN(v)) continue; if (l <= level && l > lo) (lo, a) = (l, v); if (l >= level && l < hi) (hi, b) = (l, v); } return double.IsNaN(a) ? b : double.IsNaN(b) || hi == lo ? a : a + (b - a) * (level - lo) / (hi - lo);
    }
}
/// <summary>A reference at one of several levels.</summary>
public sealed class LevelCurve { public double Level { get; set; } public double[] Y { get; set; } = []; }

/// <summary>Everything that is remembered: the connection, all settings and calibrations, and the choices in the window. A setup file is the same thing.</summary>
public sealed class UiState
{
    // ------------------------------------------------------------ connection
    public GpibConnection Connection { get; set; } = new() { Address = 20 }; public bool ConnectAtStart { get; set; } /// <summary>−1 = the virtual cables of the user; else one part of the simulator between the connectors in use: a step of a wizard, or a test.</summary>
    [JsonIgnore] public int SimulatedDut { get; set; } = App.Testing ? 0 : -1; /// <summary>The choice of the versions before 1.19, only to read their files.</summary>
    [JsonPropertyName("SimulatedDut"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? SimulatedPart { get; set; }
    private List<VirtualCable>? _cables; /// <summary>What is connected to the simulator.</summary>
    public List<VirtualCable> VirtualCables { get => _cables ??= VirtualCable.Start(); set { _cables = value; CablesStored = value != null; } } /// <summary>The file had virtual cables.</summary>
    [JsonIgnore] public bool CablesStored { get; private set; } /// <summary>A receiver with several connections in place of the cables; <see cref="SimDut.Cable"/> = the cables.</summary>
    public SimDut VirtualDevice { get; set; } = SimDut.Cable; public bool ShowDisplay { get; set; } = true;
    public bool ExternalReference { get; set; } public double ReferenceHz { get; set; } = 10e6;
    // ------------------------------------------------------------ measuring
    public InputSettings Input { get; set; } = new(); public SweepSettings Sweep { get; set; } = new(); public PowerSettings Power { get; set; } = new(); public SignalSettings Signal { get; set; } = new(); public ResponseSettings Response { get; set; } = new(); public GeneratorSettings Generator { get; set; } = new(); public AudioSettings Audio { get; set; } = new();
    public List<LowCal> LowCals { get; set; } = []; public bool UseLowCals { get; set; } = true;
    /// <summary>The receiver uses the calibrations below 10 MHz that were made with the unit that is connected.</summary>
    public void UseLow() { var d = new Dictionary<string, LowRange.OwnCurve>(); if (UseLowCals) foreach (var c in LowCals) if (c.Unit == ThisUnit.Serial && c.F.Length > 1 && c.F.Length == c.Db.Length) d[c.Connector] = new(c.F, c.Db); LowRange.Own = d; }
    public List<Correction> Corrections { get; set; } = []; public double Ppm { get; set; } public DateTime PpmTime { get; set; } public double IOffset { get; set; } public double QOffset { get; set; } public DateTime IqTime { get; set; } public List<NoiseFloor> Floors { get; set; } = []; public List<NoiseFloor> NoiseSources { get; set; } = []; public bool SubtractNoise { get; set; } public List<ResponseCal> ResponseCals { get; set; } = []; public bool UseResponseCal { get; set; } = true; /// <summary>The response is calibrated at every level of the measurement.</summary>
    public bool CalLevels { get; set; }
    // ------------------------------------------------------------ window
    public bool AskToStop { get; set; } = true; public bool Dark { get; set; } = true; public bool LogBus { get; set; } public double[]? Window { get; set; } public bool Maximized { get; set; } public int Tab { get; set; } /// <summary>2 = with the page Audio before Generator and Unit; files without it have the numbers of version 1.1.</summary>
    public int TabOrder { get; set; } = 3; public double LeftWidth { get; set; } = 348; public double RightWidth { get; set; } = 290;
    /// <summary>The panel with the settings is open; otherwise it is a narrow strip.</summary>
    public bool LeftOpen { get; set; } = true; public bool ListOpen { get; set; } = true; public bool Results { get; set; } = true; /// <summary>Page Time: the share of the upper plot in the height, and of the waterfall in the width. Wizards: the share of the plot in the height of a result, and of the settings in its width.</summary>
    public double TimeRows { get; set; } = .5; public double TimeColumns { get; set; } = .5; /// <summary>Movable borders of the other pages: the shares of the first part, and the height of the large number on the page Power.</summary>
    /// <summary>The calibrations of the maintenance menu that this program started.</summary>
    public List<UnitCal> UnitCals { get; set; } = [];
    public double SignalRows { get; set; } = .5; public double SignalColumns { get; set; } = .5; public double ListColumns { get; set; } = .4; public bool ListSettings { get; set; } = true; public bool ListTable { get; set; } = true; public double LossColumns { get; set; } = .5; public double ReferenceRows { get; set; } = .36; public double PowerHeight { get; set; } = 142; /// <summary>Page Response: the results come from the part of the curve that the plot shows, in place of the whole curve.</summary>
    public bool AnalyzeVisible { get; set; } /// <summary>Sizes of the boxes in the wizards: plot above results, options beside them, connection beside the plot.</summary>
    public double WizardRows { get; set; } = .62; public double WizardColumns { get; set; } = .22; /// <summary>The card Sound of the page Signal: all records of the memory instead of one, and the volume in percent.</summary>
    public bool SoundAll { get; set; } public double SoundVolume { get; set; } = 50; public double WizardConnect { get; set; } = .42; public double LowerHeight { get; set; } = 230; public bool LowerOpen { get; set; } = true;
    public Dictionary<string, LegendSetting> Legends { get; set; } = []; /// <summary>The windows of the plots that were taken out: left, top, width, height, 1 = maximized.</summary>
    public Dictionary<string, double[]> Plots { get; set; } = []; public Dictionary<string, AxisPin> Pins { get; set; } = []; public bool Grid { get; set; } = true; public LevelUnit Unit { get; set; }
    // ------------------------------------------------------------ spectrum
    public bool ShowNow { get; set; } = true; public bool ShowMin { get; set; } public bool ShowMax { get; set; } public bool ShowMean { get; set; } public bool ShowBand { get; set; } public bool ShowPeaks { get; set; } public bool ShowMarkers { get; set; } = true; public bool ShowLimits { get; set; } = true; public bool Persistence { get; set; } public bool LogX { get; set; }
    public int Averages { get; set; } public int Smooth { get; set; } = 1; public double Excursion { get; set; } = 6; public double Threshold { get; set; } = -200; /// <summary>So many peaks are in the table and in the plot, the highest ones first.</summary>
    public int PeakCount { get; set; } = 20; public SpectrumView View { get; set; } public List<Marker> Markers { get; set; } = []; /// <summary>The markers in the plot have their values beside their name.</summary>
    public bool MarkerValues { get; set; } = true; public List<LimitLine> Limits { get; set; } = []; public List<MathCurve> Maths { get; set; } = [];
    public bool ChannelAuto { get; set; } = true; public double ChannelCenter { get; set; } = 1e9; public double ChannelWidth { get; set; } = 200e3; public double ChannelSpacing { get; set; } = 200e3; public int ChannelsBeside { get; set; } = 2; public double OccupiedPercent { get; set; } = 99; public double OccupiedDown { get; set; } = 26; public int HarmonicCount { get; set; } = 5; /// <summary>The measured harmonics have an arrow in the spectrum.</summary>
    public bool ShowHarmonics { get; set; } = true; /// <summary>While the table of the harmonics is open the automatic level stays 14 dB above the signal.</summary>
    public bool HarmonicReserve { get; set; } = true; /// <summary>The tables of frequency ranges with limits, and which one is chosen.</summary>
    /// <summary>What was wrong in the stored settings, for a message to the user.</summary>
    [JsonIgnore] public string? Repaired { get; private set; }
    public List<RangeTable> RangeTables { get; set; } = RangeTable.Examples(); public int RangeChosen { get; set; } public bool RangeLogX { get; set; } public double RangeRows { get; set; } = .3; public double RangeRows2 { get; set; } = .66; [JsonIgnore] public RangeTable RangeNow => RangeTables[Math.Clamp(RangeChosen, 0, RangeTables.Count - 1)];
    // ------------------------------------------------------------ time
    public List<Follow> Follows { get; set; } = [new()]; /// <summary>Length of the memory in seconds; 0 = a number of spectra (<see cref="HistoryMax"/>).</summary>
    public double HistoryTime { get; set; } = 600; public int HistoryMax { get; set; } = 2000; public double HistoryEvery { get; set; } /// <summary>The part of the memory that is shown in seconds; 0 = all.</summary>
    public ReportChoices Report { get; set; } = new();
    public double TimeShown { get; set; } /// <summary>How much faster the memory is played than it was measured.</summary>
    public double ReplaySpeed { get; set; } = 1; public string Colors { get; set; } = "Turbo"; /// <summary>Fixed limits of the colors of the spectrogram; NaN = automatic.</summary>
    public double MapLo { get; set; } = double.NaN; public double MapHi { get; set; } = double.NaN;
    // ------------------------------------------------------------ signal
    /// <summary>So many seconds of records of the page Signal stay in memory; 0 = none.</summary>
    public double SignalMemory { get; set; } = 60; /// <summary>The height of the box with the records of the memory, in pixels.</summary>
    public double RecordsHeight { get; set; } = RecordsStart; public const double RecordsStart = 116, RecordsLeast = 92;
    public SignalView[] Views { get; set; } = [SignalView.Spectrum, SignalView.Level, SignalView.Frequency, SignalView.Report]; /// <summary>What the user knows about the signal and about the device.</summary>
    /// <summary>Run on the page Signal keeps the last record with a signal: for transmitters that are on the air only now and then.</summary>
    public bool OnlySignals { get; set; }
    public SignalKnown Known { get; set; } = new(); public DeviceKnown Device { get; set; } = new(); public WindowKind FftWindow { get; set; } = WindowKind.BlackmanHarris; public int FftSize { get; set; } = 1024; public double From { get; set; } public double To { get; set; } public double AudioLimit { get; set; } = 20e3; public bool CenterCarrier { get; set; } = true; /// <summary>The demodulated signal for the audio spectrum.</summary>
    public IqAnalysis.Kind AudioKind { get; set; } = IqAnalysis.Kind.Fm; public DigitalSettings Digital { get; set; } = new(); /// <summary>What the four plots showed before the digital views; empty = nothing to put back.</summary>
    public SignalView[] ViewsBefore { get; set; } = []; public Dictionary<string, bool> SignalOptions { get; set; } = [];
    // ------------------------------------------------------------ power
    /// <summary>The statistics of the power are made of the last so many readings; 0 = of all since the reset.</summary>
    public int PowerLast { get; set; } /// <summary>The peak to average ratio on the page Signal is made of the last so many records.</summary>
    public int PeakRecords { get; set; } = 40; public bool PowerBurst { get; set; } public bool Relative { get; set; } public double ReferenceDbm { get; set; } public double PowerUpper { get; set; } = double.NaN; public double PowerLower { get; set; } = double.NaN; /// <summary>The limits as they were when they were switched off.</summary>
    public double PowerUpperWas { get; set; } = double.NaN; public double PowerLowerWas { get; set; } = double.NaN; public bool PowerFrequencyTrend { get; set; }
    // ------------------------------------------------------------ audio
    /// <summary>The last unit had the option B41, so the page Audio is there before the connection is made.</summary>
    public bool AudioKnown { get; set; } /// <summary>The unit had a second generator at the last connection.</summary>
    public bool SecondKnown { get; set; } /// <summary>The unit had no option B17 (I/Q and IF interface) at the last connection. Before the first connection everything is shown.</summary>
    public bool IqMissing { get; set; } public AudioUnit AudioUnit { get; set; } public AudioShow AudioShow { get; set; } public AudioShow AudioSweepShow { get; set; } = AudioShow.Gain; public bool AudioDistortion { get; set; } = true;
    // ------------------------------------------------------------ response
    public ResponseShow Show { get; set; } public double FixtureOhm { get; set; } = 50; public bool Fit { get; set; } /// <summary>What the plot showed before a button of the tab Component changed it; null = nothing to put back.</summary>
    public ResponseShow? ShowBefore { get; set; } public bool FitBefore { get; set; } public int FitModel { get; set; } = -1; public int ResponseSmooth { get; set; } = 1; /// <summary>Several levels: every next one is drawn this many dB higher; 0 = off.</summary>
    public double ResponseStack { get; set; } /// <summary>What the page Response shows of its sweeps, and how many of them the statistics are made of (0 = all since the reset).</summary>
    public bool ResponseNow { get; set; } = true; public bool ResponseMin { get; set; } public bool ResponseMax { get; set; } public bool ResponseMean { get; set; } public bool ResponseBand { get; set; } public bool ResponsePersistence { get; set; } public int ResponseAverages { get; set; } /// <summary>The kinds of calibration ("thru", "open" …) whose own curve is in the plot of the page Response.</summary>
    public List<string> CalShown { get; set; } = [];
    // ------------------------------------------------------------ wizards
    public Dictionary<string, Dictionary<string, double>> Wizards { get; set; } = []; public double[] EnrF { get; set; } = [10e6, 2.7e9]; public double[] Enr { get; set; } = [15, 15]; public double Kelvin { get; set; } = 296;

    // ------------------------------------------------------------ markers
    [JsonIgnore] public Marker? Reference => Markers.Find(m => m.Reference);
    /// <summary>What a marker is called: its own name, REF for the reference, or its number.</summary>
    public string NameOf(Marker m) => m.Name.Length > 0 ? m.Name : m.Reference ? "REF" : m.Number.ToString(); public string ReferenceName => Reference is { } r ? NameOf(r) : "REF";
    public Marker? MarkerOf(Follow t) => t.Marker == 0 ? null : Markers.Find(m => m.Number == t.Marker);
    public Marker AddMarker(double f, string color) { int n = 1; while (Markers.Any(m => m.Number == n)) n++; var a = new Marker { Number = n, F = f, Color = color, Reference = Reference == null, Kind = Reference == null ? MarkerKind.Normal : MarkerKind.Delta }; Markers.Add(a); return a; }
    /// <summary>Another marker becomes the reference. A difference from itself makes no sense, so it becomes a normal marker, and the old reference shows its difference from the new one.</summary>
    public void MakeReference(Marker m)
    {
        if (Reference is { } old && old != m) { old.Reference = false; if (old.Kind == MarkerKind.Normal) old.Kind = MarkerKind.Delta; } m.Reference = true; Markers.Remove(m); Markers.Insert(0, m); /* the reference is the first one in the table */ if (m.Kind == MarkerKind.Delta) m.Kind = MarkerKind.Normal; foreach (var t in Follows.Where(t => t.Marker == m.Number)) t.Kind = t.Kind switch { FollowKind.Difference => FollowKind.PeakLevel, FollowKind.Offset => FollowKind.PeakFrequency, var k => k };
    }
    /// <summary>Removes a marker. A curve against time that followed it goes on at the frequency where the marker was.</summary>
    /// <returns>How many curves against time followed it.</returns>
    public int RemoveMarker(Marker m) { int n = 0; foreach (var t in Follows.Where(t => t.Marker == m.Number)) { Loose(t, m.F); n++; } Markers.Remove(m); if (m.Reference && Markers.Count > 0) MakeReference(Markers[0]); return n; }
    /// <summary>Follows a frequency from now on, no marker.</summary>
    public void Loose(Follow t, double f) { t.Marker = 0; t.F = Math.Round(f); t.Width = Math.Max(Sweep.UsedRbw * 4, Sweep.Span / 50); if (t.Kind > FollowKind.BandPower) t.Kind = t.Kind == FollowKind.Offset ? FollowKind.PeakFrequency : FollowKind.PeakLevel; }
    /// <summary>The name of a followed quantity.</summary>
    public string LabelOf(Follow t) => MarkerOf(t) is { } m ? NameOf(m) + t.Kind switch { FollowKind.PeakFrequency => ": frequency", FollowKind.Difference => $": level from {ReferenceName}", FollowKind.Offset => $": distance from {ReferenceName}", FollowKind.NoiseDensity => ": noise density", FollowKind.Width => $": width at −{m.Down:0.#} dB", _ => ": level" }
        : (t.Kind switch { FollowKind.PeakLevel => "Peak level", FollowKind.PeakFrequency => "Peak frequency", _ => "Power" }) + (double.IsNaN(t.F) ? "" : $" {Infrastructure.Eng.Neat(t.F, "Hz", 7)}");
    /// <summary>Everything that the values of a followed quantity depend on: when it changes they are calculated again from the memory. A marker that follows a peak moves by itself, that is no change.</summary>
    public string KeyOf(Follow t) { static string S(Marker? m) => m == null ? "" : $"{m.Number} {(m.Follow ? "follows" : $"{m.F:R}")}"; return MarkerOf(t) is { } m ? $"{t.Kind} marker {S(m)} {(t.Kind is FollowKind.Difference or FollowKind.Offset ? S(Reference) : "")} {(t.Kind == FollowKind.Width ? m.Down : 0)}" : $"{t.Kind} {t.F} {t.Width} {(t.Kind == FollowKind.PeakFrequency ? Excursion : 0)}"; }

    /// <summary>A copy of the settings for the measuring thread.</summary>
    /// <summary>A copy of the settings for the measuring thread. The triggers are only for the measurements of the pages (<paramref name="page"/>): a wizard or a calibration must not wait for one.</summary>
    public MeasureSetup Setup(bool page = false) { var s = Copy_(); if (page && View == SpectrumView.Harmonics && HarmonicReserve) s.Reserve = Meters.Clean - 2; if (!page) (s.Sweep.Trigger, s.Power.Trigger, s.Signal.Trigger, s.Response.Trigger) = (new(), new(), new(), new()); return s; }
    private MeasureSetup Copy_() => new() { Input = Input.Copy(), Sweep = Sweep.Copy(), Power = Power.Copy(), Signal = Signal.Copy(), Response = Response.Copy(), Generator = Generator.Copy(), Audio = Audio.Copy().AsUsed(), Corrections = [.. Corrections], Ppm = Ppm, IOffset = IOffset, QOffset = QOffset };

    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() }, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
    /// <summary>Up to version 1.6.0 these words were in British English, also in the names of the settings.</summary>
    private static void American(JsonNode? n)
    {
        if (n is JsonArray a) { foreach (var x in a) American(x); return; }
        if (n is not JsonObject o) return; foreach (var (k, v) in o.ToArray()) { American(v); string now = k.Replace("entre", "enter").Replace("olour", "olor"); if (now == k) continue; o.Remove(k); o.TryAdd(now, v); }
    }
    public static UiState Read(string path) { var n = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new InvalidDataException("The file is empty"); American(n); int order = n[nameof(TabOrder)] is JsonValue o && o.TryGetValue(out int had) ? had : 1; if (n[nameof(Tab)] is JsonValue t && t.TryGetValue(out int tab)) { if (order < 2 && tab >= 5) tab++; /* the page Audio */ if (order < 3 && tab >= 7) tab++; /* the page Generator 2 */ n[nameof(Tab)] = tab; } n[nameof(TabOrder)] = 3; var u = n.Deserialize<UiState>(Json) ?? throw new InvalidDataException("The file is empty"); u.Check(); return u; }
    /// <summary>The settings of this copy of the program; a file that cannot be read is kept under another name.</summary>
    public static UiState Load(string path, out string? message)
    {
        message = null; if (!File.Exists(path)) return new();
        try { return Read(path); } catch (Exception e) when (e is JsonException or IOException or InvalidDataException or UnauthorizedAccessException) { string bad = path + ".bad"; try { File.Copy(path, bad, true); } catch (IOException) { } message = "The settings could not be read, so the program starts with new ones. The old file is kept as " + bad; return new(); }
    }
    public void Write(string path) { string t = path + ".tmp"; File.WriteAllText(t, JsonSerializer.Serialize(this, Json)); File.Move(t, path, true); }
    /// <summary>What the external losses that are in use add between the generator and the input of a reference.</summary>
    /// <param name="own">Only those that were made of this reference, otherwise only the others.</param>
    public double Tables(ResponseCal c, double f, bool own) { double s = 0; foreach (var t in Corrections) if ((t.Reference == c.Time) == own && t.For(t.ForInput, t.ForInput ? c.Input : c.Output)) s += t.At(f); return s; }
    /// <summary>The reference as it is used. A table that was made of it corrects the same connection: without this the loss would count twice.</summary>
    public double At(ResponseCal c, double f, double level = double.NaN) => c.At(f, level) + Tables(c, f, true);
    /// <summary>Other external losses are in use now than when the reference was measured.</summary>
    public bool OtherTables(ResponseCal c) { if (c.Tables.Length != c.X.Length) return false; for (int i = 0; i < c.X.Length; i++) if (Math.Abs(Tables(c, c.X[i], false) - c.Tables[i]) > .02) return true; return false; }
    /// <summary>Corrects every choice that does not fit to the others any more. Returns what was changed, for the user.</summary>
    public string Suit(CmuInfo? i, bool generator = true)
    {
        var l = Choices.Fit(Input, Sweep, Power, PowerBurst, Signal, Response, generator ? Generator : null, i); if (!ResponseShows.Fits(Response, Show)) { Show = ResponseShows.First(Response); ShowBefore = null; } if (!ResponseShows.CanFit(Response)) (Fit, FitBefore) = (false, false);
        for (int n = 0; n < 2; n++) if (Audio.Ch[n] is { Reference: > 0 } c && !c.Tones[c.Reference - 1].On) { if (Audio.Mode == AudioMode.Multitone && Audio.Uses(n) && !(n == 1 && Audio.Linked)) l.Add($"Tone {c.Reference} is off: 0 dB is now the level of the output."); c.Reference = -1; }
        return string.Join("\n", l);
    }
    /// <summary>A sweep of an older version can start below the lowest frequency of the input.</summary>
    private static (double Start, double Stop) Above(double start, double stop) { start = Math.Max(ResponseSettings.Lowest, start); return (start, stop > start + 10 ? stop : Math.Min(2.7e9, start * 1.1 + 10)); }
    public void Check()
    {
        Connection ??= new() { Address = 20 }; Input ??= new(); Sweep ??= new(); Sweep.Trigger ??= new(); Power ??= new(); Power.Trigger ??= new(); Signal ??= new(); Signal.Trigger ??= new(); Response ??= new(); Response.Trigger ??= new(); Generator ??= new(); Generator.List ??= []; Audio ??= new(); Audio.Check(); Corrections ??= []; Corrections.RemoveAll(c => c == null || c.F.Length != c.Loss.Length); Floors ??= []; NoiseSources ??= []; ResponseCals ??= []; ResponseCals.RemoveAll(c => c == null || c.X.Length < 2 || c.X.Length != c.Y.Length); foreach (var c in ResponseCals) { c.Others ??= []; c.Others.RemoveAll(o => o == null || o.Y.Length != c.X.Length); c.Tables ??= []; if (c.Tables.Length != c.X.Length) c.Tables = [.. c.X.Select(f => Tables(c, f, false))]; /* a reference of an older version: with the tables of now */ c.Cut(); } ResponseCals.RemoveAll(c => c.X.Length < 2); Markers ??= []; Limits ??= []; Maths ??= []; Follows ??= []; Legends ??= []; Plots ??= []; Pins ??= []; Wizards ??= []; SignalOptions ??= []; Digital ??= new(); Report ??= new(); Report.Title ??= ""; Report.Notes ??= ""; if (ViewsBefore is not { Length: 4 }) ViewsBefore = []; ReplaySpeed = ReplaySpeed > 0 ? Math.Clamp(ReplaySpeed, .1, 1000) : 1; RangeTables ??= []; RangeTables.RemoveAll(t => t == null); if (RangeTables.Count == 0) RangeTables = RangeTable.Examples(); foreach (var t in RangeTables) { t.Name ??= "Ranges"; t.Note ??= ""; t.Ranges ??= []; t.Ranges.RemoveAll(r => r == null); foreach (var r in t.Ranges) r.Name ??= ""; if (t.Repair() is { Length: > 0 } wrong) { Repaired = Repaired == null ? wrong : Repaired + "\n" + wrong; Limits.RemoveAll(l => l?.Table == t.Name); } if (t.FactorF == null || t.Factor == null || t.FactorF.Length != t.Factor.Length) (t.FactorF, t.Factor) = ([], []); } RangeChosen = Math.Clamp(RangeChosen, 0, RangeTables.Count - 1);
        CalShown ??= []; ResponseAverages = Math.Clamp(ResponseAverages, 0, 500); (Response.Start, Response.Stop) = Above(Response.Start, Response.Stop); Response.Frequency = Math.Max(ResponseSettings.Lowest, Response.Frequency); foreach (string k in new[] { "filter", "amplifier", "reflection", "impedance", "mixer" }) if (Wizards.TryGetValue(k, out var own) && own != null && own.TryGetValue("start", out double from)) { bool to = own.TryGetValue("stop", out double end); var (a, b) = Above(from, to ? end : 2.7e9); own["start"] = a; if (to) own["stop"] = b; }
        PeakCount = Math.Clamp(PeakCount, 1, 200); Markers.RemoveAll(m => m == null); var used = new HashSet<int>(); foreach (var m in Markers) { m.Name ??= ""; if (m.Number < 1 || !used.Add(m.Number)) { int n = 1; while (used.Contains(n) || Markers.Any(q => q.Number == n)) n++; m.Number = n; used.Add(n); } } if (Markers.Count > 0) { var r = Reference ?? Markers[0]; foreach (var m in Markers) m.Reference = m == r; if (r.Kind == MarkerKind.Delta) r.Kind = MarkerKind.Normal; Markers.Remove(r); Markers.Insert(0, r); } Follows.RemoveAll(t => t == null); foreach (var t in Follows) if (t.Marker == 0 ? t.Kind > FollowKind.BandPower : MarkerOf(t) == null) { t.Marker = 0; if (t.Kind > FollowKind.BandPower) t.Kind = FollowKind.PeakLevel; }
        if (Views is not { Length: 4 }) Views = [SignalView.Spectrum, SignalView.Level, SignalView.Frequency, SignalView.Report]; Known ??= new(); Device ??= new(); if (Input.Connector is not ("RF1" or "RF2" or "RF4")) Input.Connector = "RF2"; Sweep.Set(Sweep.Start, Sweep.Stop); HistoryMax = Math.Clamp(HistoryMax, 10, 50000); SignalMemory = SignalMemory > 0 ? Math.Clamp(SignalMemory, 5, 3600) : 0; HistoryTime = HistoryTime > 0 ? Math.Clamp(HistoryTime, 5, 7 * 86400) : 0; TimeShown = Math.Max(0, TimeShown); if (Enr.Length != EnrF.Length || Enr.Length == 0) (EnrF, Enr) = ([10e6, 2.7e9], [15, 15]);
        if (SimulatedPart is { } old && _cables == null && Enum.IsDefined((SimDut)old)) (_cables, VirtualDevice) = VirtualCable.Before((SimDut)old, Generator.Output, Input.Connector); SimulatedPart = null; _cables = VirtualCable.Check(_cables); if (VirtualDevice is not (SimDut.Radio or SimDut.Tuner)) VirtualDevice = SimDut.Cable;
        Suit(null); /* older versions let every choice be made with every measurement */
    }
}

/// <summary>The stored curves, in a file of their own beside the settings.</summary>
public static class TraceStore
{
    public static List<Trace> Load(string path) { try { return File.Exists(path) ? JsonSerializer.Deserialize<List<Trace>>(File.ReadAllText(path), UiState.Json) ?? [] : []; } catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { return []; } }
    public static void Save(string path, List<Trace> l) { string t = path + ".tmp"; File.WriteAllText(t, JsonSerializer.Serialize(l, new JsonSerializerOptions(UiState.Json) { WriteIndented = false })); File.Move(t, path, true); }
}

/// <summary>A calibration of the maintenance menu of a unit, started by this program.</summary>
public sealed class UnitCal { public string Unit { get; set; } = ""; public string Name { get; set; } = ""; public DateTime Time { get; set; } public bool Good { get; set; } public string Remark { get; set; } = ""; }
/// <summary>What was chosen for the last PDF report.</summary>
public sealed class ReportChoices { public string Title { get; set; } = ""; public string Notes { get; set; } = ""; public bool Settings { get; set; } = true; public bool Unit { get; set; } = true; public bool GoodValues { get; set; } = true; public bool Open { get; set; } = true; public bool Letter { get; set; } = !System.Globalization.RegionInfo.CurrentRegion.IsMetric; }
