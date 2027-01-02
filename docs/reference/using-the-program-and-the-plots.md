<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-using-the-program-and-the-plots"></a>

# Using the program and the plots

[Reference](README.md) · [Help](../HELP.md)

[What's this? and Help](#ref-help) · [Typing a number](#ref-numbers) · [Follow in time](#ref-follow-time) · [Limits of the axes](#ref-scale-button) · [A plot in its own window](#ref-own-window) · [Cursors](#ref-cursors) · [Colors](#ref-color-table) · [Export](#ref-export) · [PDF report](#ref-pdf-report) · [Light or dark](#ref-theme) · [Setups](#ref-setup) · [Settings](#ref-settings) · [About](#ref-about) · [Status line](#ref-status) · [Panel with the settings](#ref-minimize-panel) · [Results in large type](#ref-summary) · [The box under the plot](#ref-tables)

<a id="ref-help"></a>

### What's this? and Help

Every button, field, page and plot has its own page of explanation in plain language: what it does, which values are usual, and what the data sheet of the maker says about it.

#### What's this?

1. Press the question mark with a circle at the top right, or Shift+F1. The mouse pointer changes into a question mark.
2. Click the item you want to know more about. The click does not carry out the function: nothing is started or changed.
3. The page opens. After one page the pointer is normal again. Press Esc to stop without choosing anything.

A page has these parts, from top to bottom:

- **What you clicked**: the button or field itself, with its icon.
- The explanation, with typical values and examples.
- **Buttons, Settings, Table and Right mouse button**: everything that is in the box that you clicked, as it is now. A blue name opens the page of that part; the arrow Back at the top goes back.

#### The list at the left

It has all pages. Type a word above it, for example \*compression\* or \*dBu\*: only the pages with that word stay in the list.

#### Help

F1, or the question mark without a circle, opens the complete manual with pictures in the web browser. The same pages are at its end, under Reference.

#### Buttons

| Name | What it does |
|---|---|
| What's this? Press it, then click on any value, button or plot for a page of explanation (Shift+F1) | Works in every window of the program. The page shows what you clicked, how to use it, and every button around it. Esc stops it. |
| Help (F1) | The complete help file in the browser: explanations, examples with drawings, and this reference. |

<a id="ref-numbers"></a>

### Typing a number

All fields for a number work in the same way.

#### Without a letter

A number without a letter is always in the unit itself: Hz, V, W, s, dBm, dBu, %. So 1 is 1 Hz, also when the field showed 5 mHz or 5 kHz before. In a field for a level the unit is the one that the field shows: −20 is −20 dBm, and in dBu it is −20 dBu.

#### With a letter

| Letter | Name | Means | Example |
|---|---|---|---|
| G | giga | × 1 000 000 000 | 2.4G = 2.4 GHz |
| M | mega | × 1 000 000 | 433.92M = 433.92 MHz |
| k or K | kilo | × 1 000 | 25k = 25 kHz |
| m | milli | ÷ 1 000 | 50m = 50 ms or 50 mV |
| u or µ | micro | ÷ 1 000 000 | 577u = 577 µs |
| n | nano | ÷ 1 000 000 000 | 100n = 100 ns |

- **M and m are not the same**: M is a million, m is a thousandth.
- The unit itself can be typed too, but it is not needed: 25k, 25 k, 25kHz and 25 kHz are all the same.
- Levels in dBm, dB, dBu and percentages have no letters: -20m is refused, because nobody knows what it would mean.
- A comma and a point are both a decimal sign: 0,5 is the same as 0.5.
- 1E9 is possible too.

#### Range

The first line of the tooltip is the range of the field: the lowest and the highest value that the unit accepts now. For levels it depends on the connector, the modulation and the external loss. A value outside the range is refused with a message, and the old value stays.

#### Keys

- Enter applies the value, Esc brings the old value back.
- The arrows up and down change the digit at the cursor: put the cursor behind the digit of 1 MHz to go in steps of 1 MHz.

<a id="ref-follow-time"></a>

### Follow in time

The arrow to a line, above every plot with the time along the horizontal axis: the waterfall and the plot against time on the page Time, the power against time, and the audio values.

- **Green**: the plot follows. The newest value is always at the right, the older ones move to the left.
- **White**: the plot does not follow by itself any more, because you chose a spectrum with the marker line, or zoomed or scrolled in time.

#### Click it

- White: the marker line is removed and the time axis is fitted again. The plot follows. The vertical axis (frequency, level or power) keeps the part that you chose.
- Green: the plot stands still, so you can look at something quietly. The measurement goes on.

The menu of the right mouse button has the same function, as long as the plot does not follow.

#### Difference from Auto X

In these plots the arrow is in the place of Auto X, because it is the same thing: the time axis follows the data. Fit all is different: it shows all data one time, and follows nothing.

#### Example

A signal comes and goes every few minutes, and you want to see one of these moments:

1. Zoom in on it in the waterfall with Ctrl + wheel, or drag a rectangle with the middle button. The arrow becomes white, that part stands still and gets more detail.
2. Look at it as long as you like: the measurement goes on in the memory.
3. Click the arrow: it is green, and the newest spectrum is at the right again. If you had zoomed in on a frequency too, that zoom stays.

When the part that you look at becomes older than the memory, it cannot be drawn any more. The plot then follows again, and the line at the bottom tells it.

#### Buttons

| Name | What it does |
|---|---|
| Follow in time | The newest spectrum is always at the right and the time axis scrolls along. The vertical scale is not changed.<br>White: you zoomed or scrolled, so the plot stands still. Click: it goes on, and becomes green. A click on the green icon lets the plot stand still. |
| Follow the newest spectrum | Takes the marker line away and fits the time axis again, so the newest spectrum is always at the right. The frequency axis is not changed.<br>White: you chose a moment, zoomed or scrolled. Click: it follows again, and becomes green. A click on the green icon lets the plot stand still. |

<a id="ref-scale-button"></a>

### Limits of the axes

Three ways to scale an axis:

| Way | What it does | Use it for |
|---|---|---|
| Auto X, Auto Y | The axis follows the data | Looking around |
| Fit all | One time to all data | After a zoom |
| Axis limits | Your own lowest and highest value | Comparing pictures |

#### Axis limits

Type the lowest and the highest value of every axis. Every limit has its own pin:

- With the pin the limit is fixed: it stays, also when all data is shown.
- Without the pin it follows the data.

So you can fix the top of a level axis at 0 dBm and let the bottom follow the noise. The colors of the waterfall have the same pins. A number is read in the unit of the axis, without prefix: for 900 MHz type 900M. See [Typing a number](#ref-numbers).

The button with the limits is green as long as at least one limit is fixed, so nobody wonders why an axis does not follow. Fit all gives all limits free again.

#### Typical values

| Plot | Lowest | Highest |
|---|---|---|
| Spectrum of a weak signal at RF 2 | −120 dBm | −20 dBm |
| Transmitter through an attenuator | −70 dBm | +40 dBm |
| Filter: pass band | −3 dB | +0.5 dB |
| Filter: stop band | −100 dB | 0 dB |
| Return loss of an antenna | −30 dB | 0 dB |

The unit itself shows 10, 20, 30, 50, 80 or 100 dB on its screen; 100 dB is a good height for a complete spectrum.

#### Buttons

| Name | What it does |
|---|---|
| Auto Y | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| Auto X | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| Axis limits | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| Color scale | Type the lowest and the highest level, or let them follow the data<br>Lowest = blue, highest = red. With the pin a value is fixed, without it follows the data. Good: the lowest 5 dB below the noise, the highest at the strongest signal. |

<a id="ref-own-window"></a>

### A plot in its own window

Takes the plot with all its buttons out of the main window. The new window comes in front, can be as large as you like and can go to another screen. Everything keeps working, also Run, the markers and the keys.

Close the window, or press the same button again, and the plot is back in its page. The place and the size of the window are remembered for every plot.

#### Use it for

- A waterfall on a second screen, while you work with the spectrum in the main window.
- A power curve that must be visible from the other side of the room.
- A tidy picture for a report: make the window as large as the picture should be, then use the disk.

#### Buttons

| Name | What it does |
|---|---|
| Own window | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |

<a id="ref-cursors"></a>

### Cursors

Lines that you put in a plot to measure distances.

- **A and B** are two vertical lines. A box shows the values of all curves at both lines, the differences and the slopes.
- **C and D** are two horizontal lines. The box shows both values and the difference.

Drag a line with the left mouse button. Both kinds can be on at the same time, in every plot with curves. The difference of two levels in dBm is shown in dB.

#### Cursors, ruler or markers?

| Tool | Stays | Shows |
|---|---|---|
| Ruler | No: follows the mouse | All curves at the mouse |
| Cursors | Yes | Two places and the difference |
| [Markers](page-spectrum.md#ref-marker) | Yes, also in the next measurement | Exact frequency and level, noise, width; only in the spectrum |

#### Examples

- **Slope of a filter**: A at 100 MHz and B at 200 MHz (one octave). The slope is in the box.
- **Rise time of a pulse**: A at 10 % and B at 90 % of the voltage, in Power against time or in the view Level.
- **Period**: A and B on two equal points of a curve against time. 1 divided by the difference is the frequency: 1 ms is 1 kHz.
- **Range of a filter**: C in the pass band, D in the stop band: the difference is the attenuation.

#### Remove them

- Click the button again: both lines of that kind disappear.
- Right click in the plot: "Remove cursor A" (or B, C, D), or two together.

#### Buttons

| Name | What it does |
|---|---|
| Cursors A and B | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| Cursors C and D | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |

<a id="ref-color-table"></a>

### Colors

The colors of a picture: the waterfall, the spectrogram, the persistence and the vector diagram.

| Table | Good for |
|---|---|
| Turbo | Small differences; the usual choice |
| Viridis, Plasma, Inferno, Magma | Even steps, also readable when printed in gray or by people who do not see all colors |
| Grayscale | Printing |
| Balance | Values around a middle |
| Jet | As on older instruments; it shows edges that are not there |

The color scale beside the picture belongs to the levels. Its limits are set with the button Color scale: put the lowest color a few dB below the noise, and the highest one at the strongest signal. With a scale of only 20 or 30 dB above the noise, weak signals become clear.

#### Settings

| Name | What it does |
|---|---|
|   | Color table<br>Choices: Turbo · Viridis · Plasma · Inferno · Magma · Thermal · Haline · Balance · Jet · Grayscale |

<a id="ref-export"></a>

### Export

- **Copy data**: the numbers go to the clipboard, ready to paste in a spreadsheet.
- **CSV**: the same in a file. Every column has its unit in the header.
- **Copy or save the picture** (PNG): of the plot, with its legend.

#### Numbers

All numbers are in scientific notation with a decimal point (1.234567E+09), so every spreadsheet reads them correctly, also with a decimal comma in Windows. A time axis is in seconds, with the date and time of the start in the header.

#### In a spreadsheet

Open the file, or paste the data, and make a chart of the kind XY (scatter): the first column is the horizontal axis. Curves with the same frequencies share their first column.

The files go to the folder Data beside the program, unless you choose another one. A CSV file of the program can be opened again as a stored curve: see [Open](stored-curves.md#ref-open-curves).

#### Buttons

| Name | What it does |
|---|---|
| Copy or save the numbers (CSV) or the picture | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |

<a id="ref-pdf-report"></a>

### PDF report

Makes a document of what you see: the results, the plots and the tables of the open page, and of other pages that have results. The button with the sheet at the top right is for the pages; every wizard has the same button beside its results.

1. Measure, and set the plots as they must be in the report: axes, curves, markers.
2. Press the button. Type a title and your notes: the device, the setup, the conclusion. They stay there for the next report.
3. Choose the pages, and whether the settings and the data of the unit are added.
4. Press "Save as PDF" and choose a name.

- The plots are drawn on white paper with sharp lines, also when the program is dark.
- **Settings**: the values in the panel at the left, as they are now.
- **Data of the unit**: model, serial number, firmware, options and the reference. Switch it off when you give the report to somebody else and do not want to show the serial number.
- A report that is made with the simulator tells that on its first page, with what was connected to the input.

When the file is still open in another program, Windows does not allow a new one with the same name: close it there first.

#### Buttons

| Name | What it does |
|---|---|
| PDF report | The results, plots and tables of this page and other pages, with the settings and your notes<br>Asks first for a title, notes, and the pages that must be in it. |
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |
| Save as PDF | Asks for the name of the file and writes the report<br>The file is made at once; a message at the bottom tells its name and the number of pages. |

#### Settings

| Name | What it does |
|---|---|
| Title | The title at the top of the first page. Empty: the title in gray. |
| Notes | Text under the title: the device that was measured, the setup, the conclusion.<br>It stays here for the next report. |
| Connections | The results, plots and tables of this page, as they are now |
| Spectrum | The results, plots and tables of this page, as they are now |
| Time | The results, plots and tables of this page, as they are now |
| Signal | The results, plots and tables of this page, as they are now |
| Power | The results, plots and tables of this page, as they are now |
| Response | The results, plots and tables of this page, as they are now |
| Audio | The results, plots and tables of this page, as they are now |
| Settings | The settings of these pages, as in the panel at the left |
| Data of the unit | Model, serial number, firmware, options and the reference oscillator |
| Paper | The size of the pages<br>Choices: A4 · Letter |
| Open the report when it is ready | In the program that shows PDF files on this computer |

<a id="ref-theme"></a>

### Light or dark

Changes the colors of the whole program. The curves keep their colors, but slightly darker on a light background. Light is better for pictures that will be printed, and in a bright room.

#### Buttons

| Name | What it does |
|---|---|
| Dark or light | The colors of the whole program. Light is better for pictures in a document. |

<a id="ref-setup"></a>

### Setups

A setup file has everything: the connection, all settings, calibrations, markers, limit lines, the [virtual cables](connection-and-unit.md#ref-simulator) of the simulator and the choices of all pages.

The program also remembers the last settings by itself, so a setup is not needed to go on tomorrow. Make one for every task that comes back.

#### Examples

| Setup | What is in it |
|---|---|
| Radio 2 m, receiver test | Generator 145 MHz, FM 3 kHz, audio input with SINAD |
| Filter test 433 MHz | Response 423 to 443 MHz, calibration, limit lines |
| Transmitter test | RF 1, external loss 30 dB, spectrum and harmonics |

A setup never switches the output of a generator on. Curves are not in a setup: save them with the disk button in the list with [stored curves](stored-curves.md#ref-curve-list).

#### Buttons

| Name | What it does |
|---|---|
| Load a setup | All settings, calibrations and choices<br>The outputs of the generators stay off after loading. |
| Save the setup in a file | All settings of all pages in one file. For example one file for each device that you test. |

<a id="ref-settings"></a>

### Settings

- **Connect when the program starts**: uses the last interface and address.
- **Screen of the unit on while connected**: switch it off to spare the screen. During remote control it shows only "Remote", and the measurements are not faster without it. When the program disconnects or closes, the screen is always switched on.
- **Write all commands in the log**: only useful to find a problem with the connection. Every command and answer is written with its time.
- **Ask before another page stops it**: the unit does one kind of measurement at a time. On: the program asks before a page with another measurement stops the present one. Off: the other page opens at once.
- The folder buttons show where the program keeps its files: beside the program itself, so a copy on a memory stick has everything. Nothing is written in Windows.
- **Start values**: all settings as after the first start. Stored curves and files stay.

#### Buttons

| Name | What it does |
|---|---|
| Settings | Connection, sound, log, and what the program does at the start. |

#### Settings

| Name | What it does |
|---|---|
| Connect when the program starts | Uses the last interface and address. When the unit is off, the program tells it and waits. |
| Screen of the unit on while connected | During remote control the unit shows its own screen Remote. Off: the screen is dark.<br>The screen is always switched on when the program disconnects or closes. |
| Write all commands in the log | For finding faults: every command and answer with the time<br>Makes the log large: switch it off when the fault is found. |
| Ask before another page stops it | The unit does one kind of measurement at a time. On: when you open a page that needs another one, while a spectrum, the power, the audio signals or a frequency response is being measured, the program asks if it may stop that.<br>Off: the other page opens at once. |

<a id="ref-about"></a>

### About

The version of the program, the license and the disclaimer.

The program is free. If you like it, please make a donation to a good cause of your own choice: health, nature, children, research, or help close to your home. Any amount makes a difference there.

#### Buttons

| Name | What it does |
|---|---|
| About CMU 200 Control | The version, the license and the maker of the program, with a word about a donation. |

<a id="ref-status"></a>

### Status line

The last message. Orange text is a warning. The whole text is in the tooltip, and all messages are in the log at the right. The number at the right is the speed: spectra, records or readings per second. On the pages Spectrum and Signal its tooltip tells what takes the time: the unit with the transfer, the calculations, or the drawing.

Double click on the message when you have seen it: the line becomes empty, so the next message is easy to notice. The message stays in the log. "Clear" in the log makes this line empty too.

#### Log

The button Log opens the list of all messages of this session. The same text is in the folder logs beside the program, one file for each day.

- Select one or more lines, then press Copy or Ctrl+C. With a right click also without the time: useful to look up an error.
- A right click on the message, or on the orange line above a plot, copies it too.
- For a problem with the connection, switch on "Write all commands in the log" in the [Settings](#ref-settings) and try again.

<a id="ref-minimize-panel"></a>

### Panel with the settings

The button at the left of the page names minimizes the panel to a narrow strip, so the plots get more room. Click again to open it. The width can be changed: drag the right border of the panel.

The strip has the same boxes in the same order as the open panel, for every page. A dot shows the state of the unit, the input and the generators. Click on a box to open the panel at that box: for example Spectrum for the settings of the spectrum. Warnings that matter are in the plot too, so nothing is missed.

The pages Unit and Connections have no settings in the panel, so they use the whole width.

#### Buttons

| Name | What it does |
|---|---|
| Settings | Shows the panel at the left, or minimizes it to a narrow strip |

<a id="ref-summary"></a>

### Results in large type

The most important results of the open page. On the page Spectrum they are calculated from what is visible in the plot: zoom in on a signal and you see the values of that signal. The small text below a number tells which part was used.

The button with the four squares at the right of the page names hides them, so the plots have more room.

A question mark of "What's this?" on one of the results opens the page of that result.

#### Buttons

| Name | What it does |
|---|---|
| Results | Show or hide the numbers in large type<br>Gives the plots more room when it is off. |

<a id="ref-tables"></a>

### The box under the plot

Tables with results that belong to the plot. Choose the table with the names at the top. The arrow at the right makes the box smaller to only its title line; a click on the blue name does the same, and a click on any name opens the box again. Drag the space above it for another height. In a small window the box folds by itself, so the plot stays visible.

#### Sort and select

- A click on a row selects it, a second click on the same row selects nothing.
- A click on the title of a column sorts the table. A second click turns the order round, a third one gives the normal order again. A small triangle shows the column and the direction.
- Values are sorted with their unit, so 900 MHz comes before 1.2 GHz. Rows without a value are at the end.
- The reference marker is always the first row, and the total of the harmonics the last one.
- **Delete** removes the selected row of every table with rows that can be removed: markers, limit lines, ranges, steps of the list, calculated curves, external losses.
- An export or a copy of the table has the order that you see.

#### The tables of the page Spectrum

| Table | Answers |
|---|---|
| [Markers](page-spectrum.md#ref-marker) | What are the frequency and the level here? |
| [Peaks](page-spectrum.md#ref-peak-marks) | Which signals are there? |
| [Channel power](page-spectrum.md#ref-channel-power) | How strong is this transmitter, and how much does it disturb the channels beside it? |
| [Bandwidth](page-spectrum.md#ref-occupied-bandwidth) | How wide is this signal? |
| [Harmonics](page-spectrum.md#ref-harmonics) | How clean is this signal? |
| [Limits](page-spectrum.md#ref-limits) | Does it stay below the mask? |

#### Buttons

| Name | What it does |
|---|---|
| [Copy or save the numbers (CSV) or the picture](#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| Show or hide the table under the plot | Gives the plot all the room. The border above it can also be dragged. |
| Markers | Values at chosen frequencies<br>Green: the markers are drawn. The check marks in the table hide single ones. |
| Peaks | List of the peaks<br>Handy for a first look: which frequencies are there? The table Peaks has the same peaks with their levels. |
| Channel power | Power in a channel and in the channels beside it<br>Also how much power comes in the channels beside it. |
| Bandwidth | Occupied bandwidth and width below the top<br>The percentage and the number of dB can be set. |
| Harmonics | Harmonics of a signal and the distortion<br>Follows every spectrum. Measure looks at each harmonic by itself with a narrow span, so also weak ones are found. |
| Limits | Limit lines: is the spectrum below or above them?<br>Pass or FAIL for each line, with the smallest distance. |
| [Add a marker at the highest peak that has none yet](page-spectrum.md#ref-marker) | With the right mouse button in the plot: at the mouse, or at the nearest peak.<br>Press it again for the second highest peak, and so on. |
| [Remove the selected marker (Delete)](page-spectrum.md#ref-marker) | Select it with a click in the table or on its flag in the plot. The reference goes to the next marker when it was REF. |
| [Remove all markers](page-spectrum.md#ref-marker) | The curves of the page Time that follow a marker disappear too; the program asks first. |
| [To the highest peak](page-spectrum.md#ref-marker) | Moves the selected marker to the top of the strongest signal in the span. |
| [To the next lower peak](page-spectrum.md#ref-marker) | Moves the selected marker to the peak that is just below the present level. Press it several times to walk through all peaks, from high to low. |
| [To the next peak at the left](page-spectrum.md#ref-marker) | Moves the selected marker to the nearest peak with a lower frequency. |
| [To the next peak at the right](page-spectrum.md#ref-marker) | Moves the selected marker to the nearest peak with a higher frequency. |
| [Marker to the center](page-spectrum.md#ref-marker) | Measures around this frequency<br>Then make the span smaller to look closer at this signal. |
| [REF](page-spectrum.md#ref-marker) | Reference: all other markers are compared with the selected marker<br>The first marker is the reference by itself. The differences in the table and in the plot change at once. |
| [Check the lines](page-spectrum.md#ref-check-lines) | Is this line real? Measures the present span three times: as it is, with about 10 dB more attenuation at the input, and once more as it is. A real signal keeps its level. A line that the receiver makes itself (harmonics and intermodulation of strong signals) changes: it gets a gray mark in the plot, and the remark in the table tells it.<br>An image frequency keeps its level too, so this check does not find it.<br>A click while it measures: stops it.<br>Takes three spectra. The signal must be steady during that time. |
| Fit the span | Sets the span so that all channels are visible<br>Leaves a little room at both sides. |
| [Measure](page-spectrum.md#ref-harmonics) | The table and the arrows follow every spectrum. This button measures the strongest signal and its harmonics once more, each by itself with a narrow span: also the ones outside the span and under the noise. With the automatic level each harmonic is measured with two level settings; when it changes, the receiver makes a part of it itself. A click while it measures: stops it. |
| [New limit line](page-spectrum.md#ref-limits) | Opens a window with a name, a kind (upper or lower) and the points: one frequency and level on each line. |
| [Change the selected limit line (or double click in the table)](page-spectrum.md#ref-limits) | Name, kind and points. "Move all by" moves the whole line up or down. |
| [Use the selected limit line, or switch it off](page-spectrum.md#ref-limits) | A line that is switched off is not drawn and not tested, but stays in the list. |
| [Remove the selected limit line (Delete)](page-spectrum.md#ref-limits) | Only this line. To keep it but not use it, switch it off with the other button. |
| [Limits of a range table](page-spectrum.md#ref-limit-tables) | Masks, spurious emissions, field strength. A window asks what is needed for their height in the plot: the antenna factor and the distance, or the carrier.<br>The wizard Check limits measures all ranges of such a table, also those outside the present span.<br>Also has a button "How to read limits", with a converter for dBm, dBµV and dBµV/m. |

#### Settings

| Name | What it does |
|---|---|
| [At most](page-spectrum.md#ref-peak-marks) | Range: 1 … 200<br>So many peaks are in the table and get an arrow in the plot: the highest ones |
| [Above valleys](page-spectrum.md#ref-peak-marks) | Range: 0.5 … 60 dB<br>A peak must stand this much above the valleys at both sides, and above the noise floor.<br>Smaller ripple on a broad signal does not count: the signal is then one peak, at its center. |
| [Threshold](page-spectrum.md#ref-peak-marks) | Range: −250 … 60 dBm<br>Peaks below this level are left out |
| [Bandwidth](page-spectrum.md#ref-channel-power) | Range: 10 Hz … 2.7 GHz<br>Bandwidth of a channel |
| [Spacing](page-spectrum.md#ref-channel-power) | Range: 10 Hz … 2.7 GHz<br>Distance between the channels |
| [Beside](page-spectrum.md#ref-channel-power) | Range: 0 … 10<br>Number of channels at each side |
| [In the middle of the span](page-spectrum.md#ref-channel-power) | The channel follows when you move the span. Without it you type its center. |
| [Center](page-spectrum.md#ref-channel-power) | Range: 10 Hz … 2.7 GHz<br>Center of the channel |
| [Power inside](page-spectrum.md#ref-occupied-bandwidth) | Range: 1 … 99.99 %<br>The occupied bandwidth holds this part of the power; normally 99 % |
| [Width at −](page-spectrum.md#ref-occupied-bandwidth) | Range: 0.5 … 100 dB<br>Width between the points that are this much below the top; 26 dB is usual |
| [Up to number](page-spectrum.md#ref-harmonics) | Range: 2 … 20<br>Highest harmonic; above 2.7 GHz nothing can be measured |
| [Show in the spectrum](page-spectrum.md#ref-harmonics) | An orange arrow in the plot at the signal and at every harmonic, on the curve, with its level: H2 is the second harmonic. A harmonic that does not stand above the noise has no arrow.<br>Click again to take them away. |
| [14 dB reserve at the input](page-spectrum.md#ref-harmonics) | While this table is open, the automatic level stays 14 dB above the signal instead of just above it. The receiver makes less harmonics itself then; the noise is higher.<br>Without automatic level at the input this does nothing. |

#### Table

| Name | What it does |
|---|---|
| Columns | Marker, Frequency, Level, From REF |

#### Right mouse button

| Name | What it does |
|---|---|
| Use as the reference | All differences are from this marker from now on. It gets the name REF and the first place in the table. |
| Follow this frequency in time | Adds the level at this frequency to the curves of the page Time. All spectra that are in the memory already are used, so the past is visible too. |
| Signal analysis at this frequency | Opens the page Signal and records the signal at this frequency: kind of modulation, deviation, depth, pulses. |
| Power meter at this frequency | Opens the page Power and measures the power around this frequency. |
| Generator at this frequency | Gives generator 1 this frequency. It does not start the generator. |
| Use as center frequency | Measures with the frequency of this marker in the middle; the span stays the same. |
| Remove | Takes this marker away. |
