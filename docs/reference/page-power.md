<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-power"></a>

# Page Power

[Reference](README.md) · [Help](../HELP.md)

[Power](#ref-tab-power) · [Power meter](#ref-power-settings) · [Kinds of measurement](#ref-power-mode) · [Frequency](#ref-power-frequency) · [Bandwidth](#ref-power-bandwidth) · [Reading](#ref-read-time) · [Averages](#ref-power-averages) · [Power against time](#ref-burst) · [Relative](#ref-relative-power) · [Limits](#ref-power-limits) · [The reading](#ref-power-reading) · [Statistics](#ref-power-statistics)

<a id="ref-tab-power"></a>

### Power

A power meter with large numbers, statistics and a curve in time.

The border between the number and the plot can be dragged. The plot follows the time as long as its arrow is green: see [Follow in time](using-the-program-and-the-plots.md#ref-follow-time).

#### Which measurement?

| Task | Choose |
|---|---|
| Power of a transmitter | [Wideband](#ref-power-mode), at RF 1 or RF 2 |
| Level of one signal between others | Selective |
| Exact frequency | With frequency |
| Shape of a pulse | Power against time |
| Adjust something for the highest power | Selective, read time 10 ms, Relative on |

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
| Power against time |   |
| [Power meter](#ref-power-settings) |   |
| [Statistics](#ref-power-statistics) |   |
| [Reference and limits](#ref-power-limits) |   |

#### Results

| Name | What it does |
|---|---|
| [Average](#ref-power-statistics) | The average power of all readings since the reset, calculated with watts, not with dB. |
| [Highest](#ref-power-statistics) | The highest reading since the reset. |
| [Lowest](#ref-power-statistics) | The lowest reading since the reset. |
| [Peak](#ref-power-statistics) | The frequency of the highest point in the visible part. It is calculated between the points, so it is finer than the steps of the sweep. A broad signal with ripple on its top gives its center. |
| [Standard deviation](#ref-power-statistics) | How much one reading differs from the average, as a rule. The average of n readings is √n times more certain. |
| [Readings](#ref-power-statistics) | The number of readings since the reset, and the time that they took. |

#### Buttons

| Name | What it does |
|---|---|
| Clear the plot | The curve starts again at time 0. The statistics go on<br>The statistics do not change. |
| [Keep](stored-curves.md#ref-keep) | Puts the curve in the list<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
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
| [Also draw the frequency (measurement with frequency counter)](#ref-power-mode) | A second curve with its own scale at the right: level and drift in one plot. Only with the measurement "With frequency". |
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |

#### Settings

| Name | What it does |
|---|---|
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

<a id="ref-power-settings"></a>

### Power meter

Choose how the power is measured, the frequency and the bandwidth. The error of the levels in the data sheet, at 20 to 35 °C:

| Measurement | RF 1, RF 2 | RF 4 IN |
|---|---|---|
| Selective, 50 MHz to 2.2 GHz | 0.5 dB | 0.7 dB |
| Selective, above 2.2 GHz | 0.7 dB | 0.9 dB |
| Wideband | 0.5 to 1.0 dB | 0.8 to 1.5 dB |

The same level reads the same again within 0.01 dB (0.03 dB for weak signals). So differences are much more accurate than the level itself: use [Relative](#ref-relative-power).

#### Settings

| Name | What it does |
|---|---|
| [Measure](#ref-power-mode) | Selective: only the signal in the bandwidth around the frequency; largest range.<br>Wideband: everything at the connector together, for example a transmitter; only for strong signals, and not at RF 4 IN, which has no detector for it. It shows the peak power, not the average.<br>With frequency counter: also measures the frequency of the signal and its lowest and highest power.<br>Against time: the power in one curve of a burst or pulse, with a trigger.<br>Choices: Selective · Wideband · With frequency · Against time (bursts) |
| [Frequency](#ref-power-frequency) | Range: 50 kHz … 2.7 GHz<br>Frequency of the signal |
| [Bandwidth](#ref-power-bandwidth) | Bandwidth of the filter around the frequency. It must be wider than the signal; narrow means less noise.<br>At most 2 MHz, with the frequency counter 1 MHz, and never more than the frequency itself.<br>Choices: 10 Hz · 20 Hz · 50 Hz · 100 Hz · 200 Hz · 500 Hz … 2 MHz |
| [Reading](#ref-read-time) | Average power: the average over the time below, right for every signal; about 12 readings per second.<br>Momentary: one very short sample, about 100 readings per second. Only for a signal with constant power: with amplitude modulation every reading is another point of the modulation.<br>Choices: Average power · Momentary (fast) |
| [Averaged over](#ref-read-time) | Range: 100 µs … 1 s<br>Time over which the power is averaged in one reading. It should be longer than one period of the modulation.<br>One curve of the unit is 9.7 ms long at 1 MHz bandwidth and longer at a smaller one; a longer time needs several of them, 80 ms each. With a trigger it is one curve, that starts at the trigger. |
| [Averages](#ref-power-averages) | Range: 1 … 1000<br>Number of measurements for one reading; the average is of the power |
| [Trigger](page-signal.md#ref-trigger) | What starts a measurement; with averages every one of them waits for its own trigger. Power against time starts exactly at the trigger. The others do not know a trigger in the unit: the program waits for it and they start about 30 ms later.<br>External: a digital signal (TTL) at the connector AUX 3 at the front.<br>Power: when the signal rises above a level; wideband sees everything at the connector (not at RF 4 IN), at the frequency only the signal there.<br>Choices: None: free running · Power, wideband · Power at the frequency · External (AUX 3) |
| [Length](#ref-burst) | Range: 10 µs … 1 s<br>Length of the curve |
| [Start](#ref-burst) | Range: −100 ms … 1 s<br>Start of the curve from the trigger; negative = before it |

<a id="ref-power-mode"></a>

### Kinds of measurement

| Kind | Measures | Range |
|---|---|---|
| Selective | Only the signal in the bandwidth around the frequency | Down to about −120 dBm at RF 4 IN |
| Wideband | The peak power of everything at the connector together | RF 1: +6 dBm, RF 2: −8 dBm, both up to the highest power of the connector |
| With frequency | Also the exact frequency (0.1 Hz steps) and the lowest and highest power | As Selective |
| Power against time | One curve of a burst or pulse | About 60 dB |

- **Wideband shows the peak power**, not the average: with a carrier or FM both are the same. Noise reads 0.6 to 3 dB higher than its average, AM with 100 % up to 6 dB higher than its carrier. Use Selective for the average, with a bandwidth that is wide enough for the signal.
- The frequency and the bandwidth do nothing with Wideband: they are not shown then.
- A transmitter with harmonics: Wideband counts them too, Selective does not. A harmonic of −20 dB makes only 0.04 dB difference.
- "With frequency" uses a filter of at most 1 MHz; the signal must be near the frequency.
- RF 4 IN has no wideband detector: Wideband is not in the list there.

For the highest power of every connector of this unit see [Connector of the input](measuring.md#ref-input-connector).

#### Buttons

| Name | What it does |
|---|---|
| Also draw the frequency (measurement with frequency counter) | A second curve with its own scale at the right: level and drift in one plot. Only with the measurement "With frequency". |

#### Settings

| Name | What it does |
|---|---|
| Measure | Selective: only the signal in the bandwidth around the frequency; largest range.<br>Wideband: everything at the connector together, for example a transmitter; only for strong signals, and not at RF 4 IN, which has no detector for it. It shows the peak power, not the average.<br>With frequency counter: also measures the frequency of the signal and its lowest and highest power.<br>Against time: the power in one curve of a burst or pulse, with a trigger.<br>Choices: Selective · Wideband · With frequency · Against time (bursts) |

<a id="ref-power-frequency"></a>

### Frequency

The receiver measures around this frequency. The signal must be inside the bandwidth: with a bandwidth of 10 kHz it may be at most 5 kHz beside it.

Do not know it? Use the button that finds the highest peak on the page Spectrum, then right click, "Power meter at this frequency".

#### Settings

| Name | What it does |
|---|---|
| Frequency | Range: 50 kHz … 2.7 GHz<br>Frequency of the signal |

<a id="ref-power-bandwidth"></a>

### Bandwidth

Wider than the signal, but not wider than needed: the noise in the band is measured too.

| Signal | Bandwidth |
|---|---|
| Unmodulated carrier | 10 kHz |
| Radio telephone, 25 kHz | 30 kHz |
| FM broadcast | 300 kHz |
| Very weak carrier with a stable frequency | 100 Hz |

The list has no bandwidth that is wider than the frequency: such a filter would also take the leak of the receiver at 0 Hz. At 300 kHz the widest one is 200 kHz. With the kind "With frequency" the widest one is 1 MHz.

With 1 MHz at RF 2 the noise is about −82 dBm; with 10 kHz it is 20 dB lower. The signal must be 20 dB above the noise for an error below 0.05 dB.

#### Settings

| Name | What it does |
|---|---|
| Bandwidth | Bandwidth of the filter around the frequency. It must be wider than the signal; narrow means less noise.<br>At most 2 MHz, with the frequency counter 1 MHz, and never more than the frequency itself.<br>Choices: 10 Hz · 20 Hz · 50 Hz · 100 Hz · 200 Hz · 500 Hz … 2 MHz |

<a id="ref-read-time"></a>

### Reading

| Reading | What it is | Use |
|---|---|---|
| Average power | The average over the time below; about 12 readings per second | Every signal |
| Momentary (fast) | One very short sample; about 100 readings per second | Only a signal with constant power |

With amplitude modulation every momentary reading is another point of the modulation: the number then jumps by several dB, although nothing is wrong.

#### Averaged over

This time must be much longer than the slowest modulation.

| Signal | Averaged over |
|---|---|
| Carrier | 1 to 10 ms |
| AM with 1 kHz | 20 ms |
| AM with speech, or with 50 Hz hum | 200 ms |
| Pulses that come 217 times in a second | 50 ms or more |

One curve of the unit is 9.7 ms long at 1 MHz bandwidth, and longer at a smaller one. A longer time needs several of them, 80 ms each.

#### Settings

| Name | What it does |
|---|---|
| Reading | Average power: the average over the time below, right for every signal; about 12 readings per second.<br>Momentary: one very short sample, about 100 readings per second. Only for a signal with constant power: with amplitude modulation every reading is another point of the modulation.<br>Choices: Average power · Momentary (fast) |
| Averaged over | Range: 100 µs … 1 s<br>Time over which the power is averaged in one reading. It should be longer than one period of the modulation.<br>One curve of the unit is 9.7 ms long at 1 MHz bandwidth and longer at a smaller one; a longer time needs several of them, 80 ms each. With a trigger it is one curve, that starts at the trigger. |

<a id="ref-power-averages"></a>

### Averages

The number of measurements for one reading. The average is of the power, in watts. More of them give a steadier number: 4 times as many halve the fluctuation.

#### Settings

| Name | What it does |
|---|---|
| Averages | Range: 1 … 1000<br>Number of measurements for one reading; the average is of the power |

<a id="ref-burst"></a>

### Power against time

The length and the start of the curve: 501 points, up to 2 MHz bandwidth.

#### Settings

- **Length**: 1.5 to 3 times the pulse.
- **Start**: a negative value shows what was before the trigger, for example −100u.
- **Bandwidth**: the edges need about 0.35 / rise time. A rise of 1 µs needs 350 kHz or more.
- **Trigger**: without one the curve starts at a random moment. For pulses use Power, wideband, or an external one: see [Trigger](page-signal.md#ref-trigger).

#### Longest curve

| Bandwidth | At most |
|---|---|
| 1 MHz | 9.75 ms |
| 10 kHz | 0.6 s |
| 1 kHz | 4 s |

When a value is not possible the program takes the nearest one and says so.

#### Example: GSM slot

Length 800u, Start −100u, Bandwidth 1 MHz, trigger Power, wideband, Medium, highest level Fixed at 5 dB above the pulse. The pulse is 577 µs long. The two cursors A and B measure its width at half of the power (3 dB below the top).

#### Settings

| Name | What it does |
|---|---|
| Length | Range: 10 µs … 1 s<br>Length of the curve |
| Start | Range: −100 ms … 1 s<br>Start of the curve from the trigger; negative = before it |

<a id="ref-relative-power"></a>

### Relative

Shows the difference in dB from a reference. Switch it on with the signal that is the reference: the present reading is then 0 dB. So a change of an antenna or a filter is visible at once.

#### Example: loss of a cable

1. Generator at RF 3 OUT, 0 dBm, a short cable to RF 2.
2. Tick "Relative to".
3. Put the cable that you want to know in between, with an adapter. The number is its loss: −0.8 dB for example.

The unit repeats a level within 0.01 dB, so this is far more accurate than its error of 0.5 dB.

#### Settings

| Name | What it does |
|---|---|
| Relative to | Shows the difference in dB from this level: the number, the results and the plot with its limits. Switching it on takes the present reading. |
|   | Range: −200 … 100 dBm<br>Reference level |

<a id="ref-power-limits"></a>

### Limits

- **Relative to**: see [Relative](#ref-relative-power).
- **Highest, Lowest**: the number becomes red when it is above or below, and green when it is good. Handy when you adjust something and look at it from a distance.
- Every limit is a dashed line in the plot, over the whole width, also in Power against time. The automatic scale always shows them. With "Relative to" the lines move along with the reference; the values in the card stay in dBm.
- A new limit starts 1 dB beside the present reading. A limit that was switched off gets its old value again.

For a transmitter of 5 W (+37 dBm) with a tolerance of 1.5 dB: Highest 38.5, Lowest 35.5.

#### Settings

| Name | What it does |
|---|---|
| [Relative to](#ref-relative-power) | Shows the difference in dB from this level: the number, the results and the plot with its limits. Switching it on takes the present reading. |
| [Relative](#ref-relative-power) | Range: −200 … 100 dBm<br>Reference level |
| Highest | The number becomes red above this power, and the plot shows a red line<br>Useful when you adjust something and look from a distance. |
|   | Range: −200 … 100 dBm<br>The limit is drawn as a line in the plot. It is a level in dBm, also when the plot shows another unit or a difference. |
| Lowest | The number becomes red below this power, and the plot shows an orange line<br>Useful when you adjust something and look from a distance. |

<a id="ref-power-reading"></a>

### The reading

The last reading, in the chosen unit, in watt and in volt (50 Ω).

| Power | dBm | Voltage in 50 Ω |
|---|---|---|
| 1 mW | 0 | 0.224 V |
| 100 mW | +20 | 2.24 V |
| 1 W | +30 | 7.07 V |
| 2 W | +33 | 10 V |
| 5 W | +37 | 15.8 V |
| 25 W | +44 | 35.4 V |
| 50 W | +47 | 50 V |

The highest value that RF 2 can stand is 2 W. For RF 1 it depends on the options of the unit: see [Connector of the input](measuring.md#ref-input-connector).

#### Settings

| Name | What it does |
|---|---|
| [Unit of the level](page-spectrum.md#ref-level-unit) | Unit of the levels, for 50 Ω<br>Choices: dBm · dBµV · dBmV · W · V |

<a id="ref-power-statistics"></a>

### Statistics

Average, highest, lowest, peak and standard deviation at the top.

- **Of** tells which readings count: all since the reset, or the last 10 to 3000.
- **Reset** starts them again. The curve in the plot stays.
- The waste bin above the plot clears the curve. The statistics go on.
- The **average** is made of watts, not of dB.
- The **standard deviation** tells how much one reading differs from the average, as a rule. The average of 100 readings is 10 times more certain than one reading.
- A distance between **highest** and **lowest** that becomes larger and larger means drift: look at the curve.
- With "the last 100" an old value disappears by itself. Use "all since the reset" for a long test.

#### Buttons

| Name | What it does |
|---|---|
| Reset | The statistics start again. The curve in the plot stays; the waste bin above the plot clears that one<br>Press it when the signal is steady, so the settling is not in the statistics. |

#### Settings

| Name | What it does |
|---|---|
| Of | Which readings count for the average, highest, lowest, peak and standard deviation at the top<br>Choices: All since the reset · Last 10 readings · Last 30 readings · Last 100 readings · Last 300 readings · Last 1000 readings · Last 3000 readings |
