<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-audio"></a>

# Page Audio

[Reference](README.md) · [Help](../HELP.md)

[Audio](#ref-tab-audio) · [Circuit](#ref-audio-circuits) · [Audio outputs](#ref-audio-output) · [Signal of an output](#ref-audio-source) · [A voltage that follows a measurement](#ref-audio-follow) · [Audio inputs](#ref-audio-input) · [Filters](#ref-audio-filter) · [Tone and distortion](#ref-audio-distortion) · [Values against time](#ref-audio-values) · [Unit of the levels](#ref-audio-unit) · [Sweep](#ref-audio-sweep) · [Multitone](#ref-multitone) · [Limits of the tones](#ref-multitone-limits) · [Harmonics of a tone](#ref-audio-harmonics) · [Audio results](#ref-audio-results)

<a id="ref-tab-audio"></a>

### Audio

The audio generator and analyzer of the option B41. This page is only there when the unit has this option.

There are two circuits: AF OUT with AF IN, and AUX 2 with AUX 1. Put the device between an output and an input.

| Measurement | Shows | Use it for |
|---|---|---|
| Values against time | Level, distortion, SINAD, frequency and DC voltage of both inputs | Adjusting, hum and noise, checking a signal |
| Sweep | A curve against frequency, level, or RF level | Frequency response, compression, sensitivity of a receiver |
| Multitone | Up to 20 tones at the same time | A frequency response in half a second |
| Harmonics | The harmonics 2 to 9, each by itself | What kind of distortion it is |

The audio part works at the same time as the generator. Only one page can measure at a time.

#### Data sheet

|  | Output | Input |
|---|---|---|
| Frequency | 20 Hz to 20 kHz | 50 Hz to 20 kHz |
| Level | 10 µV to 5 V | 50 µV to 30 V |
| Error of the level | 1.5 % | 1 to 2 % |
| Impedance | Below 4 Ω, at most 20 mA peak | 1 MΩ, 100 pF |
| Own distortion and noise | Below 0.05 % | Below 0.05 % |

#### Example: test an audio amplifier

1. AF OUT to its input, its output to AF IN. A power amplifier needs a load, 4 or 8 Ω.
2. **Never more than 30 V at the input.** 30 V in 8 Ω is 112 W.
3. An amplifier with a bridge output has no ground at its loudspeaker contacts: the outer contact of the CMU connector is ground, so do not connect it there. Use a transformer or a differential probe.
4. Values against time: tone 1 kHz, 100 mV. Read level and THD+N.
5. Sweep over the frequency, then over the level.

#### The boxes of this page

| Name | What it does |
|---|---|
| [Harmonics of a tone](#ref-audio-values) |   |
| Audio measurement |   |
| [AF OUT (output)](#ref-audio-output) |   |
| [AF IN (input)](#ref-audio-input) |   |
| [AUX 2 (output)](#ref-audio-output) |   |

#### Results

| Name | What it does |
|---|---|
| [Tone](#ref-audio-results) | The level and the frequency of the tone at the audio input. |
| [Total distortion](#ref-audio-results) | THD: only the harmonics, without noise. |
| [With noise](#ref-audio-results) | THD+N: everything except the tone itself, so distortion, noise and hum together. |
| [Strongest](#ref-audio-results) | The strongest of the harmonics. |
| [Harmonic 2](#ref-audio-results) | The second harmonic against the tone. Even harmonics come from a circuit that is not symmetrical. |
| [Harmonic 3](#ref-audio-results) | The third harmonic against the tone. Odd harmonics come from clipping at both sides. |

#### Settings

| Name | What it does |
|---|---|
| Measure | Values against time: level, distortion, SINAD, frequency and DC voltage of both inputs. The outputs give what their cards say.<br>Sweep: the output steps through frequencies or levels, for the frequency response and the distortion of an amplifier.<br>Multitone: up to 20 tones at the same time, the frequency response within half a second.<br>Harmonics: the harmonics 2 to 9 of one tone, each by itself.<br>Choices: Values against time · Sweep · Multitone · Harmonics |
| [Settings](#ref-audio-circuits) | The same for both: one card for the two outputs and one card for the two inputs. The outputs give the same signals, the inputs have the same range, coupling, band and weighting, and 0 dB is the same, so the results of the two inputs can be compared. These are the settings of AF OUT and AF IN.<br>Each its own: a card for each output and each input, with their own settings, tones and limits.<br>Choices: The same for both · Each its own |
| [Circuit](#ref-audio-circuits) | The output that gives the tones and the input that measures them. Both: one after the other.<br>Choices: AF OUT to AF IN · AUX 2 to AUX 1 · Both |
| [Against](#ref-audio-sweep) | What is stepped.<br>Frequency: frequency response.<br>Level of the output: gain and distortion against the level.<br>RF level: a radio receiver between the RF generator (with AM or FM) and the audio input; shows its sensitivity.<br>Choices: Frequency · Level of the output · RF level |
| [Start](#ref-audio-sweep) | Range: 20 Hz … 21 kHz<br>First frequency |
| [Stop](#ref-audio-sweep) | Range: 20 Hz … 21 kHz<br>Last frequency |
| [Points](#ref-audio-sweep) | Range: 2 … 1001<br>Number of points |
| [Steps](#ref-audio-sweep) | Distance between the points<br>Choices: Logarithmic · Linear |

<a id="ref-audio-circuits"></a>

### Circuit

The output that gives the tones, and the input that measures them. The unit can only use AF OUT with AF IN and AUX 2 with AUX 1. With Both the two circuits are measured one after the other, for example left and right of a stereo amplifier: this takes twice as long.

#### Settings

Is there when both circuits are used, and always with "Values against time".

- **The same for both**: one card for the outputs AF OUT and AUX 2, and one card for the inputs AF IN and AUX 1. Signal, level, range, coupling, band and weighting are the same, so the results of both inputs can be compared. Only the switches are separate: every output and every input can be switched off alone.
- **Each its own**: four cards, one for each output and each input. In a sweep, AUX 2 then also has its own level, or its own frequency.

When you go back to "The same for both", the settings of AF OUT and AF IN are used. An output that is on never changes by itself: when both outputs are on with different signals, for example because one of them follows the spectrum, the program chooses "Each its own".

#### Example: cross-talk of a stereo amplifier

Values against time, a tone only at one output, and look at the level at both inputs. 60 dB difference (a thousandth) is good.

#### Settings

| Name | What it does |
|---|---|
| Settings | The same for both: one card for the two outputs and one card for the two inputs. The outputs give the same signals, the inputs have the same range, coupling, band and weighting, and 0 dB is the same, so the results of the two inputs can be compared. These are the settings of AF OUT and AF IN.<br>Each its own: a card for each output and each input, with their own settings, tones and limits.<br>Choices: The same for both · Each its own |
| Circuit | The output that gives the tones and the input that measures them. Both: one after the other.<br>Choices: AF OUT to AF IN · AUX 2 to AUX 1 · Both |

<a id="ref-audio-output"></a>

### Audio outputs

AF OUT and AUX 2 give a tone or a DC voltage, 0 to 5 V, at most 20 mA (peak). The impedance is lower than 4 Ω.

With [the same settings for both](#ref-audio-circuits) there is one card for the two outputs, with a check mark for each of them. Otherwise each output has its own card.

The level is in volts r.m.s.; below it are the same value in dBV and dBu, and the peak voltage. A sweep, the multitone and the harmonics give the output a signal of their own: then this card shows the settings of that signal. Afterwards the output gets its own signal back.

#### Typical levels

| Goes to | Level |
|---|---|
| Microphone input | 1 to 10 mV |
| Line input, consumer | 316 mV (−10 dBV) |
| Line input, studio | 1.23 V (+4 dBu) |
| Input of a power amplifier | 0.5 to 1 V |
| Modulation input of a transmitter | 10 to 100 mV |

20 mA is not enough for a loudspeaker: 5 V needs at least 350 Ω. A headphone of 32 Ω can have at most 0.45 V.

#### Settings

| Name | What it does |
|---|---|
| AF OUT | Switches the output AF OUT on or off |
| AUX 2 | Switches the output AUX 2 on or off |
| [Signal](#ref-audio-source) | Tone: a sine wave.<br>DC voltage: a fixed voltage.<br>Follows a measurement: a DC voltage that goes up and down with a level or a frequency of the spectrum or the power meter, for a recorder or a control circuit. The pages Spectrum and Power have the same settings in the card Audio outputs.<br>Demodulated tone: the page Signal demodulates AM, FM or PM; its tone comes out here with the same frequency, and a level that belongs to its deviation or depth. No speech or music: the unit cannot send the demodulated signal itself to a connector.<br>Choices: Tone · DC voltage · Follows a measurement · Demodulated tone |
| Frequency | Range: 20 Hz … 21 kHz<br>Frequency of the tone |
| Level | Range: 0 … 5 V<br>Volts r.m.s. without load. The output gives at most 20 mA (peak). |
| On | Switches the output AUX 2 on or off |
| [Level](#ref-multitone) | Same for all tones: a level that is changed in the table is the new level of all tones.<br>Each tone its own: the table has a level for each tone.<br>Choices: Same for all tones · Each tone its own |
| [Together](#ref-multitone) | Range: 0 … 5 V<br>The sum of the levels of all tones, volts r.m.s.: with 20 tones, each tone gets a twentieth of it |
| [Tone](#ref-audio-harmonics) | Range: 500 Hz … 3 kHz<br>Frequency of the tone |

<a id="ref-audio-source"></a>

### Signal of an output

- **Tone**: a sine wave, 20 Hz to 21 kHz.
- **DC voltage**: 0 to 5 V, for example as a control voltage of an oscillator.
- **Follows a measurement**: a DC voltage that goes up and down with a level or a frequency, see [A voltage that follows a measurement](#ref-audio-follow).
- **Demodulated tone**: repeats the tone of an AM, FM or PM signal that the page Signal demodulates. The level belongs to its depth or deviation.

The unit has no command to send the demodulated signal itself to a connector. To hear speech, play the record on the PC: see [Sound](page-signal.md#ref-sound).

#### Settings

| Name | What it does |
|---|---|
| Signal | Tone: a sine wave.<br>DC voltage: a fixed voltage.<br>Follows a measurement: a DC voltage that goes up and down with a level or a frequency of the spectrum or the power meter, for a recorder or a control circuit. The pages Spectrum and Power have the same settings in the card Audio outputs.<br>Demodulated tone: the page Signal demodulates AM, FM or PM; its tone comes out here with the same frequency, and a level that belongs to its deviation or depth. No speech or music: the unit cannot send the demodulated signal itself to a connector.<br>Choices: Tone · DC voltage · Follows a measurement · Demodulated tone |

<a id="ref-audio-follow"></a>

### A voltage that follows a measurement

AF OUT and AUX 2 can give a DC voltage of 0 to 5 V that follows the spectrum or the power meter: for a recorder, a meter or a control circuit. It changes with every measurement, up to about ten times per second. The option B41 is needed.

- **Spectrum**: the highest level or its frequency, and the level or the frequency of every marker.
- **Power**: the power, and with "With frequency" also the frequency.
- **Low end and high end**: which voltage belongs to which level or frequency. In between the voltage changes evenly.
- The scale is the range that is measured: the low end is the start of the spectrum, the high end the stop. For the power meter it is the bandwidth around its frequency.

The same settings are on the page Audio, together with the other signals of these outputs.

#### Examples

| Task | Follows | Low, high end |
|---|---|---|
| Level on a moving-coil meter | Power | 0 V at −100 dBm, 5 V at 0 dBm: 50 mV per dB |
| Drift on a recorder | Frequency of a marker | 0 V at the start, 5 V at the stop |
| An alarm at a level | Highest level | A comparator at the voltage of that level |

#### Settings

| Name | What it does |
|---|---|
| AF OUT | AF OUT gives a DC voltage of 0 to 5 V that follows this level or frequency while it is measured: for a recorder, a meter or a control circuit.<br>Its other signals (tones, a fixed voltage, a demodulated tone) are on the page Audio.<br>Choices: Off · Highest level · Peak frequency |
| AUX 2 | AUX 2 gives a DC voltage of 0 to 5 V that follows this level or frequency while it is measured: for a recorder, a meter or a control circuit.<br>Its other signals (tones, a fixed voltage, a demodulated tone) are on the page Audio.<br>Choices: Off · Highest level · Peak frequency |

<a id="ref-audio-input"></a>

### Audio inputs

AF IN and AUX 1: 50 µV to 30 V, 1 MΩ. **More than 30 V can damage the input.** The mains is much higher: never connect it.

With [the same settings for both](#ref-audio-circuits) there is one card for the two inputs. In "Values against time" the check marks tell which of them are measured: each one takes about 0.2 s.

- **Range**: Automatic is right for steady signals. Fixed: for signals that come and go; choose it above the highest level.
- **Coupling**: DC also measures the DC voltage. With AC a capacitor keeps it out, for example at the output of an amplifier with one supply.
- **Lowest**: the lowest frequency that you expect. A low value makes a reading slower.

| Signal | Range | Coupling | Lowest |
|---|---|---|---|
| Line output | Automatic | AC | 50 Hz |
| Loudspeaker output of a radio | Automatic | AC | 300 Hz |
| Hum | Automatic | AC | 50 Hz |
| Voltage of a supply up to 30 V | Automatic | DC | 50 Hz |

#### Settings

| Name | What it does |
|---|---|
| AF IN | Measures AF IN. Only the inputs that are needed: each one takes about 0.2 s |
| AUX 1 | Measures AUX 1. Only the inputs that are needed: each one takes about 0.2 s |
| Range | Automatic: the unit finds the range itself.<br>Fixed: your own highest level, for a signal that comes and goes.<br>Choices: Automatic · Fixed |
| Coupling | AC: a capacitor keeps the DC voltage out.<br>DC: also measures the DC voltage, up to ±30 V, and passes tones below 20 Hz.<br>Choices: AC · DC |
| [Band](#ref-audio-filter) | Band-pass filter for all values of this input. 300 Hz to 3 kHz is usual for radio telephones, 20 Hz to 20 kHz and more for hi-fi.<br>A measurement that compares the input with the output only has the filters that let all its tones through.<br>Choices: 0 to 250 Hz · 6 Hz to 250 Hz · 50 Hz to 250 Hz · 0 to 3 kHz · 6 Hz to 3 kHz · 50 Hz to 3 kHz … 50 Hz to 21 kHz |
| [Weighting](#ref-audio-filter) | A curve that follows the sensitivity of the ear or of a telephone, for noise measurements. Not used when the input is compared with the output: the curve would then be a part of the result.<br>Choices: None · A curve · CCITT (telephone) · C-message (telephone) |
| [Tone](#ref-audio-distortion) | The tone that is taken away to measure the distortion and the noise that are left.<br>From the output: the frequency of the tone generator, or the modulation of the RF generator when the output is off.<br>Fixed: your own frequency, for a signal from another source.<br>Choices: From the output · Fixed |
| [Narrow filter](#ref-audio-filter) | A second, narrow filter behind the first one: its level is measured separately<br>Choices: At the tone · Fixed |
| [Width](#ref-audio-filter) | Range: 10 Hz … 1 kHz<br>Width of the narrow filter |
| Lowest | Range: 10 Hz … 21 kHz<br>The lowest frequency that is expected. A low one makes a reading slower, with a too high one the level is not steady. Not used when the tone comes from the output. |
| [Level of](#ref-audio-sweep) | The whole band: everything that the filter of the input lets through, also noise and hum.<br>Only the tone: through the narrow filter that follows the tone, for weak signals.<br>Choices: The whole band · Only the tone |
| [Extra wait](#ref-audio-sweep) | Range: 0 … 5 s<br>Extra time after every step, for a device that settles slowly. The time that the unit itself needs (0.15 to 0.4 s, for low frequencies and after another level) is always added. |
| [0 dB is](#ref-multitone) | What the results are compared with.<br>The output: the level of the tone at the output, so the result is the gain or loss of the device, tone by tone.<br>A fixed level, or one of the tones that are on: for the shape of the frequency response.<br>Choices: The output (gain) · A fixed level · Tone 1 · Tone 2 · Tone 3 · Tone 4 … Tone 20 |
| [Wait](#ref-multitone) | Range: 0 … 100 ms<br>The tones are on this long before the measurement starts, for a device that needs time to settle |

<a id="ref-audio-filter"></a>

### Filters

- **Band**: a band-pass filter for all values of the input.
- **Weighting**: follows the sensitivity of the ear (A) or of a telephone (CCITT, C-message), for noise.
- **Narrow filter**: a second filter of 10 Hz to 1 kHz wide. Its level is measured separately, so a weak tone in noise can be measured.

| Task | Filter |
|---|---|
| Radio telephone | Band 300 Hz to 3 kHz; or CCITT |
| Hi-fi amplifier | The whole band |
| Noise, as in most data sheets | A |
| Hum of 100 Hz beside a tone | Narrow filter at 100 Hz, 10 Hz wide |

Always tell which filter was used: the same noise is about 10 dB lower with A than without a filter when it is mostly hum.

#### Measurements that are compared with the output

A sweep of the frequency or the level, Multitone and Harmonics compare the input with the output. A weighting would then bend the curve, and a narrow band would cut tones off. So the field Weighting is not there, and the list Band only has filters that let every tone through. Your choice for the other measurements is kept.

#### Settings

| Name | What it does |
|---|---|
| Band | Band-pass filter for all values of this input. 300 Hz to 3 kHz is usual for radio telephones, 20 Hz to 20 kHz and more for hi-fi.<br>A measurement that compares the input with the output only has the filters that let all its tones through.<br>Choices: 0 to 250 Hz · 6 Hz to 250 Hz · 50 Hz to 250 Hz · 0 to 3 kHz · 6 Hz to 3 kHz · 50 Hz to 3 kHz … 50 Hz to 21 kHz |
| Weighting | A curve that follows the sensitivity of the ear or of a telephone, for noise measurements. Not used when the input is compared with the output: the curve would then be a part of the result.<br>Choices: None · A curve · CCITT (telephone) · C-message (telephone) |
| Narrow filter | A second, narrow filter behind the first one: its level is measured separately<br>Choices: At the tone · Fixed |
| Width | Range: 10 Hz … 1 kHz<br>Width of the narrow filter |

<a id="ref-audio-distortion"></a>

### Tone and distortion

The analyzer takes one tone away; what is left is distortion and noise.

- **THD+N**: distortion and noise in per cent of the whole signal.
- **SINAD**: the same in dB.

| SINAD | THD+N | Example |
|---|---|---|
| 12 dB | 25 % | A receiver at its limit: speech is just understandable |
| 20 dB | 10 % | A weak signal |
| 40 dB | 1 % | A good radio telephone |
| 60 dB | 0.1 % | A simple hi-fi amplifier |
| 66 dB | 0.05 % | The limit of this unit |

When no tone arrives, the program tells so and gives no results: a cable or device that is not connected cannot be mistaken for a measurement.

**From the output**: the tone has the frequency of the output of the same circuit. When that output is off, it is the modulation frequency of the RF generator, for the test of a receiver. 1 kHz is usual.

#### Settings

| Name | What it does |
|---|---|
| Tone | The tone that is taken away to measure the distortion and the noise that are left.<br>From the output: the frequency of the tone generator, or the modulation of the RF generator when the output is off.<br>Fixed: your own frequency, for a signal from another source.<br>Choices: From the output · Fixed |

<a id="ref-audio-values"></a>

### Values against time

Every reading has all values of both inputs. Choose what the plot shows; the others stay in memory. The DC voltage is only in the list with the coupling DC. The table gives the average, the lowest and the highest value since the reset (round arrow).

One reading takes about 0.2 s for each input.

The arrow above the plot follows the time: see [Follow in time](using-the-program-and-the-plots.md#ref-follow-time).

#### Example: signal to noise of an amplifier

1. A tone of 1 kHz at the normal level: read the level, for example +4.0 dBu.
2. Switch the output off (the input of the amplifier stays connected): read it again, for example −76 dBu.
3. The difference, 80 dB, is the signal to noise ratio. Tell which [filter](#ref-audio-filter) was used.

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

#### Buttons

| Name | What it does |
|---|---|
| Also draw the distortion (THD+N) | A second curve with its own scale at the right, in per cent. So you see at which frequency or level the distortion begins. |
| Reset | The statistics and the curve start again<br>Use it after a change of the device, so old values are not in the result. |
| [Keep](stored-curves.md#ref-keep) | Puts the curves in the list (F8)<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| Fit all | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Follow in time](using-the-program-and-the-plots.md#ref-follow-time) | The newest value is always at the right and the time axis scrolls along. The vertical scale is not changed.<br>White: you zoomed or scrolled, so the plot stands still. Click: it goes on, and becomes green. A click on the green icon lets the plot stand still. |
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
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |

#### Settings

| Name | What it does |
|---|---|
|   | What the plot shows. The DC voltage is only there when an input has the coupling DC.<br>Choices: Level · Peak voltage · Level in the narrow filter · Distortion (THD+N) · SINAD · Frequency |
|   | What the plot shows. Gain: level at the input against the level of the output (not against the RF level: then no output is used).<br>The DC voltage is only there when an input has the coupling DC.<br>Choices: Gain · Level · Peak voltage · Level in the narrow filter · Distortion (THD+N) · SINAD |
| [Unit of the levels](#ref-audio-unit) | Unit of the levels: volts r.m.s., dB from 1 V (dBV) or dB from 0.775 V (dBu, the same as dBm in 600 Ω)<br>Choices: V · dBV · dBu |
| [Shown part](page-time.md#ref-follow-live) | Follow live: only the last part of the time is shown and the plot scrolls along<br>Choices: All · 2.5 s · 5 s · 10 s · 20 s · 30 s … 24 h |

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
| Help: mouse navigation and zoom shortcuts… | A small window with everything that the mouse and the keys do in a plot. |

<a id="ref-audio-unit"></a>

### Unit of the levels

Volts r.m.s., dBV (0 dBV = 1 V) or dBu (0 dBu = 0.775 V, the same as dBm in 600 Ω).

| Voltage | dBV | dBu |
|---|---|---|
| 5 V | +14.0 | +16.2 |
| 1.23 V | +1.8 | +4.0 |
| 1 V | 0 | +2.2 |
| 0.775 V | −2.2 | 0 |
| 316 mV | −10 | −7.8 |
| 10 mV | −40 | −37.8 |

The peak voltage of a sine wave is 1.41 times its r.m.s. value.

#### Settings

| Name | What it does |
|---|---|
|   | Unit of the levels: volts r.m.s., dB from 1 V (dBV) or dB from 0.775 V (dBu, the same as dBm in 600 Ω)<br>Choices: V · dBV · dBu |

<a id="ref-audio-sweep"></a>

### Sweep

- **Frequency**: the frequency response and the distortion of a device. The table gives the band at −3 dB.
- **Level of the output**: gain and distortion against the level, with the points of 1 dB compression and 1 % distortion.
- **RF level**: a radio receiver between the RF generator and the audio input. The table gives the level for 12 dB and 20 dB SINAD: the sensitivity.

Every point waits until the tone is steady: 0.15 to 0.4 s, longest for low frequencies and after another level. "Extra wait" adds time for a device that settles slowly.

The gain is not in the list with a sweep of the RF level: the output is then a radio signal, so there is no gain in dB.

"Only the tone" measures through the narrow filter that follows the tone, for weak signals.

#### Typical settings

| Device | Sweep | From, to | Points |
|---|---|---|---|
| Hi-fi amplifier | Frequency, 1 V | 20 Hz to 20 kHz, logarithmic | 31 |
| Loudspeaker filter | Frequency, 1 V | 50 Hz to 20 kHz, logarithmic | 41 |
| Amplifier, highest power | Level at 1 kHz | 10 mV to 2 V | 31 |
| FM receiver | RF level | −125 to −90 dBm | 36 |

#### Example: sensitivity of an FM receiver

1. Generator at RF 3 OUT or RF 2, on the channel of the receiver. FM, 1 kHz, 3 kHz deviation (1.5 kHz for channels of 12.5 kHz).
2. Loudspeaker output to AF IN, squelch open, volume at about half.
3. Sweep of the RF level. Filter 300 Hz to 3 kHz or CCITT.
4. Read the level for 12 dB SINAD. −116 to −120 dBm (0.35 to 0.22 µV) is good.

A transceiver: make sure that it cannot transmit into the generator. See [the output connector](the-generator.md#ref-generator-output).

#### Settings

| Name | What it does |
|---|---|
| Against | What is stepped.<br>Frequency: frequency response.<br>Level of the output: gain and distortion against the level.<br>RF level: a radio receiver between the RF generator (with AM or FM) and the audio input; shows its sensitivity.<br>Choices: Frequency · Level of the output · RF level |
| Start | Range: 20 Hz … 21 kHz<br>First frequency |
| Stop | Range: 20 Hz … 21 kHz<br>Last frequency |
| Points | Range: 2 … 1001<br>Number of points |
| Steps | Distance between the points<br>Choices: Logarithmic · Linear |
| Level | Range: 10 µV … 5 V<br>Level of the output, volts r.m.s. |
| Level of | The whole band: everything that the filter of the input lets through, also noise and hum.<br>Only the tone: through the narrow filter that follows the tone, for weak signals.<br>Choices: The whole band · Only the tone |
| Extra wait | Range: 0 … 5 s<br>Extra time after every step, for a device that settles slowly. The time that the unit itself needs (0.15 to 0.4 s, for low frequencies and after another level) is always added. |

<a id="ref-multitone"></a>

### Multitone

Up to 20 tones at the same time: a complete frequency response in half a second. The results are in dB from the level at the output (this is the gain), from one of the tones, or from a fixed level. The table also has the level of every tone.

#### Where are the settings?

| Card | Settings |
|---|---|
| Audio measurement | The circuit, and whether [both circuits have the same settings](#ref-audio-circuits) |
| AF OUT / AUX 2 (output) | The level of the tones |
| AF IN / AUX 1 (input) | What 0 dB is, the time before the measurement, range and filter |
| The table | Frequency, level and limits of every tone |

- **Same for all tones**: "Together" is the sum of the levels of all tones: 200 mV with 20 tones gives 10 mV for each tone. All levels together are at most 5 V. The peaks can be much higher than of one tone, so stay well below the highest level of the device.
- **Each tone its own**: every tone has the level that is in the table.
- **0 dB is**: only tones that are on can be the reference. When that tone is switched off, 0 dB is the level of the output again.

#### Change the tones in the table

Click on a frequency, a level or a limit and type the new value. Enter goes to the next tone, Tab to the next field, Esc cancels.

- With "Same for all tones", a new level in one row is the new level of all tones.
- With "The same for both", the columns AF OUT and AUX 2 always have the same level: a change of one also changes the other.
- The check mark, or the word "off" as level, switches a tone off.
- "Fill the list" above the table makes a series of frequencies.

#### Both circuits at the same time

With the circuit "Both", **Settings** tells which tones are used:

- **The same for both**: AF OUT and AUX 2 give the same tones with the same level, and 0 dB is the same. The two results can be compared.
- **Each its own**: each circuit has its own tones, level, 0 dB and limits, there is a card for each output and each input, and the table has columns for each of them. With another level or another 0 dB the results in dB differ, also when both devices are the same. The page then tells so.

Example: 20 tones with 1 V together are 50 mV each. With a fixed level of 100 mV as 0 dB, a cable gives −6 dB. When 0 dB is one of the tones, the same cable gives 0 dB.

#### Examples

| Device | Tones | Together |
|---|---|---|
| Hi-fi amplifier | 20 from 20 Hz to 16 kHz, logarithmic | 500 mV |
| Radio telephone | 15 from 200 Hz to 3.4 kHz | 50 mV |
| Equalizer | The ten octaves: 31.5, 63, 125, 250, 500 Hz, 1, 2, 4, 8, 16 kHz | 500 mV |

Handy for adjusting: the whole curve moves while you turn a knob.

#### Buttons

| Name | What it does |
|---|---|
| Fill the list | Fill the list: replaces the frequencies of the tones; levels and limits stay<br>The present list is replaced. |

#### Settings

| Name | What it does |
|---|---|
| Level | Same for all tones: a level that is changed in the table is the new level of all tones.<br>Each tone its own: the table has a level for each tone.<br>Choices: Same for all tones · Each tone its own |
| Together | Range: 0 … 5 V<br>The sum of the levels of all tones, volts r.m.s.: with 20 tones, each tone gets a twentieth of it |
| 0 dB is | What the results are compared with.<br>The output: the level of the tone at the output, so the result is the gain or loss of the device, tone by tone.<br>A fixed level, or one of the tones that are on: for the shape of the frequency response.<br>Choices: The output (gain) · A fixed level · Tone 1 · Tone 2 · Tone 3 · Tone 4 … Tone 20 |
| Wait | Range: 0 … 100 ms<br>The tones are on this long before the measurement starts, for a device that needs time to settle |
| Tones | Range: 1 … 20<br>Number of tones that are on |
| From | Range: 10 Hz … 16 kHz<br>First tone |
| To | Range: 10 Hz … 16 kHz<br>Last tone |
|   | Distance between the tones<br>Choices: Logarithmic · Linear |

<a id="ref-multitone-limits"></a>

### Limits of the tones

Every tone can have a lowest and a highest result; the table and the tile then tell whether it is good.

1. Measure a device that is known to be good.
2. Type the distance above the table, for example 1.5 dB, and press "Set limits". Single limits can be changed in the table; an empty cell is no limit.
3. Connect the other devices, one by one. The tile shows Good or Bad, and the table tells which tone and which input is too high or too low.

#### Buttons

| Name | What it does |
|---|---|
| Set limits | Set limits: they lie at both sides of the present results. Measure a good device, set the limits, then compare others with it. |
| No limits | No limits: removes the limits of all tones |

#### Settings

| Name | What it does |
|---|---|
| Limits ± | Range: 0.01 … 40 dB<br>Distance of the limits from the present results |

<a id="ref-audio-harmonics"></a>

### Harmonics of a tone

One tone of 500 Hz to 3 kHz and its harmonics 2 to 9, in dB and per cent of the tone. The total (THD) has only the harmonics with a check mark, without noise. THD+N is measured separately: everything except the tone, so also noise and hum. A harmonic without a value is weaker than the unit can measure.

#### What the harmonics tell

| Strongest | Usual reason |
|---|---|
| 2, 4 | The two halves of the wave differ: a stage with one transistor or tube |
| 3, 5 | Both halves are cut off in the same way: too much level |
| Many, also high ones, worse at a low level | Crossover distortion: the bias of an output stage is too low |
| THD is low but THD+N is high | Noise or hum, not distortion |

#### Settings

| Name | What it does |
|---|---|
| Tone | Range: 500 Hz … 3 kHz<br>Frequency of the tone |
| Level | Range: 50 µV … 5 V<br>Level of the tone, volts r.m.s. |

<a id="ref-audio-results"></a>

### Audio results

The most important values of this measurement. The complete list is in the table under the plot; the disk button saves it.

#### Buttons

| Name | What it does |
|---|---|
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Show or hide the table under the plot](using-the-program-and-the-plots.md#ref-tables) | Gives the plot all the room. The border above it can also be dragged. |
| Results | Shows the table under the plot, or hides it. The border above it can also be dragged. |
| [Fill the list](#ref-multitone) | Fill the list: replaces the frequencies of the tones; levels and limits stay<br>The present list is replaced. |
| [Set limits](#ref-multitone-limits) | Set limits: they lie at both sides of the present results. Measure a good device, set the limits, then compare others with it. |
| [No limits](#ref-multitone-limits) | No limits: removes the limits of all tones |

#### Settings

| Name | What it does |
|---|---|
| [Tones](#ref-multitone) | Range: 1 … 20<br>Number of tones that are on |
| [From](#ref-multitone) | Range: 10 Hz … 16 kHz<br>First tone |
| [To](#ref-multitone) | Range: 10 Hz … 16 kHz<br>Last tone |
| [Multitone](#ref-multitone) | Distance between the tones<br>Choices: Logarithmic · Linear |
| [Limits ±](#ref-multitone-limits) | Range: 0.01 … 40 dB<br>Distance of the limits from the present results |

#### Table

| Name | What it does |
|---|---|
| Columns | Value |
