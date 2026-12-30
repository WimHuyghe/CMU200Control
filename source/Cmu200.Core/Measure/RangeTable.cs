// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using Cmu200.Core.Data;
using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

/// <summary>What the limits of a range table are: a level, a level against the carrier, or a field strength.</summary>
public enum RangeUnit { Dbm, Dbc, Field }
/// <summary>Limits in dBm: the power at the connector, or the power that the device radiates, measured with an antenna.</summary>
public enum Radiated { No, Erp, Eirp }
/// <summary>What is known about the antenna. None: there is no antenna, the limits are the voltage at the input. Unknown: nothing, the lines are drawn as if its factor were 0 dB/m, only as an indication.</summary>
public enum AntennaKind { Factor, Gain, None, Unknown }
/// <summary>What the numbers of the limits are, as the user chooses it: <see cref="RangeUnit"/>, <see cref="Radiated"/> and "no antenna" in one.</summary>
public enum LimitKind { Dbm, Dbc, Microvolt, Field, Erp, Eirp }
/// <summary>One range of frequencies with its own resolution, detector and limit. The limit goes along a straight line from the start to the stop.</summary>
public sealed class FrequencyRange
{
    public bool Enabled { get; set; } = true; public string Name { get; set; } = ""; public double Start { get; set; } public double Stop { get; set; } /// <summary>0 = automatic.</summary>
    public double Rbw { get; set; } = 1e5; public Detector Detector { get; set; } = Detector.Peak; /// <summary>NaN = no limit: the range is only shown.</summary>
    public double Limit { get; set; } public double LimitEnd { get; set; }
    public FrequencyRange Copy() => (FrequencyRange)MemberwiseClone();
    public bool HasLimit => double.IsFinite(Limit) && double.IsFinite(LimitEnd);
    public double UsedRbw => Rbw == LowRange.Emi && Stop > LowRange.Top ? 1e4 : Rbw > 0 ? Rbw : Cmu.AutoRbw(Math.Max(100, Stop - Start));
    /// <summary>The limit at a frequency (or offset) of this range.</summary>
    public double At(double f) => !HasLimit ? double.NaN : Stop > Start ? Limit + (LimitEnd - Limit) * Math.Clamp((f - Start) / (Stop - Start), 0, 1) : Limit;
}

/// <summary>A table of frequency ranges: a mask around a carrier, spurious emissions, or a pre-scan of the field strength with an antenna.</summary>
public sealed class RangeTable
{
    public string Name { get; set; } = "Ranges"; public string Note { get; set; } = ""; /// <summary>The frequencies are distances from the carrier, and every range is measured below and above it.</summary>
    public bool Mask { get; set; } public RangeUnit Unit { get; set; } /// <summary>0 = the strongest signal.</summary>
    public double Carrier { get; set; } /// <summary>The carrier is the power in this bandwidth; 0 = the whole power of the signal.</summary>
    public double CarrierBand { get; set; } /// <summary>The level (dBm) that the limits in dBc belong to; NaN = as measured.</summary>
    public double CarrierLevel { get; set; } = double.NaN; /// <summary>So many Hz at both sides of the carrier are left out (not for a mask).</summary>
    public double Skip { get; set; } /// <summary>For limits in dBm: is it the power that the device radiates?</summary>
    public Radiated Radiated { get; set; } public AntennaKind Antenna { get; set; } /// <summary>Gain of the antenna in dBi; NaN = not filled in.</summary>
    public double Gain { get; set; } = double.NaN; /// <summary>The limits of a field strength belong to this distance (m).</summary>
    public double LimitDistance { get; set; } = 3; /// <summary>The real distance (m) between the device and the antenna.</summary>
    public double Distance { get; set; } = 3; /// <summary>Antenna factor in dB/m.</summary>
    public double[] FactorF { get; set; } = []; public double[] Factor { get; set; } = []; /// <summary>Points that are closer to the limit than this are marked, in dB.</summary>
    public double Margin { get; set; } = 3; public List<FrequencyRange> Ranges { get; set; } = [];
    public RangeTable Copy() { var t = (RangeTable)MemberwiseClone(); t.Ranges = [.. Ranges.Select(r => r.Copy())]; (t.FactorF, t.Factor) = ([.. FactorF], [.. Factor]); return t; }
    public bool NeedsCarrier => Mask || Unit == RangeUnit.Dbc || Skip > 0; public string UnitText => Unit switch { RangeUnit.Dbc => "dBc", RangeUnit.Field => Antenna != AntennaKind.None ? "dBµV/m" : "dBµV", _ => "dBm" };
    // ------------------------------------------------------------------ units
    /// <summary>dBµV at 50 Ω = dBm + this.</summary>
    public const double Microvolts = 106.9897; /// <summary>Field strength in dBµV/m = e.i.r.p. in dBm + this − 20 log(distance in m), in free space.</summary>
    public const double FieldOfPower = 104.7712; /// <summary>A half-wave dipole has this gain (dB): the e.r.p. is so much lower than the e.i.r.p.</summary>
    public const double Dipole = 2.15;
    public LimitKind Kind => Unit switch { RangeUnit.Dbc => LimitKind.Dbc, RangeUnit.Field => Antenna == AntennaKind.None ? LimitKind.Microvolt : LimitKind.Field, _ => Radiated switch { Radiated.Erp => LimitKind.Erp, Radiated.Eirp => LimitKind.Eirp, _ => LimitKind.Dbm } };
    public static string KindText(LimitKind k) => k switch { LimitKind.Dbc => "dBc", LimitKind.Microvolt => "dBµV", LimitKind.Field => "dBµV/m", LimitKind.Erp => "dBm e.r.p.", LimitKind.Eirp => "dBm e.i.r.p.", _ => "dBm" };
    /// <summary>What must be added to a limit of one kind to get the same limit in another kind; NaN = there is no such number, because the antenna or the carrier is between them.</summary>
    /// <param name="distance">The distance (m) of the limits in dBµV/m.</param>
    /// <param name="carrier">The level of the carrier in dBm; NaN = not known.</param>
    public static double Between(LimitKind from, LimitKind to, double distance, double carrier)
    {
        if (from == to) return 0; double Wire(LimitKind k) => k switch { LimitKind.Dbm => 0, LimitKind.Microvolt => -Microvolts, LimitKind.Dbc => carrier, _ => double.NaN }; double Air(LimitKind k) => k switch { LimitKind.Eirp => 0, LimitKind.Erp => Dipole, LimitKind.Field => 20 * Math.Log10(distance) - FieldOfPower, _ => double.NaN }; double w = Wire(from) - Wire(to); return double.IsFinite(w) ? w : Air(from) - Air(to);
    }
    /// <summary>Another kind of limits. The numbers go along, so that they still mean the same; false = that is not possible and they stay as they are.</summary>
    public bool Change(LimitKind to, double carrier)
    {
        double add = Between(Kind, to, LimitDistance, carrier); if (double.IsFinite(add) && add != 0) foreach (var r in Ranges) (r.Limit, r.LimitEnd) = (Math.Round(r.Limit + add, 2), Math.Round(r.LimitEnd + add, 2));
        Unit = to switch { LimitKind.Dbc => RangeUnit.Dbc, LimitKind.Field or LimitKind.Microvolt => RangeUnit.Field, _ => RangeUnit.Dbm }; Radiated = to switch { LimitKind.Erp => Radiated.Erp, LimitKind.Eirp => Radiated.Eirp, _ => Radiated.No }; if (to == LimitKind.Microvolt) Antenna = AntennaKind.None; else if (NeedsAntenna && Antenna == AntennaKind.None) Antenna = AntennaKind.Factor; return double.IsFinite(add);
    }
    /// <summary>Numbers that hardly any rule has in this unit: then the unit is probably another one. Empty = nothing strange.</summary>
    public string Doubt()
    {
        var l = Ranges.Where(r => r.Enabled && r.HasLimit).ToList(); if (l.Count == 0) return ""; double hi = l.Max(r => Math.Max(r.Limit, r.LimitEnd)), lo = l.Min(r => Math.Min(r.Limit, r.LimitEnd)); string N(double v) => v.ToString("0.##", Inv).Replace('-', '−'); string unit = KindText(Kind); return Kind switch
        {
            LimitKind.Dbm or LimitKind.Erp or LimitKind.Eirp when hi >= 30 => $"Is this the right unit? {N(hi)} {unit} is {Math.Pow(10, (hi - 30) / 10).ToString("0.#", Inv)} W. When the rule gives dBµV/m (a field strength) or dBµV, type its numbers with that unit at \"Limits in\".",
            LimitKind.Dbc when hi > 0 => $"Is this the right unit? {N(hi)} dBc is above the carrier: limits in dBc are negative.",
            LimitKind.Field or LimitKind.Microvolt when lo < 0 => $"Is this the right unit? {N(lo)} {unit} is far below what a rule asks for. When the rule gives dBm, type its numbers with that unit at \"Limits in\".",
            _ => ""
        };
    }
    /// <summary>What must be added to a level in dBm at a frequency to get the unit of the limits.</summary>
    public double Add(double f, double carrier) => Unit switch { RangeUnit.Dbc => -carrier, RangeUnit.Field => Placed ? Microvolts + AntennaAt(f) + 20 * Math.Log10(Distance / LimitDistance) : Microvolts, _ => Radiated != Radiated.No && Placed ? Microvolts + AntennaAt(f) + 20 * Math.Log10(Distance) - FieldOfPower - (Radiated == Radiated.Erp ? Dipole : 0) : 0 };
    /// <summary>The lines have a place: the antenna is known, or it was chosen to draw them without it.</summary>
    private bool Placed => HasAntenna || Guess;
    /// <summary>The lines are drawn without the factor of the antenna: the right ones are lower.</summary>
    public bool Guess => NeedsAntenna && Antenna == AntennaKind.Unknown;
    /// <summary>The limits are about the field around the device, so an antenna is between them and the input.</summary>
    public bool NeedsAntenna => Unit == RangeUnit.Field || Unit == RangeUnit.Dbm && Radiated != Radiated.No;
    /// <summary>The antenna is known: its factor, or its gain.</summary>
    public bool HasAntenna => NeedsAntenna && (Antenna == AntennaKind.Gain ? double.IsFinite(Gain) : Antenna == AntennaKind.Factor && Factor.Length > 0);
    /// <summary>The antenna factor (dB/m) at a frequency. From the gain, for 50 Ω: 9.73 / (wavelength · √gain).</summary>
    public double AntennaAt(double f) => !HasAntenna ? 0 : Antenna == AntennaKind.Gain ? 20 * Math.Log10(9.7305 * f / 299792458) - Gain : FactorAt(f);
    /// <summary>Between the points along straight lines; outside them the value of the first or last point.</summary>
    public double FactorAt(double f) => FactorF.Length == 0 ? 0 : f <= FactorF[0] ? Factor[0] : f >= FactorF[^1] ? Factor[^1] : SpectrumAnalysis.Interpolate(FactorF, Factor, f);
    /// <summary>The parts of the spectrum that are measured, in absolute frequencies: inside the range of the unit, and never more points than one spectrum can have.</summary>
    public List<RangePart> Parts(double carrier)
    {
        var l = new List<RangePart>(); for (int i = 0; i < Ranges.Count; i++)
        {
            var r = Ranges[i]; if (!r.Enabled || !(r.Stop > r.Start)) continue; if (Mask) { Put(i, carrier - r.Stop, carrier - r.Start, true); Put(i, carrier + r.Start, carrier + r.Stop, false); } else if (Skip > 0 && carrier + Skip > r.Start && carrier - Skip < r.Stop) { Put(i, r.Start, carrier - Skip, false); Put(i, carrier + Skip, r.Stop, false); } else Put(i, r.Start, r.Stop, false);
        }
        return l; void Put(int i, double a, double b, bool below)
        {
            a = Math.Max(a, LowRange.Lowest); b = Math.Min(b, LowRange.Highest); if (b - a < 1) return; double rbw = Ranges[i].UsedRbw, most = rbw * Cmu.MaxPoints * .98; if (b - a < 100) { double c = Math.Clamp((a + b) / 2, LowRange.Lowest + 50, LowRange.Highest - 50); (a, b) = (c - 50, c + 50); } int n = Math.Max(1, (int)Math.Ceiling((b - a) / most)); for (int k = 0; k < n; k++) l.Add(new(i, a + (b - a) * k / n, a + (b - a) * (k + 1) / n, rbw, below));
        }
    }
    /// <summary>The limits as lines for the plot of a spectrum, in dBm at the input. Ranges that join make one line; where the table has no limit, the line stops.</summary>
    /// <param name="carrier">Frequency of the carrier; NaN = there is none.</param>
    /// <param name="level">Its level in dBm, as measured.</param>
    public List<LimitLine> Lines(double carrier, double level)
    {
        if (double.IsFinite(CarrierLevel)) level = CarrierLevel; bool measured = Unit == RangeUnit.Dbc && !double.IsFinite(CarrierLevel), bent = HasAntenna;
        var l = new List<LimitLine>(); List<double> f = [], y = []; bool relative = Mask && !(Carrier > 0) || measured; (int, bool) last = (-1, false); void Done() { if (f.Count > 1) l.Add(new() { Name = Guess ? Name + ", without the antenna factor" : Name, Table = Name, F = [.. f], Level = [.. y], Carrier = relative ? new() { F = carrier, Level = level, Band = CarrierBand, Mask = Mask, Relative = measured, Fixed = Carrier > 0 } : null }); (f, y) = ([], []); }
        foreach (var p in Parts(double.IsNaN(carrier) ? -1e12 : carrier).Where(p => Ranges[p.Range].HasLimit).OrderBy(p => p.Start))
        {
            double Limit(double q) => Math.Round(Ranges[p.Range].At(Mask ? Math.Abs(q - carrier) : q) - Add(q, level), 3); void Put(double q) { if (f.Count == 0 || f[^1] != q || y[^1] != Limit(q)) { f.Add(q); y.Add(Limit(q)); } }
            if (f.Count > 0 && Math.Abs(p.Start - f[^1]) > 1) Done(); double from = f.Count > 0 ? f[^1] : p.Start; if (last == (p.Range, p.Below) && f.Count > 1 && !bent) { f.RemoveAt(f.Count - 1); y.RemoveAt(y.Count - 1); } else Put(from);
            if (bent) foreach (double q in Bends(from, p.Stop)) Put(q); Put(p.Stop); last = (p.Range, p.Below);
        }
        Done(); if (l.Count == 2 && Mask) { l[0].Name += ", below"; l[1].Name += ", above"; } else if (l.Count > 1) for (int i = 0; i < l.Count; i++) l[i].Name += $" ({i + 1})"; return l;
    }
    /// <summary>The frequencies between two others where the line bends: the points of the antenna factor, or steps of 10 % for a gain.</summary>
    private IEnumerable<double> Bends(double a, double b) { if (Antenna == AntennaKind.Factor) { foreach (double q in FactorF) if (q > a && q < b) yield return q; } else for (double q = a * 1.1; q < b * .999; q *= 1.1) yield return Math.Round(q); }
    /// <summary>What must still be filled in before the limits have a height; empty = nothing.</summary>
    public string Missing() => NeedsAntenna && !HasAntenna && !Guess && (Antenna != AntennaKind.None || Unit != RangeUnit.Field) ? Antenna == AntennaKind.Gain ? "Fill in the gain of the antenna: without it the height of the limits is not known" : "Fill in the antenna factor, or choose at Antenna its gain or \"Not known\": without it the height of the limits is not known" : "";
    /// <summary>About how long the measurement takes, in seconds.</summary>
    public double Seconds { get { double c = Carrier > 0 ? Carrier : 1e9; return Parts(c).Sum(p => new SweepSettings { Start = p.Start, Stop = p.Stop, AutoRbw = false, Rbw = p.Rbw }.Seconds + .15) + 1.5 + (NeedsCarrier ? 1 : 0); } }
    /// <summary>What is wrong with the table; empty = it can be measured.</summary>
    public string Fault()
    {
        if (!Ranges.Any(r => r.Enabled)) return "The table has no range with a check mark"; if (!Ranges.Any(r => r.Enabled && r.HasLimit)) return "No range of the table has a limit"; foreach (var (r, i) in Ranges.Select((r, i) => (r, i + 1)).Where(q => q.r.Enabled)) { if (!(r.Stop > r.Start)) return $"Range {i}: the stop must be above the start"; if (!Mask && r.Stop <= LowRange.Lowest) return $"Range {i} is below 100 kHz, where the unit cannot measure"; if (!Mask && r.Start >= LowRange.Highest) return $"Range {i} is above 2.7 GHz, where the unit cannot measure"; } return "";
    }

    // ------------------------------------------------------------------ file
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture; private static string N(double v) => double.IsNaN(v) ? "" : v.ToString("0.######E+00", Inv); private static string Quote(string s) => s.IndexOfAny([',', '"', '\n']) >= 0 ? "\"" + s.Replace("\"", "\"\"").Replace("\r", "").Replace("\n", " ") + "\"" : s;
    public string Csv()
    {
        var b = new StringBuilder(); void L(params string[] c) => b.Append(string.Join(',', c.Select(Quote))).Append("\r\n"); L("# Range table", Name); if (Note.Length > 0) L("# Note", Note); L("# Frequencies", Mask ? "Offset" : "Absolute"); L("# Unit", Unit.ToString()); L("# Carrier (Hz)", N(Carrier)); L("# Carrier bandwidth (Hz)", N(CarrierBand)); L("# Left out around the carrier (Hz)", N(Skip)); L("# Margin (dB)", N(Margin)); if (double.IsFinite(CarrierLevel)) L("# Level of the carrier (dBm)", N(CarrierLevel)); if (Radiated != Radiated.No) L("# Radiated power", Radiated.ToString()); if (NeedsAntenna) { L("# Antenna", Antenna.ToString()); if (double.IsFinite(Gain)) L("# Antenna gain (dBi)", N(Gain)); L("# Distance of the limits (m)", N(LimitDistance)); L("# Distance of the antenna (m)", N(Distance)); } for (int i = 0; i < FactorF.Length; i++) L("# Antenna factor (Hz; dB/m)", N(FactorF[i]), N(Factor[i]));
        L("Use", "Name", "Start (Hz)", "Stop (Hz)", "RBW (Hz)", "Detector", "Limit at start", "Limit at stop"); foreach (var r in Ranges) L(r.Enabled ? "1" : "0", r.Name, N(r.Start), N(r.Stop), N(r.Rbw), r.Detector.ToString(), N(r.Limit), N(r.LimitEnd)); return b.ToString();
    }
    public static RangeTable Read(string text)
    {
        var t = new RangeTable { Name = "" }; List<double> f = [], a = []; bool head = false; foreach (string line in text.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0))
        {
            var c = Cells(line); double V(int i) => i < c.Count && double.TryParse(c[i], NumberStyles.Float, Inv, out double v) && double.IsFinite(v) ? v : throw new FormatException($"This is not a range table: \"{line}\"");
            double W(int i) => i < c.Count && c[i].Trim().Length == 0 ? double.NaN : V(i);
            if (line.StartsWith('#')) switch (c[0]) { case "# Range table": t.Name = c.ElementAtOrDefault(1) ?? ""; break; case "# Note": t.Note = c.ElementAtOrDefault(1) ?? ""; break; case "# Frequencies": t.Mask = c.ElementAtOrDefault(1) == "Offset"; break; case "# Unit": if (Enum.TryParse<RangeUnit>(c.ElementAtOrDefault(1), out var u)) t.Unit = u; break; case "# Carrier (Hz)": t.Carrier = V(1); break; case "# Carrier bandwidth (Hz)": t.CarrierBand = V(1); break; case "# Left out around the carrier (Hz)": t.Skip = V(1); break; case "# Margin (dB)": t.Margin = V(1); break; case "# Level of the carrier (dBm)": t.CarrierLevel = V(1); break; case "# Radiated power": if (Enum.TryParse<Radiated>(c.ElementAtOrDefault(1), out var how)) t.Radiated = how; break; case "# Antenna": if (Enum.TryParse<AntennaKind>(c.ElementAtOrDefault(1), out var ant)) t.Antenna = ant; break; case "# Antenna gain (dBi)": t.Gain = V(1); break; case "# Distance of the limits (m)": t.LimitDistance = Math.Clamp(V(1), .1, 1000); break; case "# Distance of the antenna (m)": t.Distance = Math.Clamp(V(1), .1, 1000); break; case "# Antenna factor (Hz; dB/m)": f.Add(V(1)); a.Add(V(2)); break; }
            else if (!head) { if (c[0] != "Use" || c.Count < 8) throw new FormatException("This is not a range table of this program"); head = true; }
            else t.Ranges.Add(new() { Enabled = c[0] != "0", Name = c.ElementAtOrDefault(1) ?? "", Start = V(2), Stop = V(3), Rbw = V(4), Detector = c.ElementAtOrDefault(5) == "Rms" ? Detector.Rms : Detector.Peak, Limit = W(6), LimitEnd = W(7) });
        }
        if (!head) throw new FormatException("This is not a range table of this program"); (t.FactorF, t.Factor) = ([.. f], [.. a]); if (t.Name.Length == 0) t.Name = "Ranges"; return t;
    }
    private static List<string> Cells(string s) { var l = new List<string>(); var b = new StringBuilder(); bool q = false; for (int i = 0; i < s.Length; i++) { char c = s[i]; if (q) { if (c == '"' && i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else if (c == '"') q = false; else b.Append(c); } else if (c == '"') q = true; else if (c == ',') { l.Add(b.ToString()); b.Clear(); } else b.Append(c); } l.Add(b.ToString()); return l; }

    // ------------------------------------------------------------------ examples
    /// <summary>Tables to start with. The numbers are those of well-known rules, but the rule that counts for a device must always be looked up.</summary>
    public static List<RangeTable> Examples()
    {
        static FrequencyRange R(string n, double a, double b, double rbw, double l, double e = double.NaN, Detector d = Detector.Peak, bool on = true) => new() { Enabled = on, Name = n, Start = a, Stop = b, Rbw = rbw, Limit = l, LimitEnd = double.IsNaN(e) ? l : e, Detector = d };
        return [
            new() { Name = "Mask of a 12.5 kHz radio channel", Note = "As mask D of FCC 47 CFR 90.210. The limits are against the whole power in the channel. Beside the channel the rule asks for 50 + 10·log(power in W) dB, and never more than 70 dB: −57 dBc for 5 W. The table has the strictest value.", Mask = true, Unit = RangeUnit.Dbc, CarrierBand = 12.5e3, Ranges = [R("Channel (no limit)", 0, 5.625e3, 100, double.NaN), R("Slope", 5.625e3, 12.5e3, 100, -20, -69.9), R("Beside the channel", 12.5e3, 50e3, 100, -70)] },
            new() { Name = "Spurious emissions, limits in dBm", Note = "As for small transmitters below 1 GHz in Europe while they transmit (ETSI EN 300 220-1, table 19). They count at the connector for the antenna, and also for what the device radiates itself: choose e.r.p. at Limits in to check that with an antenna. Within 500 kHz of the carrier the rule has narrower filters: that part is left out.", Skip = 500e3, Ranges = [R("Below 47 MHz", 30e6, 47e6, 1e5, -36), R("TV and radio band", 47e6, 74e6, 1e5, -54), R("74 to 87.5 MHz", 74e6, 87.5e6, 1e5, -36), R("FM and aviation", 87.5e6, 118e6, 1e5, -54), R("118 to 174 MHz", 118e6, 174e6, 1e5, -36), R("Digital radio", 174e6, 230e6, 1e5, -54), R("230 to 470 MHz", 230e6, 470e6, 1e5, -36), R("TV band", 470e6, 790e6, 1e5, -54), R("790 MHz to 1 GHz", 790e6, 1e9, 1e5, -36), R("Above 1 GHz", 1e9, 2.7e9, 1e6, -30)] },
            new() { Name = "Harmonics and spurious, −60 dBc", Note = "As for amateur transmitters from 30 to 225 MHz in the USA with more than 25 W (FCC 47 CFR 97.307). Up to 25 W: at most 25 µW (−16 dBm) and 40 dB below the carrier, but less than 10 µW (−20 dBm) is never asked. Below 30 MHz: 43 dB below the carrier.", Unit = RangeUnit.Dbc, Skip = 1e6, Ranges = [R("Below 1 GHz", 10e6, 1e9, 1e5, -60), R("Above 1 GHz", 1e9, 2.7e9, 1e5, -60)] },
            new() { Name = "EMI pre-scan, class B at 3 m (FCC)", Note = "Limits of FCC 47 CFR 15.109: the field strength at 3 m, up to 1 GHz with the quasi-peak detector (here peak), above it the average (here RMS). There the peak may be 20 dB higher: the last range, without a check mark.", Unit = RangeUnit.Field, Margin = 6, Ranges = [R("30 to 88 MHz", 30e6, 88e6, 1e5, 40), R("88 to 216 MHz", 88e6, 216e6, 1e5, 43.5), R("216 to 960 MHz", 216e6, 960e6, 1e5, 46), R("960 MHz to 1 GHz", 960e6, 1e9, 1e5, 54), R("Above 1 GHz, average", 1e9, 2.7e9, 1e6, 54, d: Detector.Rms), R("Above 1 GHz, peak", 1e9, 2.7e9, 1e6, 74, on: false)] },
            new() { Name = "EMI pre-scan, class B at 3 m (CISPR 32)", Note = "The field strength at 3 m, up to 1 GHz with the quasi-peak detector (here peak): the limits for 10 m plus 10 dB. Above 1 GHz the average (here RMS); there the peak may be 20 dB higher: the last range, without a check mark.", Unit = RangeUnit.Field, Margin = 6, Ranges = [R("30 to 230 MHz", 30e6, 230e6, 1e5, 40), R("230 MHz to 1 GHz", 230e6, 1e9, 1e5, 47), R("Above 1 GHz, average", 1e9, 2.7e9, 1e6, 50, d: Detector.Rms), R("Above 1 GHz, peak", 1e9, 2.7e9, 1e6, 70, on: false)] },
            new() { Name = "Mains (LISN), class B", Note = "The voltage at a LISN from 150 kHz to 30 MHz, as in CISPR 32 and FCC 47 CFR 15.107, with the filter of 9 kHz. The limits are for the quasi-peak detector (here peak); those for the average (here RMS) are 10 dB lower: the last ranges, without a check mark. Below 500 kHz the limit goes down with the logarithm of the frequency, here in two straight lines (at most 0.4 dB different). Put a pulse limiter or an attenuator between the LISN and the input, and fill in its loss.", Unit = RangeUnit.Field, Antenna = AntennaKind.None, Margin = 6, Ranges = [R("150 to 270 kHz", 150e3, 270e3, LowRange.Emi, 66, 61.1), R("270 to 500 kHz", 270e3, 500e3, LowRange.Emi, 61.1, 56), R("500 kHz to 5 MHz", 500e3, 5e6, LowRange.Emi, 56), R("5 to 30 MHz", 5e6, 30e6, LowRange.Emi, 60), R("150 to 270 kHz, average", 150e3, 270e3, LowRange.Emi, 56, 51.1, Detector.Rms, false), R("270 to 500 kHz, average", 270e3, 500e3, LowRange.Emi, 51.1, 46, Detector.Rms, false), R("500 kHz to 5 MHz, average", 500e3, 5e6, LowRange.Emi, 46, d: Detector.Rms, on: false), R("5 to 30 MHz, average", 5e6, 30e6, LowRange.Emi, 50, d: Detector.Rms, on: false)] },
            new() { Name = "Short-wave transmitter, −43 dBc", Note = "As for amateur transmitters below 30 MHz in the USA (FCC 47 CFR 97.307): harmonics and other emissions at least 43 dB below the power of the transmitter. Close to the carrier, where the modulation is, nothing is checked. Use an attenuator: even 5 W is too much for RF 2 and RF 4 IN.", Unit = RangeUnit.Dbc, Skip = 50e3, Ranges = [R("Up to 30 MHz", 100e3, 30e6, 1e4, -43), R("30 MHz to 1 GHz", 30e6, 1e9, 1e5, -43)] }];
    }
    /// <summary>The numbers of a table, whatever their unit and settings are.</summary>
    private static string Numbers(RangeTable t) => string.Join(";", t.Ranges.Select(r => $"{r.Start:0}-{r.Stop:0}:{r.Limit.ToString("0.##", Inv)}>{r.LimitEnd.ToString("0.##", Inv)}"));
    /// <summary>The numbers of the two examples for a field strength in the first test versions of 1.15.</summary>
    private static readonly string[] Before = ["30000000-88000000:40>40;88000000-216000000:43.5>43.5;216000000-960000000:46>46;960000000-2700000000:54>54", "30000000-230000000:40>40;230000000-1000000000:47>47"];
    /// <summary>
    /// Repairs a stored table. In the first test versions of 1.15 another unit left the numbers as they were, so an example for a field strength could become a table in dBm with limits of +40 dBm. And examples that nobody changed get the texts and
    /// ranges of the present version. Returns what was wrong; empty = nothing that the user has to know.
    /// </summary>
    public string Repair()
    {
        string n = Numbers(this), was = Kind == LimitKind.Dbm ? "dBm" : KindText(Kind); foreach (var e in Examples())
        {
            bool old = e.Unit == RangeUnit.Field && Array.IndexOf(Before, n) == (e.Name.Contains("FCC") ? 0 : 1) && e.Antenna != AntennaKind.None; if (!old && n != Numbers(e)) continue; bool wrong = e.Unit == RangeUnit.Field && Unit != RangeUnit.Field; if (Name == e.Name) Note = e.Note;
            if (wrong) { (Unit, Radiated) = (e.Unit, Radiated.No); Antenna = e.Antenna == AntennaKind.None ? AntennaKind.None : Antenna == AntennaKind.None ? AntennaKind.Factor : Antenna; } if (old && Name == e.Name && Ranges.TrueForAll(r => r.Enabled && r.Detector == Detector.Peak && r.Rbw == (r.Start >= 960e6 ? 1e6 : 1e5))) Ranges = e.Ranges;
            return wrong ? $"The limits of the table \"{Name}\" were in {was}, but its numbers are {KindText(Kind)}: that is repaired, and lines of it at the wrong height were taken away" : "";
        }
        return "";
    }
    /// <summary>The same numbers in the same unit as an example.</summary>
    public bool Same(RangeTable t) => Kind == t.Kind && Mask == t.Mask && Numbers(this) == Numbers(t);
}

/// <summary>A part of the spectrum that belongs to a range.</summary>
/// <param name="Below">The side below the carrier: the limit runs from the stop of the range to its start.</param>
public sealed record RangePart(int Range, double Start, double Stop, double Rbw, bool Below);
/// <summary>The measured spectrum of a part, in the unit of the limits.</summary>
/// <param name="Noise">The noise of the unit at every point, in the same unit: with an antenna factor it is not the same everywhere.</param>
public sealed record RangeCurve(RangePart Part, double[] X, double[] Y, double[] Limit, double Rbw, double[] Noise);
/// <summary>A point that is close to the limit, or above it. <paramref name="Margin"/>: how far below the limit; negative = above it.</summary>
/// <param name="Noise">Only the noise of the unit: there the limit cannot be checked.</param>
public sealed record RangePoint(int Range, double F, double Level, double Limit, double Margin, bool Noise);

public enum RangeVerdict { Pass, Fail, Unsure }
public sealed record RangeResult(RangeTable Table, double Carrier, double CarrierLevel, IReadOnlyList<RangeCurve> Curves, IReadOnlyList<RangePoint> Points, double Level, InputState State, DateTime Time)
{
    /// <summary>The worst point; NaN = nothing was measured.</summary>
    public double Worst => Points.Count == 0 ? double.NaN : Points.Min(p => p.Margin); /// <summary>A signal is above the limit; else the noise of the unit can be too high to tell.</summary>
    public RangeVerdict Verdict => Points.Any(p => !p.Noise && p.Margin < 0) ? RangeVerdict.Fail : Points.Count == 0 || Points.Any(p => p.Margin < 0) || TooNoisy.Any() || Table.Guess ? RangeVerdict.Unsure : RangeVerdict.Pass;
    /// <summary>The limit is not far enough above the noise of the unit in these ranges.</summary>
    public IEnumerable<int> TooNoisy => Curves.Where(c => c.Limit.Zip(c.Noise, (l, n) => l - n < 3).Any(q => q)).Select(c => c.Part.Range).Distinct();

    /// <summary>
    /// How far the highest peak of only noise can stand above the floor (<see cref="SpectrumAnalysis.Floor"/>), in dB. A small bandwidth sees the noise only one or two times at every point, a large one many times, so its peaks are lower;
    /// and more points give a higher one. Measured with nothing at the input of a CMU 200 (560 to 1120 points): 10.0 dB at 100 Hz, 7.8 at 1 kHz, 8.2 at 10 kHz, 6.4 at 100 kHz, 3.5 at 1 MHz with the peak detector, and not more with rms. Here a little more than that.
    /// </summary>
    public static double NoisePeak(double rbw, int points) => (rbw < 500 ? 14 : rbw < 5e4 ? 10 : rbw < 5e5 ? 8 : 5.5) + 10 * Math.Log10(Math.Log(Math.Max(100, points) / .02) / Math.Log(1000 / .02));

    /// <summary>The worst points of every range: the highest peaks against the limit, and always the worst value.</summary>
    public static List<RangePoint> Find(RangeTable t, IReadOnlyList<RangeCurve> curves, int each)
    {
        var l = new List<RangePoint>(); foreach (var g in curves.GroupBy(c => c.Part.Range))
        {
            var own = new List<RangePoint>(); foreach (var c in g)
            {
                if (c.X.Length < 3 || !t.Ranges[g.Key].HasLimit) continue; double[] m = [.. c.Y.Select((v, i) => double.IsNaN(v) ? -300 : v - c.Limit[i])]; int top = SpectrumAnalysis.MaxIndex(m); if (top < 0) continue; own.Add(P(top)); foreach (var p in SpectrumAnalysis.Peaks(c.X, m, 6, Math.Min(m.Max() - 40, -20) /* a line far above the limit does not hide the others that are above it too */, each, rbw: c.Rbw)) { int k = p.Index; if (Math.Abs(k - top) > 2 && P(k) is { Noise: false } q) own.Add(q); }
                RangePoint P(int k) { double lim = c.Limit[k], y = c.Y[k]; return new(g.Key, k > 0 && k < c.X.Length - 1 ? SpectrumAnalysis.Vertex(c.X, c.Y, k).X : c.X[k], y, lim, lim - y, y < c.Noise[k] + NoisePeak(c.Rbw, c.X.Length)); }
            }
            if (own.Exists(p => !p.Noise)) own.RemoveAll(p => p.Noise && p.Margin >= 0); l.AddRange(own.OrderBy(p => p.Margin).Take(own.TrueForAll(p => p.Noise) ? 1 : each));
        }
        return [.. l.OrderBy(p => p.Margin)];
    }
    public string Csv(Func<RangePoint, string[]> row, string[] head) => string.Join("\r\n", new[] { head }.Concat(Points.Select(row)).Select(r => string.Join(',', r))) + "\r\n";
}
