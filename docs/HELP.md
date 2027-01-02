<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

# CMU 200 Control

Makes a general RF laboratory of the Rohde &amp; Schwarz CMU 200: spectrum analyzer, signal analyzer, power meter, signal generator and frequency response analyzer. The receiver and the generator work from 100 kHz to 2.7 GHz. Wizards lead through complete measurements. With the built-in simulator everything can be tried without the unit.

> [!WARNING]
> **Check the level before you connect a signal.** RF 4 IN is destroyed above +13 dBm (20 mW). Never connect a signal to RF 3 OUT. See [Connectors and highest levels](#connectors).

## Contents

- [Getting started](#start)
  - [Installation](#install)
  - [RS-232 instead of GPIB](#rs232)
  - [First measurement](#first)
  - [The main window](#window)
  - [Working with the plots](#plots)
- [The basics](#basics)
  - [Level: dB and dBm](#dbm)
  - [Noise and resolution](#noisebasics)
  - [The right level setting](#rangebasics)
  - [Attenuators protect the unit and make it more exact](#attbasics)
  - [How exact is it?](#accbasics)
- [Spectrum](#spectrum)
  - [Below 10 MHz](#low)
  - [Resolution, points and time](#long)
  - [Persistence](#persistence)
  - [Markers, peaks, channel power, bandwidth, harmonics, limits](#tables)
  - [Markers](#markers)
  - [Is this line real?](#clean)
  - [Limits: masks, spurious emissions, EMI](#limitlines)
- [Time](#time)
  - [Save and play](#recordings)
- [Signal](#signal)
  - [Look back at the records](#records)
  - [Listen to a record](#sound)
  - [Analysis: tell what you know](#analysis)
  - [Digital modulation](#digital)
- [Power](#power)
  - [Trigger](#trigger)
- [Response](#response)
  - [Several levels in one plot](#levels)
  - [Does it drift? Several sweeps together](#sweeps)
  - [Is the calibration good?](#direct)
- [Audio](#audio)
  - [What the audio outputs can give](#afout)
- [Generator](#generator)
  - [Your own sound on the air: FM from AUX 1](#livefm)
  - [Generator 2](#generator2)
- [Unit](#unit)
  - [Which functions need an option](#options)
  - [Clock](#clock)
  - [Hard disk](#disk)
  - [Self-tests](#tests)
- [Connections](#connections)
  - [Virtual cables of the simulator](#cables)
  - [Connectors and highest levels](#connectors)
- [Wizards](#wizards)
  - [Example: a filter](#filterw)
  - [A device with a noise source](#noise)
  - [Amplifier: gain and phase in one moment](#ampm)
  - [Radios: transceiver, broadcast receiver, selectivity](#radio)
  - [Oscillators: phase noise and stability](#osc)
  - [More examples](#others)
- [Examples, step by step](#examples)
  - [Test a handheld radio (5 W, 145 MHz)](#ex-radio)
  - [What is on the air?](#ex-air)
  - [Find an interference that is there only now and then](#ex-interference)
  - [See a weak signal in the noise](#ex-weak)
  - [EMI pre-scan of a device](#ex-emi)
  - [Drift of an oscillator](#ex-drift)
  - [A band-pass filter for 433.92 MHz](#ex-filter)
  - [Loss of a cable, and use it as a correction](#ex-cable)
  - [An amplifier (gain 20 dB)](#ex-amp)
  - [Match of an antenna](#ex-antenna)
  - [A quartz crystal](#ex-crystal)
  - [A remote control for 433 MHz](#ex-remote)
  - [Sensitivity of an FM receiver (option B41)](#ex-receiver)
  - [An audio amplifier (option B41)](#ex-audio)
- [Calibration](#cal)
  - [Below 10 MHz, for your own unit](#callow)
  - [Calibrations in the unit](#calunit)
- [Stored curves and setups](#curves)
- [PDF report](#report)
- [Reference: every box, button and menu](#reference)
- [Data sheet summary](#data)
  - [Measured on one unit](#measured)
  - [Checked with real devices](#devices)
- [Problems and solutions](#trouble)
- [Keys](#keys)
- [Do you like this application?](#donation)
- [License and disclaimer](#license)

<a id="start"></a>

## Getting started

<a id="install"></a>

### Installation

The application is one file, `Cmu200Control.exe`. Put it in a folder where it may write: settings, data and logs are stored in folders next to it. Every copy has its own settings.

| For | What you need |
|---|---|
| Simulator, stored curves | Nothing |
| Keysight or Agilent 82357B and most other GPIB interfaces | The VISA driver of the maker; for the 82357B: Keysight IO Libraries Suite |
| GPIB interfaces of National Instruments | NI-488.2 or NI-VISA |
| Prologix GPIB-USB or GPIB-ETHERNET | No driver, or the USB serial driver of the controller |
| RS-232 (COM port, or a USB adapter) | The driver of the adapter, and a null-modem cable with the control lines, see [RS-232](#rs232) |
| Framework-dependent build | .NET 10 Desktop Runtime, x64 or x86 like the build. The self-contained build needs nothing. |

**64 or 32 bit?** Take the 64-bit version (x64). The 32-bit version (x86) is for 32-bit Windows, and for an older GPIB interface that only has a 32-bit driver: a 64-bit program cannot use such a driver, also not on 64-bit Windows. Both do the same. RS-232 and Prologix work with both.

The CMU 200 needs only its GPIB connector and an address, normally 20. The RF functions have a secondary address in the unit; the program reads it, or takes a free one when it is not set (on the unit: Setup &gt; Remote).

<a id="rs232"></a>

### RS-232 instead of GPIB

The cable goes from a COM port of the computer to the connector **COM 1** of the unit. It must be a **null-modem cable with the control lines**. Many simple cables have only the pins 2, 3 and 5: with these the unit does not answer.

| 9-pin connector at the computer | 9-pin connector at the unit |
|---|---|
| 2 (receive) | 3 (transmit) |
| 3 (transmit) | 2 (receive) |
| 5 (ground) | 5 (ground) |
| 7 (RTS) | 8 (CTS) |
| 8 (CTS) | 7 (RTS) |
| 4 (DTR) | 6 (DSR) |
| 6 (DSR) | 4 (DTR) |

- In the unit: **Setup &gt; Remote** at GPIB + Com 1, and **Setup &gt; Comm.** at 8 data bits, 1 stop bit, no parity, no protocol.
- In the connection window choose **RS-232** and the COM port. The baud rate is found by itself. While connected the unit works at 115200 baud, and afterwards it gets its own setting back.
- Everything works as with GPIB, but slower: about one spectrum per second instead of 14.

<a id="first"></a>

### First measurement

1. Press the gear wheel at the top left, choose the interface and the address, then press **Connect**. Without the unit: choose **Simulator**; what is connected to it is set with the [virtual cables](#cables).
2. The program reads the options, the ranges and all settings of the unit. They are on the page [Unit](#unit).
3. Connect a cable from RF 3 OUT to RF 2. Set the generator to 1 GHz and −20 dBm, and press the triangle of **Generator 1** (F4). The button becomes green and gets a square to stop it.
4. On the page Spectrum press **Run** (F5). The line at 1 GHz is about −20 dBm minus the loss of the cable.
5. Press the button beside **Center** to go to the peak, and choose a smaller span.

> [!NOTE]
> **The unit keeps its settings** when the program disconnects or closes; only its screen is switched on. A generator or audio output that is on stays on, and the message at the bottom tells it. The unit then stays in remote, because its firmware switches all outputs off as soon as it goes to local (its own keys). With all outputs off, the front panel is free after disconnecting. After connecting again everything goes on where it was. Switch the generators off first when nothing may come out of the unit.

<a id="window"></a>

### The main window

![The main window](img/01_spectrum_numbers.png)

1. **Connect** or, when the unit is connected, **Disconnect** with the address (green). The gear wheel chooses the interface and the address.
2. **Run** (F5) measures continuously, **Single** (F7) once. As long as something runs that can be stopped, its text is **Stop**. For everything that takes longer, a bar right of the Wizards tells what is done, how far it is and how long it still takes. The page Audio always tells there what it measures now.
3. **Generator 1** and **Generator 2**: the triangle starts (F4, and Shift + F4), the square stops. Green: the output is on. A unit without the option B95 or B96 has one button, **Generator**.
4. **Calibration**: cables, reference frequency, noise and more, see [below](#cal).
5. **Wizards** (F9): complete measurements step by step, with a drawing of the connections.
6. Dark or light, load and save a setup, a [PDF report](#report) of the results, settings, **What's this?**, this help, and about.
7. The most important **results** in large type.
8. **Pages**: every page is an instrument of its own.
9. Minimizes the panel to a narrow strip with the same boxes, and opens it again. A click on a box in the strip opens the panel at that box. Drag the border for another width. The pages Unit and Connections have no panel: they use the whole window.
10. The settings of the open page. On the pages Spectrum and Power, the card **Audio outputs** below them makes AF OUT or AUX 2 follow a level or a frequency (option B41).
11. **Input**, **Generator 1**, **Generator 2** and **CMU 200**: these cards are on all pages that measure RF signals. The page of a generator has only the card of this generator. "Level OK" is green when the level fits the input.
12. Buttons of the **plot**, see [below](#plots).
13. Drag moves the plot, the wheel zooms, a right click opens the menu.
14. **Tables** with results. The arrow at the right folds the box.
15. **Stored curves**, to compare them with the live measurement. The list opens with the first curve and closes when the last one is removed; the button with the folder above a plot opens files with curves.
16. Shows or hides the results in large type, and the list, also when it is still empty.
17. The last message, the speed (its tooltip tells what takes the time), and the log of this session. Double click on the message when you have seen it: the line becomes empty, and a new message is easy to notice.

> [!NOTE]
> **What's this?** Press the question mark with the circle (or Shift+F1), then click on anything: a button, field, number or plot. A page of explanation opens, and nothing is started or changed. In the blue frame at the top is the part that you clicked, with its range and its choices.

![What's this? after a click on the connector of the input](img/24_input.png)

<a id="plots"></a>

### Working with the plots

Hold the mouse still on a button to see its name. All plots, also those of the wizards, work in the same way.

![Panel minimized, vertical and horizontal cursors](img/20_minimized.png)

- **Fit all** scales the axes one time to all data (also a middle click in the plot). **Auto X** and **Auto Y** keep doing it. Fit all never switches them on. The limits can also be typed; a pin keeps one limit fixed, and the button is green as long as a limit is fixed. The colors of the waterfall have the same pins.
- **Cursors**: A and B are vertical lines, C and D horizontal ones. Drag them; the box shows values, differences and slopes. A right click puts one exactly under the mouse. Click the button once more to remove them.
- **Ruler**: follows the mouse and shows the values of all curves.
- **Right click**: a menu for the place under the mouse, for example to add a marker, to zoom in there, or to use this frequency on another page.
- **Legend**: in the plot at the upper right and transparent. Its button has other places, and a background.
- **Colors**: 24 clearly different ones, the same in every plot. With more curves the colors come again with another line pattern. For another color: right click on the curve in the list, **Color**.
- The buttons have the same order above every plot: what is shown, scales, ruler, cursors and legend, open files, disk, own window.
- **Open**: the folder above a plot opens curves from CSV and Touchstone files. They can also be dropped on the window.
- **Own window**: the arrow at the top right gives the plot its own window, also on another screen. Everything keeps working.
- **Previous view**: the curved arrow goes back to the part of the plot that you saw before the last zoom or scroll.
- **Disk**: copy the numbers, export them as CSV, copy or save the picture. All numbers are in scientific notation with a decimal point.

<a id="basics"></a>

## The basics

A few things that come back in every measurement. If you know them, most settings explain themselves.

<a id="dbm"></a>

### Level: dB and dBm

**dB** is a ratio, **dBm** a power compared with 1 milliwatt. Every 10 dB is ten times the power, 3 dB is twice. So gains and losses are simply added: a generator of 0 dBm, a cable of −1 dB and an amplifier of +20 dB give +19 dBm.

| dBm | Power | Voltage in 50 Ω | Example |
|---|---|---|---|
| +47 | 50 W | 50 V | Transmitter in a car |
| +37 | 5 W | 15.8 V | Handheld radio |
| +33 | 2 W | 10 V | **Highest power of RF 2**, and of RF 1 with the option B95, B96 or U99 |
| +20 | 100 mW | 2.24 V | Wi-Fi transmitter |
| 0 | 1 mW | 224 mV | **Highest power of RF 4 IN** |
| −30 | 1 µW | 7.1 mV | Strong signal from an antenna |
| −73 | 50 pW | 50 µV | S9 on a short-wave receiver |
| −120 | 1 fW | 0.22 µV | Limit of a good FM receiver |

<a id="noisebasics"></a>

### Noise and resolution

Noise is everywhere in the spectrum, so a wider filter collects more of it. The noise floor on the screen follows from the noise per hertz and the resolution bandwidth:

> [!NOTE]
> Noise floor = noise per hertz + 10 · log(bandwidth). For RF 4 IN, with −162 dBm/Hz: 1 MHz gives −102 dBm, 10 kHz gives −122 dBm, 100 Hz gives −142 dBm.

- A signal must be about 10 dB above the noise to read its level within 0.5 dB, and 20 dB for 0.05 dB.
- A narrow resolution shows weak signals and separates close ones, but takes more time: ten times narrower is up to 100 times slower.
- Averages do not lower the noise. They make it smooth, so a weak signal becomes visible.

<a id="rangebasics"></a>

### The right level setting

The receiver has a window of about 100 dB. The **highest level** puts its top. With Automatic the program does it for you. When you set it yourself:

| Too low | Right | Too high |
|---|---|---|
| Orange line "Overload"; false lines appear; the level reads too low | The strongest signal is 0 to 10 dB below the highest level | The noise comes up and weak signals disappear |

The **attenuator** moves this window. **Low noise**: for weak signals when there are no strong ones. **Normal**: for most work. **Low distortion**: to measure harmonics and intermodulation, because the first mixer gets 10 dB less.

<a id="attbasics"></a>

### Attenuators protect the unit and make it more exact

- **Protection**: 20 dB lets one hundredth of the power through, 30 dB one thousandth. Look how much power the attenuator itself can stand.
- **Accuracy**: when a device is not 50 Ω, a part of the signal goes up and down in the cable and gives waves in the curve. An attenuator of 6 or 10 dB at the device makes them smaller.
- Type the value as **External loss**, or measure it (Calibration, External loss). All levels are then those at the device.

<a id="accbasics"></a>

### How exact is it?

| Measurement | Error, data sheet | Better with |
|---|---|---|
| Level of a signal | 0.5 to 0.9 dB | A comparison with a known signal |
| Difference of two levels, same setting | Repeats within 0.01 to 0.03 dB | **Relative** on the page Power |
| Loss or gain on the page Response | About 0.05 dB after the calibration, when the match is good | Attenuators at both ends of the device |
| Frequency | Error of the reference: 1 ppm is 1 kHz at 1 GHz | A calibration, or 10 MHz at REF IN |

<a id="spectrum"></a>

## Spectrum

In the reference: [typical settings](reference/page-spectrum.md#ref-tab-spectrum) · [resolution](reference/page-spectrum.md#ref-rbw) · [statistics](reference/page-spectrum.md#ref-statistics) · [markers](reference/page-spectrum.md#ref-marker) · [harmonics](reference/page-spectrum.md#ref-harmonics) · [limit lines](reference/page-spectrum.md#ref-limits) · [below 10 MHz](reference/page-spectrum.md#ref-low-range)

A spectrum analyzer from 100 kHz to 2.7 GHz, with spans from 100 Hz up to the full range and resolution bandwidths from 10 Hz to 1 MHz: about 14 spectra per second over GPIB, also with the envelope and the persistence.

![Minimum, maximum, average and envelope, stored curves, a limit line and markers](img/10_markers.png)

- **Center**: the arrows left and right of it move it by half a span. The keys <kbd>←</kbd> <kbd>→</kbd> do the same, with <kbd>Shift</kbd> a tenth of the span; <kbd>↑</kbd> <kbd>↓</kbd> make the span half or twice as large. **Span**: choose a value from the list or type one.
- **Now, minimum, maximum, average, envelope**: the curves above the plot. **Statistics of** tells how many spectra count for minimum, maximum, average, envelope and persistence: the last 10, 20, 100 ... or all since the reset (the round arrow).
- When a span does not fit around the center, the center moves as far as needed. The list has two full spans: 100 kHz to 2.7 GHz, and the faster 10 MHz to 2.7 GHz.
- The **plus** (F8) puts the visible curves in the list. They stay in the plot as overlays.
- **Calculate** (the calculator in the list): difference, sum, average and more, of the live spectrum and stored curves. The result follows the live spectrum.
- **Detector**: Automatic takes RMS, but Peak when the points are further apart than the resolution. RMS shows lines up to 9 dB too low there.

<a id="low"></a>

### Below 10 MHz

The spectrum analyzer in the unit starts at 10 MHz, but its receiver works down to 100 kHz. The program uses that: it calculates the spectrum from I/Q records, corrects the level, and joins it to the sweep above 10 MHz. So short wave, the mains side of a power supply and the harmonics of a transmitter on 80 m can be measured too.

![The mains side of a power supply from 150 kHz to 30 MHz, with the limits of class B](img/27_low.png)

- The maker does not specify this range. The correction was measured on one unit: there the levels were within about 0.5 dB. Your unit can differ more, mostly below 500 kHz: measure it once, in 10 seconds and without cables, in the window [Calibration](#callow).
- There is **no filter in front of the receiver**: a strong station can disturb the others. Use an attenuator or a filter, and [Check the lines](#clean).
- 100 kHz to 10 MHz takes about 0.3 s with a resolution of 30 kHz, and 1.4 s with 1 kHz. Above 10 MHz nothing is slower than before.
- Up to 30 MHz the list Resolution also has **9 kHz**, the filter for conducted emission.

<a id="long"></a>

### Resolution, points and time

The number of points follows from the span and the resolution bandwidth, so no line can be missed between two points. One sweep of the unit has 560 points; the program puts up to 50 sweeps beside each other (28000 points). A narrow resolution is therefore only possible with a small span. The list shows how long one spectrum takes with every bandwidth, for the present span.

| Resolution | Largest span | Time for the largest span | Time for a tenth of it |
|---|---|---|---|
| 10 Hz | 280 kHz | 2 h 22 min | 14 min |
| 100 Hz | 2.8 MHz | 14 min | 1 min 26 s |
| 1 kHz | 28 MHz | 1 min 36 s | 10 s |
| 10 kHz | 280 MHz | 19 s | 2 s |
| 100 kHz | 2.69 GHz | 11 s | 1 s |

![A long measurement: the finished parts are visible, the bar at the top shows the time that is left](img/13_long.png)

- During a long measurement the bar at the top, right of the Wizards button, shows the sweep, how much is done and the time that is left. The parts that are ready are drawn at once.
- The **Stop** button at the top left, <kbd>Esc</kbd> or F5 stops at any moment, also in the middle of a sweep. What was measured stays visible.
- A changed setting also stops the sweep; it starts again with the new setting.

<a id="persistence"></a>

### Persistence

The color shows how often each level occurs, like the intensity grading of an oscilloscope. A short or rare signal stays visible under a strong one. It is made of the same spectra as the envelope: **Statistics of** sets how many, and the tooltip of the button tells how much time that is. The white line is the last spectrum; the button **Now** takes it away, so that only the colors are left. The page [Response](#sweeps) has the same for its sweeps.

![Persistence of a carrier with frequency modulation](img/12_persistence.png)

<a id="tables"></a>

### Markers, peaks, channel power, bandwidth, harmonics, limits

| Table | What it does |
|---|---|
| Markers | Level, difference, noise per hertz, or the width of a signal. See [below](#markers). |
| Peaks | The highest peaks with their distance to the highest one; **At most** sets how many, 1 to 200. In the plot the texts are vertical, so peaks beside each other all have one. A broad signal with ripple on its top, such as FM, is one peak at its center as long as the ripple is smaller than **Above valleys** (12 to 15 dB for FM). The remark tells which lines the receiver may have made itself; **Check the lines** finds out, see [below](#clean). |
| Channel power | The power in a channel, and in the channels beside it. |
| Bandwidth | The band with 99 % of the power, and the width at −26 dB. |
| Harmonics | Every harmonic in dBc and in per cent, in every spectrum, and apart from each other **THD** (only the harmonics) and **THD + N** (with the other lines and the noise). **Measure** also finds weak harmonics, each with a narrow span. A check mark shows them in the spectrum with orange arrows. |
| Limits | Upper or lower lines: typed, from a stored curve, or from a table with a mask or EMI limits, see [below](#limitlines). The tile shows Pass or FAIL. A second click on a line in the table selects nothing. |

| Channel power | Harmonics |
|---|---|
| ![Channel power](img/11_channels.png) | ![Harmonics](img/11_harmonics.png) |

![FM is one peak at the frequency of the carrier](img/11_fm.png)

Every table can be **sorted**: click on the title of a column. A second click turns the order round, a third one gives the normal order again. Values are sorted with their unit, so 900 MHz comes before 1.2 GHz. The reference marker, folders and totals keep their place.

<a id="markers"></a>

### Markers

![Markers with a name, a color and their values in the plot](img/12_markers.png)

- Click on a row, or on the flag of a marker in the plot, to select a marker. A second click selects nothing: so it is in every table and list. A click somewhere else in the plot does not move a marker. To move one: type the frequency, use the arrows, or right-click in the plot and choose "Move the selected marker here".
- The first marker is the reference, called **REF**. All differences are from it. The button with the star makes the selected marker the reference; it is always the first row.
- The **plus** adds a marker at the highest peak that has none yet. The right mouse button in the plot adds one at the mouse, or at the nearest peak.
- **Name**: is shown in the plot instead of the number. **Color**: click on the colored square in the table.
- The **check mark** hides a marker in the plot, for example for a picture. It is still measured.
- The button with the pin above the plot shows or hides all markers; without markers it places the first one. The button with the label shows the **values** beside the markers.
- A marker can follow a peak. The arrows jump from peak to peak. <kbd>Delete</kbd> removes the selected marker.
- The page [Time](#time) can draw the level or the frequency of a marker.

<a id="clean"></a>

### Is this line real?

Every receiver makes some lines itself. The CMU 200 has only a small filter in front of its first mixer, so strong signals can appear at other frequencies.

**Check the lines**, in the table Peaks, finds out for all lines at once. It measures three spectra: as it is, with about 10 dB more attenuation, and once more as it is. A real signal keeps its level. Harmonics and intermodulation of the receiver change: they get a gray mark, and the remark in the table tells it.

![Two strong signals: the lines beside them are made by the receiver](img/27_lines.png)

An image frequency keeps its level too, so this check does not find it. You can also look yourself:

- Change the **Attenuator** to Low distortion. Lines that change by more than the other ones come from the receiver.
- Put 10 dB in front of the input and set External loss to 10 dB: real lines keep their level.
- Choose a narrower resolution, or zoom in on the line.

<a id="limitlines"></a>

### Limits: masks, spurious emissions, EMI

Rules for transmitters and devices have tables: a limit, a resolution and a detector for each range of frequencies. The program has examples of well-known ones, and you can make your own. There are two ways to use them:

|  | What it does | Use it |
|---|---|---|
| **Limits of a range table**, in the table Limits | Puts the limits as lines in the spectrum, at the right height | To see at once what a change does |
| Wizard **Check limits** | Measures all ranges, each with its own resolution and detector: PASS, FAIL or NOT SURE | For a result that you can keep, with a report |

![Limits of a range table: the limits as a level in the plot, and the noise of the unit](img/27_limits.png)

- **Limits in**: dBm at the connector, dBc below the carrier, dBµV at the input, dBµV/m field strength, or radiated power. The program asks only for what that unit needs: the antenna factor and the distance, or the carrier.
- **A field strength is not a level at the input.** 40 dBµV/m is about −75 dBm with a dipole at 100 MHz. Without the antenna factor the lines are too high: only an indication.
- **Own noise** tells what the unit itself shows. In orange ranges the noise is too close to the limit to judge a device: use RF 4 IN, less attenuation or a preamplifier.
- A mask goes along with the carrier, in frequency and in level.
- **How to read limits** explains the units, converts them, and tells what the unit cannot do for EMI: it has no quasi-peak detector and sees nothing above 2.7 GHz.

![Wizard Check limits: the mask of a radio channel](img/27_mask.png)

> [!NOTE]
> The limits are those of well-known rules, but the rule that counts for your device must always be looked up. A good result is a useful check before the real test, not a proof.

<a id="time"></a>

## Time

In the reference: [examples](reference/page-time.md#ref-tab-time) · [waterfall](reference/page-time.md#ref-plot-waterfall) · [memory](reference/page-time.md#ref-history)

How a spectrum changes: curves of chosen quantities (level of a peak, its frequency, the power in a band, or a marker), a waterfall of all spectra, and the spectrum of any moment. Click in a plot to go to a moment; <kbd>Ctrl</kbd> with the arrow keys goes one spectrum back or forward. This page gets every spectrum, also while another page is open.

![Trend, waterfall and the spectrum of a moment](img/02_time.png)

- **Sizes**: drag the space between the boxes to make the one larger that you want to see in detail. The sizes are remembered; a double click gives the sizes of the start.
- The newest spectrum is always at the right. The older ones move to the left and leave the plot at the end of the **shown part**: everything, or only the last minute, 10 minutes and so on.
- **Marker line**: a click places it. It stays at its spectrum and moves with it, while the measurement goes on. A double click on the line removes it, also the right mouse button.
- **Memory**: a time window or a number of spectra. The gray text tells about how many spectra fit in a time.
- **Waterfall**: every column is a fixed piece of time and shows the highest level in it. The limits of the colors can be fixed with a pin each.

> [!NOTE]
> Everything stays in memory, so a quantity that you add later also shows the past. The curves can be kept in the list and compared with a next run. The pages Signal, Power, Response and Audio need another measurement: the program asks before it stops a running one, so there is no gap by accident. The question can be switched off in the settings.

<a id="recordings"></a>

### Save and play

The card **Memory** saves all spectra in one file, and opens it again, also without the unit and on another computer. The triangle above the spectrum of a moment (or the space bar) plays them again, from 0.2 to 1000 times as fast as they were measured.

![A recording is opened: the marker line shows the spectrum that is looked at](img/27_recording.png)

While it plays, the page Spectrum gets the same spectra: markers, maximum, average, persistence and limit lines work as if it was measured now.

<a id="signal"></a>

## Signal

In the reference: [typical settings](reference/page-signal.md#ref-tab-signal) · [all views](reference/page-signal.md#ref-signal-view) · [analysis](reference/page-signal.md#ref-signal-analysis) · [trigger](reference/page-signal.md#ref-trigger)

Records the signal itself (I and Q) and analyzes it. The resolution is finer and the dynamic range larger than those of the page Spectrum: 32768 samples of a bandwidth of 50 kHz have a resolution of about 10 Hz.

![Four views of one record](img/03_signal.png)

Each of the four plots can show: spectrum, spectrogram, level, frequency, phase, I and Q, vector diagram, distribution of the power (CCDF), demodulated AM, FM or PM, audio spectrum, a table of pulses, the results of the analysis, and for signals that send data the constellation, the eye diagram and the bits.

| Bandwidth | Longest record | Use |
|---|---|---|
| 2 MHz | 8 ms | Wide signals, pulses |
| 500 kHz | about 30 ms | FM broadcast |
| 50 kHz | 160 ms | Narrow signals, phase noise, audio |

<a id="records"></a>

### Look back at the records

Results can pass too fast to read. The last records stay in the memory, normally one minute: press **Stop** and look back.

![The strip Records with an earlier record](img/27_records.png)

- The strip **Records** has one column for each record, with its spectrum in colors. Click or drag to see that record in all plots, or use <kbd>Ctrl</kbd> + <kbd>←</kbd> <kbd>→</kbd>.
- You can still change the views, the analysis and the filters: they are calculated again for this record.
- The transfer over GPIB sets the speed: about 13 records per second with 2048 samples, 4 with 8192 and 1 with 32768. The list **Samples** shows it.

<a id="sound"></a>

### Listen to a record

The card **Sound** plays the AM, FM or PM of a record on the loudspeaker of the PC: this record repeated, or all kept records one after the other. So you hear at once whether it is speech, a tone, data or hum. The disk saves it as a WAV file.

> [!NOTE]
> Speech is chopped, because the unit measures nothing while it sends a record to the PC. For speech: bandwidth 50 kHz, 32768 samples, Audio up to 3 kHz.

<a id="analysis"></a>

### Analysis: tell what you know

The program finds out what kind of signal it is and measures the values that belong to it. This is more reliable when you tell what you already know. Leave the rest open.

| Setting | What it does |
|---|---|
| Analyze as | Automatic, or: unmodulated carrier, AM, FM, phase modulation, FSK, pulses, two carriers, wideband signal. A chosen kind is measured whatever the signal looks like. |
| Known frequency | Only the signal at this frequency counts, also when there is a stronger one beside it. Its error is shown in Hz and ppm. |
| Known bandwidth | Everything beside it is filtered away. |
| Known rate | The modulation frequency, symbol rate or repetition rate, to compare. |

**Only records with a signal** is for a transmitter that is on the air only now and then: Run leaves out the records with only noise, and the last one with a signal stays visible.

**Certainty** tells how sure the result is: high when all checks are good. Otherwise the table tells what is wrong and what to change. On the page Spectrum, a right click in the plot opens this analysis for that frequency.

<a id="digital"></a>

### Digital modulation

For signals that send data. The program finds the kind (OOK, FSK, PSK, QAM) and the symbol rate, tells how good the signal is, and shows the bits. Press **Digital views** in the card Digital modulation: the four plots change to the constellation, the eye diagram, the results and the bits.

![QPSK with 100 000 symbols per second: constellation, eye diagram, results and bits](img/27_digital.png)

- The bandwidth of the record must be 2 to 10 times the symbol rate, with some hundreds of symbols in the record.
- **EVM** is the distance of the symbols from their ideal places. A few per cent is good.
- Type the symbol rate or choose the kind when you know them: then short records and weak signals work too.
- The bits are those that go through the air, with their code and scrambling. Wi-Fi, LTE, DAB and DVB-T have many carriers at once and are not demodulated.

<a id="power"></a>

## Power

In the reference: [which measurement?](reference/page-power.md#ref-tab-power) · [kinds of measurement](reference/page-power.md#ref-power-mode) · [power against time](reference/page-power.md#ref-burst) · [relative](reference/page-power.md#ref-relative-power)

A power meter with a large number, statistics, limits and a curve in time. The limits are dashed lines in the plot, and the number becomes red outside them.

![Power meter](img/04_power.png)

| Measurement | Range at RF 2 | Use |
|---|---|---|
| Selective | about −90 to +33 dBm | One signal between others; largest range |
| Wideband | −8 to +33 dBm | The peak power of everything at the connector, for transmitters |
| With frequency | as Selective | Frequency with a resolution of 0.1 Hz, lowest and highest power |
| Power against time | as Selective | Bursts and pulses. With RF power as the trigger the curve starts at the edge |

- **Reading**: Average power is right for every signal. Momentary is faster, but only for a signal with constant power: with AM every reading is another point of the modulation.
- **Wideband** shows the peak power. With noise it reads 0.6 to 3 dB more than the average, with AM of 100 % up to 6 dB more than the carrier.
- **Statistics**: choose which readings count, all since the reset or the last 10 to 3000. **Reset** starts them again; the waste bin above the plot only clears the curve.

RF 1 measures up to 2 W, or up to 50 W when the unit has none of the options B95, B96 and U99. RF 4 IN measures from about −120 dBm to 0 dBm. The program shows the highest power of your unit at every choice of a connector.

<a id="trigger"></a>

### Trigger

The pages Spectrum, Signal, Power and Response can wait for an external signal: TTL (0 and 3.3 or 5 V) at the connector **AUX 3** at the front, normally **pin 8** with the ground at **pin 1**. Signal and Power also have a trigger on the power of the signal itself.

- While the program waits, the bar at the top shows "Waiting for the trigger".
- Signal and Power against time start exactly at the trigger. For the others the unit has no trigger: the program starts them about 30 ms after it.

<a id="response"></a>

## Response

In the reference: [typical settings](reference/page-response.md#ref-tab-response) · [level](reference/page-response.md#ref-response-level) · [calibration](reference/page-response.md#ref-response-calibration) · [analysis](reference/page-response.md#ref-device-analysis)

Generator 1 steps through the frequencies and the receiver follows: 20 to 25 points per second, from 100 kHz to 2.7 GHz. Below 10 MHz the program corrects the levels: with only a cable the curve was flat within 0.35 dB down to 100 kHz (measured on one unit), and a calibration takes this away too. "Follow the level" measures weak points again with a more sensitive input, for deep stop bands.

![Frequency response](img/05_response.png)

1. Connect the two cables directly to each other and press **Direct**. This curve becomes 0 dB. For a measurement at several levels, "Calibrate at every level" measures it at each of them: more accurate, but slower. The curve grows in the plot while it is measured, so a wrong connection is visible at once. Leave the cables connected until the result appears. Look at the curve and choose **Accept** or **Reject**, see [below](#direct).
2. Put the device between the cables and press **Run** or **Single**.
3. Read the results under the plot: kind of device, loss, bandwidth, ripple and attenuation, with their certainty.

**What do you know about the device?** In the table Analysis (and in the wizards) you can choose the kind: band-pass, low-pass, high-pass, notch, cable or attenuator, amplifier. With the known frequency the analysis looks at the right place, also when the device has another pass band; the button beside it sets start and stop. The known bandwidth is compared with the measured one, and the edges can be at −1, −3, −6 dB or another level. With Automatic the program looks at the shape only. For a low-pass or high-pass filter the results also have the slope beyond the edge, in dB per octave and per decade.

**Only a part of the curve?** Set **Analysis on**, the first setting under the plot, to **Visible part** and zoom in: the results, the component and the levels come from the part that the plot shows, and they follow when you zoom or move the curve. The line below the setting tells which part it is. **Full curve** always takes the whole curve. The wizards have the same setting beside their results.

| Measure | Shows |
|---|---|
| Transmission | Gain or loss; also at several levels, at a harmonic, or behind a mixer |
| Reflection | Return loss and VSWR, with a directional bridge or coupler. Open and short are the references. |
| Level sweep | Gain against level, with the 1 dB compression point |
| \|Z\| series, \|Z\| shunt | The impedance of a component, and with **Fit** its values: resistor, coil, capacitor, resonance circuit or quartz |

**Values of a component:** open the tab **Component** under the plot and press **Series** (the component is in the line) or **Shunt** (from the line to ground). The plot changes to the impedance with the fit, and goes back when you leave this tab. The button that is used is blue; the other one changes over.

<a id="levels"></a>

### Several levels in one plot

Tick **Several levels** to measure the curve at every level from the first to the last one. As long as the curves fall on each other, the device is linear. With **Stack** every next curve is drawn some dB higher, so you can see each of them; a note in the plot tells it. The ruler, the results and the export keep the real values.

![An amplifier at several levels, every curve drawn higher than the one before](img/28_stack.png)

**Wait initial** gives a device time to settle when the generator was just switched on or got another level; **Wait per step** is for crystals and narrow filters.

<a id="sweeps"></a>

### Does it drift? Several sweeps together

With **Run** the sweeps follow each other. The buttons above the plot show them together, as on the page Spectrum: **Now**, **Minimum**, **Maximum**, **Average**, **Envelope** and **Persistence**. **Statistics of** sets how many sweeps count, and the curved arrow starts again. The number of sweeps and their time are above the plot.

![An amplifier that warms up: envelope, minimum, maximum and average of 41 sweeps](img/25_sweeps.png)

The picture shows an amplifier that warms up. The first line of the results, **Largest change**, tells how much the curve moved, where, and whether the last sweep is higher or lower than the first. When the device is steady, the envelope is hardly wider than the line.

With several levels every level has its own statistics. When Now is off, the results come from the average, the maximum or the minimum that is shown. New settings start again; a new calibration does not, because the sweeps are kept without it.

<a id="direct"></a>

### Is the calibration good?

**While it is measured** the plot shows the points of the calibration, with the earlier one in gray. After a few points a warning tells when hardly any signal arrives or the loss is much too high: press Stop, correct the connection and start again. The wizards also show the curve while they measure.

![A calibration with an attenuator still in between: the warning comes after a few points](img/25_calibration_wrong.png)

**An earlier calibration**: the eye beside it shows or hides it as a curve in the plot, also together with the response. The card tells its loss and whether it is smooth. So you see whether you can still use it, or want to measure it again.

After a calibration with **Direct** a window shows the measured curve, with the earlier calibration as a dashed line. Two good cables lose a little more with a higher frequency, without jumps. The text tells the loss, whether the curve is smooth, and what changed since the last time. A deep notch, a step, or a loss that is larger at low frequencies comes from a bad cable or a loose connector.

![The result of a direct calibration with a bad cable](img/d_direct_bad.png)

**Accept** uses the curve from now on. **Reject** stores nothing, and the earlier calibration stays in use: check the connectors or take another cable, and press Direct again.

A single odd point of a calibration is measured again by itself; the log tells how many there were.

**Waves in the curve above 1 GHz** come from connectors that are not exactly 50 Ω. Put attenuators of 6 to 10 dB at both ends of the device, and keep them there when you press Direct.

> [!NOTE]
> The CMU 200 measures only the level, not the phase. The impedance and the kind of component follow from the shape of the curve. Series is best for more than 100 Ω, shunt for less than 25 Ω.

> [!NOTE]
> **How deep can it measure?** A little signal always leaks through the unit and between the cables. Take the device away, put 50 Ω loads on both cables, press Single and keep the curve: what lies near or below this curve in a later measurement is not real.

<a id="audio"></a>

## Audio

In the reference: [data sheet and example](reference/page-audio.md#ref-tab-audio) · [sweep](reference/page-audio.md#ref-audio-sweep) · [distortion](reference/page-audio.md#ref-audio-distortion)

An audio generator and analyzer, 20 Hz to 21 kHz. The page is only there when the unit has the **option B41**. There are two circuits: **AF OUT** with **AF IN**, and **AUX 2** with **AUX 1**.

![Frequency response and distortion of an amplifier](img/15_audio_sweep.png)

| Measurement | Result |
|---|---|
| Values against time | Level, peak, DC voltage, distortion (THD+N), SINAD and frequency of both inputs, about 5 readings per second for one input |
| Sweep: frequency | Frequency response with the band at −3 dB, and the distortion at every frequency |
| Sweep: level | Gain, 1 dB compression, and the level with 1 % distortion |
| Sweep: RF level | A radio receiver between the RF generator and the audio input: the level for 12 dB SINAD |
| Multitone | Up to 20 tones at once with limits: a complete response in half a second |
| Harmonics | The harmonics 2 to 9, each by itself, the total distortion (THD), and distortion with noise (THD+N) |

**Where are the settings?** The card **Audio measurement** has what is measured and with which circuit. The cards of the outputs have the level of the signal, and the cards of the inputs have the range, the coupling, the filter, what 0 dB is and the waiting time.

**One card or two?** When both circuits are used, **Settings** has two choices. **The same for both**: one card **AF OUT / AUX 2** and one card **AF IN / AUX 1**; every setting is for both, so the results can be compared, and only the switches are separate. **Each its own**: a card for each output and each input. When both outputs are on with different signals, the program chooses this by itself, so an output that is on never changes unexpectedly.

**The tones are changed in the table:** click on a frequency, a level or a limit and type the new value; Enter goes to the next tone, Tab to the next field. With **Same for all tones** a new level is for all tones, and with **The same for both** it is for AF OUT and AUX 2.

> [!NOTE]
> Multitone with **Both** circuits: choose **The same for both** at "Settings" to compare them. With their own settings, another level or another 0 dB gives other results in dB.

> [!NOTE]
> When no tone arrives at the input, the program tells so and shows no results. Without this check the noise of an open input would look like a bad device.

| Values against time | Multitone |
|---|---|
| ![Values against time](img/15_audio_values.png) | ![Multitone](img/15_audio_tones.png) |

<a id="afout"></a>

### What the audio outputs can give

| Signal | Use |
|---|---|
| Tone | 20 Hz to 21 kHz, up to 5 V r.m.s., at most 20 mA |
| DC voltage | 0 to 5 V |
| Follows a measurement | A DC voltage that follows a level or a frequency of the spectrum, a marker or the power meter, about ten times per second: for a recorder or a control circuit. These settings are also on the pages Spectrum and Power, in the card **Audio outputs** |
| Demodulated tone | Repeats the tone of an AM, FM or PM signal with its frequency and a level that belongs to the depth or deviation |

> [!NOTE]
> The CMU 200 has no command that sends the demodulated signal itself to a connector. So a radio program cannot be heard at AF OUT.

<a id="generator"></a>

## Generator

In the reference: [settings](reference/the-generator.md#ref-generator) · [modulation](reference/the-generator.md#ref-modulation) · [list](reference/the-generator.md#ref-list-mode) · [generator 2](reference/the-generator.md#ref-second-generator)

With the option B95 or B96 the unit has two generators. Each one has its own button at the top, its own card at the left with output, frequency, level and external loss, and its own page. The page **Generator 1** has all other functions; the text at the right of every card tells whether it is for both generators or only for generator 1. Functions that this unit does not have are switched off, with the reason.

![The page Generator 1](img/06_generator.png)

| Function | Range |
|---|---|
| Frequency | 100 kHz to 2.7 GHz, steps of 0.1 Hz |
| Level | RF 3 OUT: −90 to +13 dBm; RF 2: −137 to −10 dBm; RF 1: −137 to −27 dBm. Less with modulation, and up to 2.4 dB less below 300 kHz; above 2.2 GHz the data sheet guarantees +5, −16 and −33 dBm |
| AM | 0 to 100 %, tone up to 300 kHz |
| Double, single sideband | Tone up to 300 kHz, ±300 kHz |
| FM | Deviation up to 539 kHz, tone 1 Hz to 50 kHz |
| FM stereo (K14) | Left, right, both or opposite; pilot 19 kHz, tone 1 to 15 kHz |
| FM from AUX 1 (K29) | Your own sound, live: 28 kHz deviation per volt, at most 0.7 V, 100 Hz to 4 kHz. See [below](#livefm) |
| Hopping, pulses | Two frequencies, or on and off, 577 µs each |
| List (K47) | Up to 500 steps of 0.5 to 100 ms, from a table or a CSV file |
| Vector modulator (B17) | Your own I/Q signals of ±0.5 V |
| Clock | 40 MHz divided by a whole number, at REF OUT 2 |

**List**: click on a frequency or a level in the table to change it. Enter goes to the next step, Tab to the next field, Esc cancels. The two buttons above the plot hide the settings or the table, so the plot gets more room.

<a id="livefm"></a>

### Your own sound on the air: FM from AUX 1

With the option K29 a microphone with an amplifier, a PC or a music player at the connector **AUX 1** modulates generator 1. Choose the modulation **FM from AUX 1** and type the deviation: the text below it tells the voltage that gives it, for example 0.18 V for 5 kHz. Generator 2, hopping, pulses, the list and AF OUT do not work at the same time.

The ranges are read from your unit when it connects; the table shows those of a unit with firmware 5.21.

<a id="generator2"></a>

### Generator 2

![The page Generator 2](img/06_generator2.png)

| Function | Range (option B95 or B96) |
|---|---|
| Frequency | 350 to 550, 700 to 1100 and 1400 to 2200 MHz, steps of 2.5 kHz |
| Level | RF 3 OUT: −70 to +9 dBm; RF 2: −90 to −14 dBm; RF 1: −110 to −28 dBm; steps of 1 dB. With AM 8 dB, DSB 5 dB and SSB 2 dB less |
| Modulation | AM, DSB and SSB are the same as at generator 1: the unit has one modulator. FM is not possible |
| Not possible together | One generator at RF 1 and the other one at RF 3 OUT; generator 2 while generator 1 makes FM or steps through its list |

> [!NOTE]
> A two-tone signal without a combiner: choose the same output for both generators, or use **Two tones** on this page. Below about −22 dBm generator 2 can be several dB too low (measured on one unit), so look at both with the spectrum.

<a id="unit"></a>

## Unit

What was read from the unit: model, firmware, options, and all settings it had at the connection. Here you also set its clock, run its self-tests and copy files.

![The page Unit](img/07_unit.png)

<a id="options"></a>

### Which functions need an option

The page Unit tells which options are built in. Every list there can be searched, and the selected lines copied (Ctrl+C). The functions of B17 and B41, and generator 2, are not shown when the unit does not have the option.

| Option | Needed for |
|---|---|
| **B17**: I/Q and IF interface | The choices **Receiver** and **Generator** under "I/Q and IF connectors" on the page [Connections](#connections): vector modulator for your own I/Q signals, I/Q and IF outputs of the receiver, own IF filter<br>The connectors I/Q CH 1, IF 3 RX CH 1 and IF 3 TX CH 1 at the rear<br>The wizard I/Q and IF interface<br>The self-test of this board |
| **B41**: audio | The page Audio, the card Audio outputs, the connectors AF IN, AF OUT, AUX 1 and AUX 2<br>The wizards FM transceiver, FM broadcast receiver, Selectivity and blocking |
| **B95** or **B96**: second generator | Generator 2, two tones, the wizard Intermodulation, the method with two signals of the wizard Selectivity |
| **K14** | FM stereo, the wizard FM broadcast receiver |
| **K29** | FM from AUX 1 |
| **K47** | The list of the generator |
| **U65** | 3 and 5 MHz bandwidth on the page Signal |

> [!NOTE]
> The page [Signal](#signal) and the wizard Phase noise do not need the option B17: they use the I/Q recorder of the receiver, which every unit has.

<a id="clock"></a>

### Clock

The page Unit shows the time of the unit and the difference from the computer. **Set to PC time** makes them equal.

<a id="disk"></a>

### Hard disk

Press **Hard disk** to see the files of the unit: copy screenshots to the computer, or files to the unit (also by dropping them on the list). Names have at most 8 letters and an extension of 3; longer ones are made shorter.

![Hard disk of the unit](img/07_disk.png)

> [!WARNING]
> **Change only files in the folder USERDATA.** The other folders belong to the software of the unit: with a wrong file there it may not start any more. The program asks first.

<a id="tests"></a>

### Self-tests

The unit can test its own hardware. Press **Self-tests** on the page Unit, mark the tests and press **Run the tests**. The table at the right has the measured and the allowed values of the selected test, and what to look at when it fails.

![Self-tests](img/07_tests_3.png)

> [!WARNING]
> **Take antennas off first.** The tests with loops give weak signals at the RF connectors.

The audio part has no test of its own in the unit. This program can test it with a cable from AF OUT to AF IN, or from AUX 2 to AUX 1. The program tells which cables a test needs before it starts.

The button with the sheet makes a **PDF report**: an overview, and the measured and allowed values of the tests that failed, that passed, or both.

Tests that write in the memory of the unit are left out. Its own calibrations are in the window [Calibration](#calunit).

<a id="connections"></a>

## Connections

The table shows what all connectors at the front and at the rear do now, and what they can do; a double click opens the page with their settings. Under **Signal routing at the rear** you choose the reference frequency, the clock, and, with the option B17, the way through the I/Q and IF connectors.

![The page Connections](img/07_connections.png)

<a id="cables"></a>

### Virtual cables of the simulator

With the simulator you choose yourself what is connected: every line is a cable with its two ends, a part that is in it, and its loss. It can go from an output to an input, such as RF 3 OUT to RF 2 or AF OUT to AF IN, or bring a signal from outside: an antenna, an oscillator, a transmitter or a noise source.

![Virtual cables: a filter of your own as a table](img/07_cables.png)

- **Loss**: one value (a negative number is a gain), a usual cable, or a table of loss against frequency. The table can be typed, come from a CSV or S2P file, or from a curve, reference or external loss of the program. So a device that was measured with the real unit can stay in the simulator.
- **One connector has one cable.** Another one at the same connector is taken off and stays in the list: with the check mark you change between a direct connection and your device.
- **Nothing connected**: that input only has noise, and the card CMU 200 at the left warns about it.
- **Wizards** use your device when it is between the connectors that they use. Otherwise they have an example for every step.

<a id="connectors"></a>

### Connectors and highest levels

> [!WARNING]
> **Too much power destroys the input.** When you do not know the level, start with an attenuator of 30 dB. **RF 1 takes 50 W only when none of the options B95, B96 and U99 is installed**; with one of them it is 2 W (+33 dBm).

The program reads the options of the unit when it connects. The range and the highest power of the connected unit are shown at every place where you choose an input or an output: in the panel at the left, in the wizards with their drawings, and in the table of the page Connections. When a signal is stronger than the connector can stand, there is a warning with a sound.

| Connector | Input | Output | Highest power |
|---|---|---|---|
| RF 1 | −40 to +47 dBm; with B95, B96 or U99 to +33 dBm | −137 to −27 dBm | 50 W (+47 dBm) without the options B95, B96 and U99; **2 W (+33 dBm)** with one of them |
| RF 2 | −54 to +33 dBm | −137 to −10 dBm | 2 W (+33 dBm) |
| RF 3 OUT | – | −90 to +13 dBm | Output only: never connect a signal |
| RF 4 IN | −77 to 0 dBm | – | 1 mW (0 dBm); destroyed above +13 dBm (20 mW) |
| I/Q CH 1 (B17) | ±0.5 V | ±1 V EMF | 50 Ω |
| IF 3 RX CH 1 (B17) | 10.7 MHz | +4 dBm | +2 dBm |
| IF 3 TX CH 1 (B17) | 13.85 MHz | −5 dBm | −5 dBm |
| AF IN, AUX 1 (B41) | 50 µV to 30 V, 1 MΩ | – | 30 V |
| AF OUT, AUX 2 (B41) | – | 10 µV to 5 V, less than 4 Ω | 20 mA |
| REF IN | 10 kHz to 52 MHz, 0.5 to 2 V | – |   |
| REF OUT 1, REF OUT 2 | – | The reference; a clock of 40 MHz / 1 to 32 |   |
| AUX 3 | External trigger (TTL): pin 8, ground at pin 1 or 9 to 15; pins 6 and 7 are other inputs | – |   |

SPEECH works only in tests of mobile phones. DATA 1 and DATA 2 are reserved by the maker and have no function.

> [!NOTE]
> Take the cables off connectors that you do not use, or switch the generator off, when you measure weak signals: a strong signal at one connector also reaches the other inputs.

<a id="wizards"></a>

## Wizards

In the reference: [limits](reference/wizards.md#ref-wizard-limits) · [filter](reference/wizards.md#ref-wizard-filter) · [amplifier](reference/wizards.md#ref-wizard-amplifier) · [antenna](reference/wizards.md#ref-wizard-reflection) · [component](reference/wizards.md#ref-wizard-impedance) · [mixer](reference/wizards.md#ref-wizard-mixer) · [noise figure](reference/wizards.md#ref-wizard-noise-figure) · [phase noise](reference/wizards.md#ref-wizard-phase-noise) · [stability](reference/wizards.md#ref-wizard-stability) · [intermodulation](reference/wizards.md#ref-wizard-intermodulation) · [FM transceiver](reference/wizards.md#ref-wizard-transceiver) · [FM receiver](reference/wizards.md#ref-wizard-fm-receiver) · [selectivity](reference/wizards.md#ref-wizard-selectivity)

Press **Wizards** (F9). A wizard asks for the settings, shows how to connect the parts, sets the unit, measures, and shows the results. Every result can be kept, saved, or put in a [PDF report](#report).

- A wizard opens on the full screen.
- Drag the space between the boxes for other sizes, for example to see all results at once. The sizes are the same for all wizards and are remembered; a double click gives the sizes of the start.
- In the plots of the amplifier every curve has its frequency at its left end. The legend is off there; its button shows it.
- **Open on the page Response** closes the wizard and shows the curve on that page, with all its functions.

![The list of wizards](img/d_wizards.png)

| Wizard | Needs | Result |
|---|---|---|
| Check limits | A cable, a LISN or an antenna | PASS or FAIL for a mask, spurious emissions or field strength, with the points closest to the limit |
| Filter, cable or attenuator | 2 cables | Loss, bandwidth, ripple, attenuation; can be stored as an external loss |
| Amplifier: gain and compression | 2 cables, often an attenuator | Gain, 1 dB compression point, highest output, change of the phase with the level |
| Antenna or input match | Directional bridge or coupler, open, short, load | Return loss, VSWR, frequency of the best match |
| Component | A small fixture in the line or to ground | Impedance, and the values of a resistor, coil, capacitor or quartz |
| Mixer or frequency converter | An oscillator, or the second generator | Conversion loss, leakage |
| Device with a noise source | A broadband noise source | Gain over the whole range at once |
| Noise figure | A noise source with known ENR | Noise figure and gain (Y factor) |
| Phase noise | – | dBc/Hz from 20 Hz to 800 kHz, phase error, jitter, with the limit of the unit itself |
| Oscillator stability | A good reference at REF IN, for an absolute result | Frequency error, drift, Allan deviation; a large number to adjust a 10 MHz reference |
| Intermodulation | Second generator | Products and IP3 |
| FM transceiver | Option B41, an attenuator that stands the power of the radio | Power, deviation, distortion, hum and noise of the transmitter; sensitivity, audio and squelch of the receiver |
| FM broadcast receiver | Options K14 and B41 | Signal to noise, stereo separation, pilot tone, distortion, frequency response, sensitivity |
| Receiver: selectivity and blocking | Option B41; second generator for the method with two signals | How much stronger a signal beside the channel may be |
| I/Q and IF interface | Option B17 | Balance and level of I and Q, pins of the connector |

<a id="filterw"></a>

### Example: a filter

| Step 2: the cables without the filter | The result |
|---|---|
| ![Step 2: the cables without the filter](img/w_filter_2.png) | ![The result](img/w_filter_4.png) |

<a id="noise"></a>

### A device with a noise source

A noise source gives all frequencies at once. The wizard measures three spectra: the analyzer alone, the source directly, and the source through the device. The noise of the analyzer is subtracted, and the difference is the gain.

| The spectrum of the source | Gain with the limit by the noise |
|---|---|
| ![The spectrum of the source](img/w_noise_source_2.png) | ![Gain with the limit by the noise](img/w_noise_source_4.png) |

- The spectra of the analyzer and of the source are remembered. For the next device, choose **Use the last one** and measure only the device. This works with the same input, range, bandwidth and external loss. Measure the source again when you change the cable or the source.
- **Also passes** in the results is a second pass band, for example below the band of a band-pass filter, with the lowest point in between.
- RF 4 IN is 20 dB more sensitive than RF 2. Use it when the source is not stronger than 0 dBm in total.
- A strong source looks weaker than it is: −21 dBm at every point of the spectrum (1 MHz bandwidth) can be +10 dBm in total. The program chooses the level setting from the total power, also with the automatic level on the page Spectrum. With a fixed level choose at least the total power minus 6 dB.
- The dashed line is the limit. A deeper stop band needs a stronger source or more averages.
- An active device adds noise of its own. The wizard Noise figure measures that.

<a id="ampm"></a>

### Amplifier: gain and phase in one moment

The wizard Amplifier can also make a **Record with AM**: the level then goes through the whole range 1000 times in a second. The result has the gain (AM/AM, dotted) and the phase (AM/PM, dashed) against the level. The phase matters for digital signals: it turns their points when the level is high.

![Gain and phase of an amplifier at three frequencies](img/27_ampm.png)

Press Record with AM in step 2, with the cables connected to each other, and again in step 3 with the amplifier. When the gain of this record is different from that of the slow level sweep, the amplifier becomes warm or its supply gives way.

<a id="radio"></a>

### Radios: transceiver, broadcast receiver, selectivity

Three wizards test complete radios with the audio connectors of the option B41. The result shows every value beside the usual one of a good radio.

| FM transceiver: the transmitter and the receiver | FM broadcast receiver |
|---|---|
| ![FM transceiver: the result](img/w_transceiver_4.png) | ![FM broadcast receiver: the result](img/w_fm_receiver_3.png) |

> [!WARNING]
> **Transceiver: never without an attenuator.** Use one that stands the power of the radio (5 W: 30 dB, 10 W), also when you only test the receiver: the radio can transmit by accident.

- **Transceiver**: one cable from the antenna socket through the attenuator to RF 2. AF OUT goes to the microphone input, the loudspeaker output to AF IN.
- **Broadcast receiver**: the generator to the antenna input, the left output to AF IN and the right one to AUX 1.
- **Selectivity**: with two signals as in real life, or with one signal at every frequency. The noise of the generators limits it to about 50 dB at 25 kHz and 80 dB from 1 MHz; the gray curve shows this, and the sign &gt; means "at least".

<a id="osc"></a>

### Oscillators: phase noise and stability

**Phase noise** looks at the noise close to the carrier. The gray curve is the limit of the CMU 200 itself. Where your curve lies on it, the results have the sign **≤**: your oscillator is at least as good as this, and possibly much better.

**Oscillator stability** looks at the frequency: how far it is from its nominal value, how it drifts, and the Allan deviation. The large number follows the trimmer of a 10 MHz reference within a second.

| Phase noise, with the limit of the unit in gray | Stability of an oscillator that warms up |
|---|---|
| ![Phase noise with the limit of the unit](img/w_phase_noise_3.png) | ![Oscillator stability: warming up](img/w_stability_3.png) |

<a id="others"></a>

### More examples

| Amplifier: gain and compression | Antenna: return loss and VSWR |
|---|---|
| ![Amplifier: gain and compression](img/w_amplifier_4.png) | ![Antenna: return loss and VSWR](img/w_reflection_4.png) |

| A coil: values from the curve | Noise figure |
|---|---|
| ![A coil: values from the curve](img/w_impedance_4.png) | ![Noise figure](img/w_noise_figure_4.png) |

| Selectivity of a receiver | Third order intercept point |
|---|---|
| ![Selectivity of a receiver](img/w_selectivity_3.png) | ![Third order intercept point](img/w_intermodulation_4.png) |

| Conversion loss of a mixer | I/Q interface: the pins and the signals |
|---|---|
| ![Conversion loss of a mixer](img/w_mixer_4.png) | ![I/Q interface: the pins and the signals](img/w_iq_2.png) |

<a id="examples"></a>

## Examples, step by step

Complete measurements with settings that work. Change the frequencies for your own device. The levels are for a unit with the option B96 (RF 1 and RF 2 take at most 2 W).

<a id="ex-radio"></a>

### Test a handheld radio (5 W, 145 MHz)

With the option B41 the wizard **FM transceiver** does the transmitter and the receiver together. Without it, or for a closer look:

> [!WARNING]
> **Never without an attenuator.** 5 W is more than RF 2 can stand. Use 30 dB that can stand at least 5 W: the unit then gets +7 dBm. Do not connect it to RF 3 OUT or RF 4 IN.

| What | Page and settings | Good |
|---|---|---|
| Power | Input RF 2, External loss 30 dB. Page Power, Wideband | +36 to +38 dBm |
| Frequency error | Page Power, With frequency, bandwidth 30 kHz. No speech | Less than 2.5 ppm: 360 Hz |
| Deviation | Page Signal, bandwidth 50 kHz, 8192 samples, Audio up to 3 kHz, analyze as FM. A tone or speech | At most 5 kHz (channels of 25 kHz) or 2.5 kHz (12.5 kHz) |
| Tone squelch (CTCSS) | The same, view Audio spectrum: the line between 67 and 254 Hz | 0.5 to 1 kHz deviation |
| Harmonics | Page Spectrum, Attenuator Low distortion, table Harmonics up to 5 | More than 60 dB below the carrier |
| Channel beside it | Table Channel power: 16 kHz wide, spacing 25 kHz | More than 60 dB lower |

<a id="ex-air"></a>

### What is on the air?

1. An antenna at RF 4 IN. Take it off when you transmit nearby: this input is destroyed by more than 20 mW.
2. Page Spectrum: start 87.5 MHz, stop 108 MHz (type `87.5M` and `108M`), resolution 30 kHz.
3. Switch on Maximum and let it run for a minute. Peaks shows the frequencies.
4. Right click on a station, **Signal analysis at this frequency**, bandwidth 300 kHz: the view Audio spectrum shows the pilot tone at 19 kHz.
5. For signals that come and go: page Time, waterfall, memory 1 h, one every 1 s.

<a id="ex-interference"></a>

### Find an interference that is there only now and then

1. Set the span to the band where it disturbs, resolution Automatic.
2. Curves Maximum and Now, and **Persistence**. **Statistics of**: all since the reset.
3. Wait. A rare signal stays as a blue spot and in the maximum curve.
4. Page Time: the waterfall tells how often and how long. A regular pattern of 20 ms belongs to the mains (50 Hz).
5. A limit line just above the normal spectrum, with **Sound when the limit is passed**, warns you when it is there. Then switch off devices in the neighborhood one by one.

<a id="ex-weak"></a>

### See a weak signal in the noise

| Setting | Value | Improves |
|---|---|---|
| Input | RF 4 IN | 20 dB against RF 2 |
| Attenuator | Low noise | 9 dB |
| Span | Small: 50 kHz | Makes a narrow resolution possible |
| Resolution | 100 Hz | 40 dB against 1 MHz |
| Curve | Average of 100 | Signals 3 dB above the noise are clear |
| Calibration, Noise | Subtract the noise | Down to 10 dB below the noise |

<a id="ex-emi"></a>

### EMI pre-scan of a device

|  | In the air | In the mains cable |
|---|---|---|
| You need | An antenna with known antenna factor, 3 m from the device | A LISN, and a pulse limiter or attenuator |
| Table | EMI pre-scan, class B at 3 m | Mains (LISN), class B |
| Input | RF 4 IN, at most 1 mW | RF 2, External loss: that of the limiter |
| Range | 30 MHz to 2.7 GHz | 150 kHz to 30 MHz |

1. Page Spectrum, table Limits, **Limits of a range table**: choose the table and fill in the antenna factor. Press **Fit the spectrum** and **Show in the spectrum**.
2. Run with the curve **Maximum**, the device switched off. Keep this curve (F8): it is the neighborhood.
3. Press Reset, switch the device on, turn it and move its cables. What is new comes from the device.
4. Lines within 6 dB of the limit need work. **Check the lines** tells whether the receiver made one itself.
5. For the result, use the wizard **Check limits** and its PDF report.

> [!WARNING]
> A LISN gives strong pulses when the device is switched on or off. Use a pulse limiter, and take the cable off the input at that moment.

<a id="ex-drift"></a>

### Drift of an oscillator

1. Let the CMU 200 warm up for 10 minutes. With the option B12 its own drift is then much smaller than that of most oscillators.
2. Page Spectrum: the oscillator in the center, span 10 kHz, resolution 100 Hz.
3. Page Time: follow **Frequency of the peak**, memory 1 h, one every 5 s. Press Run and switch the oscillator on.
4. The tile Change shows the drift. The cursors A and B give the drift per minute.
5. More exact: the wizard **Oscillator stability**. It sees 0.01 Hz within a second and gives the Allan deviation too.

<a id="ex-filter"></a>

### A band-pass filter for 433.92 MHz

| Setting | Value |
|---|---|
| Generator | RF 3 OUT, 0 dBm |
| Input | RF 2 |
| Start, stop | 423 to 445 MHz, 221 points (steps of 100 kHz) |
| Bandwidth | 10 kHz |
| Follow the level | On, when the stop band is deeper than 70 dB |

1. Connect the cables directly to each other and press **Direct**. The curve must be smooth: accept it.
2. Put the filter in between and press Single.
3. Table Analysis: Device band-pass, Known frequency `433.92M`. Read loss, bandwidth at −3 dB, ripple and attenuation.
4. Keep the curve (F8), adjust or change the filter, and compare.

<a id="ex-cable"></a>

### Loss of a cable, and use it as a correction

1. Wizards, **Filter, cable or attenuator**, device Cable or attenuator, 10 MHz to 2.7 GHz, logarithmic, 201 points, 0 dBm.
2. First the two test cables together, then with the unknown cable in between.
3. The result has the average loss, the slope and the ripple. Regular waves mean a damaged cable or a bad connector.
4. Press **Save as external loss**: from then on all levels are those at the other end of the cable.

| Cable of 1 m | Loss at 100 MHz | Loss at 1 GHz |
|---|---|---|
| RG-174 | 0.3 dB | 1.0 dB |
| RG-58 | 0.15 dB | 0.6 dB |
| RG-213 | 0.07 dB | 0.25 dB |

<a id="ex-amp"></a>

### An amplifier (gain 20 dB)

> [!WARNING]
> Know its highest output power first. More than +20 dBm: put an attenuator behind it. The input of the unit stands 2 W, but the measurement is better with less.

| What | With | Settings | Good for a small amplifier |
|---|---|---|---|
| Gain against frequency | Page Response | Level −30 dBm, 10 MHz to 2 GHz | 20 dB ± 1 dB in its band |
| 1 dB compression | Wizard Amplifier | −40 to 0 dBm, steps of 1 dB | +10 to +18 dBm at the output |
| Harmonics | Page Spectrum | Output 10 dB below the compression, Low distortion | 30 dB lower or better |
| Phase against level | Wizard Amplifier, Record with AM | The same levels | A few °/dB at the compression point |
| IP3 | Wizard Intermodulation | Two tones, 1 MHz apart, −30 to −20 dBm | 10 to 15 dB above the compression point |
| Noise figure | Wizard Noise figure | Noise source 15 dB ENR, RF 4 IN | 0.5 to 4 dB |
| Does it oscillate? | Page Spectrum | No input signal, full span, Maximum | No lines at all |

**Does the gain change while it warms up?** Page Response, **Statistics of** all since the reset, **Envelope** on. Press Run and switch the amplifier on. After ten minutes the line Largest change gives the drift in dB. Press the curved arrow and look again: when the envelope stays narrow, the amplifier is warm.

<a id="ex-antenna"></a>

### Match of an antenna

1. A directional bridge: its source to RF 3 OUT, its reflected output to RF 2.
2. Wizards, **Antenna or input match**, 135 to 155 MHz, 201 points, 0 dBm.
3. Calibrate with Open, Short and Load at the end of the cable, then connect the antenna. The load tells where the bridge itself stops.
4. Look at the lowest point: is it in your band? Too low in frequency: the antenna is too long, make it shorter.
5. VSWR below 1.5 in the whole band is good, below 2 is usable.

<a id="ex-crystal"></a>

### A quartz crystal

1. Solder it in a small fixture in the line. Wizards, **Component**, Quartz crystal, Series.
2. For 12 MHz: 11.99 to 12.03 MHz, 401 points, −20 dBm, bandwidth 1 kHz, wait 10 ms.
3. The curve has a peak (series resonance) and just above it a dip (parallel resonance).
4. The result gives the series resistance (10 to 50 Ω is normal), the capacitance of the housing (3 to 7 pF) and the quality factor (20 000 to 200 000).

<a id="ex-remote"></a>

### A remote control for 433 MHz

1. A small antenna at RF 4 IN, the remote control at 1 m.
2. Page Signal: center 433.92 MHz, bandwidth 300 kHz, 32768 samples.
3. Highest level Fixed at −30 dBm; trigger **Power, wideband**, Medium. Tick **Only records with a signal** and press Run.
4. Press a button of the remote control. The view Level shows the pulses, Pulses their width and period, Analysis tells whether it is on-off keying or FSK.
5. Zoom in on the pulses: short and long ones are usually 0 and 1.
6. Press Stop and go back through the strip Records to a good one. **Digital views** shows its symbols and bits.

<a id="ex-receiver"></a>

### Sensitivity of an FM receiver (option B41)

> [!WARNING]
> With a transceiver: make sure that it cannot transmit, or put 20 to 30 dB in between and type it as External loss.

1. RF 2 to the antenna input, loudspeaker or headphone output to AF IN. Squelch open, volume at half.
2. Generator 1: the channel, −80 dBm, FM with 1 kHz and 3 kHz deviation (1.5 kHz for channels of 12.5 kHz).
3. Page Audio, **Sweep** of the RF level, −125 to −90 dBm, 36 points, filter 300 Hz to 3 kHz.
4. Read the level for 12 dB SINAD: −116 to −120 dBm is good.

<a id="ex-audio"></a>

### An audio amplifier (option B41)

| What | Settings | Good hi-fi |
|---|---|---|
| Gain and distortion | Values against time, 1 kHz, 100 mV | THD+N below 0.1 % |
| Frequency response | Sweep 20 Hz to 20 kHz, logarithmic, 31 points | ±0.5 dB |
| Highest output | Sweep of the level at 1 kHz, into the load | The point of 1 % distortion |
| Noise | Output off, filter A | 90 dB below the highest output |
| Hum | Narrow filter at 50 and 100 Hz | Below the noise |

At most 30 V at the input: 112 W in 8 Ω. An amplifier with a bridge output has no ground at its loudspeaker contacts: never connect the outer contact of the connector there.

<a id="cal"></a>

## Calibration

![Calibration: three losses in series at RF 2, and their total](img/d_calibration_1.png)

| Calibration | Takes away | How |
|---|---|---|
| External loss | The loss of cables, attenuators, filters and amplifiers, for every frequency | Type a table, open a CSV or S2P file, measure the cable with the wizard, or use a direct connection of the page Response |
| Reference frequency | The error of the crystal oscillator | Measure a signal with a known frequency, or connect 10 MHz to REF IN |
| Noise | The noise of the analyzer in a spectrum | Take the signal off and measure, at one level setting or at all of them; then switch on "Subtract the noise" |
| Below 10 MHz | What your unit differs from the one that the numbers of the program were measured with | Without cables in 10 seconds, or with a short cable for one input |
| I/Q offset | The small line at the center of the page Signal | Take the signal off and measure |
| Response | The two cables, or the errors of a bridge | Direct, or open and short, on the page Response |
| In the unit | Errors of the boards of the unit itself | Calibrations of the menu Maintenance, see [below](#calunit) |

**External loss**: every part between the connector and the device has its own line, with a check mark, a name that you can change there, and the place: input or generator, and the connector. The table of the selected line is in the frame with the same color.

**Several parts in series**, for example a cable, an attenuator and another cable: add a line for each of them with the same place. The correction is the sum of all checked ones at each frequency, and the thick line in the plot shows this total. Outside its own frequencies a loss counts as 0 dB. The fixed External loss of the cards Input and Generator is added to it.

**Frequency response**: the plot shows the curve of the reference that is selected. With **Use as external loss** a direct connection comes in the list on the first tab, with the loss of the whole connection. The loss and the reference can be used together: it counts once.

![Calibration: the references of the frequency response with their curve](img/d_calibration_6.png)

<a id="callow"></a>

### Below 10 MHz, for your own unit

The maker does not specify the unit below 10 MHz. The program corrects the level there with numbers of one unit. **Measure without cables** finds out how much your unit differs: RF 1 and RF 2 are output and input at the same time, and nothing may be connected. For RF 4 IN a short cable is more exact: **Measure with this cable**.

![Calibration below 10 MHz](img/d_calibration_4.png)

<a id="calunit"></a>

### Calibrations in the unit

The unit can calibrate some of its own boards: audio, FM modulation, settling time, and boards for mobile phones. It stores the result in its own memory and uses it also without this program. **This is not needed regularly**: only after new firmware, after a repair, or when a test shows an error.

> [!WARNING]
> **Take everything off the unit first**, and let it warm up for 30 minutes. The unit overwrites its stored data: the old data cannot be brought back. Do not switch it off before it is ready.

The maker of this program has not started these calibrations on a real unit. The result is that of the unit itself, the same as from its menu Maintenance.

<a id="curves"></a>

## Stored curves and setups

- Click selects a curve, the eye shows or hides it, a double click opens its properties, where you can also write notes. Hold the mouse on a curve for a summary. A right click has more functions: calculate, use as a limit line, use as an external loss.
- The button at the right of the page names opens and closes the list, also when it is still empty. The list closes when its last curve is removed. Pages without curves (generators, Unit, Connections) do not have this button. The plus above a plot puts curves in it.
- Open CSV files of this and other programs, or Touchstone files (S1P, S2P). They can also be dropped on the window.
- The list is remembered when the program closes. The disk button saves it in one CSV file.
- A **setup** (buttons at the top right) has all settings of the program. It never switches the generator on.

<a id="report"></a>

## PDF report

The button with the sheet, at the top right and beside the results of every wizard, makes a document of what you see: results, plots and tables, with the settings and your notes. Choose which pages must be in it.

![The window for a PDF report](img/27_report.png)

The plots are drawn on white paper with sharp lines, with the axes, markers and curves that are visible now. Switch **Data of the unit** off when others may not see the serial number.

<a id="reference"></a>

## Reference: every box, button and menu

- [Using the program and the plots](reference/using-the-program-and-the-plots.md): 17 pages
- [Connection and unit](reference/connection-and-unit.md): 12 pages
- [Measuring](reference/measuring.md): 10 pages
- [The generator](reference/the-generator.md): 19 pages
- [Stored curves](reference/stored-curves.md): 8 pages
- [Page Spectrum](reference/page-spectrum.md): 27 pages
- [Page Time](reference/page-time.md): 7 pages
- [Page Signal](reference/page-signal.md): 17 pages
- [Page Power](reference/page-power.md): 12 pages
- [Page Response](reference/page-response.md): 17 pages
- [Page Audio](reference/page-audio.md): 15 pages
- [Wizards](reference/wizards.md): 16 pages

The same pages as **What's this?** in the program. Click on a title to open it. Each page tells what the part does, gives typical values, and lists all its buttons, settings and the items of the right mouse button.

<a id="data"></a>

## Data sheet summary

|  | CMU 200 (data sheet version 09.00) |
|---|---|
| Reference | TCXO: 1·10⁻⁶ per year. Option B11: 2·10⁻⁷ per year. Option B12: 3.5·10⁻⁸ per year |
| Reference input | 10 kHz to 52 MHz, 0.5 to 2 V rms, 50 Ω |
| Generator level, 20 to 35 °C | RF 1, RF 2: 0.6 dB up to 2.2 GHz, 0.8 dB above. RF 3 OUT: 0.8 dB up to 2.2 GHz, 1.0 dB above; from 10 MHz |
| Harmonics of the generator | RF 1, RF 2: 30 dB below the carrier from 200 MHz to 2.2 GHz (20 dB from 10 to 200 MHz). RF 3 OUT: 20 dB, up to +10 dBm |
| Other lines of the generator | 40 dB below the carrier, more than 5 kHz beside it |
| Phase noise, generator | −100 dBc/Hz at 20 to 250 kHz, −110 dBc/Hz from 250 kHz |
| Phase noise, receiver | −100 dBc/Hz at 20 to 250 kHz, −110 dBc/Hz up to 400 kHz, −118 dBc/Hz from 400 kHz |
| Power, selective, 20 to 35 °C | RF 1, RF 2: 0.5 dB from 50 MHz to 2.2 GHz, 0.7 dB above. RF 4 IN: 0.7 dB, 0.9 dB above |
| Power, wideband | RF 1: 0.5 dB from +20 dBm. RF 2: 0.5 dB from +6 dBm. RF 4 IN: 0.8 dB from −19 dBm; 50 MHz to 2.7 GHz |
| Lines of the receiver itself | 50 dB below the signal (Low distortion, 20 MHz to 2.2 GHz, except 1816.115 MHz) |
| Harmonics of the receiver | RF 1, RF 2: 30 dB; RF 4 IN: 20 dB below the signal (50 MHz to 1.1 GHz) |
| Match (VSWR) | RF 1, RF 2: 1.2 up to 2 GHz, 1.6 up to 2.7 GHz. RF 3 OUT, RF 4 IN: 1.5 up to 2.2 GHz |
| FM | Deviation uncertainty 5 %, distortion 2 % at 1 kHz and 80 kHz deviation |

<a id="measured"></a>

### Measured on one unit

Values of a CMU 200 with firmware 5.21, with a cable from RF 3 OUT to RF 2. They show what to expect; your unit can be different.

| Quantity | Value |
|---|---|
| Spectra | 14 per second above 10 MHz; 3 per second for 100 kHz to 10 MHz with a resolution of 30 kHz |
| Level below 10 MHz, corrected | Within about 0.5 dB from 100 kHz at RF 2 and RF 4 IN, from −50 to −10 dBm, against a generator |
| Response | 20 to 23 points per second, repeatable within 0.02 dB |
| Noise of RF 2 | −142 dBm/Hz (noise figure about 32 dB) |
| Noise of RF 4 IN | −163 dBm/Hz (noise figure about 12 dB) |
| Noise source of +10.5 dBm at RF 2 | Flat to 1 GHz; 45 dB above the analyzer on average. The same connection measured twice: 0 dB ± 0.2 dB from 10 MHz to 2.7 GHz |
| Phase noise at 1 GHz, generator and receiver together | −81 dBc/Hz at 100 Hz, −92 at 1 kHz, −105 at 10 kHz, −104 at 100 kHz, −125 at 500 kHz |
| Leakage between the connectors | A signal of +11 dBm at RF 2 also arrived at the inputs that were not selected: 53 to 93 dB lower at RF 4 IN, but only 18 to 68 dB lower at RF 1 (100 MHz to 2.6 GHz) |
| RF 3 OUT above 2.2 GHz | +13 dBm was still correct up to 2.7 GHz |
| Intermodulation of the unit itself | 72 to 77 dB below two equal tones |
| AM 50 %, FM 20 kHz | Measured back as 50.9 % and 20.6 kHz |
| Stability of the measurement itself | Allan deviation after 0.5 s: 2·10⁻¹⁰ at 10 MHz, 2·10⁻¹² at 1 GHz |
| Level steps of the generator and receiver | 1.5 dB at 1200 and 2200 MHz; a calibration takes them away |

<a id="devices"></a>

### Checked with real devices

Each device was measured with the wizard, and point by point with the power meter as a comparison.

| Device | Result | Difference |
|---|---|---|
| Amplifier, 5 W | 46 to 49 dB gain from 10 to 100 MHz | 0.1 dB |
| Active mixer (AD831) | +4 dB at an output of 10 MHz, 0 dB at 50 MHz, −20 dB at 200 MHz | 0.2 dB |
| Low-pass and high-pass filter | −3 dB at 355 MHz and at 523 MHz | 0.35 dB |
| Ceramic filter 10.7 MHz in 50 Ω | 217 kHz wide, 21 dB loss | 0.1 dB |
| Attenuators of 10 and 3 dB | 9.97 and 3.14 dB | 0.1 dB |
| Resistors of 33 and 75 Ω, with a bridge | VSWR 1.47 to 1.57 up to 200 MHz | 0.1 dB |
| Signals with a known phase noise | At 100 Hz and 1 kHz beside the carrier | 0.5 dB |

<a id="trouble"></a>

## Problems and solutions

| Problem | Solution |
|---|---|
| No connection | Is the address right (Setup &gt; Remote on the unit)? With RS-232: does the cable have the control lines ([RS-232](#rs232))? Does another program use the interface? The button with the magnifying glass in the connection window looks for instruments. |
| Orange line "Overload" | The level is too high for the setting. Choose Automatic, a higher level, or an attenuator. |
| A spectrum takes very long | Look at the time in the list **Resolution**. Choose a wider one or a smaller span; **Automatic** is always fast. See [Resolution, points and time](#long). |
| Orange line about very low levels | The unit works with steps: more than 100 dB below its level setting it shows nothing. Choose the highest level Automatic, or a lower one. |
| The analysis is wrong | Tell what you know: the kind, the frequency, the bandwidth. |
| The noise is high | Use a smaller resolution bandwidth, a lower highest level, Low noise, or RF 4 IN. |
| A line that should not be there | Press **Check the lines** in the table Peaks, see [Is this line real?](#clean) |
| The limits are far too high or too low | Look at **Limits in**: dBµV/m, dBµV and dBm are very different numbers. For a field strength the antenna factor is needed. |
| Short wave: many weak lines everywhere | A strong station overloads the receiver, because there is no filter in front of it. Put 10 or 20 dB in front of the input. |
| Frequencies are a little wrong | Correct the reference: Calibration, Reference frequency. |
| "Not locked" | The external reference is missing or has another frequency than the one that was typed. |
| The power jumps by several dB | The signal has AM, and **Reading** is Momentary: choose Average power, and a time much longer than one period of the modulation. |
| Wideband shows more than Selective | Wideband is the peak power, and of everything at the connector. This is normal with noise, AM and digital signals. |
| A result has the sign ≤ or &gt; | The CMU 200 itself is the limit: the device is at least as good as this value. |
| Waves in a response curve above 1 GHz | Put attenuators of 6 to 10 dB at both ends of the device, and calibrate with them. |
| Pulses move through the picture | Use a trigger: RF power for strong signals, IF power for weak ones. |
| "Waiting for the trigger" does not end | No signal arrives at AUX 3: look at the pin (8), the ground (1), the edge and the level (TTL). Or choose None as the trigger. |
| Not calibrated (orange) | The range, the connectors or the cables changed. Press Direct again. |
| The screen of the unit shows "Remote" | This is normal. The key LOCAL on the unit gives the control back to its keys; disconnect first. |
| Connection lost | The program tries again every 5 seconds and goes on. |
| Audio: distortion of several per cent with only a cable, tones of a multitone not equal | The audio part can get out of step: only tones at multiples of 375 Hz are clean then. The self-test "Audio part" finds this. Switch the unit off and on again. |
| "No tone arrives" | Is the device between the right connectors? AF OUT belongs to AF IN, AUX 2 to AUX 1. |
| Something else | The log (at the bottom right) shows all messages. Select lines there and press **Copy** to look up an error; a right click on the message at the bottom left copies it too. Settings &gt; **Write all commands in the log** adds every command. |

<a id="keys"></a>

## Keys

| Key | Function |
|---|---|
| <kbd>F1</kbd> | This help |
| <kbd>Shift</kbd> + <kbd>F1</kbd> | What's this? |
| <kbd>F4</kbd>, <kbd>Shift</kbd> + <kbd>F4</kbd> | Starts or stops generator 1, generator 2 |
| <kbd>F5</kbd> | Run or stop |
| <kbd>Esc</kbd> | Stops every measurement, a calibration or a self-test |
| <kbd>F7</kbd> | Single |
| <kbd>F8</kbd> | Keep: puts the visible curves in the list |
| <kbd>F9</kbd> | Wizards |
| <kbd>←</kbd> <kbd>→</kbd> | Pages Spectrum and Time: the center half a span lower or higher. Page Signal: half of the bandwidth. With <kbd>Shift</kbd>: a tenth |
| <kbd>↑</kbd> <kbd>↓</kbd> | Pages Spectrum and Time: span half or twice as large |
| <kbd>Ctrl</kbd> + <kbd>←</kbd> <kbd>→</kbd> | Page Time: previous and next spectrum. Page Signal: previous and next record. With <kbd>Shift</kbd> too: 10 |
| <kbd>Home</kbd> <kbd>End</kbd> | Pages Time and Signal: the oldest and the newest one |
| <kbd>Space</kbd> | Page Time: plays the memory, or pauses |
| <kbd>Delete</kbd> | Removes the selected curves from the list; in a table: the selected marker, limit line, range, step or external loss |
| Wheel, <kbd>Ctrl</kbd> + wheel, <kbd>Shift</kbd> + wheel | Zoom both axes, only horizontally, only vertically |
| Middle click, middle drag | Fit all one time, zoom into a rectangle |

<a id="donation"></a>

## Do you like this application?

> [!NOTE]
> It is free. If it is useful to you, please make **a donation to a good cause of your own choice**: health, nature, children, research, or help close to your home. Any amount makes a difference there. Thank you!

<a id="license"></a>

## License and disclaimer

CMU 200 Control was written by Wim Huyghe with the help of AI tools. It is free software under the [MIT license](../LICENSE). No guarantees are offered for correct operation; use it at your own risk. It has no association with Rohde &amp; Schwarz. The names are trademarks of their owners.

| Part | License | Used for |
|---|---|---|
| ScottPlot | MIT | Plots |
| SkiaSharp with Skia, HarfBuzz | MIT, with parts under BSD, Apache 2.0, zlib and others | Drawing, used by ScottPlot |
| OpenTK, GLWpfControl | MIT, with a part under BSD | Used by ScottPlot |
| GLFW | zlib | Used by OpenTK |
| .NET, System.IO.Ports | MIT; some files of the runtime in the self-contained builds: Microsoft .NET Library License and Windows SDK License | Runtime, windows, serial ports |

The complete texts are in the [licenses of the libraries](../THIRD-PARTY-NOTICES.txt). They are also in the window About.
