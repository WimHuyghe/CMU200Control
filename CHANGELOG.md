# Changes

## v1.15 (December 2026)

**Below 10 MHz**
- Spectrum from 100 kHz: the unit cannot sweep there, so the program calculates the spectrum from I/Q records, corrects the level, and joins it to the sweep above 10 MHz. The resolution 9 kHz (EMI) is there up to 30 MHz
- Response from 100 kHz, also in the wizards, with a correction of the generator and the receiver

**Faster**
- Spectrum: 14 spectra per second over GPIB instead of 9, also with the envelope and the persistence
- Signal: the calculations are more than 10 times as fast; only the transfer from the unit sets the speed. The list Samples shows how many records per second are possible
- The status bar shows the speed, its tooltip what takes the time

**New**
- Signal: digital modulation. Finds OOK, FSK, PSK and QAM and the symbol rate, with constellation, eye diagram, EVM and other errors, and the bits
- Signal: the last records stay in the memory (normally one minute). After Stop you can go back to any of them, in the strip Records or with Ctrl and the arrow keys
- Time: save all spectra in a file, open it again, and play it, also without the unit. The page gets every spectrum in the background
- Spectrum: "Check the lines" tells which lines are real and which are made by the receiver
- Spectrum: limits from a range table (masks, spurious emissions, field strength), at the right height for the antenna, the distance or the carrier. A window explains the units and converts them
- Wizard Check limits: measures all ranges of such a table, each with its own resolution and detector: PASS, FAIL or NOT SURE
- Wizard Amplifier: "Record with AM" measures gain and phase against the level at once (AM/AM and AM/PM)
- PDF report of the pages and of the results of every wizard, with notes, settings and tables

**Changed**
- Keys: left and right move the frequency, up and down change the span; with Shift smaller steps. Ctrl with left and right goes through the spectra or the records. Delete removes the selected row of a table. F5 and F7 also use a value that was typed without Enter
- The persistence is not cleared any more when the input range changes by itself

## v1.14 (December 2026)

- Response: the lowest frequency is 10 MHz, also in the wizards, because the receiver of the unit starts there
- Response: the curve of a calibration is in the plot while it is measured, with the earlier one in gray. With Direct, a warning after a few points tells when hardly any signal arrives or the loss is much too high. The wizards also show the curve while they measure
- Response: the eye beside a calibration shows or hides its curve in the plot, to see whether it can still be used
- Response: minimum, maximum, average, envelope and persistence of the sweeps, with "Statistics of" and Reset. "Largest change" in the results tells how much the device drifted, for example an amplifier that warms up
- Wizard Amplifier: every curve has its frequency at its left end. The legend is off there, its button shows it
- 24 clearly different colors for the curves in all plots, in the dark and in the light theme. After that the colors come again with another line pattern. The choice of a color shows all of them as small squares

## v1.13 (December 2026)

First version on GitHub.

- Calibration: "Cable loss" is now "External loss", because it is also for attenuators, amplifiers and filters
- External loss: any number of them can be in series at the same connector. The correction is their sum at every frequency; outside its own frequencies a loss counts as 0 dB (before, the value at the end was used)
- External loss: the name is changed in the list itself. Beside it is the place (input or generator, and the connector), and below the list only the table of the selected loss
- External loss: the plot also shows the total for a connector with more than one loss, with only the checked ones

## v1.12 (December 2026)

- Audio: with the same settings for both circuits there are only two cards, "AF OUT / AUX 2 (output)" and "AF IN / AUX 1 (input)". Signal, level, range, coupling, band and weighting are the same for both; only the switches are separate. This is now also possible for the values against time and for sweeps
- Audio: with "Each its own" there are four cards, and in a sweep AUX 2 can have its own level or its own frequency
- Calibration, Cable loss: the selected table is clearly marked, and its settings are in a frame with the same color. A long list of tables can be scrolled
- Calibration, Frequency response: the selected reference is shown in a plot, and a direct connection can be used as a cable loss table. When both are used, the loss counts once
- Response: a remark when the cable loss tables were changed after the calibration

## v1.11 (December 2026)

- Audio: the settings are where they belong. What is measured is in the first card, the level of the signal in the card of the output, and range, 0 dB and waiting time in the card of the input
- Audio, multitone: frequency, level and limits of the tones are changed in the table itself. It shows the levels of both outputs, and it follows the settings: with the same level for all tones, or the same settings for both circuits, one change is for all of them
- Audio: a box at the top tells what is measured now, with a bar and the time that is left; results of sweeps and harmonics are shown for both inputs
- Response, Component: the buttons Series and Shunt stay, the one that is used is marked
- The list with stored curves closes when its last curve is removed; pages without curves do not have its button any more
- The drop-down lists are wide enough for all their texts
- The icon of v1.01 to v1.08 is back

## v1.10 (December 2026)

- Spectrogram and vector diagram are smooth pictures: noise is an even area instead of a pattern of blocks, and lines keep their sharpness and their level
- Persistence can be shown alone, without the last spectrum
- Power meter: the limits are always visible in the plot, also in Power against time and with a relative reading
- List of the generator: frequency and level are changed in the table itself; "Use the list" is at the top of the settings
- Audio, multitone: both circuits get the same tones and the same 0 dB, unless they are set to have their own
- Legends are in the plot at the upper right and transparent, so the plots are larger
- The list of stored curves can be opened when it is still empty
- Response: only the card of generator 1, because only this one makes the sweep
- Page Signal: SINAD, distortion and modulation frequency are also right when the record has only a few periods of the modulation

## v1.09 (December 2026)

- Waterfall and time plots: an icon and a menu item to follow the newest measurement again
- Range of every input field at the top of its tooltip; a number without a letter is always in the base unit
- List of the generator: steps upward, downward, or both
- Highest input power of RF 1 from the options of the connected unit, and the range at every choice of a connector
- "What's this?" and the help with typical values, examples, and every button and menu
- All plots can be resized
- 32-bit (x86) version next to the 64-bit one, for example for a GPIB interface with only a 32-bit driver
- Licenses of all libraries in the window About and in the help
