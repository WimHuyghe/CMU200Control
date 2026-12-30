// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Instrument;

namespace Cmu200.Core.Dsp;

/// <summary>Finds the place, the bandwidth and the symbol rate of a digital signal, also when the filter has steep edges, when the data repeats and when there is noise.</summary>
public static partial class Digital
{
    /// <summary>Where the signal is. Density = the noise beside it in V² per Hz; 0 = not known, the signal may fill the whole record.</summary>
    private readonly record struct Spot(double Middle, double Width, double Step, double Density);

    private static Spot? Place(IqRecord r)
    {
        var sp = IqAnalysis.Spectrum(r, Math.Clamp(Fft.NextPower(Math.Max(1, r.Length / 8)), 64, 2048), WindowKind.BlackmanHarris, false);
        double[] x = sp.F, y = sp.Dbm; double B = Math.Min(r.Bandwidth, r.SampleRate), step = x[1] - x[0];
        int a = SpectrumAnalysis.Index(x, r.Center - B / 2), n = Math.Min(x.Length - 1, SpectrumAnalysis.Index(x, r.Center + B / 2)) - a + 1;
        var p = new double[n]; for (int i = 0; i < n; i++) p[i] = SpectrumAnalysis.Lin(y[a + i]);
        // the level of one line of noise goes up and down a lot: some neighbors together tell much better where the signal ends
        var calm = Mean(p, 7); var o = Fast.Sorted(calm); double floor = o[n / 6], top = o[^1];
        if (top < 8 * floor) floor = 0; /* the signal may fill the whole record */ else floor = Math.Max(floor, top * 1e-6);
        double noise = 1.15 * floor, limit = 2.5 * floor; int s = Array.IndexOf(calm, top), gap = Math.Max(5, n / 12), lo = s, hi = s;
        for (int i = s, miss = 0; i >= 0 && miss <= gap; i--) if (calm[i] > limit) (lo, miss) = (i, 0); else miss++;
        for (int i = s, miss = 0; i < n && miss <= gap; i++) if (calm[i] > limit) (hi, miss) = (i, 0); else miss++;
        if (top > 1000 * floor) calm = p; /* far above the noise the single lines are sharper */ double all = 0, m = 0;
        for (int i = lo; i <= hi; i++) { double v = Math.Max(0, calm[i] - noise); all += v; m += v * x[a + i]; } if (!(all > 0)) return null;
        double sum = 0; int f = lo, t = hi;
        for (int i = lo; i <= hi; i++) { double was = sum; sum += Math.Max(0, calm[i] - noise); if (was < .005 * all && sum >= .005 * all) f = i; if (was < .995 * all && sum >= .995 * all) { t = i; break; } }
        return new(m / all, Math.Max(step, x[a + t] - x[a + f]), step, noise / 1000 * 50 / sp.Rbw);
    }

    /// <summary>
    /// The symbol rates that a signal with PSK or QAM can have, the most likely one first. The clock is only in the two edges of the spectrum: what is there at the one side is there also at the other side, one symbol rate further.
    /// With a small roll-off the edges have little power, and the power of the signal shows nearly no clock. So all frequencies get the same weight first (less where there is mostly noise).
    /// </summary>
    private static List<Tone> Edges(IqRecord z, double width, double density)
    {
        int n = z.Length, m = Fft.NextPower(2 * n); double fs = z.SampleRate; var win = Fast.Hann(n); double[] re = new double[m], im = new double[m]; double energy = 0;
        for (int i = 0; i < n; i++) { re[i] = z.I[i] * win[i]; im[i] = z.Q[i] * win[i]; energy += win[i] * win[i]; } Fft.Run(re, im);
        // the average spectrum over a part of the bandwidth, around the ends
        int side = (int)Math.Clamp(width / fs * m / 30, 3, m / 8); var ps = new double[m]; double sum = 0; double Power(int i) { i = (i % m + m) % m; return re[i] * re[i] + im[i] * im[i]; } for (int i = -side; i <= side; i++) sum += Power(i); for (int i = 0; i < m; i++) { ps[i] = sum / (2 * side + 1); sum += Power(i + side + 1) - Power(i - side); }
        double noise = density * fs * energy, least = Math.Max(1.5 * noise, ps.Max() * 1e-3); double[] wr = new double[m], wi = new double[m]; int used = 0;
        for (int i = 0; i < m; i++) { double w = ps[i] > least ? (ps[i] - noise) / ps[i] : 0; if (w > 0) used++; double g = w > 0 ? w / Math.Sqrt(ps[i]) : 0; re[i] *= g; im[i] *= g; wr[i] = w * w; }
        // the power of this signal against the time, and its spectrum: the clock is a line
        Fft.Run(re, im, true); var e = new double[n]; double mean = 0; for (int i = 0; i < n; i++) mean += e[i] = re[i] * re[i] + im[i] * im[i]; Array.Clear(re); Array.Clear(im); mean /= n; for (int i = 0; i < n; i++) re[i] = e[i] -= mean * win[i] * win[i] / (energy / n); Fft.Run(re, im);
        // without a clock its level follows from how much of the spectrum is there at both sides
        Fft.Run(wr, wi); for (int i = 0; i < m; i++) (wr[i], wi[i]) = (wr[i] * wr[i] + wi[i] * wi[i], 0); Fft.Run(wr, wi, true);
        int a = Math.Max(8, (int)(.3 * used)), b = Math.Min(m / 2 - 2, used); while (b > a && wr[b] < .012 * wr[0]) b--; if (b - a < 16) return []; var q = new double[b + 2]; double usual = 0; for (int i = a - 1; i <= b + 1; i++) q[i] = (re[i] * re[i] + im[i] * im[i]) / Math.Max(wr[i], .004 * wr[0]); for (int i = a; i <= b; i++) usual += q[i]; usual /= b - a + 1;
        var l = new List<(double Q, int K)>(); for (int i = a; i <= b; i++) if (q[i] > 9 * usual && q[i] >= q[i - 1] && q[i] > q[i + 1]) l.Add((q[i], i)); var found = new List<Tone>();
        foreach (var (s, i) in l.OrderByDescending(v => v.Q)) { if (found.Count >= 4) break; if (found.Any(t => Math.Abs(t.F / fs * m - i) < 6)) continue; double lo = (i - 1.0) / m, hi = (i + 1.0) / m; double P(double f) { var (c, d) = Fast.Tone(e, 2 * Math.PI * f); return c * c + d * d; } for (int g = 0; g < 16; g++) { double u = lo + (hi - lo) * .382, v = lo + (hi - lo) * .618; if (P(u) > P(v)) hi = v; else lo = u; } found.Add(new((lo + hi) / 2 * fs, 0, s / usual)); }
        return found;
    }

    /// <summary>When the symbols always stay the same for 2, 3 or more of them, the real rate is so many times lower. A signal without a filter has its clock also at the multiples of the rate.</summary>
    private static int Held(DigitalResult r)
    {
        var at = new List<int>(); double near = HalfDistance(r.Kind); for (int i = 1; i < r.I.Length; i++) if (Math.Sqrt(Math.Pow(r.I[i] - r.I[i - 1], 2) + Math.Pow(r.Q[i] - r.Q[i - 1], 2)) > near) at.Add(i); if (at.Count < 10) return 1;
        for (int m = 16; m > 1; m--) { var c = new int[m]; foreach (int i in at) c[i % m]++; if (c.Max() >= .97 * at.Count) return m; } return 1;
    }

    /// <summary>PSK without a filter gives a short peak of the frequency and a dip of the level at every step of the phase, which looks like FSK or on-off keying in between two symbols. With real symbols the average of a whole symbol follows that of its middle half. 1 = it follows, 0.5 or less = only peaks.</summary>
    private static double Stays(double[] y, double t0, double T)
    {
        var sum = new double[y.Length + 1]; for (int i = 0; i < y.Length; i++) sum[i + 1] = sum[i] + y[i]; double Avg(double from, double to) { int a = Math.Clamp((int)Math.Round(from), 0, y.Length - 1), b = Math.Clamp((int)Math.Round(to), a + 1, y.Length); return (sum[b] - sum[a]) / (b - a); }
        // first the moment where the middle half has the most of the signal: a short peak must be completely in it
        double top = -1, stays = 1; for (int o = -3; o <= 3; o++) { double n = 0, sh = 0, sw = 0, shh = 0, shw = 0; for (int i = 1; t0 + (i + 1.3) * T < y.Length; i++) { double t = t0 + (i + .1 * o) * T + .5, h = Avg(t - T / 4, t + T / 4), w = Avg(t - T / 2, t + T / 2); n++; sh += h; sw += w; shh += h * h; shw += h * w; } double all = n * shh - sh * sh; if (all > top * 1.02) (top, stays) = (all, (n * shw - sh * sw) / all); } return stays;
    }

    /// <summary>The filter of GFSK and GMSK lets a symbol depend on the ones beside it: the frequency only reaches the whole deviation when they are equal. This takes that part away, so that the error is the one of the transmitter and not of its filter.</summary>
    private static (double[] V, double Middle, double Outer, double Rms, double Worst, double Part)? Neighbors(double[] v, int[] d, double middle)
    {
        int n = v.Length; if (n < 24) return null; double[,] a = new double[4, 5]; Span<double> x = stackalloc double[4]; for (int i = 1; i < n - 1; i++) { x[0] = 1; x[1] = d[i]; x[2] = d[i - 1]; x[3] = d[i + 1]; for (int r = 0; r < 4; r++) { for (int c = 0; c < 4; c++) a[r, c] += x[r] * x[c]; a[r, 4] += x[r] * (v[i] - middle); } }
        for (int p = 0; p < 4; p++) { if (Math.Abs(a[p, p]) < 1e-9 * n) return null; for (int r = 0; r < 4; r++) if (r != p) { double g = a[r, p] / a[p, p]; for (int c = p; c < 5; c++) a[r, c] -= g * a[p, c]; } } double m = a[0, 4] / a[0, 0], own = a[1, 4] / a[1, 1], left = a[2, 4] / a[2, 2], right = a[3, 4] / a[3, 3], dev = own + left + right;
        if (!(own > 0) || left < 0 || right < 0 || Math.Abs(left - right) > .5 * (left + right) || own < 1.15 * (left + right)) return null; double sum = 0, worst = 0; var o = new double[n]; for (int i = 0; i < n; i++) { double e = i == 0 || i == n - 1 ? 0 : v[i] - middle - m - own * d[i] - left * d[i - 1] - right * d[i + 1]; o[i] = middle + m + dev * d[i] + e; e = Math.Abs(e) / dev; sum += e * e; worst = Math.Max(worst, e); } return (o, middle + m, dev, Math.Sqrt(sum / n), worst, (left + right) / 2 / dev);
    }
    /// <summary>The bandwidth × time of the Gaussian filter that gives a neighbor this part of the frequency; <paramref name="own"/> = the spread that the receiver adds, in symbols.</summary>
    private static double BandwidthTime(double part, double own)
    {
        // the part of the neighbor is the area of the Gauss curve beyond half a symbol
        double lo = .05, hi = 2; static double Q(double x) { double t = 1 / (1 + .2316419 * x); return Math.Exp(-x * x / 2) / Math.Sqrt(2 * Math.PI) * t * (.31938153 + t * (-.356563782 + t * (1.781477937 + t * (-1.821255978 + t * 1.330274429)))); } for (int i = 0; i < 40; i++) { double s = (lo + hi) / 2; if (Q(.5 / s) > part) hi = s; else lo = s; }
        double g = lo * lo - own * own; return g > 1e-4 ? Math.Sqrt(Math.Log(2)) / (2 * Math.PI) / Math.Sqrt(g) : double.NaN;
    }
}
