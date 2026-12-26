// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.IO.Ports;
using System.Net.Sockets;
using System.Text;

namespace Cmu200.Core.Comm;

/// <summary>
/// Prologix GPIB-USB (virtual COM port) and GPIB-ETHERNET (TCP port 1234) controllers: plain ASCII "++" commands, no driver besides the
/// USB-serial driver of the adapter (FTDI, normally installed by Windows Update).
/// </summary>
public sealed class PrologixAdapter : IGpibAdapter
{
    public enum Kind { Serial, Tcp }

    private readonly Kind _kind;
    private readonly string _target;
    private readonly int _port;
    private Stream? _stream;
    private SerialPort? _serial;
    private TcpClient? _tcp;
    private int _currentAddress = -1;
    private readonly object _lock = new();

    public PrologixAdapter(Kind kind, string target, int port)
    {
        _kind = kind; _target = target; _port = port;
    }

    public string Name => _kind == Kind.Serial ? $"Prologix {_target}" : $"Prologix {_target}:{_port}";
    public bool IsSimulator => false;

    public void Open()
    {
        try
        {
            if (_kind == Kind.Serial)
            {
                if (string.IsNullOrWhiteSpace(_target)) throw new GpibException("No COM port selected for the Prologix GPIB-USB controller.");
                _serial = new SerialPort(_target, 115200, Parity.None, 8, StopBits.One) { ReadTimeout = 1000, WriteTimeout = 1000, NewLine = "\n" };
                _serial.Open();
                _stream = _serial.BaseStream;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(_target)) throw new GpibException("No host name / IP address entered for the Prologix GPIB-ETHERNET controller.");
                _tcp = new TcpClient { NoDelay = true, ReceiveTimeout = 1000, SendTimeout = 1000 };
                if (!_tcp.ConnectAsync(_target, _port).Wait(3000)) throw new GpibException($"Cannot connect to {_target}:{_port}.");
                _stream = _tcp.GetStream();
            }
        }
        catch (GpibException) { throw; }
        catch (Exception ex) { throw new GpibException($"Cannot open {Name}: {ex.Message}", false, ex); }

        // controller mode, no automatic read-after-write, EOI with the last byte, CR LF appended; a NUL character marks EOI in the answers, do not write to the EEPROM
        foreach (var cmd in new[] { "++mode 1", "++auto 0", "++eoi 1", "++eos 0", "++read_tmo_ms 500", "++eot_enable 1", "++eot_char 0", "++savecfg 0" })
            Command(cmd);
        var ver = Query("++ver", 1500);
        if (!ver.Contains("Prologix", StringComparison.OrdinalIgnoreCase))
            throw new GpibException($"{Name} did not answer like a Prologix controller (answer: '{ver}').");
    }

    internal void Command(string text)
    {
        lock (_lock)
        {
            var b = Encoding.ASCII.GetBytes(text + "\n");
            _stream!.Write(b, 0, b.Length);
            _stream.Flush();
        }
    }

    internal string Query(string text, int timeoutMs)
    {
        lock (_lock)
        {
            Command(text);
            return ReadLine(timeoutMs);
        }
    }

    internal byte ReadByte(DateTime end)
    {
        var one = new byte[1];
        while (true)
        {
            if (DateTime.UtcNow > end) throw new GpibException("Timeout while waiting for the instrument.", true);
            try
            {
                if (_serial != null) _serial.ReadTimeout = Math.Max(20, (int)(end - DateTime.UtcNow).TotalMilliseconds);
                if (_tcp != null) _tcp.ReceiveTimeout = Math.Max(20, (int)(end - DateTime.UtcNow).TotalMilliseconds);
                int n = _stream!.Read(one, 0, 1);
                if (n <= 0) throw new GpibException("The Prologix controller closed the connection.");
                return one[0];
            }
            catch (TimeoutException) { }
            catch (IOException ex) when (ex.InnerException is SocketException { SocketErrorCode: SocketError.TimedOut }) { }
        }
    }

    internal string ReadLine(int timeoutMs)
    {
        var sb = new StringBuilder();
        var end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (true)
        {
            byte b = ReadByte(end);
            if (b == '\n') return sb.ToString().TrimEnd('\r');
            if (b != 0) sb.Append((char)b);
        }
    }

    internal void SelectAddress(int address, int secondary = -1)
    {
        int key = address + 100 * (secondary + 1); if (_currentAddress == key) return;
        Command(secondary < 0 ? $"++addr {address}" : $"++addr {address} {96 + secondary}");
        _currentAddress = key;
    }

    public bool Binary => false;
    public IGpibDevice OpenDevice(int address, int secondary = -1)
    {
        if (_stream == null) Open();
        return new Device(this, address, secondary);
    }

    public IReadOnlyList<int> FindListeners()
    {
        // The Prologix controller cannot list the bus: probe every address with a serial poll (a missing device gives a timeout / 0).
        var list = new List<int>();
        for (int a = 0; a <= 30; a++)
        {
            try
            {
                lock (_lock)
                {
                    SelectAddress(a);
                    var r = Query("++spoll", 400);
                    if (int.TryParse(r.Trim(), out _)) list.Add(a);
                }
            }
            catch (GpibException) { }
        }
        return list;
    }

    public string InterfaceClear()
    {
        if (_stream == null) Open();
        lock (_lock) { Command("++ifc"); }
        return "IFC sent (++ifc)";
    }

    public void Dispose()
    {
        try { _serial?.Close(); } catch { }
        try { _tcp?.Close(); } catch { }
        _serial = null; _tcp = null; _stream = null;
    }

    private sealed class Device : IGpibDevice
    {
        private readonly PrologixAdapter _a;
        private int _timeout = 5000;
        public int Address { get; } public int Secondary { get; }
        public Device(PrologixAdapter a, int address, int secondary) { _a = a; Address = address; Secondary = secondary; }

        public int TimeoutMs { get => _timeout; set => _timeout = value; }

        public void Write(string data)
        {
            lock (_a._lock)
            {
                _a.SelectAddress(Address, Secondary);
                // a line that starts with "++" would be taken as a controller command: escape it (never happens with the commands of the meters)
                data = data.TrimEnd('\r', '\n');
                _a.Command(data.StartsWith("++") ? "\u001b" + data : data);
            }
        }

        /// <summary>The controller ends a line at a CR or LF and takes "+" and ESC for itself: these bytes need an ESC in front of them.</summary>
        public void WriteBytes(byte[] data)
        {
            var m = new MemoryStream(); foreach (byte b in data) { if (b is 10 or 13 or 27 or 43) m.WriteByte(27); m.WriteByte(b); } m.WriteByte(10); lock (_a._lock) { _a.SelectAddress(Address, Secondary); _a._stream!.Write(m.GetBuffer(), 0, (int)m.Length); _a._stream.Flush(); }
        }

        private void StartRead()
        {
            _a.SelectAddress(Address, Secondary);
            int tmo = Math.Clamp(_timeout, 1, 3000);       // controller limit
            _a.Command($"++read_tmo_ms {tmo}");
            _a.Command("++read eoi");
        }

        public string Read()
        {
            lock (_a._lock)
            {
                StartRead();
                // the controller appends NUL where the instrument asserted EOI ("++eot_char 0")
                var sb = new StringBuilder();
                var end = DateTime.UtcNow.AddMilliseconds(Math.Clamp(_timeout, 1, 3000) + 1500);
                while (true)
                {
                    byte b = _a.ReadByte(end);
                    if (b == 0) return sb.ToString().Trim('\r', '\n', ' ');
                    sb.Append((char)b);
                }
            }
        }

        /// <summary>The controller marks the end of an answer with a NUL character: binary data that contains it cannot be read reliably.</summary>
        public byte[] ReadBytes() => throw new GpibException("Binary data cannot be read through a Prologix adapter.");

        public byte ReadStatusByte()
        {
            lock (_a._lock)
            {
                _a.SelectAddress(Address, Secondary);
                var r = _a.Query("++spoll", 1500);
                return int.TryParse(r.Trim(), out int v) ? (byte)v : throw new GpibException("Serial poll failed: '" + r + "'");
            }
        }

        public void DeviceClear() { lock (_a._lock) { _a.SelectAddress(Address, Secondary); _a.Command("++clr"); } }
        public void Trigger() { lock (_a._lock) { _a.SelectAddress(Address, Secondary); _a.Command("++trg"); } }
        public void GoToLocal() { lock (_a._lock) { _a.SelectAddress(Address, Secondary); _a.Command("++loc"); } }
        public void Remote() { }      // the Prologix controller asserts REN itself in controller mode
        public void LocalLockout() { lock (_a._lock) { _a.Command("++llo"); } }
    }
}
