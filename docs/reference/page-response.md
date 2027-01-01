<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-response"></a>

# Page Response

[Reference](README.md) · [Help](../HELP.md)

[Frequency response](#ref-tab-response) · [Settings of the response](#ref-response-settings) · [What is measured](#ref-response-job) · [Range and points](#ref-response-span) · [Level](#ref-response-level) · [Several levels](#ref-response-family) · [Stack](#ref-response-stack) · [Bandwidth of the receiver](#ref-response-bandwidth) · [Wait](#ref-response-wait) · [Frequency of the receiver](#ref-response-receiver) · [Calibration of the response](#ref-response-calibration) · [Result of the calibration](#ref-calibration-result) · [What the curve shows](#ref-response-show) · [Component](#ref-component-fit) · [Results](#ref-response-results) · [Analysis on: full curve or visible part](#ref-analyzed-part) · [Analysis of a device](#ref-device-analysis)

<a id="ref-tab-response"></a>

### Frequency response

Generator 1 steps through the frequencies and the receiver follows. Generator 2 cannot do this: it has only three bands, with steps of 1 dB. This gives the gain or loss of filters, cables and amplifiers, the match of antennas, and the impedance of components.

#### Quick start

1. Connect the two cables directly to each other and press Direct in the card [Calibration of the response](#ref-response-calibration). Accept the result when its curve is smooth.
2. Put the device between the cables and press Run.
3. The table under the plot gives the results: see [Analysis of a device](#ref-device-analysis).

The [Wizards (F9)](measuring.md#ref-wizards) do the same with drawings.

#### Typical settings

| Device | Range | Points | Level | Bandwidth |
|---|---|---|---|---|
| Band-pass filter 433 MHz | 423 to 443 MHz | 201 | 0 dBm | 10 kHz |
| Low-pass filter 30 MHz | 1 to 300 MHz, logarithmic | 301 | 0 dBm | 10 kHz |
| Ferrite, mains filter | 100 kHz to 100 MHz, logarithmic | 201 | 0 dBm | 10 kHz |
| Cable | 10 MHz to 2.7 GHz | 201 | 0 dBm | 100 kHz |
| Amplifier, 20 dB gain | 10 MHz to 2 GHz | 201 | −30 dBm | 100 kHz |
| Crystal 12 MHz | 11.99 to 12.03 MHz | 401 | −20 dBm | 1 kHz, wait 10 ms |
| Antenna 2 m, with a bridge | 135 to 155 MHz | 201 | 0 dBm | 10 kHz |

With Run the sweeps follow each other: [minimum, maximum, average, envelope](page-spectrum.md#ref-statistics) and [Persistence](page-spectrum.md#ref-persistence) show whether the device drifts.

This is a scalar measurement: it knows the level, not the phase. That is enough for loss, gain, bandwidth and match.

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
| Frequency response |   |
| [Frequency response](#ref-response-settings) |   |
| [Calibration of the response](#ref-response-calibration) |   |

#### Results

| Name | What it does |
|---|---|
| [Average loss](#ref-response-results) | The average loss in the analyzed part of the curve: for a cable or an attenuator. |
| [Ripple](#ref-response-results) | The difference between the highest and the lowest gain in the pass band. |
| [Slope](#ref-response-results) | How the loss changes over the analyzed part. |
| [Certainty](#ref-response-results) | High when all checks of the analysis are good. The table under the plot tells what is wrong. |
| [Smallest loss](#ref-response-results) | The loss at the best point of the pass band. |
| [Bandwidth](#ref-response-results) | The width between the two edges, at the number of dB in the line below it. |
| [Center](#ref-response-results) | The middle between the two edges. Q is the center divided by the bandwidth. |
| [Attenuation](#ref-response-results) | How far the stop band is below the pass band. It can be limited by the leakage between the cables. |
| [Highest gain](#ref-response-results) | The highest point of the pass band. For a filter this is its loss (a negative number). |

#### Buttons

| Name | What it does |
|---|---|
| [Open curves from CSV or Touchstone files; they can also be dropped on the window](stored-curves.md#ref-open-curves) | Also files of other programs: the first column is the frequency or the time. Of an S2P file the curve S21 is used. The curves come in the list Stored curves. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |
| [Log X](page-spectrum.md#ref-log-scale) | Logarithmic frequency axis<br>Every decade gets the same width. For wide ranges and for the slope of filters. |
| [Fit](#ref-component-fit) | Finds the values of a component (R, L, C, resonance, quartz) that give the measured curve<br>Then compare the dashed curve with the measured one: they must fall on each other. |
| [Now](page-spectrum.md#ref-statistics) | The last sweep. It can be off beside every other choice here; the results then come from the average, the maximum or the minimum that is shown.<br>The curve moves with the signal. For a quiet curve look at the average. |
| [Minimum](page-spectrum.md#ref-statistics) | The lowest value at every point<br>What is there all the time, also under signals that come and go. |
| [Maximum](page-spectrum.md#ref-statistics) | The highest value at every point<br>Run it for some minutes to find signals that are there only now and then. The curved arrow starts again. |
| [Average](page-spectrum.md#ref-statistics) | The mean power at every point. How many sweeps are used for the minimum, maximum, average, envelope and persistence is set under Statistics of in the panel at the left.<br>Makes the noise smooth: signals that are 3 dB above it become visible. 100 spectra give ±0.4 dB. |
| [Envelope](page-spectrum.md#ref-statistics) | The band between the lowest and the highest values. It shows a drift, for example of an amplifier that warms up.<br>Shows at once how much the level changes at every frequency. |
| [Persistence](page-spectrum.md#ref-persistence) | The color tells how often each value occurs. Blue is rare, red is often.<br>It is made of the same sweeps as the minimum, maximum, average and envelope.<br>Use it for signals that change, for bursts, and for interference under a strong signal. Switch "Now" off to see only the colors. |
| [Reset](page-spectrum.md#ref-statistics) | Minimum, maximum, average, envelope and persistence start again<br>Press it after every change of the signal or of the device, or the old values stay in the maximum. |
| [Keep](stored-curves.md#ref-keep) | Puts the curves that are shown (now, minimum, maximum, average) in the list (F8)<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| Fit all | Scales both axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| Auto X | The x axis always shows all data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| Auto Y | The y axes are scaled to the visible data. Zooming or scrolling with the mouse switches it off.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| Previous view | Undo the last zoom or scroll<br>Works several times, one step for each zoom or scroll. The same is in the menu of the right mouse button. |
| [Axis limits](using-the-program-and-the-plots.md#ref-scale-button) | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| Zoom in (both axes) | Mouse: wheel, Ctrl = x only, Shift = y only; middle drag = rectangle<br>Around the middle of the plot. Quicker with the wheel: it zooms around the mouse. With Ctrl only the horizontal axis, with Shift only the vertical one. Drag with the middle button: a rectangle. |
| Zoom out (both axes) | Around the middle of the plot. "Previous view" goes exactly one step back. |
| Scroll left | Mouse: left drag<br>Moves the view by a part of its width. Dragging with the left mouse button does the same. |
| Scroll right | Moves the view by a part of its width. Dragging with the left mouse button does the same. |
| Scroll up | Moves the view by a part of its height. |
| Scroll down | Moves the view by a part of its height. |
| Ruler | A vertical line that follows the mouse and shows the values of all curves<br>Also shows the values when the mouse stands still. For a difference use the two cursors. |
| [Cursors A and B](using-the-program-and-the-plots.md#ref-cursors) | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| [Cursors C and D](using-the-program-and-the-plots.md#ref-cursors) | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |
| Legend | Position and background<br>The names of the curves beside their colors. Normally at the upper right in the plot, without a background, so it takes no room. The menu has other places, and a background for when curves run behind it. |
| Grid lines | Help to read values. Switch them off for a quiet picture. |

#### Settings

| Name | What it does |
|---|---|
| [What the curve shows](#ref-response-show) | What the curve shows. The list has what fits the measurement.<br>Transmission: gain, or \|Z\| of a component in the line (series) or from the line to ground (shunt).<br>Reflection: return loss, VSWR, or the reflection in dB (S11, the return loss with a minus sign).<br>Level: what arrives at the input, without calibration.<br>Choices: Gain · Level · \|Z\| series · \|Z\| shunt · Return loss · VSWR · Reflection |
| [Smooth](page-spectrum.md#ref-smooth) | Range: 1 … 101<br>Smoothing: the average over this odd number of neighboring points; 1 = off |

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
| Sweep the visible part | Takes the part of the curve that you see now as the new start and stop, so all points are used there. |
| Level sweep at this frequency | Changes to a level sweep at the frequency under the mouse: gain and compression at that frequency. |
| Help: mouse navigation and zoom shortcuts… | A small window with everything that the mouse and the keys do in a plot. |

<a id="ref-response-settings"></a>

### Settings of the response

What is measured, range, number of points, level and bandwidth. The line below tells how long one curve takes; about 20 to 25 points per second.

A good order: first a wide and fast sweep with 101 points to find the interesting part, then "Sweep the visible part" (right click in the plot) with more points.

#### Settings

| Name | What it does |
|---|---|
| [Measure](#ref-response-job) | Transmission: gain or loss against frequency.<br>Reflection: return loss and VSWR of an antenna or input, with a directional bridge or coupler.<br>Level sweep: gain at one frequency against the level, for the compression point.<br>Choices: Transmission · Reflection · Level sweep |
| [Start](#ref-response-span) | Range: 100 kHz … 2.7 GHz<br>First frequency of the generator |
| [Stop](#ref-response-span) | Range: 100 kHz … 2.7 GHz<br>Last frequency of the generator |
| [Points](#ref-response-span) | Range: 2 … 10001<br>Number of frequencies; about 25 points per second |
| [Steps](#ref-response-span) | Logarithmic: the same number of points in every decade<br>Choices: Equal steps · Logarithmic |
| [Level](#ref-response-level) | Range: −90 … 13 dBm<br>Level of the generator at the device |
| [Several levels](#ref-response-family) | Measures the curve again at each of these levels<br>One curve for each level in the plot. They fall on each other as long as the device is linear. |
| [Receiver](#ref-response-receiver) | Where the receiver measures. Harmonics: distortion, against the level of the generator. Converted: behind a mixer, a multiplier or a frequency converter.<br>A reflection is always measured at the frequency of the generator.<br>Choices: Same frequency · 2nd harmonic · 3rd harmonic · Converted |
| [Bandwidth](#ref-response-bandwidth) | Bandwidth of the receiver. Narrow: lower noise floor, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |
| [Wait initial](#ref-response-wait) | Range: 0 … 600 s<br>Extra time before the first point, when the generator was just switched on or got another level: for a device that must settle or warm up first, such as an amplifier. With several levels: before each level. |
| [Wait per step](#ref-response-wait) | Range: 0 … 10 s<br>Extra time after every step, for a device that settles slowly (crystals, narrow filters) |
| [Averages](#ref-response-span) | Range: 1 … 1000<br>Readings at every point |
| [Statistics of](page-spectrum.md#ref-statistics) | The complete sweeps that the curves Minimum, Maximum, Average and Envelope and the persistence are made of: the last ones, or all since the reset. In gray: about how long that many sweeps take with the present settings.<br>Choices: All since the reset · 5 sweeps · 10 sweeps · 20 sweeps · 50 sweeps · 100 sweeps · 200 sweeps · 500 sweeps |
| [Follow the level](#ref-response-level) | Weak points are measured again with a more sensitive input: about 40 dB more range, but slower on steep slopes<br>Switch it on for filters with more than 70 dB attenuation. |
| [Trigger](page-signal.md#ref-trigger) | What starts a sweep of the generator. The generator is already on at the first frequency; the first point is measured about 30 ms after the trigger.<br>External: a digital signal (TTL) at the connector AUX 3 at the front.<br>Choices: None: free running · External (AUX 3) |
| [Frequency](#ref-response-span) | Range: 100 kHz … 2.7 GHz<br>Frequency of the level sweep |
| [From](#ref-response-family) | Range: −90 … 13 dBm<br>First level |
| [To](#ref-response-family) | Range: −90 … 13 dBm<br>Last level |
| [Step](#ref-response-family) | Range: 0.1 … 60 dB<br>Step of the level |

<a id="ref-response-job"></a>

### What is measured

- **Transmission**: gain or loss of a filter, cable or amplifier.
- **Reflection**: how well an antenna or input is matched, with a directional bridge or coupler.
- **Level sweep**: the gain at one frequency against the level, for the compression point of an amplifier.

#### Settings

| Name | What it does |
|---|---|
| Measure | Transmission: gain or loss against frequency.<br>Reflection: return loss and VSWR of an antenna or input, with a directional bridge or coupler.<br>Level sweep: gain at one frequency against the level, for the compression point.<br>Choices: Transmission · Reflection · Level sweep |

<a id="ref-response-span"></a>

### Range and points

From 100 kHz to 2.7 GHz. Below 10 MHz the program corrects the generator and the receiver, because the maker does not specify the receiver there. With a cable the curve was flat within 0.35 dB down to 100 kHz (measured on one unit); with a calibration this is taken away too.

| Device | Range | Points |
|---|---|---|
| Filter | 3 to 5 times its bandwidth, or more for its stop band | At least 50 in the pass band |
| Cable | Everywhere where you use it | 101 |
| Crystal | 0.2 % around its frequency | 401 |
| Unknown device | 100 kHz to 2.7 GHz, logarithmic | 201 |

A filter of 100 kHz wide in a sweep of 100 MHz with 101 points is missed completely: there is only one point in every MHz.

Logarithmic steps are good for a wide range: every decade gets the same number of points.

#### Settings

| Name | What it does |
|---|---|
| Start | Range: 100 kHz … 2.7 GHz<br>First frequency of the generator |
| Stop | Range: 100 kHz … 2.7 GHz<br>Last frequency of the generator |
| Frequency | Range: 100 kHz … 2.7 GHz<br>Frequency of the level sweep |
| Points | Range: 2 … 10001<br>Number of frequencies; about 25 points per second |
| Steps | Logarithmic: the same number of points in every decade<br>Choices: Equal steps · Logarithmic |
| Averages | Range: 1 … 1000<br>Readings at every point |

<a id="ref-response-level"></a>

### Level

The level of the generator at the device.

| Device | Level |
|---|---|
| Filter, cable, attenuator | 0 dBm, for the largest range |
| Amplifier with 20 dB gain | −30 dBm |
| Amplifier with 40 dB gain | −50 dBm |
| Crystal, SAW filter | −20 to −10 dBm |
| Mixer with +7 dBm oscillator | −10 dBm |

An amplifier must not be saturated: its output must stay at least 10 dB below its highest power, and below the highest power of the [input](measuring.md#ref-input-connector). When the curve changes with another level, it was too high.

"Follow the level" measures weak points again with a more sensitive input: this gives about 40 dB more range, for deep stop bands.

The limit is the leakage in the unit and between the cables. Measure it once with 50 Ω loads instead of the device, and keep that curve.

#### Settings

| Name | What it does |
|---|---|
| Level | Range: −90 … 13 dBm<br>Level of the generator at the device |
| Follow the level | Weak points are measured again with a more sensitive input: about 40 dB more range, but slower on steep slopes<br>Switch it on for filters with more than 70 dB attenuation. |

<a id="ref-response-family"></a>

### Several levels

Measures the curve at several levels, from the first to the last one with a fixed step: shows at which level an amplifier or a filter changes. For an amplifier: −40 to 0 dBm in steps of 10 dB. As long as the curves are the same, the device is linear.

The field Level is not shown then, because the levels come from here. Curves that fall on each other can be drawn apart: see [Stack](#ref-response-stack).

#### Settings

| Name | What it does |
|---|---|
| Several levels | Measures the curve again at each of these levels<br>One curve for each level in the plot. They fall on each other as long as the device is linear. |
| From | Range: −90 … 13 dBm<br>First level |
| To | Range: −90 … 13 dBm<br>Last level |
| Step | Range: 0.1 … 60 dB<br>Step of the level |

<a id="ref-response-stack"></a>

### Stack

Draws the curve of every next level higher by this number of dB, so that curves with the same shape do not cover each other. 0 = off; a negative number draws them lower.

- A note in the plot tells the step, and for which level the axis is right. So the picture can still be used in a document.
- Only the picture changes. The ruler, the cursors, the results and the export give the real values.
- It needs at least two levels: see [Several levels](#ref-response-family).

| Curves | A good step |
|---|---|
| An amplifier, −40 to 0 dBm | 2 to 5 dB |
| A filter with a deep stop band | 10 to 20 dB |

<a id="ref-response-bandwidth"></a>

### Bandwidth of the receiver

| Bandwidth | Noise | Use |
|---|---|---|
| 100 kHz | About −92 dBm at RF 2 | Fast; filters down to −70 dB |
| 10 kHz | 10 dB lower | Usual |
| 1 kHz | 20 dB lower | Very deep stop bands |
| 100 Hz | 30 dB lower | The last bit; slow |

The generator and the receiver have the same reference, so a narrow filter never misses the signal. Below 10 MHz at most a quarter of the frequency is used, for example 20 kHz at 100 kHz: a wider filter would also receive what the receiver makes itself at 0 Hz. A converter with its own oscillator needs a bandwidth that is wider than its error.

#### Settings

| Name | What it does |
|---|---|
| Bandwidth | Bandwidth of the receiver. Narrow: lower noise floor, but slower. Below 10 MHz never more than a quarter of the frequency is used.<br>Choices: 100 Hz · 300 Hz · 1 kHz · 3 kHz · 10 kHz · 30 kHz · 100 kHz · 300 kHz · 1 MHz |

<a id="ref-response-wait"></a>

### Wait

- **Wait per step**: extra time after every step.
- **Wait initial**: extra time before the first point, when the generator was just switched on or got another level. With several levels: before each level. For a device that must warm up or settle first, such as an amplifier or a circuit with automatic gain control.

#### Wait per step

A crystal or a very narrow filter needs time to settle: about 1 / its bandwidth. A crystal of 12 MHz with a high quality factor (bandwidth 100 Hz) needs about 10 ms.

Too short: the curve is shifted to the direction of the sweep, and its top is too low and has ripple. When a longer time gives the same curve, it is long enough.

#### Wait initial

| Device | Time |
|---|---|
| Filter, cable | 0 |
| Small amplifier | 0.1 to 1 s |
| Power amplifier that becomes warm | 10 s or more |

Is the beginning of the curve different from sweep to sweep? Then this time is too short.

#### Settings

| Name | What it does |
|---|---|
| Wait initial | Range: 0 … 600 s<br>Extra time before the first point, when the generator was just switched on or got another level: for a device that must settle or warm up first, such as an amplifier. With several levels: before each level. |
| Wait per step | Range: 0 … 10 s<br>Extra time after every step, for a device that settles slowly (crystals, narrow filters) |

<a id="ref-response-receiver"></a>

### Frequency of the receiver

- **Same frequency**: the normal choice.
- **2nd, 3rd ... harmonic**: the distortion of a device against frequency. The generator makes harmonics too: put a low-pass filter behind it.
- **Converted**: behind a mixer, multiplier or frequency converter. The receiver measures at factor × generator + offset.

A harmonic is shown in dB from the level of the generator. It is no gain, so there is no pass band and no compression point. To see what the unit makes itself, measure the cable without the device.

With Reflection this field is not there: what comes back has the frequency of the generator.

| Device | Factor | Offset |
|---|---|---|
| Mixer, difference, oscillator 100 MHz below | 1 | −100 MHz |
| Mixer, oscillator above, inverted | −1 | + the oscillator frequency |
| Doubler | 2 | 0 |

#### Settings

| Name | What it does |
|---|---|
| Receiver | Where the receiver measures. Harmonics: distortion, against the level of the generator. Converted: behind a mixer, a multiplier or a frequency converter.<br>A reflection is always measured at the frequency of the generator.<br>Choices: Same frequency · 2nd harmonic · 3rd harmonic · Converted |

<a id="ref-response-calibration"></a>

### Calibration of the response

Takes the cables, and the small errors of the generator and the receiver, out of the curve.

- **Direct**: the cables without the device. This curve becomes 0 dB. When it is measured, a window shows the curve: [accept it or reject it](#ref-calibration-result).
- **Open** and **Short**, for reflection: the average of both takes out the errors of the bridge.
- **Load**: shows how good the bridge is.

The plot shows the curve while it is measured, with the earlier calibration in gray. For Direct a warning comes after a few points when hardly any signal arrives, or when the loss is much too high: press Stop, correct the connection and start again.

The eye beside a calibration shows or hides its curve in the plot, with the response or alone. For Direct the card then also tells the loss and whether the curve is smooth. So you can decide to use it, or to measure it again.

Use the same cables, adapters and settings for the calibration and for the measurement. An adapter that is only there in one of the two is counted as a part of the device.

#### Points that are measured again

Sometimes a single point of a calibration is wrong. The program compares every point with its neighbors and measures the odd ones again; the log tells how many. So a real narrow dip stays, and a false one disappears.

The level of the generator makes small steps at 1200 and 2200 MHz. The calibration knows them: it can also be used for a sweep with other frequencies in the same range.

#### Calibrate at every level

Is there when the measurement has several levels, or is a level sweep. Every level is then compared with its own reference, because the generator and the input have small errors that differ from level to level. This is more accurate, but takes as many times longer as there are levels. One level is good enough for most measurements. Between two calibrated levels the program interpolates.

#### Measuring, Valid, Invalid

The word beside the button tells how it stands:

- **Measuring**: the calibration is not ready. Leave everything connected until it is finished; with several levels the number of the level is shown.
- **Valid**: it is finished and fits the present range. It stays valid until cables, connectors or range change.
- **Invalid**: it does not fit the present range, or its levels do not agree with each other. It is not used.

A direct connection gives nearly the same curve at every level. The program compares the levels with each other, and at the end it measures a few points of the beginning again. When the signal is different, a level is measured once more. When it stays different, nothing is stored, and the card tells what changed.

The last calibrations are remembered.

#### Buttons

| Name | What it does |
|---|---|
| Direct | Connect the cable from the generator directly to the cable of the input, without the device, then press this button |
| Remove this calibration | It is gone, also after a restart of the program. Without it the curve has the loss of the cables in it. |
| Show in the plot | This calibration as a curve of its own, to see whether you want to use it or measure it again<br>The curve is dashed. It can be shown with the response or alone. Is it smooth, and is its loss as you expect? Then you can use it; when not, measure it again. Click again to hide it. |
| Open | Leave the measuring port of the bridge open, then press this button<br>Leave the measuring port of the bridge open: everything comes back, with the sign +. Together with Short this is the 0 dB line. |
| Short | Put a short circuit on the measuring port, then press this button<br>Everything comes back with the sign −. The average of Open and Short takes the errors of the bridge out. |
| Load 50 Ω | Put a good 50 Ω load on the measuring port: shows how well the bridge works (directivity), then press this button |

#### Settings

| Name | What it does |
|---|---|
| Use the calibration | Off: the level at the input minus the level of the generator, without correction of cables and connectors |
| Calibrate at every level | The reference is measured at each level of the measurement, and every level is compared with its own reference. More accurate, because the level of the generator and the gain of the input have small errors that differ from level to level, but it takes longer.<br>Off: one reference at one level is used for all levels.<br>Takes as many times longer as there are levels. |

<a id="ref-calibration-result"></a>

### Result of the calibration

The curve of the direct connection, before it is used. The dashed line is the earlier calibration.

Good cables lose a few dB, a little more with a higher frequency, and the curve is smooth. Look for:

| Curve | Reason |
|---|---|
| A deep notch or a step | A damaged cable, or a connector that is not tight |
| More loss at low than at high frequencies | A center contact that does not touch |
| Much loss everywhere | An attenuator or the device is still in between, or the cable is at another connector |
| Regular waves of more than 0.5 dB | A bad match: put an attenuator of 6 or 10 dB at both ends |
| Different from the earlier one, with the same cables | A connector was not tight, then or now |

Accept uses this curve from now on. Reject stores nothing: the earlier calibration stays in use. Closing the window is the same as Reject.

<a id="ref-response-show"></a>

### What the curve shows

The list only has what fits to [Measure](#ref-response-job):

| Measure | The curve shows |
|---|---|
| Transmission | Gain, level, impedance (series or shunt) |
| Reflection | Return loss, VSWR, reflection (S11), level |
| Level sweep | Gain, level |
| The [receiver](#ref-response-receiver) on another frequency | 2nd harmonic, 3rd harmonic or conversion; level |

- **Reflection (S11)** is the return loss with a minus sign: −20 dB is a return loss of 20 dB.
- **\|Z\| series**: a component in the line. **\|Z\| shunt**: a component from the line to ground. Series for large values, shunt for small ones.

#### Return loss and VSWR

| Return loss | VSWR | Comes back |  |
|---|---|---|---|
| 6 dB | 3.0 | 25 % | Many transmitters reduce their power |
| 10 dB | 1.92 | 10 % | Usable antenna |
| 14 dB | 1.5 | 4 % | Good antenna |
| 20 dB | 1.22 | 1 % | Very good; good measuring devices |
| 30 dB | 1.07 | 0.1 % | A good load |

The impedance is calculated from the level only, without the phase. Kind and values of the component follow from the shape of the curve: see [Component](#ref-component-fit).

A reflection gives no curve of the impedance, because the unit measures no phase: 25 Ω and 100 Ω have the same return loss. The [results](#ref-response-results) tell between which two values the impedance is.

#### Settings

| Name | What it does |
|---|---|
|   | What the curve shows. The list has what fits the measurement.<br>Transmission: gain, or \|Z\| of a component in the line (series) or from the line to ground (shunt).<br>Reflection: return loss, VSWR, or the reflection in dB (S11, the return loss with a minus sign).<br>Level: what arrives at the input, without calibration.<br>Choices: Gain · Level · \|Z\| series · \|Z\| shunt · Return loss · VSWR · Reflection |

<a id="ref-component-fit"></a>

### Component

Choose how the component is connected: Series (in the line) or Shunt (from the line to ground). The plot then shows the impedance with the fit. The button that is used is blue; press the other one to change over. When you leave this tab, the plot shows again what it showed before.

The fit works with Transmission and with the receiver at the same frequency. In the other cases this tab tells what to change.

The fit finds the circuit that gives the measured curve: resistor, coil, capacitor, resonance circuit or quartz crystal, with their parasitic parts. "Best of all" tries every kind. ± is the uncertainty from the noise. The dashed curve must follow the measured one.

#### Series or shunt?

| Component | Example | Connect |
|---|---|---|
| Above 100 Ω at the frequency | Coil of 1 µH at 100 MHz (630 Ω) | Series |
| Below 25 Ω | Capacitor of 1 nF at 100 MHz (1.6 Ω) | Shunt |
| In between |   | Either one |

#### Which range?

- Coil: 10 times below to somewhat above its own resonance. 100 nH in a small housing resonates at about 1 GHz.
- Capacitor: the same. A 1 nF chip with 1 nH of its own resonates at 160 MHz.
- Crystal: 0.2 % around the printed frequency, with [wait](#ref-response-wait) 10 ms.

#### Buttons

| Name | What it does |
|---|---|
| Fit | Finds the values of a component (R, L, C, resonance, quartz) that give the measured curve<br>Then compare the dashed curve with the measured one: they must fall on each other. |
| Series | The component is in the line, between the generator and the input: for 10 Ω to 100 kΩ.<br>Shows \|Z\| series and switches the fit on. |
| Shunt | The component is between the line and ground: for 0.05 Ω to 500 Ω.<br>Shows \|Z\| shunt and switches the fit on. |

#### Settings

| Name | What it does |
|---|---|
| Component | The kind of component. Best of all: every kind is tried and the one with the smallest error is used.<br>Choices: Best of all · Resistor · Inductor · Capacitor · Series resonance · Parallel resonance · Quartz crystal |

<a id="ref-response-results"></a>

### Results

What follows from the curve: kind of device, loss or gain, bandwidth, center, ripple and attenuation; with a level sweep the gain and the compression point. The rows Check tell how sure this is.

After two or more sweeps the first line is "Largest change": how much the curve moved, at which frequency, in which time, and whether the last sweep is higher or lower than the first. It uses the sweeps of [Statistics of](page-spectrum.md#ref-statistics).

With **Reflection** the results are those of a match: the best return loss with its frequency, the band, the loss by the mismatch, and the limits of the impedance. Example: a return loss of 14 dB is somewhere between 33 and 75 Ω; only with the phase it would be one value.

With a **harmonic** the results are its highest and lowest value and the level at the input.

- **Analysis**: see [Analysis of a device](#ref-device-analysis). **Component**: see [Component](#ref-component-fit). **Levels**: one line for each level.
- [Analysis on](#ref-analyzed-part) chooses the full curve or only the visible part.

#### Buttons

| Name | What it does |
|---|---|
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Show or hide the table under the plot](using-the-program-and-the-plots.md#ref-tables) | Gives the plot all the room. The border above it can also be dragged. |
| Analysis | Bandwidth, ripple, attenuation, compression: with what you know about the device<br>Fill in what you know about the device at the left: then the result is more certain. |
| Component | Values of the component from the fit<br>Choose Series or Shunt first: how the component is connected. |
| Levels | One line per level<br>Gain, center and bandwidth for each level of the generator, one below the other. |
| [Sweep around the expected frequency](#ref-device-analysis) | Sets start and stop so that this device fits in<br>Three times the known bandwidth at both sides, or 20 % of the frequency when the bandwidth is not known. For a low-pass filter from a tenth to four times its edge. |
| [Series](#ref-component-fit) | The component is in the line, between the generator and the input: for 10 Ω to 100 kΩ.<br>Shows \|Z\| series and switches the fit on. |
| [Shunt](#ref-component-fit) | The component is between the line and ground: for 0.05 Ω to 500 Ω.<br>Shows \|Z\| shunt and switches the fit on. |

#### Settings

| Name | What it does |
|---|---|
| [Analysis on](#ref-analyzed-part) | Full curve: the results come from the whole curve, also when the plot shows only a part of it.<br>Visible part: only what the plot shows now is analyzed. Zoom in or move the curve, and the results follow.<br>Choices: Full curve · Visible part |
| [Device](#ref-device-analysis) | What is measured. Automatic: the program looks at the shape of the curve.<br>Choices: Automatic · Band-pass filter · Low-pass filter · High-pass filter · Notch filter · Cable or attenuator · Amplifier |
| [Known frequency](#ref-device-analysis) | Range: 0 … 2.7 GHz<br>Band-pass and notch: the center. Low-pass and high-pass: the edge. Cable, attenuator, amplifier: the frequency where it is used.<br>The analysis looks there, also when the curve has a higher point somewhere else.<br>Empty or 0 = not known. |
| [Known bandwidth](#ref-device-analysis) | Range: 0 … 2.7 GHz<br>The expected bandwidth: the analysis tells how well the measured one agrees<br>Empty or 0 = not known. |
| [Edges at](#ref-device-analysis) | The level against the highest gain where the bandwidth is measured: usually −3 dB, for some filters −1 or −6 dB<br>Choices: −0.5 dB · −1 dB · −3 dB · −6 dB · −10 dB · −20 dB · −40 dB · −60 dB |
| [Component](#ref-component-fit) | The kind of component. Best of all: every kind is tried and the one with the smallest error is used.<br>Choices: Best of all · Resistor · Inductor · Capacitor · Series resonance · Parallel resonance · Quartz crystal |

#### Table

| Name | What it does |
|---|---|
| Columns | Result, Value, Remark |

<a id="ref-analyzed-part"></a>

### Analysis on: full curve or visible part

Which part of the curve is analyzed. It counts for the results, the component and the levels, and the wizards have the same setting.

- **Full curve**: the whole curve, also when the plot shows only a part of it.
- **Visible part**: only what the plot shows now. Zoom in on a part or move the curve, and the results follow.

The line below the setting tells which part it is. The analysis needs at least 5 points; with fewer visible points the whole curve is used.

Example: a filter with two pass bands. Choose Visible part, zoom in on the first band, read the results, then move to the second one.

#### Settings

| Name | What it does |
|---|---|
| Analysis on | Full curve: the results come from the whole curve, also when the plot shows only a part of it.<br>Visible part: only what the plot shows now is analyzed. Zoom in or move the curve, and the results follow.<br>Choices: Full curve · Visible part |

<a id="ref-device-analysis"></a>

### Analysis of a device

The program finds the pass band, the edges and the loss in the curve. Leave open what you do not know; what you fill in makes the result more reliable.

- **Device**: Automatic looks at the shape. With a chosen kind only that is looked for, and a check tells when the curve looks like something else. Cable or attenuator: average loss, slope and ripple.
- **Known frequency**: the center of a band-pass or notch filter, the edge of a low-pass or high-pass filter, or the frequency where a cable or an amplifier is used. The analysis looks there, also when the filter has another pass band with less loss. The button beside it sets start and stop of the sweep so that the device fits in.
- **Known bandwidth**: to compare with the measured one.
- **Edges at**: where the bandwidth is measured. −3 dB is usual; for crystal and SAW filters also −1 or −6 dB.

#### What is good?

| Device | Usual values |
|---|---|
| SAW filter 433 MHz | 2 to 3 dB loss, 1 to 2 MHz wide, 50 dB attenuation |
| Crystal filter 10.7 MHz | 1 to 3 dB loss, 15 kHz wide at −3 dB, 80 dB attenuation |
| LC low-pass, order 7 | 0.3 dB loss, about 42 dB per octave |
| Attenuator | ±0.5 dB of its value, flat within 0.3 dB |

#### Slope of a filter

For a low-pass or high-pass filter: how steep the curve falls beyond the edge, in dB per octave and per decade. It is a straight line through the points from 10 dB to at most 60 dB below the pass band, above the noise. A filter of order n falls about 6 dB per octave for every order. The sweep must go far enough beyond the edge.

#### Certainty

High: the shape, the frequency and the bandwidth agree, both edges are in the sweep, and there are enough points. Otherwise the checks tell what is wrong and what to change.

Is there a dip in the pass band that is deeper than the edges? Then the bandwidth stops at the dip, and a remark tells where the gain is above it again. Choose a larger number at **Edges at** to count both parts.

#### Buttons

| Name | What it does |
|---|---|
| Sweep around the expected frequency | Sets start and stop so that this device fits in<br>Three times the known bandwidth at both sides, or 20 % of the frequency when the bandwidth is not known. For a low-pass filter from a tenth to four times its edge. |

#### Settings

| Name | What it does |
|---|---|
| Device | What is measured. Automatic: the program looks at the shape of the curve.<br>Choices: Automatic · Band-pass filter · Low-pass filter · High-pass filter · Notch filter · Cable or attenuator · Amplifier |
| Known frequency | Range: 0 … 2.7 GHz<br>Band-pass and notch: the center. Low-pass and high-pass: the edge. Cable, attenuator, amplifier: the frequency where it is used.<br>The analysis looks there, also when the curve has a higher point somewhere else.<br>Empty or 0 = not known. |
| Known bandwidth | Range: 0 … 2.7 GHz<br>The expected bandwidth: the analysis tells how well the measured one agrees<br>Empty or 0 = not known. |
| Edges at | The level against the highest gain where the bandwidth is measured: usually −3 dB, for some filters −1 or −6 dB<br>Choices: −0.5 dB · −1 dB · −3 dB · −6 dB · −10 dB · −20 dB · −40 dB · −60 dB |
