// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;
using System.Text;

namespace Cmu200.Core.Comm;

/// <summary>
/// GPIB through any installed VISA library (Keysight IO Libraries Suite – which contains the driver of the Agilent / Keysight 82357B –
/// or NI-VISA). The VISA DLL is loaded at run time, so the application starts and works (with the simulator, Prologix …)
/// on a PC without VISA.
/// </summary>
public sealed class VisaAdapter : IGpibAdapter, IGpibBusInfo, IGpibController
{
    private readonly int _board;
    private uint _rm;
    private readonly List<VisaDevice> _devices = new();

    public VisaAdapter(int board) => _board = board;

    public string Name => $"VISA GPIB{_board}";
    public bool IsSimulator => false;

    public void Open()
    {
        Visa.Load();
        int st = Visa.OpenDefaultRM(out _rm);
        if (st < 0) throw new GpibException($"VISA resource manager could not be opened (status 0x{st:X8}). Is the Keysight IO Libraries Suite or NI-VISA installed?");
    }

    public IGpibDevice OpenDevice(int address, int secondary = -1)
    {
        if (_rm == 0) Open();
        var d = new VisaDevice(_rm, _board, address, secondary);
        _devices.Add(d);
        return d;
    }

    public IReadOnlyList<int> FindListeners()
    {
        if (_rm == 0) Open();
        var result = new List<int>();
        var sb = new StringBuilder(256);
        int st = Visa.FindRsrc(_rm, $"GPIB{_board}::?*::INSTR", out uint list, out uint count, sb);
        if (st < 0) return result;   // VI_ERROR_RSRC_NFOUND: nothing on the bus
        for (uint i = 0; i < count; i++)
        {
            var text = sb.ToString();                    // GPIB0::8::INSTR
            var parts = text.Split("::");
            if (parts.Length >= 2 && int.TryParse(parts[1], out int addr)) result.Add(addr);
            if (i + 1 < count && Visa.FindNext(list, sb) < 0) break;
        }
        Visa.Close(list);
        result = result.Distinct().ToList();
        result.Sort();
        return result;
    }

    public IReadOnlyList<string> DescribeBus()
    {
        var list = new List<string>();
        if (_rm == 0) Open();
        int o = Visa.Open(_rm, $"GPIB{_board}::INTFC", 0, 2000, out uint intf);
        if (o < 0) { list.Add($"the interface session GPIB{_board}::INTFC could not be opened (0x{o:X8})"); return list; }
        try
        {
            void A(string name, uint attr)
            {
                uint v = 0;
                int st = Visa.GetAttribute(intf, attr, out v);
                list.Add(st >= 0 ? $"{name} = {v}" : $"{name}: not available (0x{st:X8})");
            }
            A("controller in charge (CIC)", 0x3FFF005E);
            A("system controller", 0x3FFF0068);
            A("ATN line", 0x3FFF0057);
            A("NDAC line", 0x3FFF0062);
            A("SRQ line", 0x3FFF0067);
            A("REN line", 0x3FFF0181);
            A("address state (0 undefined, 1 talker, 2 listener)", 0x3FFF005C);
            A("primary address of the interface", 0x3FFF0172);
        }
        finally { Visa.Close(intf); }
        return list;
    }

    /// <summary>Runs something with a session of the interface itself.</summary>
    private T? WithInterface<T>(Func<uint, T> f)
    {
        if (_rm == 0) Open();
        if (Visa.Open(_rm, $"GPIB{_board}::INTFC", 0, 2000, out uint intf) < 0) return default;
        try { return f(intf); } finally { Visa.Close(intf); }
    }

    /// <summary>The 82357B has address 21 from the factory: an instrument at 21 clashes with it.</summary>
    public int ControllerAddress => WithInterface(i => Visa.GetAttribute(i, Visa.ATTR_GPIB_PRIMARY_ADDR, out uint v) >= 0 ? (int)(v & 0xFFFF) + 1 : 0) - 1;
    public bool SetControllerAddress(int address) => WithInterface(i => Visa.SetAttribute(i, Visa.ATTR_GPIB_PRIMARY_ADDR, (UIntPtr)(uint)address) >= 0) && ControllerAddress == address;

    public string InterfaceClear()
    {
        if (_rm == 0) Open();
        string F(int st) => st >= 0 ? "ok" : $"0x{st:X8}";
        int o = Visa.Open(_rm, $"GPIB{_board}::INTFC", 0, 2000, out uint intf);
        if (o < 0) return $"the interface session GPIB{_board}::INTFC could not be opened ({F(o)})";
        try
        {
            int ifc = Visa.GpibSendIFC(intf);
            int ren = Visa.GpibControlREN(intf, Visa.GPIB_REN_ASSERT);
            return $"IFC {F(ifc)}, REN {F(ren)}";
        }
        finally { Visa.Close(intf); }
    }

    public void Dispose()
    {
        foreach (var d in _devices) d.Dispose();
        _devices.Clear();
        if (_rm != 0) { Visa.Close(_rm); _rm = 0; }
    }

    private sealed class VisaDevice : IGpibDevice, IDisposable
    {
        private uint _vi;
        private int _timeout = 5000;
        private const int MaxMessage = 256 * 1024;
        private byte[]? _readBuffer;

        public int Address { get; }
        public int Secondary { get; }

        public VisaDevice(uint rm, int board, int address, int secondary)
        {
            Address = address; Secondary = secondary; string name = secondary < 0 ? $"GPIB{board}::{address}::INSTR" : $"GPIB{board}::{address}::{secondary}::INSTR";
            int st = Visa.Open(rm, name, 0, 2000, out _vi);
            if (st < 0) throw new GpibException($"{name} could not be opened (VISA status 0x{st:X8}). Check the address and the cable.");
            Visa.SetAttribute(_vi, Visa.ATTR_TMO_VALUE, (UIntPtr)(uint)_timeout);
            Visa.SetAttribute(_vi, Visa.ATTR_SEND_END_EN, (UIntPtr)1u);
            Visa.SetAttribute(_vi, Visa.ATTR_TERMCHAR_EN, (UIntPtr)0u);   // messages end with EOI
        }

        public int TimeoutMs
        {
            get => _timeout;
            set { _timeout = value; Visa.SetAttribute(_vi, Visa.ATTR_TMO_VALUE, (UIntPtr)(uint)Math.Max(1, value)); }
        }

        /// <summary>Another program (or the service of the VISA library) can lock the interface for a moment: the call is repeated for some seconds.</summary>
        private static int Patient(Func<int> call)
        {
            int st = call();
            for (int k = 0; st == Visa.ERROR_LOCKED && k < 300; k++) { Thread.Sleep(10); st = call(); }
            return st;
        }

        public void Write(string data) => WriteBytes(Encoding.ASCII.GetBytes(data));

        public void WriteBytes(byte[] bytes)
        {
            int st = Patient(() => Visa.Write(_vi, bytes, (uint)bytes.Length, out _));
            if (st < 0) throw Error("write", st);
        }

        public string Read() => Encoding.Latin1.GetString(ReadBytes()).Trim('\r', '\n', ' ', '\0');

        public byte[] ReadBytes()
        {
            var buf = _readBuffer ??= new byte[MaxMessage];      // reused: the device is only used under the bus lock
            using var ms = new System.IO.MemoryStream();
            while (true)
            {
                uint n = 0; int st = Patient(() => Visa.Read(_vi, buf, (uint)buf.Length, out n));
                if (st < 0) throw Error("read", st);
                ms.Write(buf, 0, (int)n);
                if (st != Visa.SUCCESS_MAX_CNT) break;
                if (ms.Length > 256 * MaxMessage) throw new GpibException("The instrument keeps sending data: read stopped.");
            }
            return ms.ToArray();
        }

        public byte ReadStatusByte()
        {
            ushort stb = 0; int st = Patient(() => Visa.ReadSTB(_vi, out stb));
            if (st < 0) throw Error("serial poll", st);
            return (byte)stb;
        }

        public void DeviceClear() { int st = Patient(() => Visa.Clear(_vi)); if (st < 0) throw Error("device clear", st); }
        public void Trigger() { int st = Visa.AssertTrigger(_vi, 0); if (st < 0) throw Error("trigger", st); }
        public void GoToLocal() { Visa.GpibControlREN(_vi, Visa.GPIB_REN_ADDRESS_GTL); }
        public void Remote() { Visa.GpibControlREN(_vi, Visa.GPIB_REN_ASSERT_ADDRESS); }
        public void LocalLockout() { Visa.GpibControlREN(_vi, Visa.GPIB_REN_ASSERT_ADDRESS_LLO); }

        private GpibException Error(string what, int status)
            => status == Visa.ERROR_TMO
                ? new GpibException($"Timeout while waiting for the instrument ({what}).", true)
                : new GpibException($"VISA error 0x{status:X8} during {what} (GPIB address {Address}).");

        public void Dispose()
        {
            if (_vi != 0) { Visa.Close(_vi); _vi = 0; }
        }
    }
}

/// <summary>Late-bound access to the VISA DLL (visa64.dll / visa32.dll).</summary>
internal static class Visa
{
    public const uint ATTR_TMO_VALUE = 0x3FFF001A;
    public const uint ATTR_SEND_END_EN = 0x3FFF0033;
    public const uint ATTR_TERMCHAR = 0x3FFF0018;
    public const uint ATTR_TERMCHAR_EN = 0x3FFF0038;
    public const uint ATTR_GPIB_PRIMARY_ADDR = 0x3FFF0172;
    public const int SUCCESS_MAX_CNT = 0x3FFF0006;
    public const int ERROR_LOCKED = unchecked((int)0xBFFF000F);
    public const int ERROR_TMO = unchecked((int)0xBFFF0015);
    public const ushort GPIB_REN_ASSERT = 1;
    public const ushort GPIB_REN_ASSERT_ADDRESS = 3;
    public const ushort GPIB_REN_ASSERT_ADDRESS_LLO = 5;
    public const ushort GPIB_REN_ADDRESS_GTL = 6;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnOpenDefaultRM(out uint rm);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)] private delegate int FnOpen(uint rm, string name, uint access, uint timeout, out uint vi);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnClose(uint obj);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnWrite(uint vi, byte[] buf, uint count, out uint ret);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnRead(uint vi, byte[] buf, uint count, out uint ret);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnReadSTB(uint vi, out ushort stb);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnClear(uint vi);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnSetAttribute(uint vi, uint attr, UIntPtr value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnControlREN(uint vi, ushort mode);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnAssertTrigger(uint vi, ushort protocol);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnSendIFC(uint vi);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnGetAttribute(uint vi, uint attr, out uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)] private delegate int FnFindRsrc(uint rm, string expr, out uint list, out uint count, StringBuilder desc);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnFindNext(uint list, StringBuilder desc);

    private static FnOpenDefaultRM? _openRm;
    private static FnOpen? _open;
    private static FnClose? _close;
    private static FnWrite? _write;
    private static FnRead? _read;
    private static FnReadSTB? _readStb;
    private static FnClear? _clear;
    private static FnSetAttribute? _setAttr;
    private static FnControlREN? _ren;
    private static FnAssertTrigger? _trigger;
    private static FnSendIFC? _sendIfc;
    private static FnGetAttribute? _getAttr;
    private static FnFindRsrc? _find;
    private static FnFindNext? _findNext;
    private static bool _loaded;

    public static bool IsInstalled()
    {
        try { Load(); return true; } catch (GpibException) { return false; }
    }

    /// <summary>A hint for the 64-bit program when Windows has this driver only for 32-bit programs.</summary>
    internal static string Only32(string dll) => Environment.Is64BitProcess && File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), dll)) ? $" There is a driver for 32-bit programs only ({dll}): with the 32-bit (x86) version of this program it can be used." : "";

    public static void Load()
    {
        if (_loaded) return;
        var names = Environment.Is64BitProcess ? new[] { "visa64.dll", "visa32.dll" } : new[] { "visa32.dll" };
        IntPtr h = IntPtr.Zero;
        foreach (var n in names)
            if (NativeLibrary.TryLoad(n, out h)) break;
        if (h == IntPtr.Zero)
            throw new GpibException("No VISA library found (visa" + (Environment.Is64BitProcess ? "64" : "32") + ".dll). " +
                                    "Install the Keysight IO Libraries Suite (includes the 82357B driver) or NI-VISA, or use a Prologix adapter." + Only32("visa32.dll"));
        T Get<T>(string name) where T : Delegate
            => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(h, name));
        try
        {
            _openRm = Get<FnOpenDefaultRM>("viOpenDefaultRM");
            _open = Get<FnOpen>("viOpen");
            _close = Get<FnClose>("viClose");
            _write = Get<FnWrite>("viWrite");
            _read = Get<FnRead>("viRead");
            _readStb = Get<FnReadSTB>("viReadSTB");
            _clear = Get<FnClear>("viClear");
            _setAttr = Get<FnSetAttribute>("viSetAttribute");
            _ren = Get<FnControlREN>("viGpibControlREN");
            _trigger = Get<FnAssertTrigger>("viAssertTrigger");
            try { _getAttr = Get<FnGetAttribute>("viGetAttribute"); } catch { _getAttr = null; }
            try { _sendIfc = Get<FnSendIFC>("viGpibSendIFC"); } catch { _sendIfc = null; }       // optional: only needed for the recovery of a hung bus
            _find = Get<FnFindRsrc>("viFindRsrc");
            _findNext = Get<FnFindNext>("viFindNext");
        }
        catch (Exception ex)
        {
            throw new GpibException("The VISA library was found but is incomplete: " + ex.Message, false, ex);
        }
        _loaded = true;
    }

    public static int OpenDefaultRM(out uint rm) => _openRm!(out rm);
    public static int Open(uint rm, string name, uint access, uint timeout, out uint vi) => _open!(rm, name, access, timeout, out vi);
    public static int Close(uint obj) => _close!(obj);
    public static int Write(uint vi, byte[] buf, uint count, out uint ret) => _write!(vi, buf, count, out ret);
    public static int Read(uint vi, byte[] buf, uint count, out uint ret) => _read!(vi, buf, count, out ret);
    public static int ReadSTB(uint vi, out ushort stb) => _readStb!(vi, out stb);
    public static int Clear(uint vi) => _clear!(vi);
    public static int SetAttribute(uint vi, uint attr, UIntPtr value) => _setAttr!(vi, attr, value);
    public static int GpibControlREN(uint vi, ushort mode) => _ren!(vi, mode);
    public static int AssertTrigger(uint vi, ushort protocol) => _trigger!(vi, protocol);
    public static int GetAttribute(uint vi, uint attr, out uint value) { value = 0; return _getAttr != null ? _getAttr(vi, attr, out value) : unchecked((int)0xBFFF0067); }
    public static int GpibSendIFC(uint vi) => _sendIfc != null ? _sendIfc(vi) : unchecked((int)0xBFFF0038);   // VI_ERROR_NSUP_OPER
    public static int FindRsrc(uint rm, string expr, out uint list, out uint count, StringBuilder desc) => _find!(rm, expr, out list, out count, desc);
    public static int FindNext(uint list, StringBuilder desc) => _findNext!(list, desc);
}
