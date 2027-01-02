// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;

namespace Cmu200.Core.Instrument;

/// <summary>The simulated transmitters with digital modulation, the lines that the receiver makes itself, and the curves of the simulated amplifier.</summary>
public sealed partial class SimCmu
{
    /// <summary>Frequency, level, kind and symbol rate of the simulated transmitter.</summary>
    private static (double F, double Dbm, DigitalKind Kind, double Rate)? Sender(SimDut d) => d switch { SimDut.SenderQpsk => (433.92e6, -12, DigitalKind.Qpsk, 100e3), SimDut.SenderQam => (433.92e6, -14, DigitalKind.Qam16, 200e3), SimDut.SenderFsk => (433.92e6, -10, DigitalKind.Fsk2, 9600), SimDut.SenderOok => (433.92e6, -8, DigitalKind.Ook, 1 / 350e-6), _ => null };
    /// <summary>The modulation of <paramref name="n"/> samples, with an average power (on-off keying: the power while on) of 1.</summary>
    private (double[] I, double[] Q) Data(DigitalKind kind, double rate, double fs, int n)
    {
        double T = fs / rate, t0 = _r.NextDouble(); int m = (int)(n / T) + 26; double[] a = new double[n], b = new double[n]; if (kind == DigitalKind.Ook)
        {
            // a remote control: 24 bits, each three steps long, then a pause
            string code = string.Concat("101100111000110010101101".Select(c => c == '1' ? "110" : "100")) + "1" + new string('0', 31); double from = _r.NextDouble() * code.Length, v = 0, k = 1 - Math.Exp(-1 / (fs * 8e-6)); for (int i = 0; i < n; i++) a[i] = v += k * ((code[(int)(i / T + from) % code.Length] - '0') - v); return (a, b);
        }
        if (kind == DigitalKind.Fsk2) { var bit = Enumerable.Range(0, m).Select(_ => _r.Next(2) * 2.0 - 1).ToArray(); double p = 0, v = 0, w = 0, k = 1 - Math.Exp(-6 / T); for (int i = 0; i < n; i++) { v += k * (bit[(int)(i / T + t0)] - v); w += k * (v - w); p += 2 * Math.PI * 4800 * w / fs; (b[i], a[i]) = Math.SinCos(p); } return (a, b); }
        var place = Digital.Places(kind); var d = Enumerable.Range(0, m).Select(_ => place[_r.Next(place.Length)]).ToArray(); const double roll = .35; for (int i = 0; i < n; i++) { double t = i / T + 11 + t0; int c = (int)t; for (int k = c - 8; k <= c + 9; k++) { double h = Pulse(t - k, roll); a[i] += h * d[k].I; b[i] += h * d[k].Q; } } return (a, b);
    }
    /// <summary>The root raised cosine pulse.</summary>
    private static double Pulse(double t, double a) { if (Math.Abs(t) < 1e-9) return 1 - a + 4 * a / Math.PI; if (Math.Abs(Math.Abs(4 * a * t) - 1) < 1e-6) return a / Math.Sqrt(2) * ((1 + 2 / Math.PI) * Math.Sin(Math.PI / 4 / a) + (1 - 2 / Math.PI) * Math.Cos(Math.PI / 4 / a)); return (Math.Sin(Math.PI * t * (1 - a)) + 4 * a * t * Math.Cos(Math.PI * t * (1 + a))) / (Math.PI * t * (1 - 16 * a * a * t * t)); }

    /// <summary>The harmonics and the intermodulation that the receiver makes itself from the strongest signals: with more attenuation at the input they get weaker.</summary>
    private List<Tone> Own(List<Tone> l, double level)
    {
        double back = InLoss; l = [.. l.Select(t => t with { Dbm = t.Dbm - back })]; /* at the connector itself */ double q = _s["INP"] switch { "RF1" => 13, "RF4" => -22, _ => 0 }, u = level - back - q, att = (u <= -20 ? 0 : u < 0 ? (u + 20) * .25 : 5 + u * .87) + (_s["LEV:ATT"] == "LNO" ? 0 : _s["LEV:ATT"] == "LDIS" ? 14 : 9) + q; var top = l.Where(t => t.Of != 3).OrderByDescending(t => t.Dbm).Take(2).ToArray(); var o = new List<Tone>(); foreach (var t in top) if (t.Dbm > -40) { o.Add(new(2 * t.F, 2 * t.Dbm - 54 - att, 0)); o.Add(new(3 * t.F, 3 * t.Dbm - 2 * (19.5 + att), 0)); } if (top.Length == 2 && top[1].Dbm > -40) { var (a, b) = (top[0], top[1]); o.Add(new(2 * a.F - b.F, 2 * a.Dbm + b.Dbm - 2 * (19.5 + att), 0)); o.Add(new(2 * b.F - a.F, 2 * b.Dbm + a.Dbm - 2 * (19.5 + att), 0)); } return back == 0 ? o : [.. o.Select(t => t with { Dbm = t.Dbm + back })];
    }

    /// <summary>Output power where the gain of the simulated amplifier is 1.5 dB lower, and the largest phase shift.</summary>
    private const double Saturation = 14, Turning = 24;
    /// <summary>Gain (as a factor of the voltage) and phase in radians of the amplifier, for an output of <paramref name="mw"/> without compression.</summary>
    private static (double Gain, double Phase) Squeeze(double mw) { double x = mw / Math.Pow(10, Saturation / 10); return (Math.Pow(1 + x * x, -.25), Turning * Math.PI / 180 * x / (1 + x)); }
}
