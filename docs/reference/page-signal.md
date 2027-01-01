<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-signal"></a>

# Page Signal

[Reference](README.md) · [Help](../HELP.md)

[Signal](#ref-tab-signal) · [Signal record](#ref-signal-settings) · [Center](#ref-signal-center) · [Bandwidth of the record](#ref-signal-filter) · [Samples](#ref-signal-samples) · [Memory of the records](#ref-signal-memory) · [Remove the frequency offset](#ref-signal-offset) · [Analysis of a signal](#ref-signal-analysis) · [Digital modulation](#ref-digital-modulation) · [Part and resolution](#ref-signal-part) · [Demodulation](#ref-demodulation) · [Sound](#ref-sound) · [Views](#ref-signal-view) · [Trigger](#ref-trigger) · [Power](#ref-tile-signal-power) · [Peak](#ref-tile-papr) · [Carrier](#ref-tile-carrier)

<a id="ref-tab-signal"></a>

### Signal

Records the signal itself (I and Q) for a short time, and shows it in many ways. A spectrum tells how strong the frequencies are; a record also tells **when** and with which **phase**. So you see how a signal is modulated, and how a pulse looks.

#### Quick start

1. Find the signal on the page Spectrum, right click on it, "Signal analysis at this frequency".
2. Choose a [bandwidth](#ref-signal-filter) that is somewhat wider than the signal, and press Run.
3. Choose what each of the four plots shows, with the list at its left top: see [Views](#ref-signal-view).
4. The view Analysis tells what kind of signal it is, with its values.

The borders between the four plots can be dragged; a double click on a border makes them equal again.

Every record stays in the memory for some time: press Stop and look back in the box Records, see [Memory of the records](#ref-signal-memory). For signals that send data there are the constellation, the eye diagram and the bits: see [Digital modulation](#ref-digital-modulation).

#### Typical settings

| Signal | Bandwidth | Samples | Views |
|---|---|---|---|
| Radio telephone FM | 50 kHz | 8192 | FM, Audio spectrum, Spectrum, Analysis |
| Aircraft AM | 50 kHz | 8192 | AM, Audio spectrum, Level, Analysis |
| FM broadcast | 300 kHz | 16384 | FM, Audio spectrum, Spectrogram |
| Remote control 433 MHz | 300 kHz | 16384 | Level, Frequency, Pulses, Analysis |
| Data, for example QPSK | 2 to 10 × the symbol rate | 8192 | Constellation, Eye diagram, Digital results, Bits |
| GSM pulse | 500 kHz | 8192 | Level, Phase, Spectrum |
| Weak line beside a carrier | 50 kHz | 32768 | Spectrum with the window Blackman-Harris |

To hear what is in the signal: the card [Sound](#ref-sound) plays the demodulated record on the loudspeaker of the PC.

This page does not need the option B17: it uses the I/Q recorder of the receiver, which every unit has.

#### The plot

- **Fit all** (middle click in the plot) scales the axes one time to all data. It never switches Auto X or Auto Y on.
- **Auto X** and **Auto Y** keep the axes at the data while new curves arrive; zooming or moving switches them off.
- **Axis limits**: type the lowest and highest value of every axis. The pin beside a value keeps that one limit fixed while the other one still follows the data. The button is green as long as a limit is fixed. More: [Limits of the axes](using-the-program-and-the-plots.md#ref-scale-button).
- **Ruler**: a vertical line that follows the mouse and shows the values of all curves.
- **Cursors**: lines that stay, to measure differences. More: [Cursors](using-the-program-and-the-plots.md#ref-cursors).
- **Legend**: its position and its background. Normally it is in the plot at the upper right and transparent.
- **Disk**: copy the data, export it as CSV, copy or save the picture. More: [Export](using-the-program-and-the-plots.md#ref-export).
- **Own window**: takes the plot out of the main window. More: [A plot in its own window](using-the-program-and-the-plots.md#ref-own-window).

The buttons above every plot have the same order: what is shown, then the scales, then ruler, cursors and legend, and at the end the disk and the own window. When there is no room for all of them, the last ones are behind the "…" button.

#### Mouse

| Do this | Result |
|---|---|
| Drag with the left button | Moves the plot |
| Wheel | Zooms at the mouse |
| Ctrl + wheel | Zooms only horizontally |
| Shift + wheel | Zooms only vertically |
| Wheel above an axis | Zooms only that axis |
| Drag with the middle button | Zooms into a rectangle |
| Click with the middle button | Fit all |
| Right button | Menu for that place |

#### Size

Every space between two boxes with a plot can be dragged for other sizes, on all pages, in the wizards and in the calibration window. The sizes are remembered. A double click in that space gives the sizes of the start.

#### The boxes of this page

| Name | What it does |
|---|---|
| Spectrum |   |
| Level |   |
| Frequency |   |
| Analysis |   |
| [Records](#ref-signal-memory) |   |
| [Signal record](#ref-signal-settings) |   |
| [Memory](#ref-signal-memory) |   |
| [Analysis](#ref-signal-part) |   |
| [Sound](#ref-sound) |   |
| [Statistics](#ref-tile-papr) |   |
| [Digital modulation](#ref-digital-modulation) |   |

#### Results

| Name | What it does |
|---|---|
| [Signal](#ref-signal-analysis) | The kind of signal that was found in the record, and how certain that is. |
| [Frequency](#ref-tile-carrier) | The frequency of the signal, the generator or the tone, depending on the page. |
| [Power](#ref-tile-signal-power) | The average power of the part of the record that is analyzed. |
| [Peak](#ref-tile-papr) | The highest power in the record against its average. A carrier has 0 dB, noise and digital signals 8 to 12 dB. |
| [Residual FM](#ref-signal-analysis) | How much the frequency of an unmodulated carrier moves by itself, r.m.s. The data sheet of the unit guarantees less than 50 Hz of its own. |
| [Residual AM](#ref-signal-analysis) | How much the level of an unmodulated carrier moves by itself, r.m.s. The data sheet of the unit guarantees less than 0.02 % of its own. |

#### Buttons

| Name | What it does |
|---|---|
| [Keep](stored-curves.md#ref-keep) | Puts the curve in the list (F8: the curve of the first plot that has one)<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| Fit all | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| [Auto Y](using-the-program-and-the-plots.md#ref-scale-button) | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| Previous view | Undo the last zoom or scroll<br>Works several times, one step for each zoom or scroll. The same is in the menu of the right mouse button. |
| [Axis limits](using-the-program-and-the-plots.md#ref-scale-button) | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| Ruler | A line that follows the mouse and shows the values of the curves<br>Also shows the values when the mouse stands still. For a difference use the two cursors. |
| [Cursors A and B](using-the-program-and-the-plots.md#ref-cursors) | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| [Cursors C and D](using-the-program-and-the-plots.md#ref-cursors) | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |
| Legend | Position and background<br>The names of the curves beside their colors. Normally at the upper right in the plot, without a background, so it takes no room. The menu has other places, and a background for when curves run behind it. |
| [Open curves from CSV or Touchstone files; they can also be dropped on the window](stored-curves.md#ref-open-curves) | Also files of other programs: the first column is the frequency or the time. Of an S2P file the curve S21 is used. The curves come in the list Stored curves. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |

#### Settings

| Name | What it does |
|---|---|
| [Views](#ref-signal-view) | What this plot shows<br>Choices: Spectrum · Spectrogram · Level · I and Q · Frequency · Phase … Digital results |

#### Table

| Name | What it does |
|---|---|
| Columns | Result, Value, Remark |

#### Right mouse button

| Name | What it does |
|---|---|
| Save image… | Saves the plot as a picture: PNG, JPEG, BMP, or SVG with sharp lines at any size. |
| Copy image to clipboard | Copies the plot as a picture, ready to paste in a document or a message. |
| Previous view (undo zoom / scroll) | Goes back to the part of the plot that you saw before the last zoom or scroll. It can be used several times, one step for each. |
| Cursor A here | Puts the vertical line A exactly under the mouse. One line alone shows the values of all curves at that place. |
| Cursor B here | Puts the vertical line B exactly under the mouse. Together with A you see the differences and the slope between the two. |
| Horizontal cursor C here | Puts the horizontal line C at the level under the mouse. |
| Horizontal cursor D here | Puts the horizontal line D at the level under the mouse. Together with C you see the difference. |
| Analyze from here | Only the part of the record behind this time is analyzed. For plots against time. |
| Analyze up to here | Only the part of the record before this time is analyzed. Together with "Analyze from here" you choose for example one pulse. |
| Help: mouse navigation and zoom shortcuts… | A small window with everything that the mouse and the keys do in a plot. |

<a id="ref-signal-settings"></a>

### Signal record

The unit records up to 32768 samples of I and Q. The line below tells the length and the resolution.

I and Q are the two halves of a signal: I is the part in step with the center frequency, Q the part that is a quarter of a period behind. Together they hold everything: level, frequency and phase.

| Setting | Decides |
|---|---|
| [Center](#ref-signal-center) | Which frequency is 0 Hz in the record |
| [Bandwidth](#ref-signal-filter) | How wide, and how many samples in a second |
| [Samples](#ref-signal-samples) | How long |
| [Trigger](#ref-trigger) | When it starts |

#### Buttons

| Name | What it does |
|---|---|
| [To the carrier](#ref-signal-center) | Moves the center to the frequency of the signal in this record<br>Then the frequency offset is nearly 0, and the phase and the vector diagram stand still. |
| [Half of the bandwidth lower (left arrow key; with Shift a tenth of the bandwidth)](#ref-signal-center) | With Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the left edge of the record comes to the middle. |
| [Half of the bandwidth higher (right arrow key; with Shift a tenth of the bandwidth)](#ref-signal-center) | With Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the right edge of the record comes to the middle. |

#### Settings

| Name | What it does |
|---|---|
| [Center](#ref-signal-center) | Range: 50 kHz … 2.7 GHz<br>Center frequency of the record |
| [Bandwidth](#ref-signal-filter) | Bandwidth of the record. Flat (Nyquist): the same level over the whole bandwidth, for spectra and power. Gauss: no ringing on pulses.<br>A narrow filter takes fewer samples per second, so the record becomes longer.<br>Above 2 MHz only with the option U65. At most twice the center frequency: a wider record goes past 0 Hz and has the mirror image of the signal in it.<br>Choices: 50 kHz flat · 100 kHz flat · 200 kHz flat · 286 kHz flat · 500 kHz flat · 1 MHz flat · 2 MHz flat · 50 kHz Gauss · 100 kHz Gauss · 200 kHz Gauss · 300 kHz Gauss · 500 kHz Gauss · 1 MHz Gauss |
| [Samples](#ref-signal-samples) | Number of samples of a record. Fewer samples give more records per second, more samples a longer record and a finer resolution of the spectrum.<br>In gray: about how many records per second the unit can send.<br>Choices: 256 · 512 · 1024 · 2048 · 4096 · 8192 · 16384 · 32768 |
| [Trigger](#ref-trigger) | What starts a record. It starts exactly at the trigger, or as many samples before or after it as Start tells.<br>External: a digital signal (TTL) at the connector AUX 3 at the front.<br>Power: when the signal rises above a level; wideband sees everything at the connector (not at RF 4 IN), at the frequency only the signal there.<br>Choices: None: free running · Power, wideband · Power at the frequency · External (AUX 3) |

<a id="ref-signal-center"></a>

### Center

The center of the record. The arrows at both sides move it by half of the bandwidth; the keys left and right do the same, with Shift a tenth. The button beside it moves it to the carrier.

A signal exactly at the center is on top of the small direct voltage of the recorder. For weak signals 50 kHz beside it is often better, or measure the I/Q offset in the [Calibration](measuring.md#ref-calibration).

#### Buttons

| Name | What it does |
|---|---|
| To the carrier | Moves the center to the frequency of the signal in this record<br>Then the frequency offset is nearly 0, and the phase and the vector diagram stand still. |
| Half of the bandwidth lower (left arrow key; with Shift a tenth of the bandwidth) | With Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the left edge of the record comes to the middle. |
| Half of the bandwidth higher (right arrow key; with Shift a tenth of the bandwidth) | With Ctrl the arrow keys go through the records of the memory. The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the right edge of the record comes to the middle. |

#### Settings

| Name | What it does |
|---|---|
| Center | Range: 50 kHz … 2.7 GHz<br>Center frequency of the record |

<a id="ref-signal-filter"></a>

### Bandwidth of the record

- **Flat** (Nyquist): the same level over the whole bandwidth. For spectra and power.
- **Gauss**: does not ring. For pulses.

The narrower the filter, the longer the record and the finer the resolution:

| Bandwidth | Samples in a second | Length of 32768 samples | Finest resolution |
|---|---|---|---|
| 50 kHz | 200 000 | 164 ms | 6 Hz |
| 100 kHz | 400 000 | 82 ms | 12 Hz |
| 200 kHz | 1 million | 33 ms | 30 Hz |
| 300 and 500 kHz | 2 million | 16 ms | 61 Hz |
| 2 MHz | 4 million | 8 ms | 122 Hz |

Choose it 1.5 to 2 times the width of the signal. Too narrow: the edges of the modulation are cut off, so deviation and pulses are measured wrong. Too wide: more noise, and signals beside it come in.

3 and 5 MHz need the option U65; without it they are not in the list.

Below 2.5 MHz the list becomes shorter: the bandwidth is at most twice the center frequency. A wider record goes past 0 Hz and then also has the mirror image of the signal in it. At 500 kHz the widest one is 1 MHz.

#### Settings

| Name | What it does |
|---|---|
| Bandwidth | Bandwidth of the record. Flat (Nyquist): the same level over the whole bandwidth, for spectra and power. Gauss: no ringing on pulses.<br>A narrow filter takes fewer samples per second, so the record becomes longer.<br>Above 2 MHz only with the option U65. At most twice the center frequency: a wider record goes past 0 Hz and has the mirror image of the signal in it.<br>Choices: 50 kHz flat · 100 kHz flat · 200 kHz flat · 286 kHz flat · 500 kHz flat · 1 MHz flat · 2 MHz flat · 50 kHz Gauss · 100 kHz Gauss · 200 kHz Gauss · 300 kHz Gauss · 500 kHz Gauss · 1 MHz Gauss |

<a id="ref-signal-samples"></a>

### Samples

More samples give a longer record and a finer resolution. The transfer from the unit decides the speed; the gray text tells about how many records per second are possible.

| Samples | Records per second (GPIB) |
|---|---|
| 2048 | About 13 |
| 8192 | About 4 |
| 32768 | About 1 |

The record must be long enough for at least a few periods of what you want to see: 5 periods of a tone of 100 Hz are 50 ms.

#### Settings

| Name | What it does |
|---|---|
| Samples | Number of samples of a record. Fewer samples give more records per second, more samples a longer record and a finer resolution of the spectrum.<br>In gray: about how many records per second the unit can send.<br>Choices: 256 · 512 · 1024 · 2048 · 4096 · 8192 · 16384 · 32768 |

<a id="ref-signal-memory"></a>

### Memory of the records

The last records stay in the memory, so you can look at a result that passed too fast.

1. Press Stop when you saw something. While a measurement runs, a click in the strip stops it too.
2. The strip Records under the plots has one column for each record: its spectrum in colors, the newest one at the right. Click or drag to see that record in all plots.
3. Ctrl with the arrow keys goes one record back or forward, with Shift too 10 records. Home is the oldest one, End the newest one.

- **Time window**, in the card Memory: how many seconds are kept. The gray text tells about how many records that are.
- Older records disappear by themselves. The memory takes at most 1 GB, in the 32-bit version 200 MB; "full at" tells when that comes first.
- The view, the analysis and the filters can still be changed: they are calculated again for the record that you look at.
- The disk above the strip saves the list of the records, with their time, level and kind, as a CSV file.
- The strip can be made higher (drag its upper border) and can have its own window.

#### Example: a remote control

Run, press the button of the remote control, Stop. Go through the strip to the columns with a bright line: these are the records with the signal.

#### Buttons

| Name | What it does |
|---|---|
| Clear the memory | All records are gone, also the one that you look at. The next one starts a new strip. |
| The oldest record (Home) | Goes to the first record that is still in the memory. |
| Previous record (Ctrl + left arrow key; with Shift too: 10 records) | One record older. |
| Next record (Ctrl + right arrow key; with Shift too: 10 records) | One record newer. |
| Back to the newest record (End) | The plots follow the measurement again. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |

#### Settings

| Name | What it does |
|---|---|
| Time window | How many seconds of records stay in memory, to look at them again after Stop: in the strip under the plots, or with Ctrl and the arrow keys. Older ones are removed.<br>In gray: about how many records that are with the present settings. A record of 8192 samples needs 64 kB.<br>Choices: Off · 10 s · 20 s · 30 s · 1 min · 2 min · 5 min · 10 min · 20 min · 30 min |

<a id="ref-signal-offset"></a>

### Remove the frequency offset

The signal is almost never exactly at the center, so its phase turns all the time. This turns it back. Use it for the vector diagram and the phase: a vector diagram without it is a circle, whatever the modulation is.

The view Analysis tells how large the offset is, also as an error in ppm.

#### Settings

| Name | What it does |
|---|---|
| Remove the frequency offset | For phase, vector diagram and the difference in frequency: the carrier is turned back to the center, so its small offset does not turn the picture |
| Swap I and Q | Mirrors the spectrum, for example behind a mixer with a higher oscillator frequency<br>Then what was above the center is below it. Use it when the spectrum looks like a mirror picture, for example behind a converter. |

<a id="ref-signal-analysis"></a>

### Analysis of a signal

The program looks what kind of signal is in the record and measures the values that belong to it. The view Analysis shows them in a table.

#### What do you know?

Leave open what you do not know. Everything that you fill in makes the result more reliable:

- **Analyze as**: Automatic finds the kind by itself: unmodulated carrier, AM, FM, FSK, pulses, two carriers, or a wideband signal. With a chosen kind the values of that kind are measured, whatever the signal looks like. Phase modulation with one tone looks the same as FM: choose it to read radians. Signals that send data (QPSK, QAM and others) are named too: see [Digital modulation](#ref-digital-modulation).
- **Known frequency**: the record goes to this frequency, only the signal near it is analyzed (also when there is a stronger one beside it), and its error is shown in Hz and ppm.
- **Known bandwidth**: everything beside it is filtered away.
- **Known rate**: modulation frequency, symbol rate or repetition rate, to compare with the measured one.

#### A signal that is there only now and then

Tick "Only records with a signal" and press Run. The program leaves out the records with only noise, and the last one with a signal stays visible. The text at the bottom right tells that it is waiting. Single shows every record.

#### Certainty

Every result comes with checks: does the signal look like the chosen kind, do frequency, bandwidth and rate agree, is it strong enough, does it fit in the record. High: all checks are good. Medium: one is not. Low: more than one, or an important one. The table tells what to change.

#### Example: how good is this radio telephone?

| Fill in | Look at |
|---|---|
| Known frequency: its channel, for example 446.00625M | Error: at most 2.5 ppm is usual (1.1 kHz at 446 MHz) |
| Analyze as FM, with a tone of 1 kHz in the microphone | Deviation: at most 2.5 kHz for 12.5 kHz channels |
| Analyze as carrier, without speech | Residual FM: hum and noise |

Read [Connector of the input](measuring.md#ref-input-connector) before you connect a transmitter: a handheld radio needs an attenuator of 20 or 30 dB.

#### Settings

| Name | What it does |
|---|---|
| Analyze as | The kind of signal. Automatic: the program finds out what it is.<br>With a chosen kind the values of that kind are measured, and the checks tell whether the signal looks like it.<br>The two plots in the middle change to the views that belong to the chosen kind.<br>Choices: Automatic · Unmodulated carrier · AM · FM · Phase modulation · FSK (two frequencies) · Pulses or on/off keying · Two carriers · Wideband or noise |
| Known frequency | Range: 0 … 2.7 GHz<br>The frequency where the signal should be: the center of the record goes there, only a signal near it is analyzed, and its error is shown<br>Empty or 0 = not known. |
| Known bandwidth | Range: 0 … 5 MHz<br>The expected bandwidth of the signal: everything beside it is filtered away<br>Empty or 0 = not known. |
| Known rate | Range: 0 … 5 MHz<br>The expected modulation frequency, symbol rate or repetition rate, to compare with the measured one<br>Empty or 0 = not known. |
| Only records with a signal | For a transmitter that is on the air only now and then: Run leaves out the records without a signal, so the last one with a signal stays visible.<br>Single shows every record. |

<a id="ref-digital-modulation"></a>

### Digital modulation

For signals that send data: finds the kind of modulation and the symbol rate, shows how good the signal is, and gives the bits.

1. Record the signal with a [bandwidth](#ref-signal-filter) of 2 to 10 times its symbol rate, and some hundreds of symbols in the record.
2. Press the button "Digital views" in this card: the four plots change to Constellation, Eye diagram, Digital results and Bits. Press it again to go back.
3. Leave everything at Automatic first. Then fill in what you know.

It knows on-off keying (OOK), 2-FSK with GFSK and MSK, 4-FSK, BPSK, QPSK, π/4-DQPSK, 8-PSK, 16-QAM and 64-QAM.

| Plot | Shows | Good |
|---|---|---|
| Constellation | Every symbol as a dot, with the ideal places | Small groups at the marks |
| Eye diagram | Two symbols of the signal, all on top of each other | Open in the middle: the eye |
| Digital results | Kind, certainty, rate, errors | EVM of a few per cent, certainty high |
| Bits | The bits in rows, also as hex and as text | A pattern that comes back in every record |

For FSK and OOK the constellation shows the frequency or the level of each symbol, one after the other.

#### Settings

- **Kind**: Automatic takes the simplest one that fits. Choose it when you know it.
- **Symbol rate**: empty = the program finds it. Type it for short records and weak signals: 9600, 100k or 1.2M.
- **Filter**: many systems with PSK and QAM use a root raised cosine filter in the transmitter and in the receiver. With the right roll-off (0.2 to 0.5) the points become small.
- **Turned by**: nobody can see which way up a constellation is. Turn it until known bits, for example a sync word, are right. It is only there for BPSK, QPSK, 8-PSK and QAM.
- **Bits from**: leaves bits out at the start, so the bytes are at their right place.
- **Differential**: the bits are in the change from one symbol to the next. Only for BPSK, QPSK and 8-PSK.
- **Inverted bits**: 0 becomes 1, for example when the higher frequency is a 0.

#### What the errors tell

| You see | Reason |
|---|---|
| The groups are round clouds | Noise: more level, or a narrower bandwidth |
| The groups are turned, more at the outside | An amplifier that is too far in compression |
| The groups are short arcs | Phase noise, or a frequency that moves |
| All points have lines between them, no groups | Another rate or filter than the real one |
| The eye is closed on one side | The filter of the transmitter |

#### Good to know

- Noise and signals with a tone are not called digital. A steady pattern 1010 looks the same as a tone: choose the kind yourself then.
- The bits are those that go through the air: codes, scrambling and error correction are not removed.
- Wi-Fi, LTE, DVB-T and DAB have many carriers at once, and CDMA has many signals on top of each other: they are not demodulated.

#### Buttons

| Name | What it does |
|---|---|
| Digital views | The four plots show the constellation, the eye diagram, the results and the bits. Once more: back to what they showed before.<br>Use it for signals that send data. The kind, the rate and the errors are in the plot Digital results. |

#### Settings

| Name | What it does |
|---|---|
| Kind | The digital modulation. Automatic: the program tries them all and takes the simplest one that fits.<br>The bandwidth of the record must be 2 to 10 times the symbol rate, with some hundreds of symbols in the record.<br>Choices: Automatic · On-off keying (OOK) · 2-FSK, GFSK, MSK · 4-FSK · BPSK · QPSK · π/4-DQPSK · 8-PSK · 16-QAM · 64-QAM |
| Symbol rate | Range: 0 … 4 MBd<br>Symbols per second. Empty or 0 = the program finds it in the signal. Type it when the rate is known: then short records and weak signals work too. |
| Filter | The filter of the receiver. Most systems with PSK and QAM share a raised cosine filter between transmitter and receiver: with the right roll-off the points of the constellation are small.<br>Choices: Automatic · None · Root raised cosine |
| Turned by | Nobody can see in a constellation which way up it is: turn it until the known bits (for example a sync word) are right. With differential coding this makes no difference.<br>Choices: 0° · 90° · 180° · 270° |
| Bits from | Range: 0 … 4096<br>So many bits are left out at the start of the table, to get the bytes at their right place |
| Differential: the change counts | The bits are in the change from one symbol to the next one (DBPSK, DQPSK, D8PSK). π/4-DQPSK is always differential. |
| Inverted bits | 0 becomes 1 and 1 becomes 0, for example when the higher frequency is a 0 |

<a id="ref-signal-part"></a>

### Part and resolution

- **From, to**: only this part of the record is analyzed, for example one pulse. Right click in a plot: "Analyze from here" and "Analyze up to here". The button at the top of the card takes the whole record again.
- **FFT points**: more points give a finer resolution of the spectrum, but fewer parts to average. At most half of the samples of the record. The spectrogram uses at most an eighth of them, so that it has steps in time.
- **FFT window**: how the ends of the record are treated.

| Window | Good for | Price |
|---|---|---|
| Hann | Most signals |   |
| Blackman-Harris | Weak signals beside strong ones (90 dB) | Lines twice as wide |
| Flat top | The exact level of a line | Lines nearly four times as wide |
| Rectangular | Two lines very close together, pulses that fit completely | Strong skirts beside every line |

#### Buttons

| Name | What it does |
|---|---|
| The whole record | Undoes "Analyze from here" and "Analyze up to here". |

#### Settings

| Name | What it does |
|---|---|
| [Analyze as](#ref-signal-analysis) | The kind of signal. Automatic: the program finds out what it is.<br>With a chosen kind the values of that kind are measured, and the checks tell whether the signal looks like it.<br>The two plots in the middle change to the views that belong to the chosen kind.<br>Choices: Automatic · Unmodulated carrier · AM · FM · Phase modulation · FSK (two frequencies) · Pulses or on/off keying · Two carriers · Wideband or noise |
| [Known frequency](#ref-signal-analysis) | Range: 0 … 2.7 GHz<br>The frequency where the signal should be: the center of the record goes there, only a signal near it is analyzed, and its error is shown<br>Empty or 0 = not known. |
| [Known bandwidth](#ref-signal-analysis) | Range: 0 … 5 MHz<br>The expected bandwidth of the signal: everything beside it is filtered away<br>Empty or 0 = not known. |
| [Known rate](#ref-signal-analysis) | Range: 0 … 5 MHz<br>The expected modulation frequency, symbol rate or repetition rate, to compare with the measured one<br>Empty or 0 = not known. |
| [Only records with a signal](#ref-signal-analysis) | For a transmitter that is on the air only now and then: Run leaves out the records without a signal, so the last one with a signal stays visible.<br>Single shows every record. |
| From | Range: 0 … 10 s<br>Start of the part of the record that is analyzed |
| To | Range: 0 … 10 s<br>End of the part that is analyzed; 0 = the end of the record |
| FFT points | More points: finer resolution of the spectrum, but fewer parts to average. At most half of the samples of the record.<br>The spectrogram uses at most an eighth of the samples, so that it has steps in time.<br>Choices: 128 · 256 · 512 · 1024 · 2048 |
| FFT window | Blackman-Harris for weak signals beside strong ones, flat top for the exact level of a line, rectangular for the best resolution<br>Choices: Hann · Blackman-Harris · Flat top · Kaiser · None |
| [Audio up to](#ref-demodulation) | Range: 100 Hz … 2 MHz<br>Low-pass filter behind the demodulator |
| [Audio from](#ref-demodulation) | The demodulator for the view Audio spectrum and for SINAD and distortion<br>Choices: AM · FM · PM |
| [Remove the frequency offset](#ref-signal-offset) | For phase, vector diagram and the difference in frequency: the carrier is turned back to the center, so its small offset does not turn the picture |
| [Swap I and Q](#ref-signal-offset) | Mirrors the spectrum, for example behind a mixer with a higher oscillator frequency<br>Then what was above the center is below it. Use it when the spectrum looks like a mirror picture, for example behind a converter. |

<a id="ref-demodulation"></a>

### Demodulation

- **Audio up to**: the low-pass filter behind the demodulator. It takes the noise above the audio away.
- **Audio from**: which demodulated signal is used for the audio spectrum, the distortion and SINAD.

| Signal | Audio up to |
|---|---|
| Radio telephone | 3 kHz |
| Hum and residual FM as in the data sheet | 15 kHz |
| FM broadcast, mono | 15 kHz |
| FM broadcast with stereo and RDS | 60 kHz |
| Data, FSK | Twice the symbol rate |

A filter that is too low also makes the deviation and the distortion too small: the harmonics of the tone must fit in it.

#### Settings

| Name | What it does |
|---|---|
| Audio up to | Range: 100 Hz … 2 MHz<br>Low-pass filter behind the demodulator |
| Audio from | The demodulator for the view Audio spectrum and for SINAD and distortion<br>Choices: AM · FM · PM |

<a id="ref-sound"></a>

### Sound

Plays what is in the record on the loudspeaker of the PC: the AM, FM or PM, as chosen at "Audio from", behind the filter "Audio up to" (see [Demodulation](#ref-demodulation)).

| Play | What you hear |
|---|---|
| This record, repeated | The newest record again and again: a steady tone, hum or noise sounds as it is. While the unit measures, the sound follows |
| The kept records | All records of the [memory](#ref-signal-memory) with this frequency and bandwidth, one after the other |

#### Settings for speech

| Setting | Value |
|---|---|
| Bandwidth | 50 kHz |
| Samples | 32768: one record is then 0.16 s long |
| Audio up to | 3 kHz |
| Memory | 1 min |

- **Speech is chopped**, because the unit measures nothing while it sends a record to the PC. It is enough to recognize a station or a voice. To listen, a receiver is better.
- A record must be at least 10 ms long for a sound.
- The loudest part always has the same level, so a small deviation is as loud as a large one. The volume only changes how loud the PC plays it.
- The disk saves the sound as a WAV file (48 kHz, 16 bit). One record is repeated until it is three seconds long.

#### Use it for

- Is it speech, a tone, data or hum? The ear knows it at once.
- A broadcast station: bandwidth 300 kHz, FM, audio up to 15 kHz.
- Noise of a switching power supply on a carrier.

#### Buttons

| Name | What it does |
|---|---|
| Play | Plays the modulation of the record on the loudspeaker of the PC: AM, FM or PM, as chosen at "Audio from", with the filter "Audio up to"<br>Click again, or press the space bar, to pause. The marker line shows where it is. |
| Save the sound as a WAV file (48 kHz, 16 bit) | One record is repeated until it is three seconds long. The kept records come one after the other. |

#### Settings

| Name | What it does |
|---|---|
| Play | This record, repeated: a steady tone or noise sounds as it is. While the unit measures, the sound follows the newest record.<br>The kept records: all records of the memory with this frequency and bandwidth, one after the other. Speech is chopped, because the unit measures nothing while it sends a record to the PC.<br>Choices: This record, repeated · The kept records |
| Volume | Range: 0 … 100 %<br>0 to 100 %. The loudest part of the sound always has the same level, so a small deviation is as loud as a large one. |

<a id="ref-signal-view"></a>

### Views

Each plot can show any view.

| View | Shows | Tells you |
|---|---|---|
| Analysis | Kind of signal and its values, with checks | Start here |
| Spectrum | Level against frequency, with a fine resolution | Lines close to the carrier |
| Spectrogram | Frequency against time, the color is the level | Hopping, FSK, a transmitter that starts at a wrong frequency |
| Level | Power against time | Pulses, AM, rise time |
| I and Q | The two voltages | Overload: the tops are flat |
| Frequency | Frequency against time | FM, FSK, settling of a synthesizer |
| Phase | Phase against time | Phase modulation, phase jumps |
| Vector diagram | I against Q; the color is how often | See below |
| Distribution | How often the power is above the average | The peaks that an amplifier must handle |
| AM, FM, PM | The demodulated signal, with depth or deviation, distortion and tone | Quality of a transmitter |
| Audio spectrum | Spectrum of the demodulated signal | Hum, distortion, tones such as CTCSS |
| Pulses | A table with width, period, rise and fall time | Pulsed signals |
| Constellation, Eye diagram, Digital results, Bits | The symbols of a signal that sends data | See [Digital modulation](#ref-digital-modulation) |

#### The pictures

The spectrogram and the vector diagram are made of overlapping parts of the record, and the path between the samples is calculated. Noise is averaged with its neighbors, so it is an even area and not a pattern of blocks. A line, an edge and the level of a signal stay as they are. The darkest part of the scale fades into the background.

#### The vector diagram

Red is where the signal is most of the time, 0 dB. The scale goes down to places where it came only once.

| Picture | Signal |
|---|---|
| A dot | A clean carrier |
| A circle | FM, or a carrier beside the center: tick [Remove the frequency offset](#ref-signal-offset) |
| A line through the middle | DSB, BPSK |
| A line that does not reach the middle | AM below 100 % |
| Groups of dots | Digital modulation: 4 groups are QPSK |
| A round cloud | Noise |

#### The distribution

A carrier has 0 dB, a two-tone signal 3 dB. Noise, Wi-Fi and LTE are more than 8 dB above their average during 0.1 % of the time: an amplifier needs that room.

#### Settings

| Name | What it does |
|---|---|
|   | What this plot shows<br>Choices: Spectrum · Spectrogram · Level · I and Q · Frequency · Phase … Digital results |

<a id="ref-trigger"></a>

### Trigger

What starts the measurement.

| Source | Starts when |
|---|---|
| None | At once: free running |
| Power, wideband | The power of everything at the connector rises above a level |
| Power at the frequency | The signal at the measured frequency rises above a level |
| External (AUX 3) | A digital signal at the front connector AUX 3 changes |

RF 4 IN has no wideband detector: take "Power at the frequency" there.

#### The threshold

Both power triggers are measured from the [highest level](measuring.md#ref-input-level), not in dBm:

| Setting | Level (maker) |
|---|---|
| Wideband, Low | About 26 dB below the highest level |
| Wideband, Medium | About 16 dB below |
| Wideband, High | About 6 dB below |
| At the frequency | 0 to 47 dB below, as you type |

So choose the highest level "Fixed", a little above the peak of the pulse. With Automatic the threshold moves with every change. The maker advises the power at the frequency: it has a larger range than the wideband one.

#### External

TTL: 0 and 3.3 or 5 V. The signal goes to pin 8 of AUX 3 and the ground to pin 1 (or 9 to 15). Pin 6 and 7 are other inputs. Edge chooses the rising or the falling side.

#### Quiet before

The signal must be off this long before a trigger counts, at most 1 ms. So a short dip inside a burst does not start the measurement. 100 to 300 µs is good for bursts of digital radio.

#### What starts exactly at the trigger

- Signal, and [Power against time](page-power.md#ref-burst): the unit starts them itself, so a pulse is always at the same place.
- Spectrum, the other kinds of power, and Response: the unit has no trigger for them. The program waits for the trigger and starts them after it, about 30 ms later. With averages every reading waits for its own trigger. A response waits only at its first point.

These measurements miss a pulse that comes while they are still busy.

Delay is the time (or the number of samples) between the trigger and the start; negative shows what was before it.

#### It waits for ever

While the program waits, the bar at the top shows "Waiting for the trigger". Stop ends it at once. Then check: is the signal strong enough for the threshold, is the highest level not much too high, is the right pin used?

#### Settings

| Name | What it does |
|---|---|
| Trigger | What starts a spectrum. The unit does not know a trigger for spectra: the program waits for it with a very short power measurement, and the sweep starts about 30 ms after the trigger. A spectrum of several sweeps waits once.<br>External: a digital signal (TTL) at the connector AUX 3 at the front.<br>Power: when the signal rises above a level; wideband sees everything at the connector (not at RF 4 IN), at the frequency only the signal there.<br>Choices: None: free running · Power, wideband · Power at the frequency · External (AUX 3) |

<a id="ref-tile-signal-power"></a>

### Power

The average power of the part of the record that is analyzed. For a pulse, choose only the pulse with "Analyze from here" and "Analyze up to here".

<a id="ref-tile-papr"></a>

### Peak

The highest power against the average.

| Signal | Peak above average |
|---|---|
| Carrier, FM | 0 dB |
| AM, 100 % | 4.3 dB above its average, 6 dB above its carrier |
| Two equal tones | 3 dB |
| Noise, Wi-Fi, LTE | 8 to 12 dB |

An amplifier needs this room, or it cuts the peaks off and disturbs the channels beside it.

#### Of how many records?

A rare peak needs many records. In the card Statistics, **Peak of** chooses how many count for this number and for the view with the distribution of the levels (CCDF): only this record, or the last 10 to 400. The gray text tells how many there are now.

- **Reset**: the peak starts again with the next record.
- Another frequency or bandwidth starts again too.
- The other results at the top are those of one record: the one that is shown.

#### Buttons

| Name | What it does |
|---|---|
| Reset | The peak starts again with the next record<br>Use it after a change of the device, so old values are not in the result. |

#### Settings

| Name | What it does |
|---|---|
| Peak of | How many records count for the peak above the average at the top, and for the view with the distribution of the levels (CCDF). A rare peak needs many records. Another frequency or bandwidth starts again.<br>The other results at the top are those of one record: the one that is shown.<br>Choices: This record · Last 10 records · Last 40 records · Last 100 records · Last 200 records · Last 400 records |

<a id="ref-tile-carrier"></a>

### Carrier

The frequency of the strongest signal in the record, and its distance from the center. The error of the [Reference frequency](connection-and-unit.md#ref-reference) is in it.
