// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Cmu200.Core.Comm;
using Cmu200.Core.Instrument;

namespace Cmu200.Core.Measure;

public enum LinkState { Off, Connecting, On, Lost }

/// <summary>
/// The only thread that talks to the unit. Single jobs (settings, calibrations, wizards) go first; between them the running measurement is repeated. When the connection breaks it is made again by itself.
/// </summary>
public sealed class Engine : IDisposable
{
    private readonly BlockingCollection<Action> _jobs = []; private readonly Thread _thread; private Cmu? _c; private Meters? _m; private volatile Action<Meters, CancellationToken>? _loop; private CancellationTokenSource _stopLoop = new(); private int _fails; private long _next; private Dictionary<string, string>? _found; private GpibConnection? _with; private volatile bool _end;
    public LinkState State { get; private set; } public CmuInfo? Info => _c?.Info; public bool IsSimulator => _c?.IsSimulator == true; public bool Busy { get; private set; } public bool Looping => _loop != null;
    /// <summary>All events come from the measuring thread.</summary>
    public event Action? Changed; public event Action<string, bool>? Failed; /// <summary>The measurement stopped because of an error.</summary>
    public event Action<string>? Stopped; /// <summary>The connection was made again.</summary>
    public event Action? Reconnected;
    /// <summary>The settings of the unit when the connection was made.</summary>
    public IReadOnlyDictionary<string, string>? Found => _found;
    public Engine() { _thread = new Thread(Work) { IsBackground = true, Name = "CMU 200", Priority = ThreadPriority.AboveNormal /* it mostly waits, and a finished sweep must be fetched within 12 ms */ }; _thread.Start(); }
    private void Set(LinkState s) { if (State == s) return; State = s; Changed?.Invoke(); }

    private void Work()
    {
        while (!_end || _jobs.Count > 0)
        {
            if (_loop == null && State == LinkState.On && _c is { Sweeping: true } still) try { still.EndSweeps(); } catch (Exception e) when (e is CmuException or GpibException) { Handle(e); }
            Action? job; int wait = _loop != null && State == LinkState.On && Environment.TickCount64 >= _next ? 0 : State == LinkState.Lost || _loop != null ? 100 : 1000;
            try { if (!_jobs.TryTake(out job, wait)) job = null; } catch (InvalidOperationException) { break; }
            if (job != null) { Busy = true; try { job(); } finally { Busy = false; } continue; }
            if (State == LinkState.Lost && Environment.TickCount64 > _next && _with != null) { _next = Environment.TickCount64 + 5000; try { var c = new Cmu(_with); c.Connect(); var m = new Meters(c); m.ReadRanges(); (_c, _m) = (c, m); _fails = 0; Set(LinkState.On); Reconnected?.Invoke(); } catch (Exception e) when (e is CmuException or GpibException) { } continue; }
            var loop = _loop; if (loop == null || State != LinkState.On || _m == null || Environment.TickCount64 < _next) continue;
            var now = _m; now.Waiting = () => _jobs.Count > 0; try { loop(now, _stopLoop.Token); _fails = 0; }
            catch (OperationCanceledException) { }
            catch (Exception e) when (e is CmuException or GpibException) { Handle(e); if (State == LinkState.On) { if (++_fails >= 4) { _loop = null; Stopped?.Invoke(e.Message); } else { _next = Environment.TickCount64 + 700; try { _c?.Error(); _c?.Forget(); } catch (Exception x) when (x is CmuException or GpibException) { Handle(x); } } } }
            catch (Exception e) { _loop = null; Stopped?.Invoke(e.GetType().Name + ": " + e.Message); }
            finally { now.Waiting = null; }
        }
    }
    private void Handle(Exception e) { bool lost = e is GpibException or CmuException { Lost: true }; if (lost && State == LinkState.On) { _next = Environment.TickCount64 + 3000; try { _c?.Dispose(); } catch (Exception) { } (_c, _m) = (null, null); Set(LinkState.Lost); } Failed?.Invoke(e.Message, lost); }

    /// <summary>One job on the measuring thread; the running measurement continues after it.</summary>
    public Task<T> Run<T>(Func<Meters, T> job)
    {
        var t = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously); if (_end || State != LinkState.On) { t.SetException(new CmuException("The CMU 200 is not connected.")); return t.Task; }
        _jobs.Add(() => { if (_m == null) { t.TrySetException(new CmuException("The CMU 200 is not connected.")); return; } try { t.TrySetResult(job(_m)); } catch (OperationCanceledException) { t.TrySetCanceled(); } catch (Exception e) { if (e is CmuException { Lost: true } or GpibException) Handle(e); else if (e is CmuException) try { _c?.Error(); _c?.Forget(); } catch (Exception x) when (x is CmuException or GpibException) { Handle(x); } t.TrySetException(e); } }); return t.Task;
    }
    public Task Run(Action<Meters> job) => Run(m => { job(m); return true; });
    /// <summary>The measurement that is repeated all the time; null = none.</summary>
    public void Loop(Action<Meters, CancellationToken>? step) { var old = _stopLoop; _stopLoop = new(); _fails = 0; _loop = step; old.Cancel(); if (_jobs.Count == 0 && !_end) _jobs.Add(() => { if (_loop == null) try { _c?.Abort(); } catch (CmuException e) { Handle(e); } }); }
    /// <summary>Stops the present step of the measurement, for example a long sweep whose settings have changed.</summary>
    public void Interrupt() { var old = _stopLoop; _stopLoop = new(); old.Cancel(); }

    public Task<CmuInfo> Connect(GpibConnection with)
    {
        var t = new TaskCompletionSource<CmuInfo>(TaskCreationOptions.RunContinuationsAsynchronously); _jobs.Add(() =>
        {
            Close(); Set(LinkState.Connecting); try { var c = new Cmu(with); c.Connect(); var m = new Meters(c); _found = c.Snapshot(); m.ReadRanges(); (_c, _m, _with) = (c, m, with); _fails = 0; Set(LinkState.On); t.TrySetResult(c.Info); }
            catch (Exception e) { Set(LinkState.Off); t.TrySetException(e is GpibException ? new CmuException(e.Message, true, e) : e); }
        }); return t.Task;
    }
    /// <summary>Ends the connection. The unit keeps its settings; only its screen is always switched on: the unit does not do that by itself.</summary>
    private void Close(Action<Meters>? last = null) { _loop = null; if (_c == null) { Set(LinkState.Off); return; } void Try(Action a) { try { a(); } catch (Exception e) when (e is CmuException or GpibException) { } } if (last != null && _m is { } m) Try(() => last(m)); Bright(_c); Try(_c.Leave); _c.Dispose(); (_c, _m) = (null, null); Set(LinkState.Off); }
    private static void Bright(Cmu c) { for (int i = 0; i < 3; i++) try { c.ShowDisplay(true); if (c.DisplayIsOn) return; } catch (Exception e) when (e is CmuException or GpibException) { } }
    /// <summary>Stops the measurement and ends the connection; the unit stays as it is, with its generators on or off. <paramref name="last"/> is the last thing that is done, for example to take the generator back from a sweep to its own frequency.</summary>
    public Task Disconnect(Action<Meters>? last = null) { var t = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); _stopLoop.Cancel(); _loop = null; var with = State == LinkState.Lost ? _with : null; _with = null; if (_m is { } m) m.Ending = true; _jobs.Add(() =>
        {
            // the connection was lost: one more try, because the screen may be dark
            if (_c == null && with != null) try { using var c = new Cmu(with); c.Connect(); Bright(c); c.Leave(); } catch (Exception e) when (e is CmuException or GpibException) { }
            Close(last); t.TrySetResult();
        }); return t.Task; }
    public void Dispose() { if (_end) return; if (_m is { } m) { m.Ending = true; _stopLoop.Cancel(); try { _jobs.Add(() => Close()); } catch (InvalidOperationException) { } } _end = true; _jobs.CompleteAdding(); _thread.Join(5000); }
}
