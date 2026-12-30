// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using Cmu200.Core.Dsp;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

public sealed partial class Meters
{
    // ------------------------------------------------------------------ spectrum below 10 MHz
    /// <summary>
    /// A spectrum that begins below 10 MHz: the points below it come from I/Q records, the others from sweeps of the unit. All points are at equal distances, so the rest of the program does not see a difference. The level setting for
    /// the records is never below the one of the sweeps: there is no filter in front of the receiver, so a strong signal in one part would overload it in the other part too.
    /// </summary>
    private SpectrumData LowSpectrum(MeasureSetup s, CancellationToken stop, Action<SweepProgress>? progress)
    {
        Prepare(s); var w = s.Sweep; c.SetTrigger(w.Trigger); bool auto = s.Input.AutoLevel; double rbw = w.UsedRbw; var det = w.UsedDetector; var (x, low) = w.Grid(); int n = x.Length, each = Cmu.SpectrumPoints, sweeps = (n - low) / each; double step = (x[^1] - x[0]) / (n - 1), end = low < n ? x[low] - step / 2 : x[^1], total = w.Seconds; bool slow = total > 1.5; var plan = LowRange.For(x[0], end, rbw);
        var (lo, hi) = Range(s.Input, true); var (min, max) = Range(s.Input, false, w.Start); double start = Math.Max(lo, s.Input.Connector == "RF1" ? 20 : s.Input.Connector == "RF4" ? -20 : 5), least = -100 + s.Input.Loss, under = Math.Max(min, lo - 15); /* the records have the least noise with a lower setting than the sweeps */ lo = LowestLevel(lo, rbw);
        string key = Key(s, $"{w.Start:0} {w.Stop:0}"); int hold = (int)Math.Max(Hold, 3000 * total); void Go() { if (total > .4) GoOn(stop); else stop.ThrowIfCancellationRequested(); }
        // what comes in above 10 MHz also reaches the receiver while it measures below 10 MHz
        double Setting(double sweep) { double l = _low.Begin(key, start, under, hi); return Math.Clamp(sweeps > 0 && sweep > lo + .1 ? Math.Max(l, sweep) : l, min, max); }
        // before a slow spectrum a fast one finds the level settings
        if (auto && slow && (_looked != key || Environment.TickCount64 - _lookedAt > 60000))
        {
            progress?.Invoke(new(0, total, 0, 1, "Finding the level")); double wide = Math.Max(rbw, 1e5), span = x[^1] - x[Math.Min(low, n - 1)], b = Math.Max(wide, Cmu.Rbws.Where(v => v >= span / 9000 && Cmu.SweepTime(span, v) < .25).DefaultIfEmpty(1e6).Min()); var fast = LowRange.For(x[0], end, wide); for (int i = 0; i < 6; i++)
            {
                bool other = false; double l = _spec.Begin(key, start, lo, hi); Await(w.Trigger, F(s, w.Center), stop); if (sweeps > 0) { c.SetLevel(l, true); c.Input(); double top = Strongest(c.Sweep(F(s, x[low]), F(s, x[^1]), b, Detector.Peak), span / (each - 1), b, true); other = _spec.Judge(top, c.Input().HasFlag(InputState.Overload), lo, hi, 2, 5); }
                double quick = Setting(_spec.Level); c.SetLevel(quick, false); c.Input(); double most = Records(s, quick, x, new double[n], low, end, fast, wide, Detector.Peak, (_, _) => GoOn(stop)); if (!(_low.Judge(most, double.IsNaN(most) | c.Input().HasFlag(InputState.Overload), under, hi, 4, 10) | other)) break;
            }
            _looked = key; _lookedAt = Environment.TickCount64;
        }
        for (int round = 0; ; round++)
        {
            double level = auto ? _spec.Begin(key, start, lo, hi) : Math.Clamp(s.Input.Level, least, hi), below10 = auto ? Setting(level) : Math.Clamp(s.Input.Level, min, max); var y = new double[n]; Array.Fill(y, double.NaN); c.Input(); Await(w.Trigger, F(s, w.Center), stop); var state = InputState.Ok; int below = 0; bool again = false; long told = Environment.TickCount64; var clock = System.Diagnostics.Stopwatch.StartNew();
            void Tell(string what, int part, int parts, double done, int got, bool points)
            {
                if (progress == null || !points && Environment.TickCount64 - told < 90) return; told = Environment.TickCount64; var m = points && total > .5 ? (double[])y.Clone() : null; if (m != null) { for (int i = got; i < n; i++) m[i] = double.NaN; if (s.HasTable(true, s.Input.Connector)) for (int i = 0; i < got; i++) m[i] += s.Loss(true, s.Input.Connector, x[i]); }
                double t = clock.Elapsed.TotalSeconds, all = done > .1 ? t / done : total; progress(new(Math.Min(.98, done), Math.Max(0, all - t), part, parts, parts > 1 ? $"{what} {part} of {parts}" : what, got, m == null ? null : x, m, rbw, det, sweeps > 0 ? level : below10));
            }
            c.SetLevel(below10, false); double part = (plan.Seconds + (sweeps > 0 ? .1 : 0)) / total, highest = Records(s, below10, x, y, low, end, plan, rbw, det, (r, got) => { Go(); if (r < plan.Records) Tell("Record", r + 1, plan.Records, part * r / plan.Records, got, true); });
            if (double.IsNaN(highest)) { if (auto && _low.Judge(double.NaN, true, under, hi, 4, 10, hold, true) && round < 6) continue; throw new CmuException("The signal is too strong for the level setting of the input: raise the highest level, or choose the automatic level."); }
            state |= c.Input(); if (auto) { double used = _low.Level; bool other = _low.Judge(highest, state.HasFlag(InputState.Overload), under, hi, 4, 10, hold, true); if (other && (slow ? _low.Level > used && round < 2 : round < 5)) continue; }
            if (sweeps > 0)
            {
                c.SetLevel(level, true); double one = (total - plan.Seconds) / sweeps; for (int p = 0; p < sweeps; p++)
                {
                    int at = low + p * each; if (total > .5) Tell("Sweep", p + 1, sweeps, part + (1 - part) * p / sweeps, at, true); var q = c.Sweep(F(s, x[at]), F(s, x[at + each - 1]), rbw, det, t => { Go(); Tell("Sweep", p + 1, sweeps, part + (1 - part) * (p + Math.Min(.98, t / one)) / sweeps, at, false); }); below += Cmu.Lift(q, level); q.AsSpan(0, Math.Min(each, q.Length)).CopyTo(y.AsSpan(at)); Go();
                    if (p == sweeps - 1 || !auto || round >= 5) continue; var st = c.Input(); state |= st; if (st.HasFlag(InputState.Overload) || q.Max() > level) { _spec.Judge(Strongest(y, step, rbw, det == Detector.Peak), true, lo, hi, 2, 5, hold, true); again = true; break; }
                }
                if (again) continue; var last = c.Input(); state |= last; if (auto) { double used = _spec.Level; bool other = _spec.Judge(Strongest(y, step, rbw, det == Detector.Peak), last.HasFlag(InputState.Overload), lo, hi, 2, 5, hold, true); if (other && (slow ? _spec.Level > used && round < 2 : round < 5)) continue; }
            }
            if (s.HasTable(true, s.Input.Connector)) for (int i = 0; i < n; i++) y[i] += s.Loss(true, s.Input.Connector, x[i]); return new(x, y, rbw, det, sweeps > 0 ? level : below10, state, DateTime.Now) { Below = below };
        }
    }
    /// <summary>
    /// The first <paramref name="low"/> points of a spectrum, from records beside each other up to the frequency <paramref name="end"/>. RMS is the average power of all transforms of a record, Peak the highest one; when the points are further apart
    /// than the filter is wide, a point also shows everything until halfway its neighbors.
    /// </summary>
    /// <param name="done">Hears after every record how many are ready, and how many points.</param>
    /// <returns>The highest level at any moment, as the receiver sees it; NaN = the converter was overloaded.</returns>
    private double Records(MeasureSetup s, double level, double[] x, double[] y, int low, double end, LowRange.Plan plan, double rbw, Detector det, Action<int, int> done)
    {
        double x0 = x[0], step = (x[^1] - x0) / (x.Length - 1), width = (end - x0) / plan.Records, highest = 0; bool peak = det == Detector.Peak, wide = step > .7 * rbw; int size = Fft.NextPower((int)Math.Ceiling(4.0 * plan.Window)); double bin = plan.Filter.SampleRate / size; var (win, _, gain) = Windows.Get(WindowKind.BlackmanHarris, plan.Window); double unit = 1e3 / 50 / Math.Pow(gain * plan.Window, 2);
        double[] re = new double[size], im = new double[size], sum = new double[low]; var count = new int[low]; for (int r = 0; r < plan.Records; r++)
        {
            double from = x0 + r * width, to = from + width, tuned = Math.Round(F(s, (from + to) / 2)), mid = tuned * (1 + s.Ppm * 1e-6); var rec = c.Record(tuned, plan.Filter, plan.Samples, 0) ?? throw new CmuException("The I/Q recorder gave no data."); if (rec.Length == 0) return double.NaN; rec = IqAnalysis.WithoutOffset(rec, s.IOffset, s.QOffset); for (int i = 0; i < rec.Length; i++) highest = Math.Max(highest, rec.I[i] * rec.I[i] + rec.Q[i] * rec.Q[i]);
            var (first, last) = LowRange.Correct(rec.I, rec.Q, plan.Filter, mid, s.Input.Connector, level - s.Input.Loss, plan.Window); var pow = new double[size]; int frames = 0; for (int at = first; at + plan.Window <= last || frames == 0; at += Math.Max(1, plan.Window / 2))
            {
                Array.Clear(re); Array.Clear(im); for (int i = 0; i < plan.Window && at + i < rec.Length; i++) { re[i] = rec.I[at + i] * win[i]; im[i] = rec.Q[at + i] * win[i]; } Fft.Run(re, im); for (int i = 0; i < size; i++) { double p = re[i] * re[i] + im[i] * im[i]; pow[i] = peak ? Math.Max(pow[i], p) : pow[i] + p; } frames++;
            }
            // the lines of the transform inside this part and one beside it
            int a = (int)Math.Ceiling((from - mid) / bin) - 1, b = (int)Math.Floor((to - mid) / bin) + 1; var v = new double[b - a + 1]; for (int k = a; k <= b; k++) v[k - a] = pow[((k % size) + size) % size] * unit / (peak ? 1 : frames);
            if (wide || peak) for (int k = a + 1; k < b; k++) { int i = Math.Clamp((int)Math.Round((mid + k * bin - x0) / step), 0, low - 1); sum[i] = peak ? Math.Max(sum[i], v[k - a]) : sum[i] + v[k - a]; count[i]++; }
            for (int i = Math.Clamp((int)Math.Ceiling((from - x0) / step - 1e-6), 0, low - 1); i < low && x[i] <= to + 1e-6 * step; i++) { double u = Math.Clamp((x[i] - mid) / bin - a, 0, b - a - 1e-9); int j = (int)u; double p = v[j] + (u - j) * (v[j + 1] - v[j]); if (peak) (sum[i], count[i]) = (Math.Max(sum[i], p), 1); else if (!wide || count[i] == 0) (sum[i], count[i]) = (p, 1); }
            int got = r == plan.Records - 1 ? low : Math.Clamp((int)Math.Floor((to - x0) / step + (wide || peak ? .5 : 1)), 0, low); for (int i = 0; i < low; i++) if (count[i] > 0) y[i] = SpectrumAnalysis.Log(peak ? sum[i] : sum[i] / count[i]); done(r + 1, got);
        }
        return highest > 0 ? 10 * Math.Log10(highest / 50 * 1e3) : -200;
    }
}
