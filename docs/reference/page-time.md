<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-page-time"></a>

# Page Time

[Reference](README.md) · [Help](../HELP.md)

[Time](#ref-tab-time) · [Followed in time](#ref-follow) · [Shown part](#ref-follow-live) · [Memory](#ref-history) · [Waterfall](#ref-plot-waterfall) · [Spectrum of a moment](#ref-plot-moment)

<a id="ref-tab-time"></a>

### Time

Shows how a spectrum changes: curves of chosen quantities, a waterfall with all spectra, and the spectrum of any moment. The settings of the spectrum are those of the page Spectrum.

#### How to use it

1. Set the spectrum on the page Spectrum, then open this page and press Run.
2. Click in a plot to see the spectrum of that moment. A marker line stays at this moment.
3. The arrow keys go one spectrum back or forward, with Shift 10. End goes back to the newest one.
4. The arrow above the plots tells whether they follow the time: [Follow in time](using-the-program-and-the-plots.md#ref-follow-time).

Drag the space between the boxes for other sizes; they are remembered. A double click there gives the sizes of the start.

#### Examples

| Question | Follow | Settings |
|---|---|---|
| How much does this oscillator drift after switching on? | Frequency of the peak | Span 10 kHz, resolution 100 Hz, one hour |
| When is this transmitter on the air? | Level of the peak near its frequency | Span 1 MHz, the longest memory |
| Does the antenna tuner work? | Level of the peak | Smallest span, 1 minute |
| Which channels are used in a day? | Waterfall | The whole band, one spectrum every 10 s |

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
| Against time |   |
| [Waterfall](#ref-plot-waterfall) |   |
| [Newest spectrum](#ref-plot-moment) |   |
| [Followed in time](#ref-follow) |   |
| [Memory](#ref-history) |   |

#### Results

| Name | What it does |
|---|---|
| [Peak level](#ref-follow) | The first quantity that is followed in time, as it is now. |
| [Change](#ref-follow) | The difference between the highest and the lowest value in the visible time. |

#### Buttons

| Name | What it does |
|---|---|
| [Keep](stored-curves.md#ref-keep) | Puts the visible curves in the list, to compare them with a later run<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| Fit all | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Follow in time](using-the-program-and-the-plots.md#ref-follow-time) | The newest spectrum is always at the right and the time axis scrolls along. The vertical scale is not changed.<br>White: you zoomed or scrolled, so the plot stands still. Click: it goes on, and becomes green. A click on the green icon lets the plot stand still. |
| [Auto Y](using-the-program-and-the-plots.md#ref-scale-button) | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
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
| [Shown part](#ref-follow-live) | Shown part of the time in both plots. The newest spectrum is always at the right; the older ones move to the left and leave the plot at the end of this time.<br>All: the whole memory; the axis becomes longer in steps (10 s, 20 s, 30 s, 1 min …).<br>In gray: about how many spectra that are with the present settings.<br>Choices: All · 10 s · 20 s · 30 s · 1 min · 2 min · 5 min |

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

<a id="ref-follow"></a>

### Followed in time

The plus adds a quantity. Each one has a color, an eye to hide it and a button to remove it.

| Quantity | Use |
|---|---|
| Level of the peak | The highest level in a band, or in the whole span |
| Frequency of the peak | Drift of an oscillator |
| Power in the band | Modulated signals: the level of the peak jumps, the power does not |
| Marker | The level or the frequency of a marker of the page Spectrum. Its name and color are used |

"Near a frequency" looks only in a band around it: use it when there is a stronger signal beside the one that you want to follow.

All spectra are in memory, so a new quantity also shows the past.

#### Buttons

| Name | What it does |
|---|---|
| Follow one more frequency; it starts at the highest peak | Adds a curve to the plot. The past is filled in too, because all spectra are in memory. |
| Remove all | Takes all curves away. The spectra in the memory stay. |
| Do not follow this any more | Takes this curve out of the plot. |
| Hide this curve | The curve stays in the list and goes on, but is not drawn. The axis then fits the other curves. |

#### Settings

| Name | What it does |
|---|---|
|   | Choices: Level of the peak · Frequency of the peak · Power in the band |
|   | Markers are made on the page Spectrum. A marker that follows a peak is also traced here.<br>Choices: in the whole span · near a frequency · of marker 0 |

<a id="ref-follow-live"></a>

### Shown part

The part of the time that is shown. The newest value is always at the right side; the older ones move to the left and leave the plots at the end of the time.

- **All** shows everything that is in the memory: the axis becomes longer in steps.
- A time, for example 1 min, shows only the last part. The gray number is about how many spectra that is, with the present settings.

This only chooses what you see. How much is remembered is set under [Memory](#ref-history).

#### Settings

| Name | What it does |
|---|---|
|   | Shown part of the time in both plots. The newest spectrum is always at the right; the older ones move to the left and leave the plot at the end of this time.<br>All: the whole memory; the axis becomes longer in steps (10 s, 20 s, 30 s, 1 min …).<br>In gray: about how many spectra that are with the present settings.<br>Choices: All · 10 s · 20 s · 30 s · 1 min · 2 min · 5 min |
|   | Follow live: only the last part of the time is shown and the plot scrolls along<br>Choices: All · 10 s · 1 min · 5 min · 1 h |

<a id="ref-history"></a>

### Memory

Choose a time window (for example the last 10 minutes) or a number of spectra. The oldest ones disappear.

- The gray text tells about how many spectra fit in a time. It depends on the span and the resolution, because they decide how long one spectrum takes.
- When a time has too many spectra for the memory, the program keeps fewer of them, equally spread. The text below tells the step.
- "One every" keeps one spectrum every so many seconds, for a long measurement.

#### Examples

| You want to see | Window | One every |
|---|---|---|
| Short disturbances | 1 min | 0 (all) |
| A receiver that warms up | 1 h | 5 s |
| A complete day | 24 h | 60 s |

The 32-bit version of the program keeps at most 75 million points of all spectra together. You only notice this with spectra of many thousands of points during hours; the 64-bit version has no such limit.

The spectra are only in the memory of the computer: they are gone when the program closes. Save the curves with the plus, and the waterfall with the disk.

#### Buttons

| Name | What it does |
|---|---|
| Clear the memory | The waterfall and the curves start empty. What was not saved is gone. |

#### Settings

| Name | What it does |
|---|---|
| Time window | How far back the spectra stay in memory; older ones are removed. In gray: about how many spectra that are with the present settings.<br>Or choose a number of spectra.<br>Choices: A number of spectra · 10 s · 20 s · 30 s · 1 min · 2 min … 24 h |
| One every | Range: 0 … 86.4 ks<br>Time between two spectra that are kept; 0 = all |

<a id="ref-plot-waterfall"></a>

### Waterfall

The newest spectrum is at the right and the older ones move to the left. The vertical axis is the frequency, the color is the level. Every column is a fixed piece of time, so the picture moves evenly. When a column has more than one spectrum it shows the highest level of them, so a short signal is never lost.

#### What do you see?

| Picture | Meaning |
|---|---|
| A straight horizontal line | A carrier that is always there |
| A line that goes slowly up or down | An oscillator that drifts |
| A line with gaps | A transmitter that is keyed |
| Many short stripes at different frequencies | Frequency hopping, Bluetooth |
| A vertical stripe over all frequencies | A click or spark, or an overload of the input |

#### Look at one moment

Click on a moment to see its spectrum. The marker line stays at this spectrum and moves to the left with it, while the measurement goes on. When its spectrum leaves the memory, the line goes away by itself.

To remove the line and follow the newest spectrum again:

- Click the arrow above the plot: it becomes green. See [Follow in time](using-the-program-and-the-plots.md#ref-follow-time).
- Or right click, "Follow the newest spectrum".
- Or double click on the line.

The time axis is then fitted again. The frequency axis stays as it is, so a zoom on one channel is kept.

#### Colors

The button Color scale sets the levels of the lowest and the highest color, each with a pin: with the pin it is fixed, without it follows the data. For weak signals: the lowest color 5 dB below the noise, the highest 30 dB above it. More: [Colors](using-the-program-and-the-plots.md#ref-color-table).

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
| Fit all | Scales the axes one time to all data, with automatic colors (middle click in the plot)<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Follow the newest spectrum](using-the-program-and-the-plots.md#ref-follow-time) | Takes the marker line away and fits the time axis again, so the newest spectrum is always at the right. The frequency axis is not changed.<br>White: you chose a moment, zoomed or scrolled. Click: it follows again, and becomes green. A click on the green icon lets the plot stand still. |
| [Color scale](using-the-program-and-the-plots.md#ref-scale-button) | Type the lowest and the highest level, or let them follow the data<br>Lowest = blue, highest = red. With the pin a value is fixed, without it follows the data. Good: the lowest 5 dB below the noise, the highest at the strongest signal. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |

#### Settings

| Name | What it does |
|---|---|
| [Colors](using-the-program-and-the-plots.md#ref-color-table) | Color table<br>Choices: Turbo · Viridis · Plasma · Inferno · Magma · Thermal · Haline · Balance · Jet · Grayscale |

#### Right mouse button

| Name | What it does |
|---|---|
| Save image… | Saves the plot as a picture: PNG, JPEG, BMP, or SVG with sharp lines at any size. |
| Copy image to clipboard | Copies the plot as a picture, ready to paste in a document or a message. |
| Fit all | Scales the axes one time to all data. Auto X and Auto Y keep the state that they had. |
| Help: mouse navigation and zoom shortcuts… | A small window with everything that the mouse and the keys do in a plot. |

<a id="ref-plot-moment"></a>

### Spectrum of a moment

The spectrum at the time that was clicked. The arrows go to the first, the previous, the next and the newest spectrum; the keys Home, left, right and End do the same, and with Shift 10 spectra at a time. The plus keeps this spectrum in the list, so you can compare two moments.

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
| [The first spectrum (Home)](the-generator.md#ref-step) | Goes to the oldest spectrum in the memory. |
| [Previous spectrum (left arrow; with Shift 10 spectra)](the-generator.md#ref-step) | One spectrum older. The marker line in the waterfall moves with it. |
| [Next spectrum (right arrow; with Shift 10 spectra)](the-generator.md#ref-step) | One spectrum newer. |
| [Back to the newest spectrum, without the marker line (End)](the-generator.md#ref-step) | Both plots follow the measurement again. |
| [Keep](stored-curves.md#ref-keep) | Puts this spectrum in the list<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |
| Fit all | Scales the axes one time to all data (middle click in the plot). Auto X and Auto Y stay as they are.<br>One time only: the next curve can be outside the plot again when Auto X and Auto Y are off. |
| [Auto X](using-the-program-and-the-plots.md#ref-scale-button) | The x axis follows the data. Zooming or scrolling with the mouse switches it off.<br>While it is green, the plot jumps back to the whole range with every new curve. |
| [Auto Y](using-the-program-and-the-plots.md#ref-scale-button) | The y axes follow the data. Off: the scale is held.<br>Switch it on when the level changes much, off when you want to compare: with a held scale a change of 1 dB stays visible. Zooming or scrolling up and down switches it off. |
| [Axis limits](using-the-program-and-the-plots.md#ref-scale-button) | Type the minimum and maximum of every axis<br>For pictures that must have the same scale, for example 0 to −100 dBm. An empty box means: this side follows the data. The icon is green as long as one limit is fixed. |
| Ruler | A line that follows the mouse and shows the values of the curves<br>Also shows the values when the mouse stands still. For a difference use the two cursors. |
| [Cursors A and B](using-the-program-and-the-plots.md#ref-cursors) | Two vertical lines that can be dragged; shows the values of the curves, the differences and slopes. Off removes them.<br>Example: put both at the edges of a pulse; the difference is its width, and 1 / difference its frequency. |
| [Cursors C and D](using-the-program-and-the-plots.md#ref-cursors) | Two horizontal lines that can be dragged; shows their values and the difference. Off removes them.<br>Example: put both at the top and the noise; the difference is the distance in dB. |
| Legend | Position and background<br>The names of the curves beside their colors. Normally at the upper right in the plot, without a background, so it takes no room. The menu has other places, and a background for when curves run behind it. |
| [Open curves from CSV or Touchstone files; they can also be dropped on the window](stored-curves.md#ref-open-curves) | Also files of other programs: the first column is the frequency or the time. Of an S2P file the curve S21 is used. The curves come in the list Stored curves. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |
| [Own window](using-the-program-and-the-plots.md#ref-own-window) | Takes this plot out of the main window, so it can be as large as you like, also on another screen<br>Handy with two screens: the spectrum large on one, the settings on the other. Closing the window puts the plot back in its place. |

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
