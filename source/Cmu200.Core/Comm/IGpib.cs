// CMU 200 Control - control software for the R&S CMU 200 radio communication tester
// Copyright (c) 2026 Wim Huyghe
// Licensed under the MIT License. The full text is in the file LICENSE in the root of this project.
// SPDX-License-Identifier: MIT

namespace Cmu200.Core.Comm;

/// <summary>Error of the communication layer (adapter missing, bus error, timeout …).</summary>
public sealed class GpibException : Exception
{
    public bool IsTimeout { get; }
    public GpibException(string message, bool isTimeout = false, Exception? inner = null) : base(message, inner) => IsTimeout = isTimeout;
}

/// <summary>One instrument on the GPIB bus .</summary>
public interface IGpibDevice
{
    int Address { get; }
    /// <summary>Secondary address (0 to 30), -1 = none.</summary>
    int Secondary { get; }

    /// <summary>I/O timeout in milliseconds for the reads.</summary>
    int TimeoutMs { get; set; }

    /// <summary>Sends the string as it is, EOI asserted with the last byte.</summary>
    void Write(string data);

    /// <summary>Sends a command with a binary block. A line feed must not be added: the adapter does what its line needs.</summary>
    void WriteBytes(byte[] data);

    /// <summary>Reads one text message until EOI; line terminators are removed. Throws with IsTimeout on timeout.</summary>
    string Read();

    /// <summary>Reads one message until EOI as bytes (binary blocks).</summary>
    byte[] ReadBytes();

    byte ReadStatusByte();
    void DeviceClear();
    void Trigger();
    void Remote();
    void GoToLocal();
    void LocalLockout();
}

/// <summary>A GPIB interface (VISA resource manager, NI-488.2 board, Prologix controller, simulator).</summary>
public interface IGpibAdapter : IDisposable
{
    string Name { get; }
    bool IsSimulator { get; }

    /// <summary>Opens the interface; throws a <see cref="GpibException"/> with a readable message when the driver is not installed.</summary>
    void Open();
    IGpibDevice OpenDevice(int address, int secondary = -1);

    /// <summary>The interface can carry binary blocks (a Prologix controller cannot: it marks the end of an answer with a NUL character).</summary>
    bool Binary => true;
    /// <summary>A line of some kB per second (RS-232): the program must not ask for more than it needs.</summary>
    bool Slow => false;

    /// <summary>Addresses (0-30) of the listeners found on the bus.</summary>
    IReadOnlyList<int> FindListeners();

    /// <summary>Interface clear (IFC) and REN again: releases a hung handshake. Returns what was done (for the log).</summary>
    string InterfaceClear();
}

/// <summary>Optional: an adapter that can report the state of its bus lines (service information).</summary>
public interface IGpibBusInfo
{
    IReadOnlyList<string> DescribeBus();
}

/// <summary>Optional: the GPIB address of the interface itself. An instrument with the same address cannot be used and disturbs the others.</summary>
public interface IGpibController
{
    /// <summary>Own address of the interface, -1 when it is not known.</summary>
    int ControllerAddress { get; }
    /// <summary>Gives the interface another address until it is plugged in again or its settings are changed; returns whether it worked.</summary>
    bool SetControllerAddress(int address);
}

public enum GpibBackend
{
    /// <summary>Any VISA library (Keysight IO Libraries Suite, NI-VISA …): the normal choice for the Agilent / Keysight 82357B.</summary>
    Visa,
    /// <summary>National Instruments NI-488.2 (gpib-32.dll).</summary>
    Ni488,
    /// <summary>Prologix GPIB-USB controller (virtual COM port).</summary>
    PrologixUsb,
    /// <summary>Prologix GPIB-ETHERNET controller (TCP port 1234).</summary>
    PrologixLan,
    /// <summary>Built-in simulated instruments (no hardware needed).</summary>
    Simulator,
    /// <summary>The serial interface COM 1 of the unit itself: no GPIB adapter is needed.</summary>
    Serial,
}

/// <summary>The GPIB interface and the address of the instrument (stored in the settings file).</summary>
public sealed class GpibConnection
{
    public GpibBackend Backend { get; set; } = GpibBackend.Visa;
    /// <summary>VISA / NI-488.2 board (interface) number, GPIB0 = 0.</summary>
    public int Board { get; set; }
    /// <summary>Prologix USB and RS-232: COM port ("COM5").</summary>
    public string ComPort { get; set; } = "";
    /// <summary>Prologix LAN: host name or IP address.</summary>
    public string Host { get; set; } = "";
    public int Port { get; set; } = 1234;
    /// <summary>Primary address of the CMU 200 (20 from the factory).</summary>
    public int Address { get; set; } = 20;
    /// <summary>RS-232: the baud rate that the unit has of itself (19200 when it was never changed). It is found at the connection.</summary>
    public int Baud { get; set; } = SerialAdapter.NormalBaud; /// <summary>RS-232: the unit has the high speed now, for the time of the connection.</summary>
    public bool Raised { get; set; }
    /// <summary>In a few characters, for the toolbar.</summary>
    public string Short => Backend switch { GpibBackend.Simulator => "Simulator", GpibBackend.Serial => $"RS-232 {ComPort}", _ => $"GPIB {Address}" };
    /// <summary>What a message for the user must tell to look at.</summary>
    public string Where => Backend == GpibBackend.Serial ? ComPort : $"GPIB address {Address}";

    public string Describe() => Backend switch
    {
        GpibBackend.Visa => $"GPIB{Board}, address {Address} (VISA)",
        GpibBackend.Ni488 => $"GPIB{Board}, address {Address} (NI-488.2)",
        GpibBackend.PrologixUsb => $"Prologix {ComPort}, address {Address}",
        GpibBackend.PrologixLan => $"Prologix {Host}:{Port}, address {Address}",
        GpibBackend.Serial => $"RS-232 {ComPort}{(Raised ? $", {SerialAdapter.FastBaud} baud" : "")}",
        _ => "Simulator",
    };
}

public static class GpibFactory
{
    /// <summary>The simulated CMU 200: it keeps its state between connections, like the real one.</summary>
    public static Instrument.SimCmu Simulator { get; private set; } = new();
    public static void ResetSimulator() => Simulator = new Instrument.SimCmu();

    public static IGpibAdapter Create(GpibConnection c) => c.Backend switch
    {
        GpibBackend.Visa => new VisaAdapter(c.Board),
        GpibBackend.Ni488 => new Ni488Adapter(c.Board),
        GpibBackend.PrologixUsb => new PrologixAdapter(PrologixAdapter.Kind.Serial, c.ComPort, 0),
        GpibBackend.PrologixLan => new PrologixAdapter(PrologixAdapter.Kind.Tcp, c.Host, c.Port),
        GpibBackend.Simulator => new Instrument.SimAdapter(Simulator),
        GpibBackend.Serial => new SerialAdapter(c),
        _ => throw new GpibException("Unknown interface type."),
    };

    public static string BackendName(GpibBackend b) => b switch
    {
        GpibBackend.Visa => "VISA (Keysight / NI)",
        GpibBackend.Ni488 => "NI-488.2",
        GpibBackend.PrologixUsb => "Prologix GPIB-USB",
        GpibBackend.PrologixLan => "Prologix GPIB-ETHERNET",
        GpibBackend.Serial => "RS-232 (COM port)",
        _ => "Simulator",
    };
}
