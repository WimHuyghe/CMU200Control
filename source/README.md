# Source of CMU 200 Control

C# / WPF on .NET 10, MIT License (see [LICENSE](../LICENSE); it also applies to the pictures and the test data in this folder).

| Folder | Contents |
|---|---|
| `Cmu200Control` | The program: windows, pages, wizards, plots, help |
| `Cmu200.Core` | Everything without windows: GPIB and RS-232, the commands of the unit, the simulator, measurements and calculations |
| `Cmu200.Tests` | Unit tests |

NuGet packages: ScottPlot.WPF and System.IO.Ports; xUnit for the tests. The licenses are in [THIRD-PARTY-NOTICES.txt](../THIRD-PARTY-NOTICES.txt), which is also inside the exe. After an update of a package, change this file too: `publish.ps1` stops when a library in the exe is not in it with the same version.

## Build and test

```powershell
dotnet build source/Cmu200.slnx
dotnet test source/Cmu200.Tests
powershell -ExecutionPolicy Bypass -File publish.ps1
```

`publish.ps1` makes four builds, each one exe, in the folder `publish`: 64 and 32 bit, with and without the .NET runtime. Add `-Screenshots` to remake the pictures of the help first.

## Tests in the program

- With the simulator: `Cmu200Control.exe --selftest report.txt`. `--only Spectrum,Power` does only the parts that start with these words.
- With a real unit at GPIB address 20: `--selftest report.txt --hw 20`; connect RF 3 OUT to RF 2 with a cable (without it the checks of the level fail). With RS-232: the COM port instead of the address, for example `--hw COM3`. For the audio checks: a cable from AF OUT to AF IN, and nothing at AUX 1 and AUX 2.
- With the cable at RF 4 IN: set the environment variable `CMU200_INPUT=RF4`. The generator then never gives more than 0 dBm.
- More parts for a real unit, only on request: `--only "Clock,Hard disk,Persistence"` (the disk part uses its own folder and deletes it), and `--only Trigger`: it needs a cable from RF 3 OUT to RF 4 IN and pulses of 2 Hz (TTL) at AUX 3, pin 8 with the ground at pin 1. When the file `report.txt.on` or `report.txt.off` appears, switch the pulses on or off and delete the file.
- With a noise source at RF 2 instead of the cable: add `--noise "command"`. The program runs this command with `on` or `off` behind it to switch the source. With a device behind the source, add `--source file.csv` with the spectrum of the source alone (frequency in Hz, level in dBm at 1 MHz bandwidth).
- The unit tests in `HardwareTests` run only when `CMU200_ADDRESS` is set, for example to 20.

The self-test puts back the settings that it found in the unit. The firmware switches all outputs off when the unit goes to local, so with a generator or audio output on, the program leaves the unit in remote.

## Help and documentation

- `Cmu200Control/Help/HelpTopics.txt` has the pages of "What's this?" and of the reference; its first lines explain the format. `Help.html` has the chapters.
- The buttons, fields and menus come from the program itself: after a change of a window run `Cmu200Control.exe --shots folder --only parts` and copy `HelpParts.txt` from that folder to `Cmu200Control/Help`. The part "Parts of the help" of the self-test tells when this was forgotten.
- `python make-docs.py` makes the folder `docs` from the help.

## Safety

- The highest input power is in one place: `Cmu200.Core/Instrument/RfLimits.cs`. RF 1 takes 50 W only without the options B95, B96, U99 and B99, otherwise 2 W; without a connection the program shows 2 W.
- The program never writes in the calibration memory (EEPROM) of the unit by itself, and the self-tests that write there are left out on purpose. The calibrations of the menu Maintenance (`UnitCalibration` in `CmuTests.cs`) start only from the window Calibration, after a question. Never start them in a test with a real unit.
