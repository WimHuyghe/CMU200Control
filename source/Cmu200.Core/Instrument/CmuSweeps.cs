// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT
using System.Diagnostics;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>
/// Sweeps one after the other with the same settings. The unit goes on sweeping while it sends the last one, so a spectrum takes only the time of a sweep: 71 ms instead of 90 ms with a command for each (measured, up to 14.1 per second).
/// The unit has no answer that waits for the end of a sweep, and it writes the next sweep over the last one. But it counts its sweeps, and it only starts to write about 18 ms after it told the new number: a sweep that is fetched before that is complete.
/// </summary>
public sealed partial class Cmu
{
    /// <summary>The shortest time from sweep to sweep that the unit can do, in seconds.</summary>
    public const double ShortestSweep = .0705;
    /// <summary>Time from sweep to sweep in seconds when the unit goes on by itself, measured on a real unit.</summary>
    public static double RunTime(double span, double rbw) => Math.Max(ShortestSweep, .02 + 3 / rbw + 3.05 * span / (rbw * rbw));
    /// <summary>Only one sweep of less than a second is worth it: a longer one hardly gets faster, and when the program is busy at its end it would be lost.</summary>
    public static bool CanRun(double span, double rbw, int parts) => parts == 1 && RunTime(span, rbw) < 1;
    /// <summary>Time from spectrum to spectrum in seconds while the measurement runs.</summary>
    public static double UsualTime(double span, double rbw, int parts) => CanRun(span, rbw, parts) ? RunTime(span, rbw) : SpectrumTime(span, rbw, parts);
    /// <summary>
    /// A sweep is only fetched when its end was seen: the question for the number came less than this many ms after the last answer, which still had the old number. At the end of a sweep the unit answers about 20 ms later than usual.
    /// </summary>
    private const double Asked = 8, Answered = 40; /// <summary>The unit counts up to 10000 sweeps; it starts again before that.</summary>
    private const int MostCounted = 9000;
    private string _row = ""; private int _seen; private double _heard, _endAt, _each;
    /// <summary>The unit is sweeping by itself.</summary>
    public bool Sweeping => _row.Length > 0;
    /// <summary>Sweeps that came too late to be fetched, for the self test.</summary>
    public int Missed { get; private set; }
    private static double Ms => Stopwatch.GetTimestamp() * 1e3 / Stopwatch.Frequency;

    /// <summary>These questions do not change anything for a sweep; before every other command to the function group the unit stops sweeping, so a sweep never has two settings.</summary>
    private static bool Harmless(string cmd) => cmd is "FETC:SPEC:STAT?" or "FETC:ARR:SPEC:CURR?" or "STAT:OPER:SYMB:EVEN?" or "SYST:ERR?";
    private void BeforeCommand(IGpibDevice d, string cmd) { if (_row.Length > 0 && d != _base && !Harmless(cmd)) EndSweeps(); }
    /// <summary>Stops the sweeps; nothing happens when the unit is not sweeping.</summary>
    public void EndSweeps() { if (_row.Length == 0) return; _row = ""; if (_rf != null) W("ABOR:SPEC"); }

    /// <summary>The next complete sweep. The first one starts the unit, or one with other settings.</summary>
    /// <param name="busy">Gets the seconds since the start of this sweep, about ten times per second; ends the waiting when it throws. The unit goes on sweeping then.</param>
    public double[] NextSweep(double start, double stop, double rbw, Detector d, Action<double> busy)
    {
        string row = $"{N(start)} {N(stop)} {N(rbw)} {d}"; bool ready = false; try
        {
            if (_row != row || _seen >= MostCounted)
            {
                EndSweeps(); Tune(start, stop, rbw, d); Put("CONF:SPEC:CONT:REP", "CONT,NONE,NONE"); Put("CONF:SPEC:CONT", "ARR,1"); W("INIT:SPEC"); (_row, _seen, _each) = (row, 0, 800 * RunTime(stop - start, rbw)); _heard = _endAt = Ms;
            }
            double span = stop - start, most = 20 + 3 * SweepTime(span, rbw), from = Ms, told = from; _quiet = true; while (true)
            {
                // sleeping saves hundreds of questions per second; a sleep takes up to 16 ms, so it ends well before the sweep
                while (_endAt + _each - Ms is var left && left > 42) { Thread.Sleep(left > 150 ? 50 : 1); if (Ms - told > 90) { told = Ms; busy((Ms - _endAt) / 1e3); } }
                double at = Ms, quiet = at - _heard; int n = Counted(Q("FETC:SPEC:STAT?")); double answer = _heard = Ms; if (n != _seen)
                {
                    // when the program did not ask for a while, the end can be long ago and the unit may be writing the next sweep already
                    bool fresh = n == _seen + 1 && quiet < Asked && answer - at < Answered; if (!fresh) { Missed++; _each *= .8; /* never late again and again: look earlier next time */ } else if (n == _seen + 1 && _seen > 0) _each = Math.Min(answer - _endAt, 1.05 * _each + 1); (_seen, _endAt) = (n, answer); if (fresh) break;
                }
                if (at - from > 1000 * most) { _quiet = false; throw new CmuException($"The sweep did not end after {most:0} s."); } if (at - told > 90) { told = at; busy((at - _endAt) / 1e3); }
            }
            _quiet = false; var y = Numbers(Q("FETC:ARR:SPEC:CURR?", 6000)); if (y.Length < 100) { Check("Spectrum"); throw new CmuException("The unit gave no spectrum."); } ready = true; return y;
        }
        catch (OperationCanceledException) { ready = true; throw; }
        finally { _quiet = false; if (!ready) try { EndSweeps(); } catch (Exception e) when (e is CmuException or GpibException) { } }
    }
    /// <summary>The number of finished sweeps from the state of the measurement, for example "RUN,NONE,17".</summary>
    private int Counted(string s) { if (s.StartsWith("RUN") && int.TryParse(s.AsSpan(s.LastIndexOf(',') + 1), out int n)) return n; _quiet = false; Check("Spectrum"); throw new CmuException("The unit stopped the sweep: " + s); }
}
