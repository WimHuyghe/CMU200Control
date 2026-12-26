# Drivers

CMU 200 Control talks to the unit over **GPIB (IEEE-488)**. Only the GPIB adapter needs a driver; the program itself needs no installation. **RS-232** is possible too: slower, but without a GPIB interface.

| Interface | What to install | Where |
|---|---|---|
| **Agilent / Keysight 82357A / 82357B** (USB-GPIB) | **Keysight IO Libraries Suite** (free): the USB driver *and* the VISA library (`visa32.dll` / `visa64.dll`) that the program loads. Install it **before** plugging in the adapter. | <https://www.keysight.com> (search for "IO Libraries Suite") |
| Other VISA based adapters | The VISA library of the maker (NI-VISA …) | maker |
| National Instruments with NI-488.2 only | NI-488.2 (`gpib-32.dll`) | <https://www.ni.com> |
| Prologix GPIB-USB | Only the USB serial (FTDI) driver, normally installed by Windows Update | – |
| Prologix GPIB-ETHERNET | Nothing | – |
| RS-232: a COM port, or a USB adapter | Only the driver of the adapter, normally installed by Windows Update. The cable to COM 1 of the unit must be a null-modem cable **with the control lines**: 2–3, 3–2, 5–5, 7–8, 8–7, 4–6, 6–4 | – |
| Built-in simulator | Nothing | – |

Tested with an 82357B and the Keysight IO Libraries, and with RS-232 through a USB adapter. The NI-488.2 and Prologix connections have not been tested with a real unit.

The installer of the IO Libraries is not in this folder: it is very large, needs a license acceptance on the site of Keysight and changes with every release.

## Settings of the CMU 200

* Setup > Remote: interface GPIB, primary address 20 (other addresses are possible). For RS-232: GPIB + Com 1, and Setup > Comm. at 8 data bits, 1 stop bit, no parity, no protocol. The program finds the baud rate.
* The unit has secondary addresses: 0 is the base system, and every function group has its own. The program looks for the group RF (non signalling); when it has no address, the program gives it a free one.
* Use only one program at a time with the unit.

## Runtime of the program

* `publish\*-self-contained`: nothing to install (the .NET runtime is included).
* `publish\*-framework-dependent`: the free [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) of the same bitness.

## 64 or 32 bit

The 64-bit program (x64) needs a 64-bit driver: `visa64.dll`, or the 64-bit `gpib-32.dll` of NI-488.2. The 32-bit program (x86) needs the 32-bit `visa32.dll` or `gpib-32.dll`.
The Keysight IO Libraries install both on 64-bit Windows. When an older interface only has a 32-bit driver, use the 32-bit program: it also works on 64-bit Windows.
RS-232 and Prologix need none of these drivers.
