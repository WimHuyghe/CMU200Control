// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace Cmu200.App.Infrastructure;

public enum LogLevel { Info, Warning, Error, Bus }

public sealed record LogEntry(DateTime Time, LogLevel Level, string Message)
{
    public string TimeText => Time.ToString("HH:mm:ss.fff");
    public string LevelText => Level switch { LogLevel.Bus => "BUS", LogLevel.Warning => "WARN", LogLevel.Error => "ERROR", _ => "INFO" };
}

/// <summary>
/// Application log: kept in memory for the log window and appended to logs\yyyy-MM-dd.log next to the executable.
/// </summary>
public static class Log
{
    private const int MaxEntries = 2000;
    private static readonly object FileLock = new();

    public static ObservableCollection<LogEntry> Entries { get; } = new();

    /// <summary>Also write every command and answer of the instrument (application setting).</summary>
    public static bool LogBus { get; set; }

    public static void Info(string message) => Add(LogLevel.Info, message);
    public static void Warn(string message) => Add(LogLevel.Warning, message);
    public static void Error(string message) => Add(LogLevel.Error, message);
    public static void Bus(string message) { if (LogBus) Add(LogLevel.Bus, message); }

    private static readonly System.Collections.Concurrent.ConcurrentQueue<LogEntry> Pending = new();
    private static Timer? _flushTimer;
    private static int _flushing;

    /// <summary>
    /// Queues the entry; a timer writes the queue to the file and the log window every 200 ms. Writing each line at once (open, append, close
    /// the file and update the window) cost several ms per line and slowed the acquisition down when the bus traffic was logged.
    /// </summary>
    private static void Add(LogLevel level, string message)
    {
        Pending.Enqueue(new LogEntry(DateTime.Now, level, message));
        _flushTimer ??= new Timer(_ => Flush(), null, 200, 200);
        if (level == LogLevel.Error) Flush();
    }

    /// <summary>Writes the queued entries (also called at exit).</summary>
    public static void Flush()
    {
        if (Interlocked.Exchange(ref _flushing, 1) == 1) return;
        try
        {
            if (Pending.IsEmpty) return;
            var batch = new List<LogEntry>();
            while (Pending.TryDequeue(out var e)) batch.Add(e);
            try
            {
                lock (FileLock)
                    foreach (var g in batch.GroupBy(e => e.Time.Date))
                        File.AppendAllText(Path.Combine(AppPaths.LogDir, $"{g.Key:yyyy-MM-dd}.log"),
                            string.Concat(g.Select(e => $"{e.Time:HH:mm:ss.fff}  {e.LevelText,-5}  {e.Message}{Environment.NewLine}")));
            }
            catch { /* a read-only folder must not stop the application */ }
            var app = Application.Current;
            if (app == null) return;
            app.Dispatcher.BeginInvoke(() =>
            {
                foreach (var e in batch) Entries.Add(e);
                while (Entries.Count > MaxEntries) Entries.RemoveAt(0);
            });
        }
        finally { Interlocked.Exchange(ref _flushing, 0); }
    }

    public static void Crash(Exception ex)
    {
        try { File.AppendAllText(Path.Combine(AppPaths.LogDir, "error.log"), $"{DateTime.Now:O}\n{ex}\n\n"); } catch { }
    }
}
