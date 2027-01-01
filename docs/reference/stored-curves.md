<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-stored-curves"></a>

# Stored curves

[Reference](README.md) · [Help](../HELP.md)

[Stored curves](#ref-curve-list) · [Show or hide](#ref-visible) · [Remove](#ref-remove-curves) · [Open](#ref-open-curves) · [Save](#ref-save-curves) · [Keep (F8)](#ref-keep) · [Calculate](#ref-maths) · [Properties](#ref-properties)

<a id="ref-curve-list"></a>

### Stored curves

Every page shows the curves that belong to it. They are drawn in the plot together with the live curve.

The button at the right of the page names opens and closes the list, also when there is no curve yet. It opens by itself with the first curve, and closes when the last one is removed. The pages of the generators, Unit and Connections have no curves, so they do not have this button. The plus above a plot puts the present curves in it, and the button with the folder opens files with curves.

- Click selects a curve, a second click on it selects nothing. Ctrl + click selects more of them.
- The eye shows or hides it.
- Hold the mouse on a curve: a summary with its settings, its highest and lowest value and your notes.
- Double click opens the [Properties](#ref-properties): name, color, line, offset, notes.
- Drop CSV or Touchstone files on the window to open them.

The list is remembered when the program closes.

#### What can you do with a stored curve?

| Goal | Do this |
|---|---|
| Compare before and after | Press [Keep (F8)](#ref-keep), change something, measure again |
| See only the difference | Right click, "Subtract it from the live curve" |
| Test other devices against a good one | Right click, "Make a limit line of it…" |
| Take a cable out of all levels | Right click, "Use as external loss…" |
| Make a report | Right click, "Save as…" or "Copy data to clipboard" |

#### Buttons

| Name | What it does |
|---|---|
| Stored curves | Shows or hides the list. On this page it is empty now. The plus in the toolbar of a plot stores the present curves, and the folder in that toolbar opens files. |

<a id="ref-visible"></a>

### Show or hide

Shows or hides the selected curves; nothing selected means all of them. Hidden curves stay in the list and keep their data.

<a id="ref-remove-curves"></a>

### Remove

Takes the selected curves out of the list (Delete). Files that were saved stay.

- One curve: click on it, then press the button or the Delete key.
- More curves: select them with Ctrl or Shift and a click.
- Limit lines and corrections that were made of a curve keep their own copy. A calculated curve that uses it disappears from the plot.

Do you only want to see less in the plot? Hide a curve with the eye: then it stays in the list. See [Show or hide](#ref-visible).

<a id="ref-open-curves"></a>

### Open

This button is at the plots that can show stored curves. Files can also be dropped on the window. It opens:

- CSV files of this program, with their settings and notes.
- Tables of other programs with the frequency in the first column.
- Touchstone files (S1P, S2P) of a network analyzer or a manufacturer: so you can compare a filter with its data sheet.

#### Buttons

| Name | What it does |
|---|---|
| Open curves from CSV or Touchstone files; they can also be dropped on the window | Also files of other programs: the first column is the frequency or the time. Of an S2P file the curve S21 is used. The curves come in the list Stored curves. |

<a id="ref-save-curves"></a>

### Save

Saves the selected curves, or all visible ones when nothing is selected, as one CSV file with a column for every curve. Settings and notes are in the header of the file.

<a id="ref-keep"></a>

### Keep (F8)

The plus puts copies of the curves that are shown in the list, with the time in their name. They stay in the plot, so the next measurement can be compared with them.

On the page Response it is the same: what is shown there (now, minimum, maximum, average) comes in the list.

#### Example: does this ferrite help?

1. Measure the spectrum with the Maximum curve on for some seconds, press Keep.
2. Put the ferrite on the cable, press Reset, and measure as long as before.
3. Right click on the stored curve: "Subtract it from the live curve". A negative value is the improvement in dB.

#### Buttons

| Name | What it does |
|---|---|
| Keep | Puts the curves that are shown (now, minimum, maximum, average) in the list (F8)<br>Stored curves stay when the measurement goes on, so you can compare before and after a change. They are only in memory: save them as a file to keep them. |

<a id="ref-maths"></a>

### Calculate

A curve that is calculated from two others: the live curve, the average or a stored curve. The result follows the live curve. Keep stores the calculated curve too.

| Calculation | Use |
|---|---|
| A − B (in dB) | The effect of a filter, an antenna, a change |
| A + B, power | Two transmitters together: two equal levels give +3 dB |
| A − B, power | Takes the noise or a background out |
| Average | The mean of two measurements |
| Highest, lowest | The worst or the best of two |

The difference in dB of two levels is a gain. Sum and difference of the **power** work with watts: right for signals that are not related, for example noise.

Curve A and curve B are always two different curves. Without a curve B only the offset is added to curve A.

The offset is added to the result, for example the gain of an antenna in dB.

#### Buttons

| Name | What it does |
|---|---|
| New calculated curve | Choose curve A, what to do, and curve B. It is calculated again with every new spectrum. |
| Remove the selected curve (Delete) | Only the calculated curve; the curves that it is made of stay. |
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |

#### Settings

| Name | What it does |
|---|---|
| Name | The name of the calculated curve in the list. Empty: the program makes one of the formula. |
| Curve A | The first curve<br>Choices: Live spectrum |
| Curve B | The second curve. Without one only the offset is added to curve A.<br>Choices: nothing (only the offset) · Average of the live spectra |
| Calculation | Sum and difference of the power work with watts, not with dB: they are right for signals that are not related to each other, for example noise.<br>Choices: A − B · A + B, power · A − B, power · Average of A and B · Highest of A and B · Lowest of A and B |
| Offset | Range: −300 … 300 dB<br>Added to the result |
| Show in the plot | Without the check mark it stays in the list but is not drawn. |

#### Table

| Name | What it does |
|---|---|
| Columns | Name, Calculation, Shown |

<a id="ref-properties"></a>

### Properties

Name, color, line and width of a stored curve, and the settings of its measurement.

- **Color**: 24 clearly different ones. New curves take the next color that is not in use.
- **Offset**: a number that is added to all values, in the unit of the curve. −3 makes the curve 3 dB lower. Two offsets add up.
- **Notes**: whatever you want to remember, for example the serial number of the device or the length of the cable. They are shown when the mouse is on the curve in the list, and they are saved in its CSV file.

#### Buttons

| Name | What it does |
|---|---|
| Add | Adds the offset to all values of this curve |
| Close | Closes the window. The settings are kept. A result of a wizard is gone when you did not keep or save it. |

#### Settings

| Name | What it does |
|---|---|
| Name | Is shown in the legend, in the list and in files. |
| Line | Choices: Solid · Dashed · Dotted · Short dashes |
| Width | Range: 0.5 … 8<br>Width of the line in pixels |
| Offset | Range: −1000000 … 1000000 dBm<br>A number to add to all values |
| Notes | Your own notes about this curve: they are shown when the mouse is on it in the list, and they are saved with it in the CSV file |
