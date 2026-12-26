// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

using System.IO;
using System.IO.Ports;
using System.Text;

namespace Cmu200.Core.Comm;

/// <summary>A line that carries bytes in both directions: a COM port, or a simulated one for the tests.</summary>
public interface ISerialLine : IDisposable
{
    string Name { get; }
    void Open();
    void Write(byte[] data);
    /// <summary>Waits until there is something and gives what there is; 0 = nothing came within the time.</summary>
    int Read(byte[] buffer, int timeoutMs);
    /// <summary>Throws away what came in.</summary>
    void Discard();
}

/// <summary>A COM port of the computer: 8 data bits, 1 stop bit, no parity, no handshake.</summary>
public sealed class ComLine(string port, int baud) : ISerialLine
{
    private SerialPort? _p;
    public string Name => port;
    public void Open()
    {
        if (string.IsNullOrWhiteSpace(port)) throw new GpibException("No COM port is chosen.");
        try { _p = new SerialPort(port, baud, Parity.None, 8, StopBits.One) { Handshake = Handshake.None, DtrEnable = true, RtsEnable = true, ReadBufferSize = 1 << 20, WriteTimeout = 20000 }; _p.Open(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { _p = null; throw new GpibException(e is UnauthorizedAccessException ? $"{port} is in use by another program." : $"{port} cannot be opened: {e.Message}", false, e); }
    }
    private SerialPort Port => _p ?? throw new GpibException($"{port} is not open.");
    public void Write(byte[] data)
    {
        // a long block is sent in parts, so that the time limit is for each part and not for the whole
        try { for (int i = 0; i < data.Length; i += 1024) Port.Write(data, i, Math.Min(1024, data.Length - i)); }
        catch (Exception e) when (e is IOException or InvalidOperationException or TimeoutException) { throw new GpibException($"{port} does not work any more: {e.Message}", false, e); }
    }
    public int Read(byte[] buffer, int timeoutMs)
    {
        try { Port.ReadTimeout = Math.Max(1, timeoutMs); return Port.Read(buffer, 0, buffer.Length); }
        catch (TimeoutException) { return 0; }
        catch (Exception e) when (e is IOException or InvalidOperationException or OperationCanceledException) { throw new GpibException($"{port} does not work any more: {e.Message}", false, e); }
    }
    public void Discard() { try { _p?.DiscardInBuffer(); } catch (Exception e) when (e is IOException or InvalidOperationException) { } }
    public void Dispose() { try { _p?.Dispose(); } catch (Exception e) when (e is IOException or InvalidOperationException) { } _p = null; }
}

/// <summary>
/// The CMU 200 at its serial interface COM 1. There is one line for all function groups: the secondary address goes in front of every command ("1;INP?"). A line feed ends a command and an answer; a binary block
/// tells its own length. There is no service request and no device clear: after an answer that did not come, everything that still comes in is thrown away.
/// The speed is found by asking at every baud rate. The unit gets the highest one for as long as the connection lasts, and its own one back at the end.
/// A break is never sent, because it resets the unit.
/// </summary>
public sealed class SerialAdapter : IGpibAdapter
{
    public static readonly int[] Bauds = [9600, 19200, 38400, 57600, 115200];
    /// <summary>What the unit has when a COM port is used for the remote control, and the highest it can do.</summary>
    public const int NormalBaud = 19200, FastBaud = 115200;
    /// <summary>The unit is silent between two parts of an answer for at most this time.</summary>
    private const int Gap = 1500;
    /// <summary>What the user must look at when there is no answer.</summary>
    public const string Check = "Check that the unit is switched on and has finished its start (about 2 minutes). The cable goes to the connector COM 1 of the unit and must be a null-modem cable with the control lines: 2 to 3, 3 to 2, 5 to 5, 7 to 8, 8 to 7, 4 to 6 and 6 to 4. With only the pins 2, 3 and 5 the unit does not answer. In the unit: SETUP, Remote must be at GPIB + Com 1, and SETUP, Comm. at 8 data bits, 1 stop bit, no parity, no protocol";
    private readonly GpibConnection _with; private readonly Func<int, ISerialLine> _make; private ISerialLine? _line; private int _baud;
    private readonly byte[] _in = new byte[65536]; private int _at, _have;
    public SerialAdapter(GpibConnection with, Func<int, ISerialLine>? make = null) { _with = with; _make = make ?? (b => new ComLine(with.ComPort, b)); _baud = with.Baud; }
    public string Name => $"RS-232 {_with.ComPort}, {_baud} baud"; public bool IsSimulator => false; public bool Slow => true; public bool Binary => true; public int Baud => _baud;
    public void Open()
    {
        if (_line != null) return; int found = new[] { _with.Raised ? FastBaud : _with.Baud, NormalBaud, FastBaud, 57600, 38400, 9600 }.Distinct().FirstOrDefault(Try); if (found == 0) throw new GpibException($"There is no answer from a CMU 200 at {_with.ComPort}. {Check}.", true);
        // after a connection that broke off the unit can still have the high speed; its own one is known from before
        if (!(_with.Raised && found == FastBaud)) (_with.Baud, _with.Raised) = (found, false); if (found == FastBaud) return; if (Change(FastBaud)) _with.Raised = true; else if (!Try(found) && !Again(found)) { Close(); throw new GpibException($"The CMU 200 at {_with.ComPort} does not answer any more after the change of the baud rate.", true); }
    }
    /// <summary>Opens the port with this baud rate and asks for the name of the unit.</summary>
    private bool Try(int baud)
    {
        Close(); _line = _make(baud); _baud = baud; try { _line.Open(); } catch (GpibException) { Close(); throw; } var d = new Device(this, _with.Address, 0) { TimeoutMs = 900 };
        // the first line only ends what an earlier program, or the plugging of the cable, may have left behind
        for (int i = 0; i < 2; i++) try { d.Write("\n"); d.DeviceClear(); d.Write("*IDN?"); if (d.Read().Contains("CMU", StringComparison.OrdinalIgnoreCase)) return true; } catch (GpibException e) when (e.IsTimeout) { } Close(); return false;
    }
    /// <summary>Gives the unit another baud rate and goes along with it.</summary>
    private bool Change(int baud) { if (_line == null) return false; new Device(this, _with.Address, 0).Write($"SYST:COMM:SER1:BAUD {baud}"); if (_line is ComLine) Thread.Sleep(600); return Try(baud); }
    /// <summary>The unit took the high speed, but the line does not work with it: it is told without an answer to go back.</summary>
    private bool Again(int baud) { Close(); _line = _make(FastBaud); _baud = FastBaud; _line.Open(); return Change(baud); }
    /// <summary>The unit gets its own baud rate back.</summary>
    private void Back() { if (_line == null || !_with.Raised || _baud == _with.Baud) return; try { if (Change(_with.Baud)) _with.Raised = false; } catch (GpibException) { } }
    private void Close() { _line?.Dispose(); _line = null; (_at, _have) = (0, 0); }
    public IGpibDevice OpenDevice(int address, int secondary = -1) { Open(); return new Device(this, address, Math.Max(0, secondary)); }
    /// <summary>There is only one unit at the line: it is asked for its name.</summary>
    public IReadOnlyList<int> FindListeners() => [];
    public string InterfaceClear() { Quiet(); return "RS-232: the input was made empty"; }
    public void Dispose() { Back(); Close(); }
    /// <summary>The ports of this computer, in the order of their numbers.</summary>
    public static string[] Ports() { try { return [.. SerialPort.GetPortNames().Distinct().OrderBy(p => int.TryParse(p.AsSpan(3), out int n) ? n : 999)]; } catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException) { return []; } }

    private void Quiet() { var line = Line; (_at, _have) = (0, 0); line.Discard(); var clock = System.Diagnostics.Stopwatch.StartNew(); while (line.Read(_in, 120) > 0 && clock.ElapsedMilliseconds < 10000) { } line.Discard(); }
    private byte Next(int timeout) { if (_at >= _have) { _at = 0; _have = Line.Read(_in, timeout); if (_have <= 0) { _have = 0; throw new GpibException("Timeout while waiting for the instrument.", true); } } return _in[_at++]; }
    private byte[] Answer(int timeout)
    {
        var m = new MemoryStream(); byte b = Next(timeout); while (true)
        {
            m.WriteByte(b); if (b == '\n') return m.ToArray(); if (b == '#')
            {
                // #<number of digits><number of bytes><bytes>: the bytes may contain line feeds
                byte d = Next(Gap); m.WriteByte(d); if (d is >= (byte)'1' and <= (byte)'9') { int n = 0; bool good = true; for (int i = 0; i < d - '0'; i++) { byte c = Next(Gap); m.WriteByte(c); if (c is < (byte)'0' or > (byte)'9') { good = false; break; } n = n * 10 + c - '0'; } if (good) { while (n > 0) { m.WriteByte(Next(Gap)); int k = Math.Min(--n, _have - _at); m.Write(_in, _at, k); _at += k; n -= k; } try { b = Next(200); } catch (GpibException) { return m.ToArray(); } continue; } }
            }
            b = Next(Gap);
        }
    }

    private sealed class Device(SerialAdapter a, int address, int secondary) : IGpibDevice
    {
        public int Address => address; public int Secondary => secondary; public int TimeoutMs { get; set; } = 5000;
        private byte[] Head => Encoding.ASCII.GetBytes($"{secondary};");
        public void Write(string data) { if (data.Trim('\r', '\n').Length == 0) { a.Line.Write([(byte)'\n']); return; } foreach (string l in data.Split('\n', '\r')) if (l.Length > 0) WriteBytes(Encoding.Latin1.GetBytes(l)); }
        // an old answer must not be taken for the answer to this command
        public void WriteBytes(byte[] l) { (a._at, a._have) = (0, 0); a.Line.Discard(); a.Line.Write([.. Head, .. l, (byte)'\n']); a._sent = l.Length + 3; }
        // the time in which the characters travel is added to the time that the unit may think
        public byte[] ReadBytes() => a.Answer(TimeoutMs + 200 + a._sent * 10000 / a.Baud);
        public string Read() => Encoding.Latin1.GetString(ReadBytes()).Trim('\r', '\n', ' ', '\0');
        public byte ReadStatusByte() { Write("*STB?"); return byte.TryParse(Read(), out byte b) ? b : (byte)0; }
        public void DeviceClear() => a.Quiet(); public void Trigger() => Write("*TRG"); public void Remote() { } public void LocalLockout() { }
        /// <summary>The last thing of a connection: the unit gets its own baud rate back, and then the front panel is free.</summary>
        public void GoToLocal() { if (secondary != 0 || !a._with.Raised) return; a.Back(); if (a._line != null) Write("*GTL"); }
    }
    private ISerialLine Line => _line ?? throw new GpibException($"{_with.ComPort} is not open."); private int _sent;
}
