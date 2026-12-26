// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;

namespace Cmu200.Core.Instrument;

/// <summary>
/// The highest power that the RF connectors of the connected unit can stand. This is the only place with these values: every list, text, drawing and warning takes them from here.
/// RF 1 takes 50 W only in a unit without a second generator (B95, B96) and without the sensitive RF 1 (U99, B99). With one of these options it is 2 W, as at RF 2.
/// As long as the options of the unit are not known, RF 1 counts as 2 W: the safe side.
/// </summary>
public static class RfLimits
{
    private static readonly string[] Lower = ["B95", "B96", "U99", "B99"];
    /// <summary>Above this level, in dBm, RF 4 IN is destroyed.</summary>
    public const double Destroys = 13;
    public static bool Known(CmuInfo? i) => i is { Options.Count: > 0 };
    /// <summary>The installed options that make the highest power of RF 1 lower.</summary>
    public static string[] Because(CmuInfo? i) => i == null ? [] : [.. Lower.Where(i.Has)];
    /// <summary>RF 1 of this unit takes 50 W.</summary>
    public static bool HighPower(CmuInfo? i) => Known(i) && Because(i).Length == 0;
    /// <summary>RF 1 has the ranges of RF 2 (option U99 or B99).</summary>
    public static bool Sensitive(CmuInfo? i) => i != null && (i.Has("U99") || i.Has("B99"));
    /// <summary>The highest power at a connector in dBm; NaN = no signal at all may come in there.</summary>
    public static double Highest(string connector, CmuInfo? i) => connector switch { "RF1" => HighPower(i) ? 47 : 33, "RF2" => 33, "RF4" => 0, _ => double.NaN };
    /// <summary>For example "2 W (+33 dBm)".</summary>
    public static string Power(string connector, CmuInfo? i) => Highest(connector, i) switch { 47 => "50 W (+47 dBm)", 33 => "2 W (+33 dBm)", 0 => "1 mW (0 dBm)", _ => "no signal" };
    /// <summary>For a drawing or a list, for example "max. 2 W".</summary>
    public static string Short(string connector, CmuInfo? i) => Highest(connector, i) switch { 47 => "max. 50 W", 33 => "max. 2 W", 0 => "max. 0 dBm", _ => "output only" };
    /// <summary>The highest power with what belongs to it, for example "2 W (+33 dBm), because of the option B96".</summary>
    public static string Text(string connector, CmuInfo? i) => connector switch
    {
        "RF1" when !Known(i) => Power(connector, i) + ", as long as the options of the unit are not known",
        "RF1" when Because(i) is { Length: > 0 } w => $"{Power(connector, i)}, because of the option{(w.Length > 1 ? "s" : "")} {string.Join(" and ", w)}",
        "RF4" => Power(connector, i) + ". More than +13 dBm (20 mW) destroys it",
        "RF3" => "only an output: never connect a signal here",
        _ => Power(connector, i),
    };
    /// <summary>The power at the connector is higher than it can stand; half a dB is left for the error of the measurement.</summary>
    public static bool TooMuch(string connector, double dbm, CmuInfo? i) => dbm > Highest(connector, i) + .5;
    /// <summary>What to tell when there is too much power at a connector.</summary>
    public static string Warning(string connector, double dbm, CmuInfo? i)
    {
        string name = connector switch { "RF1" => "RF 1", "RF2" => "RF 2", "RF4" => "RF 4 IN", _ => "RF 3 OUT" }; double w = Math.Pow(10, (dbm - 30) / 10); string much = w >= 1 ? w.ToString("0.#", CultureInfo.InvariantCulture) + " W" : (w * 1e3).ToString("0.#", CultureInfo.InvariantCulture) + " mW";
        return $"TOO MUCH POWER at {name}: {dbm.ToString("+0.0;−0.0", CultureInfo.InvariantCulture)} dBm ({much}). The highest is {Text(connector, i)}. Switch the signal off, or put an attenuator in between.";
    }
}
