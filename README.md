<img src="source/Cmu200Control/Assets/app.png" width="72" align="right" alt="Icon">

# CMU 200 Control

Turns a **Rohde & Schwarz CMU 200** radio communication tester into a general RF laboratory: spectrum analyzer, signal (I/Q) analyzer,
power meter, signal generator and scalar network analyzer, from 100 kHz to 2.7 GHz. A Windows program, one file, over **GPIB** or **RS-232**.

It uses the RF functions of the base unit ("non signalling"), so no options for mobile phone standards are needed. With the option B41 there is also an audio analyzer.
Everything can be tried without an instrument: a **simulator** is built in. With virtual cables you choose what is connected to it, also a device of your own.

Questions, experiences and news: the **[topic on the EEVblog forum](https://www.eevblog.com/forum/testgear/rohde-schwarz-cmu-200-new-free-open-source-windows-software/)**.

![Spectrum with a carrier, stored curve and results](docs/img/01_spectrum.png)

> [!WARNING]
> **Check the level before you connect a signal.** RF 4 IN is destroyed above +13 dBm (20 mW). Never connect a signal to RF 3 OUT.
> RF 1 takes 50 W only when none of the options B95, B96 and U99 is installed; with one of them it is 2 W, like RF 2.
> The program reads the options and shows the range and the highest power wherever you choose a connector.

> **Disclaimer** – This program was written by Wim Huyghe, mainly with the help of AI tools, to work with my own instrument. It was tested with one unit only (see [Tested with](#tested-with)).
> No guarantees are offered for correct operation. **Use it at your own risk.**
> It has **no association with Rohde & Schwarz**: it is not made, endorsed or supported by them. The names are trademarks of their owners.

## What it can do

| Page | In short |
|---|---|
| **Spectrum** | 100 kHz to 2.7 GHz, resolution 10 Hz to 1 MHz, up to 14 spectra per second. Below 10 MHz, where the unit cannot sweep, the program calculates the spectrum from I/Q records. It puts up to 50 sweeps of the unit beside each other (28 000 points), so a narrow resolution also works in a wider span. Minimum, maximum, average, persistence, markers, peak list, channel power, occupied bandwidth, harmonics with THD and THD + N, limit lines and masks. "Check the lines" tells which lines the receiver makes itself |
| **Time** | Waterfall of all spectra, curves of a level, frequency, band or marker against time, and the spectrum of any moment. All spectra can be saved, opened and played again |
| **Signal** | I/Q records up to 32 768 samples: spectrum, spectrogram, level, frequency, phase, vector diagram, CCDF, demodulated AM / FM / PM, audio spectrum, pulse table. It finds out what kind of signal it is, and tells how sure it is. **Digital modulation** (OOK, FSK, PSK, QAM): constellation, eye diagram, EVM and bits. After Stop you can go back through the last records, and play them on the loudspeaker of the PC |
| **Power** | Selective (the average, also of a modulated signal), wideband, with a frequency counter, and power against time for bursts. Statistics, external trigger |
| **Response** | Generator and receiver step together: filters, cables, amplifiers, return loss with a bridge, impedance and values of a component. From 100 kHz, 20 to 25 points per second, with calibration of the cables. Several levels in one sweep, also drawn above each other. Minimum, maximum, average, envelope and persistence of many sweeps show a drift, for example of an amplifier that warms up |
| **Audio** (B41) | Level, THD+N, SINAD, sweeps, multitone, harmonics; sensitivity of a receiver (12 dB SINAD) |
| **Generator 1, 2** | AM, FM, SSB, DSB, FM stereo, hopping, pulses, list of up to 500 steps. With the option K29 your own sound modulates the generator live. A second generator with the option B95 or B96: two tones without a combiner |
| **Unit, Connections** | Options, clock, self-tests of the hardware with measured and allowed values and a PDF report, files on the hard disk of the unit; what every connector does now, and what it can stand. With the simulator: virtual cables between the connectors, each with its own loss |

**Fifteen wizards** with drawings lead through complete measurements: limits (transmitter masks, spurious emissions, EMI pre-scan), filter or cable, amplifier (compression, AM/AM and AM/PM), antenna match, component, mixer, device with a noise source, noise figure, phase noise, oscillator stability (Allan deviation), intermodulation, FM transceiver, FM broadcast receiver, selectivity and blocking of a receiver, I/Q and IF interface.

And further: external loss of cables, attenuators and amplifiers in series, and other calibrations · stored curves with notes, and calculations with them · CSV and Touchstone files · PDF reports · every plot in its own window · dark and light theme ·
a **"What's this?"** page for every button, box and menu, with typical values and examples · portable: settings, data and logs are beside the program.

## Screenshots

These pictures were made with the built-in simulator.

| | |
|---|---|
| ![Persistence](docs/img/12_persistence.png) **Persistence** – a carrier with frequency modulation | ![Time](docs/img/02_time.png) **Time** – level against time, waterfall, and the spectrum of a moment |
| ![Signal](docs/img/03_signal.png) **Signal** – four views of one I/Q record | ![Markers](docs/img/10_markers.png) **Markers and limits** |
| ![Wizard filter](docs/img/w_filter_4.png) **Wizard** – result of a band-pass filter | ![Noise figure](docs/img/w_noise_figure_4.png) **Wizard** – noise figure and gain |
| ![Drift](docs/img/25_sweeps.png) **Response** – an amplifier that warms up: 41 sweeps together | ![Amplifier](docs/img/w_amplifier_4.png) **Wizard** – gain and compression of an amplifier |
| ![Digital modulation](docs/img/27_digital.png) **Digital modulation** – constellation, eye diagram, results and bits of a QPSK signal | ![Below 10 MHz](docs/img/27_low.png) **Below 10 MHz** – 150 kHz to 30 MHz with the limits for the mains side of a device |
| ![Mask](docs/img/27_mask.png) **Wizard** – a radio telephone against the mask of its channel | ![Lines](docs/img/27_lines.png) **Check the lines** – which ones are real? |
| ![FM transceiver](docs/img/w_transceiver_4.png) **Wizard** – transmitter and receiver of an FM transceiver | ![Stability](docs/img/w_stability_3.png) **Wizard** – an oscillator that warms up |
| ![Virtual cables](docs/img/07_cables.png) **Virtual cables** – the simulator with a filter of your own | ![Wizard drawing](docs/img/w_filter_2.png) **Wizard** – the drawing tells how to connect everything |
| ![Audio](docs/img/15_audio_sweep.png) **Audio** – response and distortion of an amplifier | ![What's this](docs/img/24_input.png) **What's this?** – the page of the input connector |

## Download

Get the latest version from the **[Releases page](../../releases/latest)**. Windows 10 or 11. Every zip contains `Cmu200Control.exe` and the licenses; the help is inside the program.
Take the 64-bit version (x64), unless your Windows is 32-bit or your GPIB interface only has a 32-bit driver.

| Zip | Needs on the PC | Size |
|---|---|---|
| `CMU200Control-v1.19-win-x64.zip` | 64 bit; nothing else (self-contained) | ≈ 73 MB |
| `CMU200Control-v1.19-win-x64-runtime.zip` | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) x64 | ≈ 17 MB |
| `CMU200Control-v1.19-win-x86.zip` | 32 bit; nothing else (self-contained) | ≈ 69 MB |
| `CMU200Control-v1.19-win-x86-runtime.zip` | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) x86 | ≈ 17 MB |

Unzip to a folder where the program may write (not `C:\Program Files`) and start `Cmu200Control.exe`.
Windows SmartScreen may warn the first time because the exe is not code-signed ("More info" → "Run anyway").

## First steps

1. **Without an instrument:** press the gear wheel at the top left, choose *Simulator*, press *Connect*, then *Run*. What is connected to the simulated unit is set on the page *Connections*.
2. **GPIB:** install the driver of your GPIB interface ([drivers/README.md](drivers/README.md)). In the unit: Setup > Remote, address 20.
3. **RS-232:** a null-modem cable **with the control lines** to COM 1 of the unit; many simple cables have only three wires and do not work. The pins are in the [help](docs/HELP.md#rs232). About one spectrum per second instead of 14.
4. Connect a cable from RF 3 OUT to RF 2, set the generator to 1 GHz and −20 dBm, and press *Run*.

## Documentation

The complete user guide is the same help that the program opens with F1:

- **[docs/HELP.md](docs/HELP.md)** – all chapters: the basics (dBm, noise, level setting), every page, the wizards, 14 examples step by step, calibration, data sheet summary, problems and solutions
- **[docs/reference](docs/reference/README.md)** – every box, button and menu, with typical values
- **[Help as web page](https://wimhuyghe.github.io/CMU200Control/)** – both in one page with a search box

## Tested with

One CMU 200 with firmware V5.21 and the options B11/B12, B17, B21, B41, B96, K14, K29 and K47.

| | |
|---|---|
| **Tested on this unit** | All pages; both generators; external trigger; audio with a cable; self-tests; hard disk. Wizards compared point by point with the power meter: filters and attenuators, an amplifier of 5 W, an active mixer (AD831), and the match of resistors with a bridge. Phase noise compared with signals of a known phase noise. Also used on the unit: the wizards for a device with a noise source, intermodulation, limits, and stability (with its own generator). FM with the sound from AUX 1. Spectrum below 10 MHz at RF 2 and RF 4 IN against a generator, and the response from 100 kHz with a cable; digital modulation with 16-QAM from a generator. GPIB with an Agilent 82357B and the Keysight IO Libraries; RS-232 with a USB adapter. The 32-bit version: complete self-test with the simulator, and a short test over GPIB |
| **Only with the simulator** | The other kinds of digital modulation; the wizards noise figure and component; the I/Q and IF connectors at the rear; units with other options |
| **Not with a real device yet** | The wizards FM transceiver, FM broadcast receiver, and selectivity: all commands were tried on the unit with cables, but no radio was connected. An antenna |
| **Not tested** | RF 1 below 10 MHz with a signal from outside (it was only compared with the generator of the unit itself). The calibrations that the unit can do itself (window Calibration, tab In the unit): none was started; NI-488.2 and Prologix interfaces; other firmware versions |

Reports from owners of other units are very welcome: please open an [issue](../../issues), or write in the [EEVblog topic](https://www.eevblog.com/forum/testgear/rohde-schwarz-cmu-200-new-free-open-source-windows-software/), and add the log (at the bottom right of the program). It names the serial number of your unit: take that out if you do not want to show it.

The program never writes in the calibration memory of the unit by itself, and self-tests that write there are left out. Since v1.17 it can start the calibrations of the menu Maintenance of the unit: only when you choose one, and after a question that tells what is overwritten.

## Build from source

C# / WPF on .NET 10: `dotnet build source/Cmu200.slnx`, or open that file in Visual Studio 2026. See [source/README.md](source/README.md) for the projects, the tests and the help texts.
The release zips are built from this source by GitHub Actions ([build workflow](.github/workflows/build.yml)).

## License

[MIT](LICENSE) © 2026 Wim Huyghe. The libraries that are used (ScottPlot, SkiaSharp, HarfBuzzSharp, OpenTK, GLWpfControl, GLFW, .NET) have their own licenses: [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).
The self-contained versions contain the .NET runtime; a few of its files have license terms of Microsoft instead of the MIT License. The texts are also in the program, in the window About.

If you like this program, please make a donation to **a good cause of your own choice**.
