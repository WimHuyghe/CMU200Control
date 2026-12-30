<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-wizards"></a>

# Wizards

[Reference](README.md) · [Help](../HELP.md)

[The plot of a wizard](#ref-wizard-plot) · [Check limits](#ref-wizard-limits) · [Filter, cable or attenuator](#ref-wizard-filter) · [Amplifier: gain and compression](#ref-wizard-amplifier) · [Antenna or input match](#ref-wizard-reflection) · [Component](#ref-wizard-impedance) · [Mixer or frequency converter](#ref-wizard-mixer) · [Device with a noise source](#ref-wizard-noise-source) · [Noise figure](#ref-wizard-noise-figure) · [Phase noise](#ref-wizard-phase-noise) · [Intermodulation](#ref-wizard-intermodulation) · [I/Q and IF interface](#ref-wizard-iq)

<a id="ref-wizard-plot"></a>

### The plot of a wizard

The measurement of this step, or the result. It has the same buttons as the plots of the main window: zoom with the wheel, measure with the cursors, save the picture.

When the curve of a calibration step is not smooth, go back one step and tighten the connectors first. The result can never be better than this step.

#### Buttons

| Name | What it does |
|---|---|
| [Log X](page-spectrum.md#ref-log-scale) | Logarithmic frequency axis (not for a mask)<br>Every decade gets the same width. For wide ranges and for the slope of filters. |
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

<a id="ref-wizard-limits"></a>

### Check limits

Measures all ranges of a table one after the other, each with its own resolution and detector, and compares them with the limits. The span of the page Spectrum does not matter.

1. **Table and limits**: choose an example, copy it, or make your own table. Double click on a frequency or limit to change it.
2. **Measure**: the drawing shows how to connect. The time is told before.
3. **Result**: PASS, FAIL or NOT SURE, the plot, and the points that are closest to the limit.

#### The examples

| Table | For |
|---|---|
| Mask of a 12.5 kHz radio channel | How wide a radio telephone may be (as FCC 90.210, mask D) |
| Spurious emissions, limits in dBm | Small transmitters below 1 GHz in Europe (as EN 300 220-1) |
| Harmonics and spurious, −60 dBc | Amateur transmitters from 30 to 225 MHz (as FCC 97.307) |
| Short-wave transmitter, −43 dBc | Amateur transmitters below 30 MHz (as FCC 97.307) |
| EMI pre-scan, class B at 3 m | Field strength of a device, with an antenna (FCC 15.109, or CISPR 32) |
| Mains (LISN), class B | What a device sends into the mains, 150 kHz to 30 MHz |

The numbers are those of well-known rules, but the rule that counts for your device must always be looked up.

#### Settings

- **Ranges are**: frequencies, or distances from the carrier. With distances every range is measured below and above the carrier: that is a mask.
- **Limits in**, antenna, distance, carrier: see [Limits of a range table](page-spectrum.md#ref-limit-tables).
- **Mark within**: points that are closer to the limit than this are marked.
- **Leave out ±**: so far beside the carrier nothing is checked, because the wanted signal is there.
- The resolution of a range is part of the rule. A range that is long for its filter is measured in several parts.

#### The result

| Text | Meaning |
|---|---|
| PASS | Every line stays below its limit, and the noise is low enough to be sure |
| FAIL | At least one line is above its limit |
| NOT SURE | Nothing is above the limit, but the noise of the unit is too close to it, or the antenna factor is not known |

"Only noise" in the list is a point where the unit sees no signal. Double click on a point: the wizard closes, and the page Spectrum measures around that frequency. The result stays in the wizard.

"Limits in the spectrum" adds the limits as lines on the page Spectrum. The table can be saved as a CSV file and opened again, and the button with the sheet makes a [PDF report](using-the-program-and-the-plots.md#ref-pdf-report).

#### Example: harmonics of a handheld radio (145 MHz, 5 W)

1. 30 dB attenuator that can stand 5 W, to RF 2. Type 30 dB at External loss.
2. Table "Harmonics and spurious, −60 dBc". Carrier: leave it empty, then the strongest signal is taken.
3. Attenuator of the input at Low distortion, so the receiver makes no harmonics of its own.
4. Press Measure, and keep the transmit key pressed until it is ready.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| New empty table | Then add ranges with the plus above the table. |
| Copy of this table | Change the copy, so the example stays as it is. |
| Remove this table | The program asks first. The examples can be brought back with the round arrow. |
| Adds the examples of the program that are not in the list any more, or were changed | Your own tables, and the changed ones, stay in the list. |
| Open a table from a file | A CSV file that was saved with the button beside it. |
| Save this table in a file (CSV) | To use it on another computer, or to change it in a spreadsheet. |
| How to read limits | What the units mean, how a limit gets its height in the plot, and what the CMU 200 can and cannot do for EMI work. With a converter for dBm, dBµV and dBµV/m.<br>Stays open beside the other windows. |
| New range after the selected one | It starts where the selected one stops, with the same limit. Double click on a value in the table to change it. |
| Remove the selected range (Delete) | The other ranges stay as they are. |
| [Log X](page-spectrum.md#ref-log-scale) | Logarithmic frequency axis (not for a mask)<br>Every decade gets the same width. For wide ranges and for the slope of filters. |
| [Fit all](#ref-wizard-plot) | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| [Auto Y](using-the-program-and-the-plots.md#ref-scale-button) | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| [Previous view](#ref-wizard-plot) | Undo the last zoom or scroll<br>Works several times, one step for each zoom or scroll. The same is in the menu of the right mouse button. |
| [Axis limits](using-the-program-and-the-plots.md#ref-scale-button) | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| [Ruler](#ref-wizard-plot) | A line that follows the mouse and shows the values of the curves<br>Also shows the values when the mouse stands still. For a difference use the two cursors. |
| [Cursors A and B](using-the-program-and-the-plots.md#ref-cursors) | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| [Cursors C and D](using-the-program-and-the-plots.md#ref-cursors) | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |
| [Legend](#ref-wizard-plot) | Position and background<br>The names of the curves beside their colors. Normally at the upper right in the plot, without a background, so it takes no room. The menu has other places, and a background for when curves run behind it. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |

#### Settings

| Name | What it does |
|---|---|
|   | The table that is measured. The first ones are examples: copy or change them.<br>The rule that counts for your device must always be looked up.<br>Choices: Mask of a 12.5 kHz radio channel · Spurious emissions, limits in dBm · Harmonics and spurious, −60 dBc · EMI pre-scan, class B at 3 m (FCC) · EMI pre-scan, class B at 3 m (CISPR 32) · Mains (LISN), class B · Short-wave transmitter, −43 dBc |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Name | The name of the table |
| Ranges are | Frequencies: from 100 kHz to 2.7 GHz.<br>Distances: every range is measured below and above the carrier, with the same limit.<br>Choices: Frequencies · Distances (mask) |
| Mark within | Range: 0 … 60 dB<br>Points that are closer to the limit than this are marked |
| Limits in | The unit of the numbers in the table.<br>dBm: power at the connector, the device is connected with a cable.<br>dBc: so far below the carrier.<br>dBµV: voltage at the input, for example from a LISN.<br>dBµV/m: field strength at some distance, received with an antenna.<br>dBm e.r.p. and e.i.r.p.: power that the device radiates, received with an antenna. E.r.p. is compared with a half-wave dipole, e.i.r.p. with an antenna that radiates equally to all sides (2.15 dB more).<br>With another unit the numbers are converted, so that the limits stay the same. Where that is not possible you are asked first.<br>Choices: dBm · dBc · dBµV · dBµV/m · dBm e.r.p. · dBm e.i.r.p. |
| Carrier | Range: 0 … 2.7 GHz<br>The frequency of the transmitter. Empty or 0 = the strongest signal. |
| Power in | Range: 0 … 100 MHz<br>The level of the carrier is the power in this bandwidth: for a modulated signal the width of the channel. Empty or 0 = the whole power of the signal. |
| Carrier level | Range: −140 … 90 dBm<br>The level of the carrier that the limits in dBc belong to. Empty = as measured: then the limits go along with the level. Type a value when the carrier itself cannot be measured now, for example behind a notch filter, or when the rule means the nominal power. |
| External loss | Range: −50 … 90 dB<br>Loss of the cable and of an attenuator before the input. All levels are corrected for it, so without the right value the spectrum has the wrong height against the limits. It is the same value as on the card Input. For a loss that depends on the frequency use Calibration, External loss. |

#### Table

| Name | What it does |
|---|---|
| Columns | No., Name, From, To, Resolution, Detector, Limit from (dBc), Limit to (dBc) |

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

<a id="ref-wizard-filter"></a>

### Filter, cable or attenuator

Measures the gain or loss of anything with an input and an output. First the cables without the device, then the device. The result has bandwidth, ripple and attenuation. The curve of a cable can be stored as an external loss for all other measurements.

#### Typical settings

| Device | Start, stop | Points | Level | Bandwidth |
|---|---|---|---|---|
| SAW filter 433.92 MHz | 423 to 445 MHz | 221 | 0 dBm | 10 kHz |
| Crystal filter 10.7 MHz | 10.65 to 10.75 MHz | 201 | −10 dBm | 1 kHz |
| Low-pass for a 2 m transmitter | 50 to 1000 MHz | 201 | 0 dBm | 10 kHz |
| Duplexer 145 MHz | 143 to 147 MHz | 401 | +10 dBm | 1 kHz |
| Cable | 10 MHz to 2.7 GHz | 201 | 0 dBm | 100 kHz |
| Attenuator | 10 MHz to 2.7 GHz | 101 | 0 dBm | 10 kHz |

"Sweep around the expected frequency" fills start and stop for you, from the kind of device, the frequency and the bandwidth.

#### Good to know

- Filters are made for 50 Ω at both sides. Crystal filters need another impedance (often 1 to 3 kΩ): without the right matching their pass band has waves.
- Attenuators of 6 or 10 dB at both ends of the device make the result more exact when the match of the device is bad.
- How deep a stop band can be measured depends on the leakage in the unit and between the cables. Measure it once with a load of 50 Ω at both cables instead of the device: what is below that curve cannot be measured. Good cables that do not lie beside each other help.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| [Sweep around the expected frequency](page-response.md#ref-device-analysis) | Sets start and stop so that this device fits in<br>Three times the known bandwidth at both sides, or 20 % of the frequency when the bandwidth is not known. For a low-pass filter from a tenth to four times its edge. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| [Device](page-response.md#ref-device-analysis) | What is measured. Automatic: the program looks at the shape of the curve.<br>Choices: Automatic · Band-pass filter · Low-pass filter · High-pass filter · Notch filter · Cable or attenuator · Amplifier |
| [Known frequency](page-response.md#ref-device-analysis) | Range: 0 … 2.7 GHz<br>Band-pass and notch: the center. Low-pass and high-pass: the edge. Cable, attenuator, amplifier: the frequency where it is used.<br>The analysis looks there, also when the curve has a higher point somewhere else.<br>Empty or 0 = not known. |
| [Known bandwidth](page-response.md#ref-device-analysis) | Range: 0 … 2.7 GHz<br>The expected bandwidth: the analysis tells how well the measured one agrees<br>Empty or 0 = not known. |
| [Edges at](page-response.md#ref-device-analysis) | The level against the highest gain where the bandwidth is measured: usually −3 dB, for some filters −1 or −6 dB<br>Choices: −0.5 dB · −1 dB · −3 dB · −6 dB · −10 dB · −20 dB · −40 dB · −60 dB |
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Start | Range: 100 kHz … 2.7 GHz<br>First frequency |
| Stop | Range: 100 kHz … 2.7 GHz<br>Last frequency |
| Points | Range: 5 … 5001<br>Number of frequencies; about 25 points per second |
| Steps | Logarithmic: the same number of points in every decade<br>Choices: Equal steps · Logarithmic |
| Level | Range: −90 … 13 dBm at RF3<br>Level of the generator. Passive devices: about −10 dBm. Amplifiers: so low that they do not saturate. |
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, more range, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |

<a id="ref-wizard-amplifier"></a>

### Amplifier: gain and compression

Raises the level step by step at one or more frequencies. The gain of every amplifier drops at a high level: at the 1 dB compression point (P1dB) it is 1 dB lower. "Record with AM" adds the phase.

In the plots every curve has its frequency at its left end, in its own color. The legend is off there, because it would cover the compression points; its button shows it.

#### Record with AM: gain and phase in one moment

The generator gives a carrier with 100 % amplitude modulation, so the level goes through the whole range 1000 times in a second. One I/Q record then has the gain and the phase at every level.

1. In step 2 press "Record with AM" too, while the cables are connected to each other: this record is the reference.
2. In step 3 press it again with the amplifier in between.
3. The result has the gain (AM/AM) as a dotted line and the phase (AM/PM) as a dashed line, with its own axis at the right.

- **AM/PM at P1dB**: how many degrees the phase turns for 1 dB more level. It makes the points of a digital signal turn at high levels. A few °/dB is usual near the compression.
- The level sweep is slow, the record is fast. When the two give another gain, the amplifier becomes warm or its supply gives way.
- Both go up to the level that you typed at "Level to", as long as the generator can give it with modulation. This level must be allowed at the input of the device.

#### Which attenuator?

The output of the amplifier must stay below the highest power of the [input](measuring.md#ref-input-connector); the first page shows it for this unit. Keep 10 dB of reserve:

| The amplifier can give | Attenuator behind it, for RF 2 | It must stand |
|---|---|---|
| Up to +20 dBm (0.1 W) | None, or 10 dB | 0.1 W |
| +30 dBm (1 W) | 10 dB | 1 W |
| +40 dBm (10 W) | 20 dB | 10 W |
| +47 dBm (50 W) | 30 dB | 50 W |

Type its value in the field Attenuator. Its exact loss is measured in the first step.

#### Typical settings

| Device | Level from, to | Step |
|---|---|---|
| Low noise amplifier, 20 dB, P1dB +10 dBm | −40 to −5 dBm | 1 dB |
| Gain block, 15 dB, P1dB +18 dBm | −30 to +8 dBm | 1 dB |
| Power amplifier, 30 dB, 1 W | −30 to +5 dBm | 1 dB |

"Level to" must be about 5 dB above the expected compression at the input: P1dB of the output minus the gain. Look in the data sheet of the device how much its input can stand.

Switch the supply of the amplifier on before the generator gives a high level, and never use an amplifier without a load. When its output has a DC voltage, put a DC block in between.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Frequency | Range: 100 kHz … 2.7 GHz<br>Frequency of the level sweep, or the first one |
| Number | Range: 1 … 21<br>Number of frequencies: with more than one, the compression point is shown against frequency |
| Last frequency | Range: 100 kHz … 2.7 GHz<br>Last frequency, when the number is more than 1 |
| Level from | Range: −90 … 13 dBm at RF3<br>Lowest input level: 20 to 30 dB below the expected compression |
| Level to | Range: −90 … 13 dBm at RF3<br>Highest input level. The amplifier must stand this level. |
| Step | Range: 0.1 … 10 dB<br>Step of the level |
| Attenuator | Range: 0 … 60 dB<br>Attenuator between the amplifier and the input: needed when the amplifier can give more than the input can take. 0 = none. |
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, more range, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |
| Calibrate at every level | The reference without the amplifier is measured at each level of the sweep: more accurate, but slower.<br>Off: one reference is used for all levels.<br>Takes as many times longer as there are levels. |

<a id="ref-wizard-reflection"></a>

### Antenna or input match

Needs a directional bridge or coupler. Open and short are the references, the load is a test of the bridge, then the antenna follows. The result is return loss and VSWR, with the frequency of the best match.

#### Connections

| Connector of the bridge | Goes to |
|---|---|
| Input (source) | The generator |
| Coupled, reflected | The input |
| Output, device (DUT) | Open, short, load, and then the antenna |

#### Typical settings

| Antenna | Start, stop | Points |
|---|---|---|
| 2 m band | 135 to 155 MHz | 201 |
| 70 cm band | 410 to 460 MHz | 201 |
| Wi-Fi 2.4 GHz | 2300 to 2600 MHz | 151 |
| Wideband | 10 MHz or the lowest frequency of the bridge, to 2.7 GHz | 401 |

- The load shows how good the bridge is (its directivity). A bridge with 30 dB measures a return loss of 20 dB with an error of about 3 dB.
- An antenna radiates the signal of the generator. Keep the level low, 0 dBm or less, and do not do this near a frequency that others need.
- An antenna also receives: a strong transmitter nearby gives a wrong peak in the curve.
- Measure at the antenna, or calibrate at the end of the cable. A long cable makes every antenna look good: 3 dB of loss improves the return loss by 6 dB.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Start | Range: 100 kHz … 2.7 GHz<br>First frequency |
| Stop | Range: 100 kHz … 2.7 GHz<br>Last frequency |
| Points | Range: 5 … 5001<br>Number of frequencies; about 25 points per second |
| Steps | Logarithmic: the same number of points in every decade<br>Choices: Equal steps · Logarithmic |
| Level | Range: −90 … 13 dBm at RF3<br>Level of the generator. A bridge loses 12 dB or more, so use 0 to +10 dBm. An antenna radiates this signal: keep the level low. |
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, more range, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |

<a id="ref-wizard-impedance"></a>

### Component

The component is between the two cables (series) or from the line to ground (shunt), on a small fixture. The result is the impedance against frequency and the values of the component: resistor, coil, capacitor, resonance circuit or quartz.

#### Which connection?

| Component | Connect | Start, stop |
|---|---|---|
| Resistor 1 Ω to 50 Ω | Shunt | 10 to 500 MHz |
| Resistor 100 Ω to 10 kΩ | Series | 10 to 500 MHz |
| Coil 10 nH to 10 µH | Series | 10 MHz to 1 GHz |
| Capacitor 10 pF | Series | 10 MHz to 1 GHz |
| Capacitor 1 nF to 100 nF | Shunt | 10 to 500 MHz |
| Quartz crystal | Series | 0.1 % below and above its frequency |

#### Good to know

- The leads of the fixture count too: 1 mm of wire is about 1 nH. For small coils and large capacitors, use a fixture with a ground plane and solder the component directly.
- Calibrate with the fixture: closed with a short wire for series, empty for shunt.
- A quartz needs a low level (−20 dBm or less) and [a wait](page-response.md#ref-response-wait) of 10 ms, or it is measured beside its frequency.
- Ferrite and ceramic capacitors change with the voltage and the current: here they are measured with a very small signal.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Component | Sets good starting values for the sweep<br>Choices: Resistor, coil, capacitor · Quartz crystal, resonator |
| In the fixture | Series: for 5 Ω to 20 kΩ. Shunt: for 0.05 to 500 Ω<br>Choices: Series: in the line · Shunt: from line to ground |
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Start | Range: 100 kHz … 2.7 GHz<br>First frequency. For a quartz: just below the frequency that is printed on it. |
| Stop | Range: 100 kHz … 2.7 GHz<br>Last frequency |
| Points | Range: 5 … 5001<br>Number of frequencies; about 25 points per second |
| Steps | Logarithmic: the same number of points in every decade<br>Choices: Equal steps · Logarithmic |
| Level | Range: −90 … 13 dBm at RF3<br>Level of the generator. Small quartz crystals: −20 dBm or lower. |
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, more range, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |
| Wait | Range: 0 … 10 s<br>Extra time after every step: a quartz needs about 10 ms to settle |

<a id="ref-wizard-mixer"></a>

### Mixer or frequency converter

The generator is the input signal, the receiver measures at the output frequency. The oscillator is your own signal source, or the second generator of the CMU 200. The result is the conversion loss, and how much of the input and the oscillator leaks to the output.

#### What to expect of a passive ring mixer

|  | Usual value |
|---|---|
| Oscillator level | +7 dBm (also +10, +13, +17 dBm types) |
| Conversion loss | 5 to 8 dB |
| Oscillator to output | 25 to 40 dB lower |
| Highest input level | 10 dB below the oscillator |

#### Example: from 433 MHz to 10.7 MHz

Input 430 to 436 MHz, Oscillator 422.3 MHz, Output: difference. Level −10 dBm. The output is then between 7.7 and 13.7 MHz.

- The second generator gives at most +13 dBm at RF 3 OUT, less when both use the same connector: see [Generator 2](the-generator.md#ref-second-generator).
- The conversion loss with too little oscillator level is much higher. Check the level at the mixer first, with the page Power.
- The output can go down to 100 kHz. The receiver is most accurate from 10 MHz; below it the program corrects the level.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Input from | Range: 100 kHz … 2.7 GHz<br>First frequency at the input of the mixer |
| to | Range: 100 kHz … 2.7 GHz<br>Last frequency at the input of the mixer |
| Oscillator | Range: 0 … 10 GHz<br>Frequency of the local oscillator |
| Output | The product that is measured at the output of the mixer<br>Choices: Difference of the two · Sum of the two |
| Points | Range: 5 … 5001<br>Number of frequencies; about 25 points per second |
| Level | Range: −90 … 13 dBm at RF3<br>Level at the input of the mixer: at least 10 dB below the oscillator |
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, more range, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |

<a id="ref-wizard-noise-source"></a>

### Device with a noise source

A noise source has all frequencies at once. First its own spectrum is measured, then its spectrum through the device. Weak sources and strong ones (with an amplifier, up to 1 W at RF 2) are both possible: the program chooses the level setting from the total power. The difference is the gain over the whole range. The noise of the analyzer is measured too and taken out.

The dashed line shows the limit: what is below it disappears in the noise of the analyzer. More averages lower it.

#### How far can it measure?

| Source | Level | Range at RF 4 IN |
|---|---|---|
| Noise source, 15 dB ENR | −159 dBm/Hz | A few dB: too weak for filters |
| Noise source, 35 dB ENR | −139 dBm/Hz | About 20 dB |
| Zener noise source with amplifiers | −90 dBm/Hz | 50 dB or more |

- Averages: 100 is good for a curve with an error of 0.5 dB.
- RF 4 IN takes at most 0 dBm **of the whole spectrum together**. A source of −90 dBm/Hz over 3 GHz has a total of +5 dBm: use RF 2 for it.
- A sweep with the generator has a much larger range. The noise source is handy when the device has its own frequency conversion, or to see a filter change while you turn it.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Start | Range: 10 MHz … 2.69 GHz<br>First frequency |
| Stop | Range: 11 MHz … 2.7 GHz<br>Last frequency |
| Bandwidth | Wide: the average is steady sooner. Narrow: steeper slopes are visible.<br>Choices: 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |
| Sections | Range: 1 … 20<br>The range is measured in this many parts of 560 points each: more detail in a wide range |
| Averages | Range: 1 … 1000<br>Number of sweeps for the average. Four times as many: half the fluctuation. |

<a id="ref-wizard-noise-figure"></a>

### Noise figure

Needs a noise source with known ENR. The noise is measured with the source on and off, first directly and then with the amplifier (Y factor method). The result is the noise figure and the gain, corrected for the noise of the analyzer.

A normal source has 15 dB ENR. RF 4 IN has a noise figure of about 12 dB, RF 2 about 32 dB: use RF 4 IN.

#### Typical settings

| Setting | Value |
|---|---|
| Input | RF 4 IN |
| Range | Somewhat wider than the band of the amplifier |
| Bandwidth | 1 MHz; narrower than the amplifier |
| Averages | 100; 400 for a noise figure below 1 dB |
| ENR | The table that is printed on the source, one frequency on each line |

#### What to expect

| Device | Noise figure |
|---|---|
| Good low noise amplifier | 0.5 to 1 dB |
| Gain block | 3 to 5 dB |
| Passive cable or filter | Equal to its loss |

#### Good to know

- The gain must be high enough: with 20 dB or more, the 12 dB of the analyzer adds only a little. With 10 dB of gain the uncertainty is much larger: put a second amplifier behind it, in both measurements.
- Phones and transmitters in the neighborhood come in: close the box of the amplifier, and use good cables.
- Every 0.1 dB error of the ENR is 0.1 dB error of the noise figure.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Start | Range: 10 MHz … 2.69 GHz<br>First frequency |
| Stop | Range: 11 MHz … 2.7 GHz<br>Last frequency |
| Bandwidth | Wide: the average is steady sooner. Narrow: steeper slopes are visible.<br>Choices: 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |
| Sections | Range: 1 … 20<br>The range is measured in this many parts of 560 points each: more detail in a wide range |
| Averages | Range: 1 … 1000<br>Number of sweeps for the average. Four times as many: half the fluctuation. |
| Temperature | Range: −50 … 100 °C<br>Temperature of the noise source when it is off: normally the room temperature |
| Table | One point on each line: frequency and dB, for example<br>100 MHz 0.35<br>2.7 GHz 1.8<br>A table from a spreadsheet can be pasted; a number without unit is in Hz. |

<a id="ref-wizard-phase-noise"></a>

### Phase noise

Shows how clean an oscillator is: noise beside the carrier in dBc/Hz, from 20 Hz to 800 kHz. The phase error, the jitter and the residual FM follow from it.

The unit itself is the limit: at 1 GHz about −92 dBc/Hz at 1 kHz, −105 dBc/Hz at 10 and 100 kHz, and −125 dBc/Hz at 500 kHz (measured on one unit). The second step measures it on yours.

#### Data sheet, analyzer

| Beside the carrier | Better than |
|---|---|
| 20 to 250 kHz | −100 dBc/Hz |
| 250 to 400 kHz | −110 dBc/Hz |
| From 400 kHz | −118 dBc/Hz |

#### What to expect at 10 kHz beside the carrier

| Source | Phase noise |
|---|---|
| Crystal oscillator, 10 to 100 MHz | −140 dBc/Hz: cannot be measured here |
| Good synthesizer, 1 GHz | −100 to −110 dBc/Hz: at the limit |
| Cheap PLL module, 1 GHz | −80 to −95 dBc/Hz |
| Oscillator without PLL (VCO), 1 GHz | −85 to −105 dBc/Hz |

- The level must be steady and strong enough: −20 to 0 dBm at RF 4 IN, +10 dBm at RF 2.
- The oscillator must stay within 500 kHz of the frequency, and must not drift much: let it warm up.
- Lines in the curve at 50, 100, 150 Hz are hum of the supply. A bump at 1 to 100 kHz is the loop filter of a PLL.
- Averages: 10 for a fast view, 50 for a smooth curve.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Find | The strongest signal in the whole range<br>The program looks through the whole range and fills in the frequency. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Frequency | Range: 1 MHz … 2.7 GHz<br>Frequency of the oscillator, within 500 kHz |
| Averages | Range: 1 … 200<br>Number of records in each of the three bandwidths. Every record takes about a second. |

<a id="ref-wizard-intermodulation"></a>

### Intermodulation

Both generators go through the device. An amplifier that is not perfectly linear makes extra signals beside the two tones: with tones at 900 and 901 MHz they are at 899 and 902 MHz. The result is the third order intercept point (IP3).

The first step measures the unit itself: about 72 dB below the tones. A device is only measured well when its products are at least 10 dB stronger.

#### How it is calculated

IP3 at the output = level of one tone + half of the distance to the products. Example: tones of 0 dBm, products at −40 dBm: 0 + 40/2 = +20 dBm.

When the tones become 1 dB stronger, the products become 3 dB stronger. The plot has dashed lines with these slopes. When the measured products do not follow their line, the device is saturated (at the high levels), or the products come from the unit itself or its noise (at the low levels). The table marks those levels, and the result is the middle value of the good ones.

#### Typical settings

| Device | Level of each tone | Distance |
|---|---|---|
| Low noise amplifier, 20 dB | −35 to −20 dBm | 1 MHz |
| Gain block, 15 dB | −20 to −5 dBm | 1 MHz |
| Power amplifier | 10 to 20 dB below its highest input | 1 MHz |
| Narrow filter with an amplifier | As above | Less than half of its bandwidth |

As a rule the IP3 of an amplifier is 10 to 15 dB above its 1 dB compression point.

An attenuator between the device and the input makes the distortion of the analyzer smaller: 10 dB more of it gives 20 dB cleaner measurement of the products. For the highest power see [Connector of the input](measuring.md#ref-input-connector).

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Standard settings | Sets the values of this wizard back to the standard<br>Useful when something was changed that you do not understand any more. Connections and stored curves stay. |

#### Settings

| Name | What it does |
|---|---|
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| First tone | Range: 350 MHz … 2.2 GHz<br>Frequency of the main generator |
| Distance | Range: 10 kHz … 100 MHz<br>The second generator is this much higher |
| Level from | Range: −90 … 10 dBm<br>Lowest level of each of the two tones |
| to | Range: −90 … 10 dBm<br>Highest level of each tone. The products must be visible, but the device must not be saturated. |
| Step | Range: 0.5 … 20 dB<br>Step of the level |
| Attenuator | Range: 0 … 60 dB<br>Attenuator between the device and the input. It also makes the distortion of the analyzer smaller. 0 = none. |

<a id="ref-wizard-iq"></a>

### I/Q and IF interface

Only for units with the option B17: for its connectors at the rear. The drawing shows the pins, the result shows the balance between I and Q.

| Task | What you connect | What it shows |
|---|---|---|
| Your own I/Q signals to RF | A generator with two outputs to the I/Q inputs of the modulator | A finished RF signal, and how well I and Q fit |
| I/Q signals of a received signal | An oscilloscope to the I/Q outputs of the receiver | The baseband of a received signal |
| Test an I/Q demodulator | The outputs of your demodulator to the I/Q inputs of the receiver | Balance, phase error and offset of your demodulator |
| Your own filter in the IF path | A filter between the IF output and the IF input | The effect of the filter on the signal |

#### Limits (data sheet)

|  | Value |
|---|---|
| I/Q inputs | ±0.5 V, 50 Ω, 0 to 2.5 MHz |
| I/Q outputs | ±1 V without load, 50 Ω |
| Own error between I and Q | Below 2 % |
| Offset | Below 4 mV |
| IF of the receiver, 10.7 MHz | Input at most +2 dBm |
| IF of the generator, 13.85 MHz | Input at most −5 dBm |

#### A good demodulator

| Balance | Phase error | Mirror signal |
|---|---|---|
| 0.1 dB | 0.5° | −43 dB |
| 0.3 dB | 2° | −32 dB |
| 1 dB | 5° | −23 dB |

At RF frequencies below 1200.1 MHz the spectrum at the I/Q connectors is mirrored (operating manual). When your signal is at the wrong side of the center, exchange the cables of I and Q.

#### Buttons

| Name | What it does |
|---|---|
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Next | Goes to the next step. It is gray until this step has what it needs, for example a finished calibration. |
| Your own I/Q signals to RF | The unit works as a vector modulator for the two signals of your own generator. |
| I/Q signals of a received signal | The unit works as a receiver; an oscilloscope shows the two baseband signals. |
| Test an I/Q demodulator | Measures the two outputs of your own circuit: balance, 90° error, offset and mirror signal. |
| Your own filter in the IF path | Your filter for 10.7 MHz comes in the receiver of the unit, and its curve is measured. |

#### Settings

| Name | What it does |
|---|---|
| Frequency | Range: 10 MHz … 2.7 GHz<br>Frequency of the RF signal |
| Test tone | Range: 100 Hz … 1 MHz<br>Distance of the test signal from the center |
| Generator | The output of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Input | The input where the signal comes in. This unit:<br>RF 1: −40 to +33 dBm. Highest power 2 W (+33 dBm), because of the option B96.<br>RF 2: −54 to +33 dBm. Highest power 2 W (+33 dBm).<br>RF 4 IN: −77 to 0 dBm. Highest power 1 mW (0 dBm). More than +13 dBm (20 mW) destroys it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
