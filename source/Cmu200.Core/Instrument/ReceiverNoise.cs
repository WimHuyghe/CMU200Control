// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Data;

namespace Cmu200.Core.Instrument;

/// <summary>
/// The noise of the receiver at its most sensitive setting, as measured with nothing at the inputs of a CMU 200 (2026-12-28): −102 dBm with RMS in 10 kHz at RF 2, 20.7 dB less at RF 4 IN and 13 dB more at RF 1.
/// It tells before a measurement whether a limit can be seen at all; another unit can be some dB better or worse.
/// </summary>
public static class ReceiverNoise
{
    /// <summary>The average power of the noise in dBm/Hz.</summary>
    public static double Density(string connector) => connector switch { "RF1" => -129, "RF4" => -162.7, _ => -142 };
    /// <summary>The average power of the noise in dBm/Hz at a level setting. Measured from the lowest setting up to +30 dBm: from about 30 dB above the lowest setting on, the noise rises with it.</summary>
    public static double Density(string connector, double setting) => 10 * Math.Log10(Math.Pow(10, Density(connector) / 10) + Math.Pow(10, (setting - 136.5) / 10));
    /// <summary>The highest points of only noise in a spectrum, in dBm. The peak detector shows them about 11 dB above the average power at every bandwidth; with RMS a wide filter sees many values at every point, so they are lower. Below 10 MHz the receiver is less sensitive.</summary>
    public static double Highest(string connector, double rbw, Detector d, double f = 1e9) => Density(connector) + LowRange.Loss(connector, f, f, -40) + 10 * Math.Log10(Math.Max(10, rbw)) + (d == Detector.Rms ? rbw >= 1e6 ? 1.5 : rbw >= 1e5 ? 4 : rbw >= 1e4 ? 6 : 8 : 11.5);
    /// <summary>The name of a connector as it is on the front.</summary>
    public static string Name(string connector) => connector switch { "RF1" => "RF 1", "RF4" => "RF 4 IN", _ => "RF 2" };
}
