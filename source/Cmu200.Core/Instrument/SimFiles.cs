// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Text;
using System.Text.RegularExpressions;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>The clock and the hard disk of the simulated unit, and its serial interface.</summary>
public sealed partial class SimCmu
{
    /// <summary>How much the clock of the simulated unit is ahead of the computer.</summary>
    public TimeSpan ClockOff { get; set; } = TimeSpan.FromMinutes(14); private DateTime Clock => DateTime.Now + ClockOff;
    private string _dir = @"\USERDATA\SAVE"; private readonly HashSet<string> _folders = new(StringComparer.OrdinalIgnoreCase) { "", @"\LOG", @"\USERDATA", @"\USERDATA\PRINT", @"\USERDATA\SAVE", @"\USERDATA\REMOTE", @"\INSTALL" };
    /// <summary>The files of the simulated unit with their whole names.</summary>
    public Dictionary<string, (byte[] Data, DateTime Time)> Files { get; } = new(StringComparer.OrdinalIgnoreCase) { [@"\USERDATA\PRINT\PRINT00.WMF"] = ([.. Enumerable.Range(0, 5000).Select(i => (byte)(i * 7))], new(2026, 1, 5, 14, 2, 10)), [@"\USERDATA\PRINT\PRINT01.WMF"] = (new byte[48213], new(2026, 1, 5, 14, 6, 44)), [@"\USERDATA\SAVE\DATA00.SAV"] = (Encoding.ASCII.GetBytes("settings\r\nof the simulated unit\r\n"), new(2026, 2, 1, 9, 30, 0)), [@"\LOG\VERSION.LOG"] = (Encoding.ASCII.GetBytes("V5.21\r\n"), new(2026, 2, 1, 9, 0, 0)) };
    private static string? Name(string arg) { var m = Regex.Match(arg, "\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : null; }
    private string Whole(string name) => name.StartsWith('\\') ? name.TrimEnd('\\') : _dir + "\\" + name;
    private string? Disk(string h, bool ask, string arg)
    {
        string? Bad(string e) { _errors.Enqueue(e); return null; } string? name = Name(arg); string all = name == null ? "" : Whole(name); switch (h)
        {
            case "SYST:TIME:DATE": { var c = Clock; if (ask) return $"{c.Year},{c.Month},{c.Day}"; var v = arg.Split(',').Select(int.Parse).ToArray(); ClockOff += new DateTime(v[0], v[1], v[2]) - c.Date; return null; }
            case "SYST:TIME:TIME": { var c = Clock; if (ask) return $"{c.Hour},{c.Minute},{c.Second}"; var v = arg.Split(',').Select(int.Parse).ToArray(); ClockOff += new TimeSpan(v[0], v[1], v[2]) - c.TimeOfDay; return null; }
            case "MMEM:DIR": return $"INT,\"{_dir}\""; case "MMEM:CDIR": all = all.TrimEnd('\\'); if (!_folders.Contains(all)) return Bad("-250,\"Mass storage error\""); _dir = all; return null;
            case "MMEM:SCAN": { string In(string p) => p.StartsWith(_dir + "\\", StringComparison.OrdinalIgnoreCase) && p.LastIndexOf('\\') == _dir.Length ? p[(_dir.Length + 1)..] : ""; var d = _folders.Select(In).Where(s => s.Length > 0).Prepend("..").Select(s => ",\"" + s + "\""); var f = Files.Keys.Select(In).Where(s => s.Length > 0).Select(s => ",\"" + s + "\"").ToList(); return "INT,D" + string.Concat(d) + (f.Count > 0 ? ",F" + string.Concat(f) : ""); }
            case "MMEM:INFO": { if (!Files.TryGetValue(all, out var f)) return Bad("-256,\"File name not found\""); var t = f.Time; return $"{t.Year},{t.Month},{t.Day},{t.Hour},{t.Minute},{t.Second},{f.Data.Length},\"\",\"\""; }
            case "MMEM:DATA": { if (!Files.TryGetValue(all, out var f)) return Bad("-256,\"File name not found\""); string n = f.Data.Length.ToString(Inv); _bin = [.. Encoding.ASCII.GetBytes($"#{n.Length}{n}"), .. f.Data, 10]; return null; }
            case "MMEM:DEL": return Files.Remove(all) ? null : Bad("-256,\"File name not found\""); case "MMEM:MKD": return _folders.Add(all) ? null : Bad("-250,\"Mass storage error\""); case "MMEM:RMD": return !Files.Keys.Any(k => k.StartsWith(all + "\\", StringComparison.OrdinalIgnoreCase)) && _folders.Remove(all) ? null : Bad("-250,\"Mass storage error\"");
            default: return Bad("-113,\"Undefined header\"");
        }
    }
    /// <summary>MMEM:DATA "name",#ndddd… with the bytes of a file.</summary>
    internal void Store(byte[] line)
    {
        int p = Array.IndexOf(line, (byte)'#'); string? name = p < 0 ? null : Name(Encoding.Latin1.GetString(line, 0, p)); if (name == null) { _errors.Enqueue("-160,\"Block data error\""); return; } int nd = line[p + 1] - '0', n = int.Parse(Encoding.ASCII.GetString(line, p + 2, nd), Inv); if (line.Length < p + 2 + nd + n) { _errors.Enqueue("-161,\"Invalid block data\""); return; } Files[Whole(name)] = (line[(p + 2 + nd)..(p + 2 + nd + n)], Clock);
    }
}

/// <summary>The serial interface of the simulated unit: the same line of characters as at COM 1, also in its speed.</summary>
public sealed class SimLine(SimCmu unit, int baud) : ISerialLine
{
    private readonly List<byte> _line = []; private readonly Queue<byte> _out = []; private int _block = -1, _sec; private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew(); private double _free;
    /// <summary>As slow as the real line; off for tests.</summary>
    public bool RealTime { get; set; } /// <summary>All bytes that were sent and received.</summary>
    public long Bytes { get; private set; }
    public string Name => "COM1"; public void Open() { } public void Dispose() { } public void Discard() => _out.Clear();
    public void Write(byte[] data)
    {
        if (unit.Broken || baud != unit.Baud) return; Bytes += data.Length; foreach (byte b in data)
        {
            // a line feed inside a block of data does not end the command
            _line.Add(b); if (_block > 0) { _block--; continue; } if (_block < 0 && b is >= (byte)'0' and <= (byte)'9') { int p = _line.IndexOf((byte)'#'); if (p > 0 && _line.Count > p + 2 && _line.Count == p + 2 + _line[p + 1] - '0') { _block = int.Parse(Encoding.ASCII.GetString([.. _line[(p + 2)..]])); continue; } } if (b != '\n') continue;
            byte[] l = [.. _line[..^1]]; bool data1 = _block == 0; _line.Clear(); _block = -1; if (l.Length == 0) continue; int s = Array.IndexOf(l, (byte)';'); if (s is > 0 and < 3 && int.TryParse(Encoding.ASCII.GetString(l, 0, s), out int sec)) { _sec = sec; l = l[(s + 1)..]; } if (data1) unit.Store(l); else if (unit.Do(_sec, Encoding.Latin1.GetString(l)) is { } a) foreach (byte x in a) _out.Enqueue(x);
        }
    }
    public int Read(byte[] buffer, int timeoutMs)
    {
        int n = Math.Min(Math.Min(buffer.Length, 512), _out.Count); for (int i = 0; i < n; i++) buffer[i] = _out.Dequeue(); Bytes += n; if (RealTime && n > 0) { double now = _clock.Elapsed.TotalSeconds; _free = Math.Max(_free, now) + n * 10.0 / baud; Thread.Sleep((int)Math.Max(0, 1000 * (_free - now))); } return n;
    }
}
