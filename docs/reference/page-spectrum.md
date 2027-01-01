<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-spectrum"></a>

# Page Spectrum

[Reference](README.md) · [Help](../HELP.md)

[Spectrum](#ref-tab-spectrum) · [Below 10 MHz](#ref-low-range) · [Settings of the spectrum](#ref-spectrum-settings) · [Center and span](#ref-span) · [Resolution](#ref-rbw) · [Progress](#ref-progress) · [Detector](#ref-detector) · [Statistics of](#ref-statistics) · [Smooth](#ref-smooth) · [Persistence](#ref-persistence) · [Logarithmic frequency](#ref-log-scale) · [Unit of the level](#ref-level-unit) · [Peaks](#ref-peak-marks) · [Check the lines](#ref-check-lines) · [Markers](#ref-marker) · [Channel power](#ref-channel-power) · [Bandwidth](#ref-occupied-bandwidth) · [Harmonics](#ref-harmonics) · [Limit lines](#ref-limits) · [Limits of a range table](#ref-limit-tables) · [How to read limits](#ref-reading-limits) · [Peak](#ref-tile-peak) · [Level](#ref-tile-level) · [Noise floor](#ref-tile-floor) · [Total power](#ref-tile-total) · [Occupied band](#ref-tile-occupied) · [Noise distance](#ref-tile-snr)

<a id="ref-tab-spectrum"></a>

### Spectrum

The level against frequency, from 100 kHz to 2.7 GHz. Every point stands for the power that comes through a narrow filter at that frequency.

#### Quick start

1. Choose the [connector](measuring.md#ref-input-connector) and look at its highest power before you connect the signal.
2. Set the [center and the span](#ref-span), and press Run.
3. The button beside Center puts the highest peak in the middle. The magnifying glass beside Span takes the visible part of the plot as the new span.
4. Right click in the plot: add a [Markers](#ref-marker) here or at the nearest peak, or measure around this frequency.

#### Typical settings

| Task | Span | Resolution | Curves |
|---|---|---|---|
| What is on the air? | Full, or 100 MHz | Automatic | Now and Maximum |
| Is my transmitter clean? | 5 × its frequency | Automatic | Now, table [Harmonics](#ref-harmonics) |
| Width of an FM signal | 50 kHz | 300 Hz | Maximum |
| Sidebands of AM, 1 kHz | 10 kHz | 50 Hz | Now |
| Weak signal in the noise | 100 kHz | 300 Hz | Average |
| Interference that comes and goes | Its band | Automatic | Maximum and [Persistence](#ref-persistence) |
| Short wave: which stations are there? | 100 kHz to 30 MHz | 9 kHz or less | Now, [below 10 MHz](#ref-low-range) |
| Is this device below the limits? | Its ranges | As the rule asks | Table [Limits](#ref-limits), or the [Check limits](wizards.md#ref-wizard-limits) |

#### Data sheet

|  | Value |
|---|---|
| Frequency | 10 MHz to 2.7 GHz; the program adds [100 kHz to 10 MHz](#ref-low-range) |
| Resolution | 10 Hz to 1 MHz in steps of 1, 2, 3, 5 |
| Points of one sweep | 560 (the program puts up to 50 sweeps beside each other) |
| Noise, at 1 kHz resolution | 100 dB below the level setting (95 dB above 2.2 GHz) |
| Error of the level, 20 to 35 °C | Less than 0.5 dB at RF 1 and RF 2, 0.7 dB at RF 4 IN (0.7 and 0.9 dB above 2.2 GHz) |
| Own lines, with Low distortion | More than 50 dB below the signal |
| Own harmonics | More than 30 dB below the signal at RF 1 and RF 2, 20 dB at RF 4 IN |

Weak signals close to strong ones are better visible on the page [Signal](page-signal.md#ref-tab-signal), with a range of about 80 dB and a resolution of down to 6 Hz.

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
| [Spectrum](#ref-spectrum-settings) |   |

#### Results

| Name | What it does |
|---|---|
| [Peak](#ref-tile-peak) | The frequency of the highest point in the visible part. It is calculated between the points, so it is finer than the steps of the sweep. A broad signal with ripple on its top gives its center. |
| [Level](#ref-tile-level) | The level of that highest point, also in volt and watt. |
| [Noise floor](#ref-tile-floor) | The level of the noise in the visible part, and the same per hertz of bandwidth (dBm/Hz). |
| [Total power](#ref-tile-total) | The sum of all power in the visible part. "Estimated" means that it was calculated from the Peak detector: choose RMS for an exact value. |
| [Occupied band](#ref-tile-occupied) | The band that holds 99 % of the power. The percentage is set in the table Bandwidth under the plot. |
| [Noise distance](#ref-tile-snr) | How far the highest peak is above the noise floor. Below about 10 dB the level of a signal is not accurate any more. |

#### Buttons

| Name | What it does |
|---|---|
| [Open curves from CSV or Touchstone files; they can also be dropped on the window](stored-curves.md#ref-open-curves) | Also files of other programs: the first column is the frequency or the time. Of an S2P file the curve S21 is used. The curves come in the list Stored curves. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |
| [Log X](#ref-log-scale) | Logarithmic frequency axis<br>Every decade gets the same width. For wide ranges and for the slope of filters. |
| [Now](#ref-statistics) | The last spectrum. It can be off beside every other choice here, so that only the envelope or the persistence is left; markers and peaks still use it.<br>The curve moves with the signal. For a quiet curve look at the average. |
| [Minimum](#ref-statistics) | The lowest level at every frequency<br>What is there all the time, also under signals that come and go. |
| [Maximum](#ref-statistics) | The highest level at every frequency (max hold)<br>Run it for some minutes to find signals that are there only now and then. The curved arrow starts again. |
| [Average](#ref-statistics) | The mean power at every frequency. How many spectra are used for the minimum, maximum, average, envelope and persistence is set under Statistics of in the panel at the left.<br>Makes the noise smooth: signals that are 3 dB above it become visible. 100 spectra give ±0.4 dB. |
| [Envelope](#ref-statistics) | The band between the lowest and the highest levels<br>Shows at once how much the level changes at every frequency. |
| [Persistence](#ref-persistence) | The color tells how often each level occurs, so short or rare signals stay visible under strong ones. Blue is rare, red is often.<br>It is made of the same spectra as the minimum, maximum, average and envelope: all since the reset. An older spectrum disappears. The number is set under Statistics of in the panel at the left.<br>Use it for signals that change, for bursts, and for interference under a strong signal. Switch "Now" off to see only the colors. |
| [Reset](#ref-statistics) | Minimum, maximum, average, envelope and persistence start again<br>Press it after every change of the signal or of the device, or the old values stay in the maximum. |
| [Keep](stored-curves.md#ref-keep) | Puts the curves that are shown (now, minimum, maximum, average) in the list (F8)<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| [Peaks](#ref-peak-marks) | Arrows at the highest peaks, with the frequency. How they are found is set under Peaks below the plot.<br>Handy for a first look: which frequencies are there? The table Peaks has the same peaks with their levels. |
| [Markers](#ref-marker) | Shows or hides them in the plot. There are none yet: press here for the first one, at the highest peak.<br>Green: the markers are drawn. The check marks in the table hide single ones. |
| [Values](#ref-marker) | The markers in the plot show what they measure. Off: only their names.<br>There are no markers yet.<br>Also in a saved picture, so a reader sees the numbers. |
| [Limit lines](#ref-limits) | Shows or hides them in the plot. There are none yet: press here to make one.<br>Green: the lines are drawn and the tile shows Pass or FAIL. |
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
| [Unit of the level](#ref-level-unit) | Unit of the levels, for 50 Ω<br>Choices: dBm · dBµV · dBmV · W · V |

#### Right mouse button

| Name | What it does |
|---|---|
| Save image… | Saves the plot as a picture: PNG, JPEG, BMP, or SVG with sharp lines at any size. |
| Copy image to clipboard | Copies the plot as a picture, ready to paste in a document or a message. |
| Previous view (undo zoom / scroll) | Goes back to the part of the plot that you saw before the last zoom or scroll. It can be used several times, one step for each. |
| Zoom: center here and a span of one tenth | Measures around the frequency under the mouse with a span that is ten times smaller. The resolution becomes finer too. Use it to look closer at one signal. |
| Cursor A here | Puts the vertical line A exactly under the mouse. One line alone shows the values of all curves at that place. |
| Cursor B here | Puts the vertical line B exactly under the mouse. Together with A you see the differences and the slope between the two. |
| Horizontal cursor C here | Puts the horizontal line C at the level under the mouse. |
| Horizontal cursor D here | Puts the horizontal line D at the level under the mouse. Together with C you see the difference. |
| Add a marker here | A new marker at the frequency under the mouse. |
| Add a marker at the nearest peak | A new marker at the top of the signal that is closest to the mouse. This is more accurate than aiming with the mouse. |
| Center frequency here | Measures with this frequency in the middle; the span stays the same. |
| Follow this frequency in time | Adds the level at this frequency to the curves of the page Time. All spectra that are in the memory already are used, so the past is visible too. |
| Signal analysis at this frequency | Opens the page Signal and records the signal at this frequency: kind of modulation, deviation, depth, pulses. |
| Power meter at this frequency | Opens the page Power and measures the power around this frequency. |
| Generator at this frequency | Gives generator 1 this frequency. It does not start the generator. |
| Help: mouse navigation and zoom shortcuts… | A small window with everything that the mouse and the keys do in a plot. |

<a id="ref-low-range"></a>

### Below 10 MHz

The spectrum analyzer in the unit starts at 10 MHz, but its receiver works down to 100 kHz. The program uses that: it takes I/Q records beside each other, calculates the spectrum from them, corrects the level, and joins it to the sweep above 10 MHz. You choose the range as usual, for example 100 kHz to 30 MHz.

| Range | Resolution | One spectrum takes about |
|---|---|---|
| 100 kHz to 10 MHz | 30 kHz | 0.3 s |
| 100 kHz to 10 MHz | 1 kHz | 1.4 s |
| 7.0 to 7.2 MHz | Automatic | 0.15 s |
| 100 kHz to 2.7 GHz | 1 MHz | 1.6 s |

#### How accurate?

The maker does not specify this range. The receiver becomes less sensitive to low frequencies: 0.5 dB at 5 MHz, 1.7 dB at 1 MHz, 3 dB at 200 kHz, 5.5 dB at 100 kHz. The program corrects this with values that were measured on one unit, at RF 2 and RF 4 IN; RF 1 uses those of RF 2. There the result was within about 0.5 dB. Another unit can differ more, mostly below 500 kHz: measure yours once in the window [Calibration](measuring.md#ref-calibration), tab Below 10 MHz. It takes 10 seconds and needs no cables.

#### Good to know

- **No filter in front of the receiver.** Everything that the antenna gives arrives at the mixer together. A strong station can disturb the others or make lines that do not exist: put an attenuator in front, or a filter, and use [Check the lines](#ref-check-lines).
- **Resolution**: from 20 Hz. Up to 30 MHz there is also 9 kHz, the filter for conducted emission (EMI).
- There is no quasi-peak detector. The detector Peak hardly ever reads less than that, so it is on the safe side.
- The receiver has a weak line of its own near 134 kHz.
- The other pages that receive one frequency, Signal and Power, use the same correction. The page [Response](page-response.md#ref-tab-response) also works from 100 kHz.

#### Use it for

- Short-wave, medium-wave and long-wave stations, with an antenna at RF 4 IN or RF 2.
- Harmonics of a transmitter on 80 m, with enough attenuation.
- What a switching power supply sends back into the mains, with a LISN: see [Check limits](wizards.md#ref-wizard-limits).

<a id="ref-spectrum-settings"></a>

### Settings of the spectrum

Frequency range, resolution, detector and statistics. The number of points follows from the span and the resolution. The line below tells what is in use and how long one spectrum takes.

Start with everything at Automatic: it gives a fast and clear picture. Change one thing at a time:

- Two signals look like one, or the noise is too high: a narrower [resolution](#ref-rbw).
- It takes too long: a smaller [Center and span](#ref-span) or a wider resolution.
- The noise jumps: the curve Average, see [Statistics of](#ref-statistics).
- A signal is not always there: the curve Maximum, or the [Trigger](page-signal.md#ref-trigger).

#### Buttons

| Name | What it does |
|---|---|
| [Center at the highest peak](#ref-span) | The strongest signal in the span moves to the middle; the span stays the same. Press it again after a smaller span: it becomes more accurate each time. |
| [Half a span lower (left arrow key; with Shift a tenth of the span)](#ref-span) | The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the left edge comes to the middle, so nothing is skipped when you search through a band. |
| [Half a span higher (right arrow key; with Shift a tenth of the span)](#ref-span) | The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the right edge comes to the middle, so nothing is skipped when you search through a band. |
| [Span](#ref-span) | Measures only the part that is visible in the plot<br>Zoom in on a signal with the wheel first, then press this: the whole sweep is used for that part, with a finer resolution. |

#### Settings

| Name | What it does |
|---|---|
| [Center](#ref-span) | Range: 100 kHz … 2.7 GHz<br>Center frequency. Below 10 MHz the unit cannot sweep: there the program calculates the spectrum from I/Q records and corrects the level, which is less exact than above 10 MHz, mostly below 500 kHz. There is no filter in front of the receiver: a strong station disturbs the others. |
| [Span](#ref-span) | Range: 100 Hz … 2.6999 GHz<br>Width of the spectrum, 100 Hz to 2.6999 GHz. When the new span does not fit around the center frequency, the center moves as little as possible.<br>Choices: 1 kHz · 2 kHz · 5 kHz · 10 kHz · 20 kHz · 50 kHz … Full: 100 kHz to 2.7 GHz |
| [Start](#ref-span) | Range: 100 kHz … 2.7 GHz<br>First frequency. Below 10 MHz the unit cannot sweep: there the program calculates the spectrum from I/Q records and corrects the level, which is less exact than above 10 MHz, mostly below 500 kHz. There is no filter in front of the receiver: a strong station disturbs the others. |
| [Stop](#ref-span) | Range: 100 kHz … 2.7 GHz<br>Last frequency |
| [Resolution](#ref-rbw) | Resolution bandwidth: the width of the filter, with the time for one spectrum of the present span.<br>Narrow: less noise and lines close together are separate, but slower.<br>Span / resolution bandwidth is the number of points, at most 28000. So 10 Hz is possible up to a span of 280 kHz, 100 Hz up to 2.8 MHz. Below 10 MHz the narrowest one is 20 Hz.<br>9 kHz, up to 30 MHz, is the filter for conducted emissions: its width is the one at 6 dB, as the EMI rules (CISPR 16) want it.<br>Choices: Automatic · 100 kHz · 200 kHz · 300 kHz · 500 kHz · 1 MHz |
| [Detector](#ref-detector) | What a point shows of the values in its part of the span. Automatic: RMS, but Peak when the points are further apart than the resolution, because RMS shows lines too low there. RMS is right for noise, channel power and modulated signals; Peak also catches short pulses and reads noise about 7 dB higher.<br>Choices: Automatic · RMS: average power · Peak: highest value |
| [Statistics of](#ref-statistics) | The spectra that the curves Minimum, Maximum, Average and Envelope and the persistence are made of: the last ones, or all since the reset. In gray: about how long that many spectra take with the present settings.<br>Choices: All since the reset · 5 spectra · 10 spectra · 20 spectra · 50 spectra · 100 spectra · 200 spectra · 500 spectra |
| [Smooth](#ref-smooth) | Range: 1 … 201<br>Smoothing over neighboring points, 1 = off. A narrow line becomes lower and wider. |
| [Trigger](page-signal.md#ref-trigger) | What starts a spectrum. The unit does not know a trigger for spectra: the program waits for it with a very short power measurement, and the sweep starts about 30 ms after the trigger. A spectrum of several sweeps waits once.<br>External: a digital signal (TTL) at the connector AUX 3 at the front.<br>Power: when the signal rises above a level; wideband sees everything at the connector (not at RF 4 IN), at the frequency only the signal there.<br>Choices: None: free running · Power, wideband · Power at the frequency · External (AUX 3) |

<a id="ref-span"></a>

### Center and span

The span is the width of the spectrum: choose a usual value from the list, or type any value from 100 Hz to 2.7 GHz.

- **Center**: the arrows left and right of it move it by half a span, so what was at the edge comes to the middle. The keys left and right do the same, with Shift a tenth of the span. The keys up and down make the span half or twice as large. The icon with the wave puts the strongest signal in the middle.
- **Span**: the icon with the magnifying glass takes over the part that is visible in the plot.
- **Start and stop**: the same thing in another way.

When a span does not fit around the center, the center moves, but only as far as needed. The list has two full spans: 100 kHz to 2.7 GHz, and 10 MHz to 2.7 GHz, which is faster because the unit does it alone (see [Below 10 MHz](#ref-low-range)). When the present resolution is too narrow for a wider span, it becomes wider; the status line tells it.

#### Which span?

| You look at | Span |
|---|---|
| One carrier and its hum or noise | 1 to 10 kHz |
| A radio telephone channel (12.5 or 25 kHz) | 50 to 100 kHz |
| An FM broadcast station | 500 kHz |
| The whole FM band | 87.5 to 108 MHz as start and stop |
| A Wi-Fi channel | 50 MHz |
| Harmonics of 145 MHz | 100 MHz to 1 GHz as start and stop |
| Short wave | 100 kHz to 30 MHz as start and stop |

A rule: 3 to 10 times the width of the signal. Then you see the signal and the noise beside it.

A number without a letter is in Hz: type 100M for 100 MHz.

#### Buttons

| Name | What it does |
|---|---|
| Center at the highest peak | The strongest signal in the span moves to the middle; the span stays the same. Press it again after a smaller span: it becomes more accurate each time. |
| Half a span lower (left arrow key; with Shift a tenth of the span) | The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the left edge comes to the middle, so nothing is skipped when you search through a band. |
| Half a span higher (right arrow key; with Shift a tenth of the span) | The keys work when no field has the keyboard: a click in a plot is enough.<br>What was at the right edge comes to the middle, so nothing is skipped when you search through a band. |
| Span | Measures only the part that is visible in the plot<br>Zoom in on a signal with the wheel first, then press this: the whole sweep is used for that part, with a finer resolution. |

#### Settings

| Name | What it does |
|---|---|
| Center | Range: 100 kHz … 2.7 GHz<br>Center frequency. Below 10 MHz the unit cannot sweep: there the program calculates the spectrum from I/Q records and corrects the level, which is less exact than above 10 MHz, mostly below 500 kHz. There is no filter in front of the receiver: a strong station disturbs the others. |
| Span | Range: 100 Hz … 2.6999 GHz<br>Width of the spectrum, 100 Hz to 2.6999 GHz. When the new span does not fit around the center frequency, the center moves as little as possible.<br>Choices: 1 kHz · 2 kHz · 5 kHz · 10 kHz · 20 kHz · 50 kHz … Full: 100 kHz to 2.7 GHz |
| Start | Range: 100 kHz … 2.7 GHz<br>First frequency. Below 10 MHz the unit cannot sweep: there the program calculates the spectrum from I/Q records and corrects the level, which is less exact than above 10 MHz, mostly below 500 kHz. There is no filter in front of the receiver: a strong station disturbs the others. |
| Stop | Range: 100 kHz … 2.7 GHz<br>Last frequency |

<a id="ref-rbw"></a>

### Resolution

The resolution bandwidth is the width of the filter that moves over the spectrum, measured at −3 dB. It decides three things:

- **What you can separate**: two lines that are closer together than the filter look like one.
- **The noise**: a ten times narrower filter has 10 dB less noise. Noise is power per hertz.
- **The time**: a ten times narrower filter takes up to 100 times longer for the same span.

| Resolution | Noise at RF 4 IN | Noise at RF 2 |
|---|---|---|
| 1 MHz | −102 dBm | −82 dBm |
| 100 kHz | −112 dBm | −92 dBm |
| 10 kHz | −122 dBm | −102 dBm |
| 1 kHz | −132 dBm | −112 dBm |
| 100 Hz | −142 dBm | −122 dBm |

(Measured with the attenuator at Low noise.)

#### Time and points

The list shows how long one spectrum of the present span takes with every bandwidth. The number of points is span / resolution, so no signal can be missed between two points. The CMU measures 560 points in one sweep; the program puts up to 50 sweeps beside each other: 28000 points.

That is why a narrow bandwidth is only possible with a small span: 10 Hz up to 280 kHz, 100 Hz up to 2.8 MHz, 1 kHz up to 28 MHz, 100 kHz for the full span. Other values are not in the list. Below 10 MHz the narrowest one is 20 Hz.

**9 kHz** is there up to 30 MHz: the filter that the rules for conducted emission (EMI) ask for, measured at −6 dB.

Automatic takes a bandwidth that gives a fast and clear picture. The chosen value is at the right in gray.

#### Examples

| Task | Resolution |
|---|---|
| Two carriers, 10 kHz from each other | 1 kHz |
| Sidebands of 50 Hz hum | 10 Hz |
| Sidebands of a tone of 1 kHz | 100 Hz |
| Power of a modulated signal | 1 to 3 % of its width |
| Shape of a pulse | Wider than 1 / pulse length |

#### Settings

| Name | What it does |
|---|---|
| Resolution | Resolution bandwidth: the width of the filter, with the time for one spectrum of the present span.<br>Narrow: less noise and lines close together are separate, but slower.<br>Span / resolution bandwidth is the number of points, at most 28000. So 10 Hz is possible up to a span of 280 kHz, 100 Hz up to 2.8 MHz. Below 10 MHz the narrowest one is 20 Hz.<br>9 kHz, up to 30 MHz, is the filter for conducted emissions: its width is the one at 6 dB, as the EMI rules (CISPR 16) want it.<br>Choices: Automatic · 100 kHz · 200 kHz · 300 kHz · 500 kHz · 1 MHz |

<a id="ref-progress"></a>

### Progress

The bar at the top shows what is done now, how far it is, and how long it still takes: for a slow sweep, a calibration, a wizard or the self-tests.

- The Stop button at the top left, the Esc key or F5 stops it at any moment, also in the middle of a sweep.
- A narrow resolution with a wide span can take minutes or hours. The parts that are ready are drawn at once, and what was measured stays visible when you stop.
- A calibration that is stopped changes nothing: the earlier one stays valid.
- When you change a setting, the sweep stops and starts again with the new setting.

The page Audio always tells what it does as long as it measures:

| Measurement | The box shows |
|---|---|
| Values against time | The inputs that are read, and the number of readings |
| Sweep | The point with its frequency or level, how far the sweep is, and the time that is left |
| Multitone | The circuit that is measured now |
| Harmonics | The tone, and then its harmonics, for each input |

Before a long spectrum the program makes one fast sweep to find the right level setting.

<a id="ref-detector"></a>

### Detector

What a point shows when it stands for a part of the span with many values.

| Detector | Shows | Use it for |
|---|---|---|
| Automatic | RMS, or Peak when the points are further apart than the resolution | Nearly always |
| RMS | The power | Noise, modulated signals, channel power |
| Peak | The highest value | Narrow lines in a wide span, short pulses |

- With Peak, noise is about 7 dB higher than with RMS: that is not an error, it is the top of the noise.
- With RMS in a wide span, lines can be up to 9 dB too low, because the power is spread over the distance between two points. That is why Automatic changes to Peak there. The present choice is at the right in gray.

#### Settings

| Name | What it does |
|---|---|
| Detector | What a point shows of the values in its part of the span. Automatic: RMS, but Peak when the points are further apart than the resolution, because RMS shows lines too low there. RMS is right for noise, channel power and modulated signals; Peak also catches short pulses and reads noise about 7 dB higher.<br>Choices: Automatic · RMS: average power · Peak: highest value |

<a id="ref-statistics"></a>

### Statistics of

The curves Minimum, Maximum, Average and Envelope, and the Persistence, are all made of the same spectra: the last 10, 20, 100 ... ones, or all since the reset. Another number works at once, because the last 500 spectra are remembered (fewer when they have very many points).

| Curve | Use |
|---|---|
| Now | What happens at this moment |
| Maximum (max hold) | Catches signals that come and go; the width of a modulated signal |
| Minimum | Lines that are always there, for example interference by a clock, between signals that come and go |
| Average | Makes the noise smooth, so weak signals become visible |
| Envelope | The band between the lowest and the highest levels |

The average is made of the power (watts), not of the dB values, so noise gets its right level.

#### How many?

| Spectra | The noise still moves by |  |
|---|---|---|
| 10 | ±1.4 dB | A fast view |
| 100 | ±0.4 dB | A weak signal 3 dB above the noise is clear |
| 1000 | ±0.14 dB | Measuring noise |

The curved arrow above the plot starts again. A new range or resolution also starts again.

#### On the page Response

The same curves, made of complete sweeps of the frequency response. They show whether a device changes with time, for example an amplifier that warms up.

1. Choose "All since the reset" in the list Statistics of, and switch Envelope on.
2. Press Run, and switch the device on.
3. Read the first line of the results: "Largest change" tells how many dB, at which frequency and in which time, and whether the last sweep is higher or lower than the first.
4. Press the curved arrow when the device is warm: the envelope must stay narrow now.

- With several levels every level has its own statistics, in its own color.
- When Now is off, the results come from the average, the maximum or the minimum that is shown.
- Other settings of the sweep start again. A new calibration does not: the sweeps are stored without it.

#### Buttons

| Name | What it does |
|---|---|
| Now | The last spectrum. It can be off beside every other choice here, so that only the envelope or the persistence is left; markers and peaks still use it.<br>The curve moves with the signal. For a quiet curve look at the average. |
| Minimum | The lowest level at every frequency<br>What is there all the time, also under signals that come and go. |
| Maximum | The highest level at every frequency (max hold)<br>Run it for some minutes to find signals that are there only now and then. The curved arrow starts again. |
| Average | The mean power at every frequency. How many spectra are used for the minimum, maximum, average, envelope and persistence is set under Statistics of in the panel at the left.<br>Makes the noise smooth: signals that are 3 dB above it become visible. 100 spectra give ±0.4 dB. |
| Envelope | The band between the lowest and the highest levels<br>Shows at once how much the level changes at every frequency. |
| Reset | Minimum, maximum, average, envelope and persistence start again<br>Press it after every change of the signal or of the device, or the old values stay in the maximum. |

#### Settings

| Name | What it does |
|---|---|
| Statistics of | The spectra that the curves Minimum, Maximum, Average and Envelope and the persistence are made of: the last ones, or all since the reset. In gray: about how long that many spectra take with the present settings.<br>Choices: All since the reset · 5 spectra · 10 spectra · 20 spectra · 50 spectra · 100 spectra · 200 spectra · 500 spectra |

<a id="ref-smooth"></a>

### Smooth

The average over neighboring points; 1 is off. A narrow line becomes lower and wider, so use it only for broad signals and noise. 5 to 15 is usual for the noise of a broad signal.

More averages (the curve [Average](#ref-statistics)) are better than smoothing, but take longer.

#### Settings

| Name | What it does |
|---|---|
| Smooth | Range: 1 … 201<br>Smoothing over neighboring points, 1 = off. A narrow line becomes lower and wider. |

<a id="ref-persistence"></a>

### Persistence

The color tells how often a level occurs at a frequency: blue is rare, red is often. A short or rare signal under a strong one stays visible, like the intensity grading of an oscilloscope.

It is made of the same spectra as the minimum, maximum, average and envelope. [Statistics of](#ref-statistics) in the panel tells how many. An older spectrum disappears. The tooltip of the button tells how much time that is.

The white line is the last spectrum. The button "Now" takes it away, so that only the colors are left; markers and peaks still use it.

- Few spectra: the picture follows a change quickly, but rare signals are gone soon.
- Many spectra: smooth colors, and rare signals stay visible.

#### What do you see?

| Picture | Meaning |
|---|---|
| A thin red line at the top of a peak | A steady carrier |
| A broad colored area at a signal | Modulation, or a level that changes |
| Blue spots above the noise | Something that is there only now and then |
| Two separate red bands above each other | A signal that is switched on and off |

#### Example: a short disturbance in the 433 MHz band

Center 433.92 MHz, span 2 MHz, resolution Automatic, Statistics of all since the reset. Let it run for some minutes: remote controls and sensors give blue peaks, a steady disturbance is red.

The automatic scale also shows what is only in the persistence. It needs a linear frequency axis and a level in dBm, dBµV or dBmV.

#### On the page Response

It is made of complete sweeps: a thin red line is a steady device, a broad band is a device that drifts, and two lines are a bad contact. The frequency axis must be linear.

#### Buttons

| Name | What it does |
|---|---|
| Persistence | The color tells how often each level occurs, so short or rare signals stay visible under strong ones. Blue is rare, red is often.<br>It is made of the same spectra as the minimum, maximum, average and envelope: all since the reset. An older spectrum disappears. The number is set under Statistics of in the panel at the left.<br>Use it for signals that change, for bursts, and for interference under a strong signal. Switch "Now" off to see only the colors. |

<a id="ref-log-scale"></a>

### Logarithmic frequency

Every decade gets the same width: 10 to 100 MHz is as wide as 100 MHz to 1 GHz. Useful for a wide span with interesting low frequencies, for example harmonics, and for filters: their slope is then a straight line.

#### Buttons

| Name | What it does |
|---|---|
| Log X | Logarithmic frequency axis<br>Every decade gets the same width. For wide ranges and for the slope of filters. |

<a id="ref-level-unit"></a>

### Unit of the level

All in 50 Ω.

| dBm | dBµV | dBmV | Voltage | Power |
|---|---|---|---|---|
| +30 | 137 | 77 | 7.07 V | 1 W |
| 0 | 107 | 47 | 224 mV | 1 mW |
| −20 | 87 | 27 | 22.4 mV | 10 µW |
| −47 | 60 | 0 | 1 mV | 20 nW |
| −107 | 0 | −60 | 1 µV | 20 fW |

- dBm is usual for transmitters and circuits, dBµV for antennas and interference, dBmV for cable television (there in 75 Ω: other values).
- In dB scales you see strong and weak signals together. Watt and volt show only the strongest ones.

#### Settings

| Name | What it does |
|---|---|
|   | Unit of the levels, for 50 Ω<br>Choices: dBm · dBµV · dBmV · W · V |

<a id="ref-peak-marks"></a>

### Peaks

Arrows with the frequency at the highest peaks, in the plot and in the table Peaks.

- **At most**: so many peaks are shown, 1 to 200. The highest ones come first.
- **Above valleys**: a peak must stand this much above the valleys at both sides and above the noise floor.
- **Threshold**: peaks below this level are left out.

#### Broad signals

A broad signal with ripple on its top, for example FM: when the ripple is smaller than "Above valleys", the signal is one peak. Its frequency is the center between the two flanks, not the highest ripple; its level is the highest level of the signal. A larger value makes one peak of deeper ripple, a smaller value shows the lines themselves.

| Signal | Above valleys |
|---|---|
| Separate carriers | 6 dB |
| Noisy picture, only real signals | 10 dB |
| FM as one signal | 12 to 15 dB: its two edges stand about 10 dB above the middle |
| Every line of an FM or AM signal | 3 dB, with a narrow resolution |

The texts are vertical, so peaks that are close to each other all have one. A thin line goes from the text to its arrow when there was no place straight above it.

The remark in the table tells which lines the receiver may have made itself: harmonics, mirror signals, and lines at a fixed distance. [Check the lines](#ref-check-lines) finds out.

#### Buttons

| Name | What it does |
|---|---|
| Peaks | Arrows at the highest peaks, with the frequency. How they are found is set under Peaks below the plot.<br>Handy for a first look: which frequencies are there? The table Peaks has the same peaks with their levels. |

#### Settings

| Name | What it does |
|---|---|
| At most | Range: 1 … 200<br>So many peaks are in the table and get an arrow in the plot: the highest ones |
| Above valleys | Range: 0.5 … 60 dB<br>A peak must stand this much above the valleys at both sides, and above the noise floor.<br>Smaller ripple on a broad signal does not count: the signal is then one peak, at its center. |
| Threshold | Range: −250 … 60 dBm<br>Peaks below this level are left out |

<a id="ref-check-lines"></a>

### Check the lines

Is this line real, or does the receiver make it itself? Strong signals make harmonics and intermodulation in the first mixer. These change much more than the signal when it gets weaker, and that is what this button uses.

1. Set the span so that the lines you doubt are in it, and make the signal steady.
2. Press "Check the lines". The program measures three spectra: as it is, with about 10 dB more attenuation at the input, and once more as it is.
3. Read the remark in the table Peaks. Lines that the receiver makes get a gray mark in the plot.

| Remark | Meaning |
|---|---|
| Real: keeps its level | The line comes from outside |
| Made by the receiver | It changed with the attenuation: a harmonic or intermodulation of a stronger signal |
| Changes by itself: cannot tell | The first and the third spectrum are different: the signal is not steady |
| Too close to the noise to tell | Take a narrower resolution, or a smaller span |

The result stays as long as the settings of the input are the same; the button with the bin removes it.

#### What it does not find

An image frequency keeps its level like a real signal, because the mixer handles it in the same way. To find one: put a filter in front of the input, or look whether the signal is where you know it must be.

#### When lines are made by the receiver

Choose [Low distortion](measuring.md#ref-input-attenuation), a higher [highest level](measuring.md#ref-input-level), or an attenuator in front of the input. When the strong signal is outside the span, a filter that takes it away is better.

#### Buttons

| Name | What it does |
|---|---|
| Check the lines | Is this line real? Measures the present span three times: as it is, with about 10 dB more attenuation at the input, and once more as it is. A real signal keeps its level. A line that the receiver makes itself (harmonics and intermodulation of strong signals) changes: it gets a gray mark in the plot, and the remark in the table tells it.<br>An image frequency keeps its level too, so this check does not find it.<br>A click while it measures: stops it.<br>Takes three spectra. The signal must be steady during that time. |

<a id="ref-marker"></a>

### Markers

Values at chosen frequencies, up to any number.

#### Add and move

- The plus adds a marker at the highest peak that has none yet: the first one at the highest peak, the next one at the second highest, and so on.
- The right mouse button in the plot adds one at the mouse, or at the nearest peak.
- A click on a row of the table, or on the flag of a marker in the plot, selects a marker. A second click on it selects nothing.
- A click somewhere else in the plot does not move a marker. To move the selected one: type its frequency, use the arrows, or click with the right mouse button in the plot and choose "Move the selected marker here".
- "Follow the peak" keeps a marker at the top of a signal that moves. The arrows jump to the highest peak, the next lower one, or the next at the left or right.

#### Kinds

| Kind | Shows | Example |
|---|---|---|
| Normal | Frequency and level | Level of a carrier |
| Difference | From the reference marker | A harmonic 45 dB below the signal |
| Noise density | Power per hertz, corrected for the filter and the detector | −174 dBm/Hz is the noise of a resistor |
| Width | Width of the signal at a number of dB below its top | 26 dB for a transmitter, 3 dB for a filter |

The reference itself cannot have the kind Difference.

#### Reference

All differences are from one marker, called REF. The first marker is the reference; the button with the star makes the selected marker the reference (also with a right click on a marker or a row). It is always the first row of the table.

#### Name, color, and in the plot

- Name: replaces the number or REF in the plot and in the tables. Empty: the number again.
- Color: click on the colored square in the table.
- The check mark in the table shows or hides a marker in the plot, for example for a picture. A hidden marker is still measured.
- The button with the pin above the plot shows or hides all markers. When there are none yet, it places the first one at the highest peak.
- The button with the label shows the values beside the markers in the plot. It is gray as long as no marker is shown.
- A right click on a row: use the marker as the reference, follow its frequency in time, or use it as the center frequency or on the pages Signal, Power and Generator.
- Delete removes the selected marker.

#### Example: phase noise of a signal by hand

1. A marker at the carrier: this is REF.
2. A second marker 10 kHz beside it, kind Noise density.
3. The level of the second minus that of the first is the noise in dBc/Hz. The unit itself has about −105 dBc/Hz there. For the complete curve use the wizard [Phase noise](wizards.md#ref-wizard-phase-noise).

#### Buttons

| Name | What it does |
|---|---|
| Markers | Shows or hides them in the plot. There are none yet: press here for the first one, at the highest peak.<br>Green: the markers are drawn. The check marks in the table hide single ones. |
| Values | The markers in the plot show what they measure. Off: only their names.<br>There are no markers yet.<br>Also in a saved picture, so a reader sees the numbers. |
| Add a marker at the highest peak that has none yet | With the right mouse button in the plot: at the mouse, or at the nearest peak.<br>Press it again for the second highest peak, and so on. |
| Remove the selected marker (Delete) | Select it with a click in the table or on its flag in the plot. The reference goes to the next marker when it was REF. |
| Remove all markers | The curves of the page Time that follow a marker disappear too; the program asks first. |
| To the highest peak | Moves the selected marker to the top of the strongest signal in the span. |
| To the next lower peak | Moves the selected marker to the peak that is just below the present level. Press it several times to walk through all peaks, from high to low. |
| To the next peak at the left | Moves the selected marker to the nearest peak with a lower frequency. |
| To the next peak at the right | Moves the selected marker to the nearest peak with a higher frequency. |
| Marker to the center | Measures around this frequency<br>Then make the span smaller to look closer at this signal. |
| REF | Reference: all other markers are compared with the selected marker<br>The first marker is the reference by itself. The differences in the table and in the plot change at once. |

<a id="ref-channel-power"></a>

### Channel power

The power in a channel, and in the channels beside it, relative to the channel. This shows how much a transmitter disturbs its neighbors.

- **Bandwidth**: width of the channel that is added up.
- **Spacing**: distance from one channel to the next one.
- **Beside**: how many channels at each side.
- "Fit the span" makes all channels visible.

#### Usual values

| System | Bandwidth | Spacing | Usual limit beside |
|---|---|---|---|
| Radio telephone 12.5 kHz | 8.5 kHz | 12.5 kHz | −60 dB |
| Radio telephone 25 kHz, FM | 16 kHz | 25 kHz | −70 dB |
| FM broadcast | 200 kHz | 200 kHz | −30 dB |
| WCDMA | 3.84 MHz | 5 MHz | −33 dB (handset) |
| Wi-Fi, 20 MHz | 20 MHz | 20 MHz | −20 to −30 dB |

The limits are only an indication: look in the standard of your system.

#### Good settings

Use the RMS detector (Automatic does this) and a resolution of 1/50 to 1/100 of the channel: 300 Hz for a channel of 16 kHz. With the attenuator at Low distortion the receiver adds less by itself. Average at least 10 spectra.

#### Settings

| Name | What it does |
|---|---|
| Bandwidth | Range: 10 Hz … 2.7 GHz<br>Bandwidth of a channel |
| Spacing | Range: 10 Hz … 2.7 GHz<br>Distance between the channels |
| Beside | Range: 0 … 10<br>Number of channels at each side |
| In the middle of the span | The channel follows when you move the span. Without it you type its center. |
| Center | Range: 10 Hz … 2.7 GHz<br>Center of the channel |

<a id="ref-occupied-bandwidth"></a>

### Bandwidth

- **Occupied bandwidth**: the band that holds 99 % of the power. Half a per cent is below it and half a per cent above it. The noise floor is subtracted first.
- **Width at −x dB**: between the points that are so much below the top; 26 dB is usual for transmitters, 3 dB for filters.

The resolution must be clearly narrower than the signal, 1 to 3 % of its width; otherwise you measure the filter of the analyzer.

#### What to expect

| Signal | Width (99 %) |
|---|---|
| AM, speech up to 3 kHz | 6 kHz |
| SSB | 2.4 to 2.7 kHz |
| FM, 2.5 kHz deviation, tone 1 kHz | 5 to 7 kHz |
| FM, 5 kHz deviation, tone 3 kHz | About 16 kHz |
| FM broadcast | 180 to 200 kHz |
| Wi-Fi, 20 MHz | 16.5 to 17.5 MHz |

The rule of Carson for FM: 2 × (deviation + highest tone).

#### Settings

| Name | What it does |
|---|---|
| Power inside | Range: 1 … 99.99 %<br>The occupied bandwidth holds this part of the power; normally 99 % |
| Width at − | Range: 0.5 … 100 dB<br>Width between the points that are this much below the top; 26 dB is usual |

<a id="ref-harmonics"></a>

### Harmonics

The strongest signal and its harmonics, with their level, in dBc and in per cent. The table follows every new spectrum.

- **Measure**: measures the signal and its harmonics once more, one by one with a narrow span: also the ones outside the span and under the noise. The button is green while it measures, with the time that is left below it. A click stops it.
- **Up to number**: 5 is usual. The highest frequency is 2.7 GHz: for 900 MHz only the harmonics 2 and 3 can be measured.
- **Show in the spectrum**: an orange arrow at the signal and at every harmonic, on the curve, with its level; H2 is the second harmonic. A harmonic that does not stand above the noise has no arrow.
- **14 dB reserve at the input**: while this table is open, the automatic level stays 14 dB above the signal. The receiver then makes less harmonics itself, but the noise is higher.
- **Fit the span**: makes the signal and all its measured harmonics visible.

#### THD or THD + N?

The last rows of the table keep the two apart:

| Row | What is in it |
|---|---|
| THD: harmonics only | The sum of the harmonics that stand above the noise |
| Other lines, together | Lines in the span that are not a harmonic |
| Noise, together | All noise in the span, also that of the receiver: it becomes more with a wider span |
| THD + N: all of these | Everything except the signal itself |

THD belongs to the device. THD + N also depends on the span and on the noise of the unit, so always give the span with it.

| Against the signal | Distortion |
|---|---|
| −20 dBc | 10 % |
| −40 dBc | 1 % |
| −60 dBc | 0.1 % |

#### What is good?

| Source | Second harmonic |
|---|---|
| Amateur transmitter below 30 MHz | At least 43 dB down |
| Transmitter above 30 MHz, up to 25 W | At least 40 to 60 dB down |
| Generator of this unit | 20 to 30 dB down guaranteed, usually better |
| Oscillator module without a filter | 20 to 30 dB down |

#### The receiver makes harmonics too

The data sheet allows harmonics of its own at −30 dB at RF 1 and RF 2, and −20 dB at RF 4 IN. So:

1. Keep "14 dB reserve at the input" on, or choose [Low distortion](measuring.md#ref-input-attenuation).
2. Press Measure: with the automatic level each harmonic is measured with two level settings. When it changes, the receiver makes a part of it itself, and the table tells it.
3. Or measure, put 10 dB more in front of the input, and measure again. Real harmonics keep their distance to the signal; when they become relatively weaker, the receiver made them.
4. For very clean signals, put a filter in front that takes away the signal itself.

Remember the highest power of the input before you connect a transmitter: see [Connector of the input](measuring.md#ref-input-connector).

#### Buttons

| Name | What it does |
|---|---|
| Measure | The table and the arrows follow every spectrum. This button measures the strongest signal and its harmonics once more, each by itself with a narrow span: also the ones outside the span and under the noise. With the automatic level each harmonic is measured with two level settings; when it changes, the receiver makes a part of it itself. A click while it measures: stops it. |
| Fit the span | Sets the span so that the signal and its harmonics are visible<br>Leaves a little room at both sides. |

#### Settings

| Name | What it does |
|---|---|
| Up to number | Range: 2 … 20<br>Highest harmonic; above 2.7 GHz nothing can be measured |
| Show in the spectrum | An orange arrow in the plot at the signal and at every harmonic, on the curve, with its level: H2 is the second harmonic. A harmonic that does not stand above the noise has no arrow.<br>Click again to take them away. |
| 14 dB reserve at the input | While this table is open, the automatic level stays 14 dB above the signal instead of just above it. The receiver makes less harmonics itself then; the noise is higher.<br>Without automatic level at the input this does nothing. |

<a id="ref-limits"></a>

### Limit lines

The spectrum must stay below (or above) a line. The tile shows Pass or FAIL, with the smallest distance; a sound is possible.

#### Make a line

- Type points: a frequency and a level on each line, for example \`88M -40\`. Between two points the line is straight. A table from a spreadsheet can be pasted.
- Or from a stored curve: right mouse button in the list, "Make a limit line of it…". With a distance of 3 dB a good device becomes the limit for all other ones.
- "Move all by" moves a line up or down.
- Or from a [range table](#ref-limit-tables): masks, spurious emissions and field strength, with the right height in the plot.
- **Goes along with the carrier**: the line of a mask moves with the strongest signal, in frequency and in level. Without it the line stands still.

A click on a line in the table selects it, a second click selects nothing: then the red of a FAIL is easy to see.

#### Example: harmonics of a transmitter at 145 MHz, +37 dBm

| Frequency | Upper limit |
|---|---|
| 10 MHz | −36 dBm |
| 140 MHz | −36 dBm |
| 140.1 MHz | +40 dBm |
| 150 MHz | +40 dBm |
| 150.1 MHz | −36 dBm |
| 2.7 GHz | −30 dBm |

Put the attenuator that is needed for this transmitter in [External loss](measuring.md#ref-external-loss), so the levels are those of the transmitter itself.

#### Buttons

| Name | What it does |
|---|---|
| Limit lines | Shows or hides them in the plot. There are none yet: press here to make one.<br>Green: the lines are drawn and the tile shows Pass or FAIL. |
| New limit line | Opens a window with a name, a kind (upper or lower) and the points: one frequency and level on each line. |
| Change the selected limit line (or double click in the table) | Name, kind and points. "Move all by" moves the whole line up or down. |
| Use the selected limit line, or switch it off | A line that is switched off is not drawn and not tested, but stays in the list. |
| Remove the selected limit line (Delete) | Only this line. To keep it but not use it, switch it off with the other button. |
| Move | Adds this to all levels |
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |

#### Settings

| Name | What it does |
|---|---|
| Name | Is shown in the table and at the line in the plot, for example "Harmonics EN 301 489". |
| Kind | Choices: Upper: the spectrum must stay below · Lower: the spectrum must stay above |
| Sound when the limit is passed | A short tone at every change from Pass to FAIL: you do not have to look at the screen while you adjust a device. |
| Table | One point on each line: frequency and level in dBm, for example<br>100 MHz 0.35<br>2.7 GHz 1.8<br>A table from a spreadsheet can be pasted; a number without unit is in Hz. |
| Move all by | Range: −300 … 300 dB<br>Moves the whole line up; negative = down |

<a id="ref-limit-tables"></a>

### Limits of a range table

Rules for transmitters and devices have tables: for each range of frequencies a limit, a resolution and a detector. This window puts such a table as limit lines in the plot, at the right height.

1. Choose the table. The first ones are examples of well-known rules.
2. Fill in what is needed for the height, under the table.
3. Press "Fit the spectrum": span, resolution and detector then belong to the limits.
4. Press "Show in the spectrum". As long as the lines are there, every change here moves them at once.

#### The unit decides what is needed

| Limits in | Means | Needs |
|---|---|---|
| dBm | Power at the connector, with a cable | Nothing |
| dBc | So far below the carrier | A carrier in the spectrum, or its frequency and level |
| dBµV | Voltage at the input, for example from a LISN | Nothing |
| dBµV/m | Field strength at a distance, with an antenna | Antenna factor, and the distance |
| dBm e.r.p., e.i.r.p. | Power that the device radiates, with an antenna | Antenna factor or gain, and the distance |

- **A limit in dBµV/m is not a level at the input**: 40 dBµV/m is about −75 dBm with a dipole at 100 MHz.
- **Antenna factor**: a table from the maker of the antenna, a frequency and a value in dB/m on each line. Without a table you can use the gain of the antenna.
- **Not known**: the lines are drawn as if the factor were 0 dB/m, so they are too high. Then they are only an indication, and a result is never PASS.
- **Limits valid at** and **Antenna is at**: when the distances are different, the limits are corrected for it: 6 dB for half the distance.
- **External loss**: a cable or attenuator before the input. It is the same value as in the card [Input](measuring.md#ref-external-loss).

#### The list at the right

It has every range with its limit in the unit of the table and as a level in the plot. **Own noise** is what the unit itself shows with this resolution and detector at the present input. Orange: the noise is above the limit or less than 6 dB below it, so a device cannot be judged there. RF 4 IN has about 20 dB less noise than RF 2, but it stands at most 1 mW.

A range without its check mark is not used. The line at the bottom shows the calculation for the selected range.

#### Another unit

When you change "Limits in", the numbers are converted, so the limits stay the same. Where that is not possible the program asks first. It also warns for values that cannot be right, for example +40 dBm.

More: [How to read limits](#ref-reading-limits). To measure all ranges of a table, each with its own resolution, use the [Check limits](wizards.md#ref-wizard-limits).

#### Buttons

| Name | What it does |
|---|---|
| Limits of a range table | Masks, spurious emissions, field strength. A window asks what is needed for their height in the plot: the antenna factor and the distance, or the carrier.<br>The wizard Check limits measures all ranges of such a table, also those outside the present span.<br>Also has a button "How to read limits", with a converter for dBm, dBµV and dBµV/m. |
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Show in the spectrum | Puts the limits of this table as limit lines in the plot of the page Spectrum, or takes them away. While they are there, every change here moves them at once.<br>Click again to take them away. |
| Fit the spectrum | Sets the span of the page Spectrum to the ranges of this table, and its resolution and detector to those that the limits belong to<br>Ranges with the same resolution and detector are taken together. When there are more kinds of ranges, every click goes to the next group. |
| Wizard | Closes this window and opens the wizard Check limits: it changes the tables, and measures every range with its own resolution, also outside the span of the page Spectrum<br>The table and its settings are the same there. |
| How to read limits | What the units mean, how a limit gets its height in the plot, and what the CMU 200 can and cannot do for EMI work. With a converter for dBm, dBµV and dBµV/m.<br>Stays open beside the other windows. |
| Remove the selected range from the table (Delete) | To leave it out for now, take its check mark away. |

#### Settings

| Name | What it does |
|---|---|
|   | The table with the limits. The first ones are examples: the rule that counts for your device must always be looked up.<br>The wizard Check limits changes the tables, and measures all their ranges.<br>Choices: Mask of a 12.5 kHz radio channel · Spurious emissions, limits in dBm · Harmonics and spurious, −60 dBc · EMI pre-scan, class B at 3 m (FCC) · EMI pre-scan, class B at 3 m (CISPR 32) · Mains (LISN), class B · Short-wave transmitter, −43 dBc |
| Limits in | The unit of the numbers in the table.<br>dBm: power at the connector, the device is connected with a cable.<br>dBc: so far below the carrier.<br>dBµV: voltage at the input, for example from a LISN.<br>dBµV/m: field strength at some distance, received with an antenna.<br>dBm e.r.p. and e.i.r.p.: power that the device radiates, received with an antenna. E.r.p. is compared with a half-wave dipole, e.i.r.p. with an antenna that radiates equally to all sides (2.15 dB more).<br>With another unit the numbers are converted, so that the limits stay the same. Where that is not possible you are asked first.<br>Choices: dBm · dBc · dBµV · dBµV/m · dBm e.r.p. · dBm e.i.r.p. |
| Carrier | Range: 0 … 2.7 GHz<br>The frequency of the transmitter. Empty or 0 = the strongest signal. |
| Power in | Range: 0 … 100 MHz<br>The level of the carrier is the power in this bandwidth: for a modulated signal the width of the channel. Empty or 0 = the whole power of the signal. |
| Carrier level | Range: −140 … 90 dBm<br>The level of the carrier that the limits in dBc belong to. Empty = as measured: then the limits go along with the level. Type a value when the carrier itself cannot be measured now, for example behind a notch filter, or when the rule means the nominal power. |
| External loss | Range: −50 … 90 dB<br>Loss of the cable and of an attenuator before the input. All levels are corrected for it, so without the right value the spectrum has the wrong height against the limits. It is the same value as on the card Input. For a loss that depends on the frequency use Calibration, External loss. |

#### Table

| Name | What it does |
|---|---|
| Columns | Range, From carrier, Stop, Limit (dBc), In the plot (dBm), Own noise (dBm) |

<a id="ref-reading-limits"></a>

### How to read limits

A window with an explanation of the units, a converter, and what the CMU 200 can and cannot do for EMI work.

**The converter**: type a level and choose its unit. It shows the same level as dBm, dBµV and volt at the input, as field strength at the distance that you typed, and as radiated power.

#### The most important points

- Up to 1 GHz the EMI limits are for the **quasi-peak** detector. The unit does not have it, so Peak is used. It hardly ever reads less: a device that stays below the line with Peak will do so with quasi-peak too.
- Above 1 GHz the limit is an average, with a filter of 1 MHz. RMS comes close to it.
- A LISN gives strong pulses when the device is switched on or off: use a pulse limiter, and take the cable off the input at that moment.
- Keep 6 dB or more below the limit. At home, with reflections from walls and cables, 10 dB is better.
- Measure once with the device on and once with it off: what stays comes from the neighborhood.
- A good result here is a useful check before the real test, but no proof.

<a id="ref-tile-peak"></a>

### Peak

The frequency of the highest peak in the visible part; for a broad signal with ripple on its top this is the center of the signal (see [Peaks](#ref-peak-marks)). It is calculated between the points, so it is finer than the steps of the sweep.

How accurate? With a good signal about a tenth of the resolution, plus the error of the [Reference frequency](connection-and-unit.md#ref-reference). The page [Power with frequency](page-power.md#ref-power-mode) is much more accurate: steps of 0.1 Hz.

#### Results

| Name | What it does |
|---|---|
| Peak | The frequency of the highest point in the visible part. It is calculated between the points, so it is finer than the steps of the sweep. A broad signal with ripple on its top gives its center. |

<a id="ref-tile-level"></a>

### Level

The level at the highest point in the visible part, also in volt and watt.

The data sheet guarantees an error of less than 0.5 dB at RF 1 and RF 2 between 50 MHz and 2.2 GHz (20 to 35 °C). Loss of cables is only taken away when you type it as [External loss](measuring.md#ref-external-loss) or in the [Calibration](measuring.md#ref-calibration).

#### Results

| Name | What it does |
|---|---|
| Level | The level of that highest point, also in volt and watt. |

<a id="ref-tile-floor"></a>

### Noise floor

The level of the noise in the visible part, and the same per hertz of bandwidth (dBm/Hz).

#### Lower it

| Change | Improvement |
|---|---|
| Ten times narrower [resolution](#ref-rbw) | 10 dB |
| [Highest level](measuring.md#ref-input-level) 10 dB lower, while there is no overload | Up to 10 dB |
| [Attenuator](measuring.md#ref-input-attenuation) at Low noise | 9 dB against Normal |
| RF 4 IN instead of RF 2 | 20 dB |
| A low noise amplifier in front | Up to 10 dB more |

The absolute limit at room temperature is −174 dBm/Hz. RF 4 IN has about −162 dBm/Hz, RF 2 about −142 dBm/Hz.

#### Results

| Name | What it does |
|---|---|
| Noise floor | The level of the noise in the visible part, and the same per hertz of bandwidth (dBm/Hz). |

<a id="ref-tile-total"></a>

### Total power

The sum of the power in the visible part. Zoom in on one signal and it is the power of that signal, also when it is modulated: that is what a power meter would show.

"Estimated" means that it was calculated from the Peak detector: choose RMS for an exact value.

#### Results

| Name | What it does |
|---|---|
| Total power | The sum of all power in the visible part. "Estimated" means that it was calculated from the Peak detector: choose RMS for an exact value. |

<a id="ref-tile-occupied"></a>

### Occupied band

The band that holds 99 % of the power in the span. The percentage is set in the table [Bandwidth](#ref-occupied-bandwidth).

#### Results

| Name | What it does |
|---|---|
| Occupied band | The band that holds 99 % of the power. The percentage is set in the table Bandwidth under the plot. |

<a id="ref-tile-snr"></a>

### Noise distance

How far the highest peak is above the noise floor.

| Distance | Meaning |
|---|---|
| Below 6 dB | Hardly a signal; the level reads more than 1 dB too high |
| 10 dB | The level reads 0.4 dB too high |
| 20 dB and more | The noise does not matter |

#### Results

| Name | What it does |
|---|---|
| Noise distance | How far the highest peak is above the noise floor. Below about 10 dB the level of a signal is not accurate any more. |
