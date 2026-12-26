// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;
using System.Text;

namespace Cmu200.Core.Comm;

/// <summary>National Instruments NI-488.2 (gpib-32.dll), loaded at run time.</summary>
public sealed class Ni488Adapter : IGpibAdapter
{
    private readonly int _board;
    private int _boardUd = -1;
    private readonly List<Ni488Device> _devices = new();

    public Ni488Adapter(int board) => _board = board;
    public string Name => $"NI-488.2 GPIB{_board}";
    public bool IsSimulator => false;

    public void Open()
    {
        Ni.Load();
        _boardUd = Ni.ibfind($"GPIB{_board}");
        if (_boardUd < 0) throw new GpibException($"NI-488.2 interface GPIB{_board} not found (configure it in NI MAX).");
    }

    public IGpibDevice OpenDevice(int address, int secondary = -1)
    {
        if (_boardUd < 0) Open();
        var d = new Ni488Device(_board, address, secondary);
        _devices.Add(d);
        return d;
    }

    public IReadOnlyList<int> FindListeners()
    {
        if (_boardUd < 0) Open();
        var list = new List<int>();
        var addrs = new short[32];
        var found = new short[32];
        for (short i = 0; i < 31; i++) addrs[i] = i;
        addrs[31] = -1;                               // NOADDR terminator
        Ni.FindLstn(_board, addrs, found, 31);
        for (int i = 0; i < Ni.ThreadIbcnt() && i < 31; i++) list.Add(found[i]);
        return list;
    }

    public string InterfaceClear()
    {
        if (_boardUd < 0) Open();
        int a = Ni.ibsic(_boardUd), b = Ni.ibsre(_boardUd, 1);
        return $"IFC {(a >= 0 ? "ok" : "failed")}, REN {(b >= 0 ? "ok" : "failed")}";
    }

    public void Dispose()
    {
        foreach (var d in _devices) d.Dispose();
        _devices.Clear();
    }

    private sealed class Ni488Device : IGpibDevice, IDisposable
    {
        private int _ud;
        private int _timeout = 5000;
        private readonly int _board;
        public int Address { get; }
        public int Secondary { get; }

        public Ni488Device(int board, int address, int secondary)
        {
            _board = board; Address = address; Secondary = secondary;
            _ud = Ni.ibdev(board, address, secondary < 0 ? 0 : 0x60 + secondary, Tmo(_timeout), 1, 0);
            if (_ud < 0) throw new GpibException($"NI-488.2: device at address {address} could not be opened.");
        }

        public int TimeoutMs { get => _timeout; set { _timeout = value; Ni.ibtmo(_ud, Tmo(value)); } }

        private static int Tmo(int ms)
        {
            int[] limits = { 0, 0, 0, 0, 0, 1, 3, 10, 30, 100, 300, 1000, 3000, 10000, 30000, 100000, 300000, 1000000 };
            for (int i = 5; i < limits.Length; i++) if (ms <= limits[i]) return i;
            return 17;
        }

        private static void Check(int sta, string what)
        {
            if ((sta & 0x8000) != 0)
            {
                bool tmo = (sta & 0x4000) != 0;
                throw new GpibException(tmo ? $"Timeout while waiting for the instrument ({what})." : $"NI-488.2 error {Ni.ThreadIberr()} during {what}.", tmo);
            }
        }

        public void Write(string data) => WriteBytes(Encoding.ASCII.GetBytes(data));

        public void WriteBytes(byte[] b)
        {
            Check(Ni.ibwrt(_ud, b, b.Length), "write");
        }

        public string Read() => Encoding.Latin1.GetString(ReadBytes()).Trim('\r', '\n', ' ', '\0');

        public byte[] ReadBytes()
        {
            var buf = new byte[256 * 1024];
            using var ms = new System.IO.MemoryStream();
            while (true)
            {
                int sta = Ni.ibrd(_ud, buf, buf.Length);
                Check(sta, "read");
                ms.Write(buf, 0, Ni.ThreadIbcnt());
                if ((sta & 0x2000) != 0 || Ni.ThreadIbcnt() < buf.Length) break;   // END
                if (ms.Length > 1024 * 1024) throw new GpibException("The instrument keeps sending data (more than 1 MB): read stopped.");
            }
            return ms.ToArray();
        }

        public byte ReadStatusByte()
        {
            byte[] spr = new byte[1];
            Check(Ni.ibrsp(_ud, spr), "serial poll");
            return spr[0];
        }

        public void DeviceClear() => Check(Ni.ibclr(_ud), "device clear");
        public void Trigger() => Check(Ni.ibtrg(_ud), "trigger");
        public void GoToLocal() => Ni.ibloc(_ud);
        public void Remote()
        {
            int board = Ni.ibfind($"GPIB{_board}");
            if (board >= 0) Ni.ibsre(board, 1);
        }
        public void LocalLockout()
        {
            // LLO universal command (0x11) to the bus; needs the interface board
            int board = Ni.ibfind($"GPIB{_board}");
            if (board >= 0) Ni.ibcmd(board, new byte[] { 0x11 }, 1);
        }

        public void Dispose()
        {
            if (_ud >= 0) { Ni.ibonl(_ud, 0); _ud = -1; }
        }
    }
}

internal static class Ni
{
    [DllImport("gpib-32.dll", CharSet = CharSet.Ansi)] public static extern int ibfind(string name);
    [DllImport("gpib-32.dll")] public static extern int ibdev(int board, int pad, int sad, int tmo, int eot, int eos);
    [DllImport("gpib-32.dll")] public static extern int ibwrt(int ud, byte[] buf, int cnt);
    [DllImport("gpib-32.dll")] public static extern int ibrd(int ud, byte[] buf, int cnt);
    [DllImport("gpib-32.dll")] public static extern int ibrsp(int ud, byte[] spr);
    [DllImport("gpib-32.dll")] public static extern int ibclr(int ud);
    [DllImport("gpib-32.dll")] public static extern int ibloc(int ud);
    [DllImport("gpib-32.dll")] public static extern int ibtrg(int ud);
    [DllImport("gpib-32.dll")] public static extern int ibtmo(int ud, int v);
    [DllImport("gpib-32.dll")] public static extern int ibonl(int ud, int v);
    [DllImport("gpib-32.dll")] public static extern int ibsic(int ud);
    [DllImport("gpib-32.dll")] public static extern int ibsre(int ud, int v);
    [DllImport("gpib-32.dll")] public static extern int ibcmd(int ud, byte[] buf, int cnt);
    [DllImport("gpib-32.dll")] public static extern void FindLstn(int board, short[] addrs, short[] results, int limit);
    [DllImport("gpib-32.dll")] public static extern int ThreadIberr();
    [DllImport("gpib-32.dll")] public static extern int ThreadIbcnt();

    private static bool _checked;
    public static void Load()
    {
        if (_checked) return;
        if (!NativeLibrary.TryLoad("gpib-32.dll", out var h))
            throw new GpibException("NI-488.2 (gpib-32.dll) is not installed." + Visa.Only32("gpib-32.dll"));
        NativeLibrary.Free(h);
        _checked = true;
    }
}
