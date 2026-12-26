// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Cmu200.Core.Comm;

namespace Cmu200.Core.Instrument;

/// <summary>A file or a folder on the hard disk of the unit; the size is -1 when it is not known yet.</summary>
public sealed record UnitFile(string Name, bool IsFolder, long Size = -1, DateTime? Time = null);

/// <summary>The clock and the hard disk of the unit; both belong to the base system.</summary>
public sealed partial class Cmu
{
    // ------------------------------------------------------------------ clock
    /// <summary>Date and time of the clock in the unit.</summary>
    public DateTime Now()
    {
        for (int i = 0; ; i++)
        {
            // the date is read before and after the time: at midnight they could belong to two days
            var d = Numbers(QB("SYST:TIME:DATE?")); var t = Numbers(QB("SYST:TIME:TIME?")); if (d.Length < 3 || t.Length < 3 || double.IsNaN(d[0] + t[0])) throw new CmuException("The unit did not tell the time of its clock."); if (i == 0 && t[0] == 23 && QB("SYST:TIME:DATE?") is { } later && Numbers(later)[2] != d[2]) continue;
            try { return new DateTime((int)d[0], (int)d[1], (int)d[2], (int)t[0], (int)t[1], (int)t[2]); } catch (ArgumentOutOfRangeException) { throw new CmuException("The clock of the unit has no valid date."); }
        }
    }
    /// <summary>
    /// Gives the clock of the unit the time of the computer: it is sent at the beginning of a second, because the unit only takes whole seconds. The result is what the unit then says, and how much later than the
    /// computer that is, in seconds.
    /// </summary>
    public (DateTime Unit, double Off) SetClock(Func<DateTime>? now = null)
    {
        now ??= () => DateTime.Now; CleanB(); var t = now(); if (!IsSimulator) { Thread.Sleep(1000 - t.Millisecond); t = now(); } if (t is { Hour: 23, Minute: 59, Second: > 55 }) { Thread.Sleep(6000); t = now(); }
        WB($"SYST:TIME:DATE {t.Year},{t.Month},{t.Day}"); t = now(); WB($"SYST:TIME:TIME {t.Hour},{t.Minute},{t.Second}"); CheckB("Clock"); var u = Now(); return (u, Math.Round((u - now()).TotalSeconds));
    }
    private void CleanB() { for (int i = 0; i < 20 && !QB("SYST:ERR?").StartsWith('0'); i++) { } }
    private void CheckB(string what) { string e = QB("SYST:ERR?"); if (e.StartsWith('0')) return; CleanB(); throw new CmuException($"{what}: {Explain(e)}"); }

    // ------------------------------------------------------------------ hard disk
    /// <summary>The folders in which the unit keeps what the user made: print files (screenshots), stored settings.</summary>
    public const string PrintFolder = @"\USERDATA\PRINT", SaveFolder = @"\USERDATA\SAVE";
    /// <summary>The disk of the unit knows only names of 8 letters with an extension of 3.</summary>
    public static bool GoodName(string s) => Regex.IsMatch(s, @"^[A-Za-z0-9_\-~!#$%&'()@^`{}]{1,8}(\.[A-Za-z0-9_\-~!#$%&'()@^`{}]{1,3})?$");
    /// <summary>A name of a file of the computer as the unit can store it.</summary>
    public static string ShortName(string name)
    {
        static string C(string s) => Regex.Replace(s, @"[^A-Za-z0-9_\-]", ""); int dot = name.LastIndexOf('.'); string a = C(dot > 0 ? name[..dot] : name), b = C(dot > 0 ? name[(dot + 1)..] : ""); if (a.Length == 0) a = "FILE"; if (a.Length > 8) a = a[..8]; if (b.Length > 3) b = b[..3]; return (b.Length > 0 ? a + "." + b : a).ToUpperInvariant();
    }
    private static string Q8(string s) => s.Contains('"') ? throw new CmuException("A name on the unit cannot contain quotation marks.") : "\"" + s + "\"";
    /// <summary>The folder that the unit works in now.</summary>
    public string Folder() { var m = Regex.Match(QB("MMEM:DIR?", 15000), "\"([^\"]*)\""); return m.Success && m.Groups[1].Value.Length > 0 ? m.Groups[1].Value : @"\"; }
    public void OpenFolder(string path) { CleanB(); WB($"MMEM:CDIR {Q8(path)},INT"); CheckB("Folder " + path); }
    /// <summary>Works in a folder and then goes back to the folder that the unit had open: its own menus use that one.</summary>
    public T InFolder<T>(string path, Func<Cmu, T> job) { string was = Folder(); OpenFolder(path); try { return job(this); } finally { try { OpenFolder(was); } catch (CmuException) { } } }
    /// <summary>What is in the folder that is open: first the folders, then the files, without their sizes.</summary>
    public List<UnitFile> List() => Parse(QB("MMEM:SCAN?", 30000));
    /// <summary>The answer is INT,D,"folder",…,F,"file",…; without folders or files the part is missing.</summary>
    public static List<UnitFile> Parse(string answer)
    {
        var l = new List<UnitFile>(); bool folder = false; foreach (Match m in Regex.Matches(answer, "\"([^\"]*)\"|[^,\"]+")) { if (!m.Groups[1].Success) { string s = m.Value.Trim(); if (s == "D") folder = true; else if (s == "F") folder = false; } else if (m.Groups[1].Value is { Length: > 0 } n && n is not ("." or "..")) l.Add(new(n, folder)); }
        return [.. l.Where(f => f.IsFolder).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase), .. l.Where(f => !f.IsFolder).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)];
    }
    /// <summary>Size and date of a file in the folder that is open.</summary>
    public UnitFile Describe(string name)
    {
        var v = Numbers(QB($"MMEM:INFO? {Q8(name)}", 15000).Split('"')[0].TrimEnd(',')); if (v.Length < 7 || double.IsNaN(v[6])) { CleanB(); return new(name, false); } DateTime? t = null; try { t = new DateTime((int)v[0], (int)v[1], (int)v[2], (int)v[3], (int)v[4], (int)v[5]); } catch (ArgumentOutOfRangeException) { } return new(name, false, (long)v[6], t);
    }
    /// <summary>The bytes of a file in the folder that is open.</summary>
    public byte[] ReadFile(string name)
    {
        if (!_adapter.Binary) throw new CmuException("Files cannot be copied through this interface: it cannot carry binary data. Use VISA, NI-488.2 or RS-232."); CleanB(); Send(_base, $"MMEM:DATA? {Q8(name)}"); _base!.TimeoutMs = 60000; byte[] b;
        try { b = _base.ReadBytes(); } catch (GpibException e) { if (!e.IsTimeout) throw new CmuException("The connection with the CMU 200 is broken: " + e.Message, true, e); try { _base.DeviceClear(); } catch (GpibException x) { throw new CmuException("The CMU 200 does not answer any more.", true, x); } CheckB(name); throw new CmuException($"The unit did not send {name}."); }
        Log($"← {b.Length} bytes"); if (b.Length < 2 || b[0] != '#' || b[1] is < (byte)'1' or > (byte)'9') { CheckB(name); throw new CmuException($"The unit did not send {name}."); } int nd = b[1] - '0', len = int.Parse(Encoding.ASCII.GetString(b, 2, nd), Inv); if (b.Length < 2 + nd + len) throw new CmuException($"{name} did not arrive completely: {b.Length - 2 - nd} of {len} bytes."); return b[(2 + nd)..(2 + nd + len)];
    }
    /// <summary>Writes a file in the folder that is open; a file with the same name is replaced.</summary>
    public void WriteFile(string name, byte[] data)
    {
        if (!GoodName(name)) throw new CmuException($"{name}: the disk of the unit only takes names of at most 8 letters and digits, with an extension of 3."); CleanB(); string n = data.Length.ToString(Inv); Log($"→ 0;MMEM:DATA {Q8(name)},#{n.Length}{n}… ({n} bytes)");
        try { _base!.WriteBytes([.. Encoding.ASCII.GetBytes($"MMEM:DATA {Q8(name)},#{n.Length}{n}"), .. data]); } catch (GpibException e) { throw new CmuException($"The CMU 200 does not accept the file: {e.Message}", true, e); }
        QB("*OPC?", 60000); CheckB(name);
    }
    public void MakeFolder(string name) { if (!GoodName(name)) throw new CmuException($"{name}: the disk of the unit only takes names of at most 8 letters and digits, with an extension of 3."); CleanB(); WB($"MMEM:MKD {Q8(name)},INT"); CheckB(name); }
    public void DeleteFile(string name) { CleanB(); WB($"MMEM:DEL {Q8(name)},INT"); CheckB(name); }
    public void DeleteFolder(string name) { CleanB(); WB($"MMEM:RMD {Q8(name)},INT"); CheckB(name); }
}
