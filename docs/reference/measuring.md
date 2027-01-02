<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-measuring"></a>

# Measuring

[Reference](README.md) · [Help](../HELP.md)

[Run (F5)](#ref-run) · [Single (F7)](#ref-single) · [Input](#ref-input) · [Connector of the input](#ref-input-connector) · [Highest level](#ref-input-level) · [Attenuator](#ref-input-attenuation) · [External loss](#ref-external-loss) · [Calibration](#ref-calibration) · [Calibrations of the unit itself](#ref-unit-calibrations) · [Wizards (F9)](#ref-wizards)

<a id="ref-run"></a>

### Run (F5)

Measures continuously. Every page has its own measurement: another page starts another one.

As long as something runs that can be stopped, the text is Stop: click it to stop, also for Single, a calibration, a wizard or a self-test. The keys F5 and Esc do the same. The keys work everywhere in the program; F5 and F7 also use a value that you typed but did not confirm with Enter.

You can change every setting while it runs. A new range or resolution also starts the minimum, maximum and average again, because old and new spectra do not belong together.

#### Buttons

| Name | What it does |
|---|---|
| Run | Measures continuously what the open page shows (F5)<br>Starts again by itself after every change of a setting. Click again, F5 or Esc: stops. |

<a id="ref-single"></a>

### Single (F7)

One measurement of the open page: one spectrum, one record, one reading, one complete curve or one complete sweep.

Use it for a slow measurement with a narrow bandwidth, for a pulse with a [Trigger](page-signal.md#ref-trigger), or when the picture must stand still while you look at it.

#### Buttons

| Name | What it does |
|---|---|
| Single | Measures once: one spectrum, one record, one reading or one sweep (F7)<br>For a measurement of a moment, or with a trigger. Click again while it is busy: stops. |

<a id="ref-input"></a>

### Input

Where the signal comes in and how the receiver is set. These settings belong to all pages.

"Level OK" is green when the level fits. "Overload" means that the levels are not correct: use a higher level or an attenuator.

#### The usual settings

| Signal | Connector | Highest level | Attenuator |
|---|---|---|---|
| Antenna, weak signals | RF 4 IN | Automatic | Low noise |
| Generator, circuit, up to 2 W | RF 2 | Automatic | Normal |
| Transmitter within the limit of RF 1 | RF 1 | Automatic | Normal |
| Harmonics or intermodulation | RF 2 | Automatic | Low distortion |
| Pulses, signals that come and go | RF 2 | Fixed, just above the peak | Normal |

Always think of the highest power **before** the cable goes on: see [Connector of the input](#ref-input-connector).

#### Settings

| Name | What it does |
|---|---|
| [Connector](#ref-input-connector) | Connector with the signal that is measured. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| [Highest level](#ref-input-level) | Automatic: the program chooses the lowest level setting without overload, so the noise is as low as possible.<br>Fixed: your own value, for a signal that comes and goes.<br>Choices: Automatic · Fixed |
| [Attenuator](#ref-input-attenuation) | Low noise: 10 dB less noise, for weak signals.<br>Low distortion: 10 dB more room before the receiver makes its own harmonics and intermodulation.<br>Choices: Low noise · Normal · Low distortion |
| [External loss](#ref-external-loss) | Range: −50 … 90 dB<br>Loss of an attenuator or cable before the input: all levels are corrected for it. For a loss that depends on the frequency use Calibration, External loss. |

<a id="ref-input-connector"></a>

### Connector of the input

|  | RF 1 | RF 2 | RF 4 IN |
|---|---|---|---|
| For | Transmitters | Normal signals | Weak signals, antennas |
| Highest power, options B95, B96, U99 **not** installed | 50 W (+47 dBm) | 2 W (+33 dBm) | 0 dBm; +13 dBm (20 mW) destroys it |
| Highest power, one of them installed | **2 W (+33 dBm)** | 2 W (+33 dBm) | The same |
| Selective power from | −40 dBm | −54 dBm | −80 dBm |
| Wideband power | +6 to +47 dBm | −8 to +33 dBm | −33 to 0 dBm |
| Noise at 10 kHz (measured) | −89 dBm | −102 dBm | −122 dBm |

The powers are from the data sheet. The noise was measured with the attenuator at Low noise; signals weaker than the data sheet guarantees are visible too, with a larger error.

#### Rules

- The line with the warning sign below the choice tells the highest power of the chosen connector for this unit. The list and its tooltip have it for all three.
- More than 2 W: put an attenuator in front that can stand the power. 20 dB makes 0.05 W of 5 W, 30 dB makes 0.05 W of 50 W.
- Not sure how strong a signal is? Use an attenuator of 30 dB first, and take it away when the level is low enough.
- "Too much power" in red, with a sound: the signal is stronger than the connector can stand. Switch it off at once.
- A unit that takes 50 W does so from +5 to +30 °C; at +45 °C it is 25 W.
- A strong signal at a connector that is not selected still leaks to the other inputs. Take that cable off when you measure weak signals.

#### Example

A radio of 5 W (+37 dBm): behind 20 dB it is +17 dBm, good for RF 2. Directly it may only be connected to RF 1 of a unit without the options B95, B96 and U99; also there the attenuator is better, because the receiver then makes fewer harmonics itself. Type 20 dB as [External loss](#ref-external-loss) and all levels are right again.

#### Settings

| Name | What it does |
|---|---|
| Connector | Connector with the signal that is measured. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |

<a id="ref-input-level"></a>

### Highest level

The unit sets its attenuators for this level. The noise follows it: 10 dB lower gives about 10 dB less noise, until the noise of the receiver itself is reached.

- **Automatic**: the program looks for the lowest setting without overload. For noise and other broadband signals it also counts the total power, because the input gets all frequencies at once. It also looks beside the measured part: a strong signal outside the span, or outside the bandwidth of the record, would overload the receiver too.
- **Fixed**: your own value.

#### When to choose Fixed

| Case | Value |
|---|---|
| Pulses, or a transmitter that comes and goes | 3 dB above the peak |
| A series that must be compared, or a limit line at the edge | The same for all |
| Before you subtract the noise | The value of the noise calibration |
| Modulated signal | Average power + 10 dB |

The maker describes the same setting as RF Max. Level: signals above it cannot be measured. The largest range at RF 2 is reached with a level of −4 dBm or more, at RF 4 IN from −22 dBm (data sheet).

#### Settings

| Name | What it does |
|---|---|
| Highest level | Automatic: the program chooses the lowest level setting without overload, so the noise is as low as possible.<br>Fixed: your own value, for a signal that comes and goes.<br>Choices: Automatic · Fixed |

<a id="ref-input-attenuation"></a>

### Attenuator

Every receiver has a compromise: a strong signal at its mixer gives a good distance to the noise, but the mixer then makes its own harmonics and intermodulation. This setting chooses the side.

| Choice | Level at the mixer | Good for | Price |
|---|---|---|---|
| Low noise | 10 dB higher | Weak signals, noise, large range | No reserve: risk of overload and intermodulation |
| Normal | Normal | Most measurements |   |
| Low distortion | 10 dB lower | Harmonics, intermodulation, two or more strong signals | More noise |

Measured on one unit: Low noise has 9 dB less noise than Normal, and Low distortion 16 dB more noise than Low noise. The data sheet guarantees that lines of the receiver itself are 50 dB lower with Low distortion (20 to 2200 MHz).

#### Is a line real?

Change this setting, or put 10 dB more in front of the input.

- The line keeps its distance to the signal: it is real.
- The line changes by another amount or disappears: the receiver made it.

The program can do this for all lines at once: [Check the lines](page-spectrum.md#ref-check-lines).

#### Settings

| Name | What it does |
|---|---|
| Attenuator | Low noise: 10 dB less noise, for weak signals.<br>Low distortion: 10 dB more room before the receiver makes its own harmonics and intermodulation.<br>Choices: Low noise · Normal · Low distortion |

<a id="ref-external-loss"></a>

### External loss

The loss of an attenuator or cable.

- **At the input**: with 20 dB here and a 20 dB attenuator at the input, all levels are those before the attenuator.
- **At the generator**: the other way round. The output gives more, so the level is right behind the cable.
- A negative value is a gain: −20 for an amplifier of 20 dB in front of the input.

This is one value for all frequencies. Tables with values for several frequencies, also of several parts in series, are under [Calibration](#ref-calibration). Their loss is added to this one.

#### Typical losses of a cable of 1 m

| Cable | 100 MHz | 1 GHz | 2.5 GHz |
|---|---|---|---|
| RG-58 | 0.2 dB | 0.6 dB | 1.0 dB |
| RG-174 (thin) | 0.3 dB | 1.0 dB | 1.7 dB |
| RG-214, LMR-400 | 0.05 dB | 0.2 dB | 0.3 dB |

These are values for good cables; every connector adds about 0.05 dB. Measure your own cable in a minute with the [Filter, cable or attenuator](wizards.md#ref-wizard-filter): at the end press "Save as external loss".

#### Settings

| Name | What it does |
|---|---|
| External loss | Range: −50 … 90 dB<br>Loss of an attenuator or cable before the input: all levels are corrected for it. For a loss that depends on the frequency use Calibration, External loss. |

<a id="ref-calibration"></a>

### Calibration

Takes the errors of cables, attenuators and of the unit out of the results.

| Part | What it corrects | When |
|---|---|---|
| External loss | Levels, with tables of loss against frequency | Long or thin cables, attenuators, filters, amplifiers, above 500 MHz |
| Reference frequency | All frequencies | Without an external reference |
| Noise | The noise that the analyzer adds to a weak signal | Signals less than 10 dB above the noise |
| Below 10 MHz | The level from 100 kHz to 10 MHz, for your own unit | Once, and after a repair |
| I/Q offset | The small direct voltage of the I/Q recorder | A line exactly at the center on the page Signal |
| Frequency response | The cables and the generator on the page Response | Before every series |
| In the unit | The boards of the unit itself, see [Calibrations of the unit itself](#ref-unit-calibrations) | After new firmware or a repair |

#### External loss

Everything between the connector and the point where you want to know the level: cables, attenuators, filters, amplifiers. Each part has its own line in the list:

- The **check mark**: only the checked ones are counted.
- The **name**: click on it and type another one. Enter is ready, Esc gives the old name back.
- The **place**: the input or the generator, and the connector.
- Its **table** is below the list, in the frame with the same color as the selected line: one frequency with its loss on each line. An amplifier has negative numbers.

A table can be typed, come from a CSV or S2P file, or be measured with the [Filter, cable or attenuator](wizards.md#ref-wizard-filter). Between two frequencies the program calculates the values. Of an S2P file the program takes S21: a filter gets positive numbers, an amplifier negative ones.

**Several parts in series**: add a line for each of them, with the same place. The correction is the sum of all checked ones at each frequency.

- Outside its own frequencies a loss counts as 0 dB. So the total makes a step where a table begins or ends: give the table a wider range when the part is also used there.
- With only one line in the table, the loss is the same at every frequency.
- The fixed [External loss](#ref-external-loss) of the cards Input and Generator is added to it. Do not fill in the same part twice.
- The plot shows every loss (dotted: not checked), and with more than one at the same connector also their **total**: the thick line.

| Example: receiver test at RF 2 | Line in the list | Loss at 1 GHz |
|---|---|---|
| Cable to the antenna switch | Cable 1 | 0.6 dB |
| Attenuator | Attenuator 6 dB | 6.05 dB |
| Cable to the device | Cable 2 | 0.5 dB |
| All together | Total, input RF 2 | 7.15 dB |

A **direct connection** that was measured for the page Response can also be a loss: choose it with "From a reference", or press "Use as external loss" on the tab Frequency response. It has the loss of the whole connection: when it was made of two cables, it is the loss of both together.

- A reference and the loss that was made of it can be used at the same time: it counts once.
- A reference is what was left with the losses that were checked while it was measured. When others are checked now, or when this reference is already in the list, it comes in the list without a check mark.
- After a change of the other losses, the card "Calibration of the response" asks for a new calibration.

#### Frequency response

The tab shows all references that were measured, with the curve of the selected one. A curve near 0 dB that goes down slowly is a good cable. When a reference was measured at several levels, every level has its own curve.

#### Reference frequency

1. Take a signal with a known frequency: 10 MHz of a GPS receiver, or a transmitter with a known carrier. A higher frequency gives a more accurate result.
2. Type its true frequency and press Measure.

The correction is in ppm: 0.1 ppm is 100 Hz at 1 GHz. See [Reference frequency](connection-and-unit.md#ref-reference) for the usual errors.

#### Noise

Noise adds to a signal as power: a signal as strong as the noise reads 3 dB too high.

| Signal above the noise | Reads too high by |
|---|---|
| 20 dB | 0.04 dB |
| 10 dB | 0.4 dB |
| 6 dB | 1 dB |
| 3 dB | 1.8 dB |
| 0 dB | 3 dB |

Take the cable off the input, choose the settings that you need, press "Measure for the present settings", and tick "Subtract the noise from the spectrum". Every combination of input, bandwidth and level has its own noise. With enough averages, signals of 10 dB below the noise become measurable.

**Measure at all level settings** does it once for every setting that the automatic level can choose, in steps of 5 dB. The noise is then always subtracted, whatever the signal needs. It takes about as many times longer; what was measured before a stop is kept.

#### Below 10 MHz

The maker does not specify the unit there. The program corrects its level, up to 6.4 dB at 100 kHz, with numbers that were measured with one unit. Here you measure how much **your own unit** differs, with its own generator. The level at 20 MHz is the comparison.

- **Measure without cables**: RF 1 and RF 2 are output and input at the same time. Nothing may be connected there. RF 4 IN gets the average of the two. It takes about 10 seconds.
- **Measure with this cable**: a short cable from an output to the input that you choose, without attenuator. This is the most exact way, and needed for RF 4 IN when it must be better than about 0.5 dB.
- **Use the calibration**: without the check mark only the numbers of the program count.

Below 300 kHz the generator itself is only known within about 0.5 dB, so the correction cannot be better there. All pages that measure below 10 MHz use it: see [Below 10 MHz](page-spectrum.md#ref-low-range).

#### Buttons

| Name | What it does |
|---|---|
| Calibration | Corrections for the errors of the hardware: loss of cables and attenuators, noise of the receiver, frequency of the reference oscillator, offset of the I/Q converter |
| Add an external loss | A new line with its own table: frequencies with their loss in dB. The losses at the same connector are added together, for example a cable and an attenuator. |
| Open | A CSV or S2P file with the loss or the gain of a cable, an attenuator or an amplifier |
| From a reference | A direct connection that was measured for the frequency response becomes an external loss |
| Measure a cable or attenuator with the wizard; at the end press "Save as external loss" | Opens the wizard for filters and cables. First both cables directly to each other, then with the unknown cable in between. It takes about a minute. |
| Remove this external loss (Delete for the selected one) | The levels are then no longer corrected for it. Stored curves do not change. |
| Fit all | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| [Auto Y](using-the-program-and-the-plots.md#ref-scale-button) | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| Previous view | Undo the last zoom or scroll<br>Works several times, one step for each zoom or scroll. The same is in the menu of the right mouse button. |
| [Axis limits](using-the-program-and-the-plots.md#ref-scale-button) | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| Ruler | A line that follows the mouse and shows the values of the curves<br>Also shows the values when the mouse stands still. For a difference use the two cursors. |
| [Cursors A and B](using-the-program-and-the-plots.md#ref-cursors) | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| [Cursors C and D](using-the-program-and-the-plots.md#ref-cursors) | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |
| Legend | Position and background<br>The names of the curves beside their colors. Normally at the upper right in the plot, without a background, so it takes no room. The menu has other places, and a background for when curves run behind it. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| Measure | Measures the frequency of the signal and corrects all frequencies from now on |
| Remove | No correction any more |
| Measure for the present settings | Measures the average noise with the settings of the page Spectrum, at the level setting that it has now<br>Take the signal away from the input first. Repeat it after a change of span, resolution or level setting. |
| Measure at all level settings | Measures the average noise once at every level setting that the automatic level can choose, in steps of 5 dB. The noise is then always subtracted, whatever level setting the signal needs.<br>It takes about as many times longer; what was measured before a stop is kept.<br>Takes longer, but the noise is then always subtracted when the automatic level chooses another setting. |
| Remove the selected line (Delete), or all lines when none is selected | The levels are then no longer corrected for it. Stored curves do not change. |
| Measure without cables | RF 1 and RF 2 are output and input at the same time: the generator and the receiver work at the same connector, one after the other. RF 4 gets the average of the two: its receiver behind the connector is the same.<br>Takes about 10 s.<br>Nothing may be connected to RF 1 and RF 2. Do it once for your unit. |
| Measure with this cable | The most exact way, for one input: a short cable without attenuator. Needed for RF 4 IN when it must be better than about 0.5 dB.<br>A short, good cable without attenuator. |
| Use as external loss | Use as external loss: this curve becomes a line on the first tab, with the loss of the whole direct connection (all cables together)<br>Two cables together have the loss of both. When it could count twice, it comes in the list without a check mark. |
| [Start the selected calibration](#ref-unit-calibrations) | First comes a question: nothing may be connected, and the unit overwrites the data that it stored before<br>Read the page with the explanation first: the unit overwrites its stored data, and that cannot be undone. |

#### Settings

| Name | What it does |
|---|---|
| In use | Use this loss. Without the mark it stays in the list, but it is not counted. |
| Place | Where this loss is.<br>Input: it is added to what is measured at this connector.<br>Generator: the generator gives more, so that the wanted level arrives at the end of the cable.<br>Choices: Input: RF 1 · Input: RF 2 · Input: RF 4 IN · Input: all · Generator: RF 1 · Generator: RF 2 · Generator: RF 3 OUT · Generator: all |
| Name | The name: a click selects this loss and shows its table below the list, one more click changes the name. Delete removes the selected loss. |
| Table | One point on each line: frequency and dB, for example<br>100 MHz 0.35<br>2.7 GHz 1.8<br>A table from a spreadsheet can be pasted; a number without unit is in Hz. |
| True frequency | Range: 100 kHz … 2.7 GHz<br>The exact frequency of the signal |
| Correction | Range: −100 … 100 ppm<br>Correction in parts per million, when you know it already. 0 = none. |
| Averages | Range: 1 … 1000<br>Number of spectra for the average |
| Subtract the noise from the spectrum | Only where a noise spectrum for exactly the present settings exists. Weak signals are then measured more accurately, down to about 10 dB below the noise when enough spectra are averaged. |
|   | Output of the generator. The connector of the input is not in the list.<br>Choices: RF 1 · RF 3 OUT |
|   | Input that is calibrated. The connector of the generator is not in the list.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Use the calibration | Without it the program only uses its own numbers, which were measured with one unit |

#### Table

| Name | What it does |
|---|---|
| Columns | Input, Range, Bandwidth, Level setting, Noise, Measured |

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

<a id="ref-unit-calibrations"></a>

### Calibrations of the unit itself

The unit can calibrate some of its own boards, as in its menu Maintenance. It stores the result in its own memory and uses it for all its measurements, also without this program.

**This is not needed regularly.** Do it after new firmware when the manual asks for it, after a repair, or when a self-test or a comparison shows that it is needed. When the unit measures well, leave it as it is.

| Calibration | Makes more exact | Needs |
|---|---|---|
| Audio board | The audio measurements and the audio generators | B41 |
| FM modulation | The measurement of FM, and the deviation of the generator | – |
| Settling time | The levels after a change to a frequency above 1.2 GHz | An RXTX board of version 10 |
| WCDMA generator level | The level of the WCDMA generator | K66 |
| WCDMA correction filter | The measurement of WCDMA modulation | K65 to K69 and the accessory CMU-Z6 |
| CDMA2000 signalling unit | The signalling unit for CDMA2000 | B83 |

#### Before you start

1. Take **everything** off the unit: all RF, AF, AUX and I/Q cables, and antennas. Only the mains cable and the cable to the computer stay.
2. The unit must be warm: on for at least 30 minutes.
3. Run the [Self-tests](connection-and-unit.md#ref-self-tests) first and keep their report, so you can compare.

- The unit **overwrites** the data of its last calibration of this kind. The old data cannot be brought back.
- It cannot be stopped. Do not switch the unit off before it is ready; it can take some minutes.
- The list tells when each one was done here, and with which result.
- The maker of this program has not started these calibrations on a real unit. It is the same function as in the menu Maintenance of the unit.

The calibration of the levels needs equipment of a service laboratory. The program does not touch that data.

#### Buttons

| Name | What it does |
|---|---|
| Start the selected calibration | First comes a question: nothing may be connected, and the unit overwrites the data that it stored before<br>Read the page with the explanation first: the unit overwrites its stored data, and that cannot be undone. |

<a id="ref-wizards"></a>

### Wizards (F9)

A wizard leads through a complete measurement. Every step has a drawing that shows how to connect the parts, and the program sets the unit by itself. The results can be kept in the list or saved.

| Wizard | Answers |
|---|---|
| [Check limits](wizards.md#ref-wizard-limits) | Does this transmitter or device stay below its limits? |
| [Filter, cable or attenuator](wizards.md#ref-wizard-filter) | Which frequencies pass, with how much loss? |
| [Amplifier](wizards.md#ref-wizard-amplifier) | How much gain, up to which level, and does its phase stay the same? |
| [Antenna or input match](wizards.md#ref-wizard-reflection) | Does this antenna fit at 145 MHz? |
| [Component](wizards.md#ref-wizard-impedance) | What is this coil, capacitor or crystal? |
| [Mixer](wizards.md#ref-wizard-mixer) | How much conversion loss and leakage? |
| [Noise source](wizards.md#ref-wizard-noise-source) | A filter or amplifier over its whole range at once |
| [Noise figure](wizards.md#ref-wizard-noise-figure) | How much noise does this preamplifier add? |
| [Phase noise](wizards.md#ref-wizard-phase-noise) | How clean is this oscillator? |
| [Oscillator stability](wizards.md#ref-wizard-stability) | How far is this oscillator from its frequency, and how much does it drift? |
| [Intermodulation](wizards.md#ref-wizard-intermodulation) | How linear is this amplifier (IP3)? |
| [FM transceiver](wizards.md#ref-wizard-transceiver) | Are the transmitter and the receiver of this radio in order? |
| [FM broadcast receiver](wizards.md#ref-wizard-fm-receiver) | How good is this stereo receiver? |
| [Selectivity and blocking](wizards.md#ref-wizard-selectivity) | How strong may a signal beside the channel be? |
| [I/Q and IF interface](wizards.md#ref-wizard-iq) | The connectors of the option B17 |

A wizard opens on the full screen. Drag the space between the boxes for other sizes, for example to see all results at once; the sizes are remembered for all wizards. "Open on the page Response" closes the wizard and shows the curve there. "Standard settings" sets the values of that wizard back.

Every list only has choices that fit:

- The output and the input are always two different connectors. One connector for both would measure the unit itself, not your device.
- The list Plot has the parts that were measured.
- A resolution is never wider than the range.

#### Buttons

| Name | What it does |
|---|---|
| Wizards | Step by step, with a drawing of the connections: filters, amplifiers, antennas, impedance, noise figure, intermodulation, phase noise… (F9) |
