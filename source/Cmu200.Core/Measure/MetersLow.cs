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
        var (lo, hi) = Range(s.Input, true); var (min, max) = Range(s.Input, false, w.Start); double start = Math.Max(lo, s.Input.Connector == "RF1" ? 20 : s.Input.Connector == "RF4" ? -20 : 5), least = -100 + s.Input.Loss, under = Math.Max(min, lo - 15); /* the records have the least noise with a lower setting than the sweeps */ lo = LowestLevel(lo, rbw); if (auto) { lo = Others(s.Input, lo, hi); under = Math.Max(under, Math.Min(lo, Everything)); start = Math.Max(start, lo); }
        string key = Key(s, $"{w.Start:0} {w.Stop:0}"); int hold = (int)Math.Max(Hold, 3000 * total); void Go() { if (total > .4) GoOn(stop); else stop.ThrowIfCancellationRequested(); }
        // what comes in above 10 MHz also reaches the receiver while it measures below 10 MHz
        double Setting(double sweep) { double l = _low.Begin(key, start, under, hi); return Math.Clamp(sweeps > 0 && sweep > lo + .1 ? Math.Max(l, sweep) : l, min, max); }
        // before a slow spectrum a fast one finds the level settings
        if (auto && slow && (_looked != key || Environment.TickCount64 - _lookedAt > 60000))
        {
            progress?.Invoke(new(0, total, 0, 1, "Finding the level")); double wide = Math.Max(rbw, 1e5), span = x[^1] - x[Math.Min(low, n - 1)], b = Math.Max(wide, Cmu.Rbws.Where(v => v >= span / 9000 && Cmu.SweepTime(span, v) < .25).DefaultIfEmpty(1e6).Min()); var fast = LowRange.For(x[0], end, wide); for (int i = 0; i < 6; i++)
            {
                bool other = false; double l = _spec.Begin(key, start, lo, hi); Await(w.Trigger, F(s, w.Center), stop); if (sweeps > 0) { c.SetLevel(l, true); c.Input(); double top = Strongest(c.Sweep(F(s, x[low]), F(s, x[^1]), b, Detector.Peak), span / (each - 1), b, true); other = _spec.Judge(top, c.Input().HasFlag(InputState.Overload), lo, hi, 2 + s.Reserve, 5); }
                double quick = Setting(_spec.Level); c.SetLevel(quick, false); c.Input(); double most = Records(s, quick, x, new double[n], low, end, fast, wide, Detector.Peak, (_, _) => GoOn(stop)); if (!(_low.Judge(most, double.IsNaN(most) | c.Input().HasFlag(InputState.Overload), under, hi, 4 + s.Reserve, 10) | other)) break;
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
            if (double.IsNaN(highest)) { if (auto && _low.Judge(double.NaN, true, under, hi, 4 + s.Reserve, 10, hold, true) && round < 6) continue; throw new CmuException("The signal is too strong for the level setting of the input: raise the highest level, or choose the automatic level."); }
            state |= c.Input(); if (auto) { double used = _low.Level; bool other = _low.Judge(highest, state.HasFlag(InputState.Overload), under, hi, 4 + s.Reserve, 10, hold, true); if (other && (slow ? _low.Level > used && round < 2 : round < 5)) continue; }
            if (sweeps > 0)
            {
                c.SetLevel(level, true); double one = (total - plan.Seconds) / sweeps; for (int p = 0; p < sweeps; p++)
                {
                    int at = low + p * each; if (total > .5) Tell("Sweep", p + 1, sweeps, part + (1 - part) * p / sweeps, at, true); var q = c.Sweep(F(s, x[at]), F(s, x[at + each - 1]), rbw, det, t => { Go(); Tell("Sweep", p + 1, sweeps, part + (1 - part) * (p + Math.Min(.98, t / one)) / sweeps, at, false); }); below += Cmu.Lift(q, level); q.AsSpan(0, Math.Min(each, q.Length)).CopyTo(y.AsSpan(at)); Go();
                    if (p == sweeps - 1 || !auto || round >= 5) continue; var st = c.Input(); state |= st; if (st.HasFlag(InputState.Overload) || q.Max() > level) { _spec.Judge(Strongest(y, step, rbw, det == Detector.Peak), true, lo, hi, 2 + s.Reserve, 5, hold, true); again = true; break; }
                }
                if (again) continue; var last = c.Input(); state |= last; if (auto) { double used = _spec.Level; bool other = _spec.Judge(Strongest(y, step, rbw, det == Detector.Peak), last.HasFlag(InputState.Overload), lo, hi, 2 + s.Reserve, 5, hold, true); if (other && (slow ? _spec.Level > used && round < 2 : round < 5)) continue; }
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
        if (LowRange.Broad(rbw)) return BroadRecords(s, level, x, y, low, end, plan, rbw, det, done);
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
    /// <summary>
    /// The same for a wide resolution bandwidth. Its filter reaches beyond the edges of a record, so near them it would miss power: noise had steps of 2 to 3 dB at every edge. So the power of all records is put beside each other in fine steps
    /// first, and the filter goes over the whole range. Peak: every step counts times what the highest transform of its record was above the average there, so 1 for a line and about 6 for noise.
    /// </summary>
    private double BroadRecords(MeasureSetup s, double level, double[] x, double[] y, int low, double end, LowRange.Plan plan, double rbw, Detector det, Action<int, int> done)
    {
        const double fineRbw = 5e4; double x0 = x[0], step = (x[^1] - x0) / (x.Length - 1), highest = 0, rate = plan.Filter.SampleRate; var (a0, a1) = LowRange.Around(x0, end, rbw); double width = (a1 - a0) / plan.Records, reach = .57 * plan.Filter.Bandwidth; bool peak = det == Detector.Peak, wide = step > .7 * rbw;
        int fine = (int)Math.Round(1.9 * rate / fineRbw), size = Fft.NextPower(4 * fine); double bin = rate / size; int g0 = (int)Math.Floor(Math.Max(6e4, a0 - reach) / bin), n = (int)Math.Ceiling((a1 + reach) / bin) - g0 + 1; double[] dens = new double[n], ratio = new double[n]; Array.Fill(ratio, 1); double At(int j) => (g0 + j) * bin;
        var (w1, _, gain1) = Windows.Get(WindowKind.BlackmanHarris, fine); var (w2, _, _) = Windows.Get(WindowKind.BlackmanHarris, plan.Window); double unit = 1e3 / 50 / Math.Pow(gain1 * fine, 2) / (SpectrumAnalysis.NoiseFactor * fineRbw); double[] re = new double[size], im = new double[size], mean = new double[size], most = new double[size], one = new double[size];
        // the filter, a little narrower because the fine steps have a width too
        double used = Math.Sqrt(rbw * rbw - fineRbw * fineRbw); int half = (int)Math.Ceiling(1.6 * rbw / bin); var h = new double[2 * half + 1]; for (int k = -half; k <= half; k++) h[k + half] = rbw / used * bin * Math.Pow(2, -4 * Math.Pow(k * bin / used, 2));
        for (int r = 0; r < plan.Records; r++)
        {
            double from = a0 + r * width, to = from + width, tuned = Math.Round(F(s, (from + to) / 2)), mid = tuned * (1 + s.Ppm * 1e-6); var rec = c.Record(tuned, plan.Filter, plan.Samples, 0) ?? throw new CmuException("The I/Q recorder gave no data."); if (rec.Length == 0) return double.NaN; rec = IqAnalysis.WithoutOffset(rec, s.IOffset, s.QOffset); for (int i = 0; i < rec.Length; i++) highest = Math.Max(highest, rec.I[i] * rec.I[i] + rec.Q[i] * rec.Q[i]);
            var (first, last) = LowRange.Correct(rec.I, rec.Q, plan.Filter, mid, s.Input.Connector, level - s.Input.Loss, plan.Window);
            int Frames(double[] win, int length, double[] sum, double[]? top) { int count = 0; for (int at = first; at + length <= last || count == 0; at += Math.Max(1, length / 2), count++) { Array.Clear(re); Array.Clear(im); for (int i = 0; i < length && at + i < rec.Length; i++) { re[i] = rec.I[at + i] * win[i]; im[i] = rec.Q[at + i] * win[i]; } Fft.Run(re, im); for (int i = 0; i < size; i++) { double p = re[i] * re[i] + im[i] * im[i]; sum[i] += p; if (top != null) top[i] = Math.Max(top[i], p); } } return count; }
            Array.Clear(mean); int n1 = Frames(w1, fine, mean, null), n2 = 1; if (peak) { Array.Clear(one); Array.Clear(most); n2 = Frames(w2, plan.Window, one, most); }
            double left = r == 0 ? mid - reach : from, right = r == plan.Records - 1 ? mid + reach : to; for (int j = Math.Max(0, (int)Math.Ceiling(left / bin) - g0); j < n && At(j) < right; j++) { double u = (At(j) - mid) / bin; int k = (int)Math.Floor(u); u -= k; int p = ((k % size) + size) % size, q = (p + 1) % size; dens[j] = ((1 - u) * mean[p] + u * mean[q]) / n1 * unit; if (peak && one[p] > 0) ratio[j] = most[p] * n2 / one[p]; }
            // nothing comes in below 100 kHz: the filter would see only half of the noise there. It gets the noise that is a little higher; a line does not change that
            double rest = 0; if (r == 0 && At(0) < 1.2e5) { int p = (int)Math.Ceiling(1.4e5 / bin) - g0, q = Math.Min(n, p + (int)(5e5 / bin)); var some = dens[p..q].Where(v => v > 0).Order().ToArray(); if (some.Length > 8) { rest = some[some.Length / 2]; for (int j = 0; j < p; j++) dens[j] = Math.Max(dens[j], rest); } _under = rest; }
            int ready = r == plan.Records - 1 ? low : Math.Clamp((int)Math.Floor((to - 1.2 * rbw - x0) / step), 0, low), begin = 0; if (ready == 0) { done(r + 1, 0); continue; } var level_ = new double[n]; Parallel.For(0, n, j => { if (At(j) < x0 - step - bin || At(j) > (r == plan.Records - 1 ? end + step + bin : to)) return; double p = 0; for (int k = -half; k <= half; k++) { int m = j + k; p += h[k + half] * (m < 0 ? At(0) < 1.2e5 ? _under : 0 : m >= n ? 0 : dens[m] * ratio[m]); } level_[j] = p; });
            for (int i = begin; i < ready; i++)
            {
                double f = Math.Clamp(x[i] / bin - g0, 0, n - 2), t; int j = (int)f; t = f - j; double v = level_[j] + t * (level_[j + 1] - level_[j]); if (wide || peak) { int p = Math.Clamp((int)Math.Ceiling((Math.Max(x0, x[i] - step / 2)) / bin) - g0, 0, n - 1), q = Math.Clamp((int)Math.Floor(Math.Min(end, x[i] + step / 2) / bin) - g0, 0, n - 1); double sum = 0; int count = 0; for (int m = p; m <= q; m++) { if (peak) v = Math.Max(v, level_[m]); else { sum += level_[m]; count++; } } if (!peak && count > 0) v = sum / count; }
                y[i] = SpectrumAnalysis.Log(v);
            }
            done(r + 1, ready);
        }
        return highest > 0 ? 10 * Math.Log10(highest / 50 * 1e3) : -200;
    }
    private double _under;
    /// <summary>
    /// Calibrates an input below 10 MHz with the generator of the unit: what must be added to the numbers of the program. With the same connector as output and input no cable is needed (only RF 1 and RF 2 can do that). The levels are compared with
    /// 20 MHz, so the loss of the cable does not count when it is a short one.
    /// </summary>
    public LowRange.OwnCurve CalibrateLow(string output, string input, Action<double>? progress = null, CancellationToken stop = default)
    {
        bool inside = output == input; double g = output == "RF1" && inside ? -30 : input == "RF1" ? -10 : -20; double[] f = [2e7, .. LowRange.CalPoints], v = new double[f.Length]; c.SetTrigger(new()); c.Forget("LEV:MAX"); c.SetOutput(output, 0); c.SetInput(input, 0, RxAttenuation.LowNoise); c.Modulate(new GeneratorSettings { Modulation = Modulation.Off });
        var q = c.Info.Connectors.Find(k => k.IsInput && k.Name == input); double least = input == "RF1" ? -20 : input == "RF2" ? -30 : -50, most = q?.Hi ?? 33, level = Math.Min(most, Math.Max(least, g + 5)); try
        {
            for (int i = 0; i < f.Length; i++)
            {
                stop.ThrowIfCancellationRequested(); c.Generator(f[i], g); if (i == 0) { c.Output(true); c.Q("*OPC?"); Thread.Sleep(300); } else Thread.Sleep(30);
                for (int r = 0; r < 12; r++) { c.SetLevel(level, false); c.Input(); v[i] = c.Power(f[i], f[i] < 3e5 ? 1e3 : 1e4); if (!(double.IsNaN(v[i]) || v[i] > level + 1) || level >= most) break; level = Math.Min(most, level + 5); }
                if (i == 0) { c.Output(false); double none = c.Power(f[0], 1e4); c.Output(true); c.Q("*OPC?"); Thread.Sleep(300); if (!(v[0] > none + 40) || !inside && !(v[0] > g - 20)) throw new CmuException(inside ? $"The signal does not come from {output} OUT to {input} IN inside the unit ({v[0]:0.0} dBm)." : $"There is no signal at {input}: is the cable between {output} and {input}?"); }
                double sum = v[i]; for (int r = 1; r < 4; r++) sum += c.Power(f[i], f[i] < 3e5 ? 1e3 : 1e4); v[i] = sum / 4 + LowRange.BuiltIn(input, f[i], f[i], level) + LowRange.Weak(f[i]) - (inside ? LowRange.Inside(input, f[i]) : 0); progress?.Invoke((i + 1.0) / f.Length);
            }
        }
        finally { c.Output(false); }
        double[] db = [.. v.Skip(1).Select(x => Math.Round(v[0] - x, 2))]; int bad = Array.FindIndex(db, x => !(Math.Abs(x) < 6)); if (bad >= 0) throw new CmuException($"{(double.IsNaN(db[bad]) ? "No level" : $"A difference of {Math.Abs(db[bad]):0.0} dB")} at {LowRange.CalPoints[bad] / 1e6:0.###} MHz: that is not the receiver. Is something connected that should not be there?"); return new([.. LowRange.CalPoints], db);
    }
    /// <summary>The level settings that the automatic level can choose for a spectrum, from below.</summary>
    public double[] SpectrumLevels(MeasureSetup s)
    {
        var (lo, hi) = Range(s.Input, true); lo = LowestLevel(lo, s.Sweep.UsedRbw); var l = new List<double> { lo }; for (double v = 5 * Math.Floor(lo / 5) + 5; v < hi; v += 5) if (v > lo + .01) l.Add(v); if (hi > l[^1] + .01) l.Add(hi); return [.. l];
    }
}
