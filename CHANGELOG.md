# Changes

## v1.19 (January 2027)

**Virtual cables for the simulator**

With the simulator you now choose yourself what is connected, on the page Connections:
- Cables from any output to any input that fits, such as RF 3 OUT to RF 2, RF 1 to RF 4 IN or AF OUT to AF IN, and signals from outside: an antenna, oscillators, transmitters and noise sources
- Each cable has its own external loss: one value, a usual cable, or a table of loss against frequency. The table can be typed, come from a CSV or S2P file, or from a curve, reference or external loss of the program. So a device that was measured with the real unit can stay in the simulator
- Parts in a cable: filters, attenuator, amplifiers, mixer, crystal, inductor, capacitor and bridges
- The cables are drawn between the connectors, and the card CMU 200 warns when nothing is connected to the input in use
- The wizards use your own virtual device when it is between the connectors that they use
- This replaces the list "Simulated part" in the card CMU 200; older settings are converted
- The simulator now takes the external losses in the settings into account, as the real unit does

**Corrected, also for the real unit**
- Calibration, external loss: a file with the gain of an amplifier (S2P with a positive S21, or a CSV file with a gain) was taken as a loss. It is now a gain. Please check such a table if you opened one with an older version

## v1.18 (January 2027)

**Only choices that fit**

Every drop-down menu now only has what makes sense in the chosen mode. When another setting makes a choice impossible, the program corrects it and tells so in the status bar.

These combinations could give a wrong result before:
- Response, Reflection: no gain, no |Z| and no receiver at another frequency any more. New: reflection in dB (S11), and the limits between which the impedance is
- Response, harmonics: shown as 2nd or 3rd harmonic with its highest and lowest value, no longer as a gain with a pass band
- Response and wizards: generator and input can no longer be the same connector, which measured the CMU 200 itself
- RF 4 IN: no wideband power and no wideband trigger, because it has no detector for them
- Power: the bandwidth is never wider than the frequency, and at most 1 MHz with the frequency counter
- Signal: at low frequencies the record cannot go past 0 Hz, where the mirror image of the signal comes in
- Audio: a sweep, Multitone and Harmonics do not use the weighting, and only the bands that let all tones through
- Generator 1: only modulation filters that are wide enough for the modulation
- Wizards: no resolution that is wider than the range; 9 kHz only up to 30 MHz

Only less confusing:
- Audio: DC voltage only with the coupling DC, no gain with a sweep of the RF level, and a tone that is off is no reference
- Signal: "Turned by" and "Differential" only for the modulations where they do something
- Modulations and filters of an option (K14, K29, U65) only when the unit has it
- Wizards for radios and amplifiers: only the plots of what was measured
- Calculate with curves: a curve cannot be combined with itself

## v1.17 (January 2027)

(v1.16 was only a test version: its changes are here too.)

**New: radios and oscillators**
- Wizard FM transceiver: power, frequency error, deviation, limiter, distortion, hum and noise of the transmitter; sensitivity, frequency response and squelch of the receiver (option B41)
- Wizard FM broadcast receiver: signal to noise in mono and stereo, separation, pilot tone, distortion, frequency response and sensitivity (options K14 and B41)
- Wizard Receiver: selectivity and blocking, with both generators or with one signal, also the image frequency (option B41)
- Wizard Oscillator stability: frequency error, drift, time error and Allan deviation, with a large number to adjust a 10 MHz reference
- Generator 1: FM from AUX 1, live. A microphone with an amplifier, a PC or a music player modulates the generator (option K29)
- Signal: the card Sound plays the demodulated record on the loudspeaker of the PC, or saves it as a WAV file

**New: calibration**
- Below 10 MHz: measures how much your own unit differs, in 10 seconds and without cables, or with a short cable
- Noise: at all level settings at once, so the noise is always subtracted with the automatic level
- In the unit: starts the calibrations of the menu Maintenance (audio, FM modulation, settling time and others). Only after a question, because the unit overwrites its stored data

**More exact**
- Wizard Phase noise: shows the limit of the CMU 200 itself, and the sign ≤ where the unit is the limit. Before, the first record after a change could be wrong, and a strong signal gave a much too high value
- Power: the selective power is the average, also of a modulated signal. Before, every reading was one moment of the modulation. The wideband power is marked as the peak power that it is
- Spectrum, harmonics: the table follows every spectrum, with THD (only harmonics) and THD + N apart from each other, in dBc and in per cent. The automatic level keeps 14 dB of reserve, so the receiver makes less harmonics itself
- Automatic level: also looks at strong signals outside the measured part, which would overload the receiver
- Response: single wrong points of a calibration are measured again. A calibration can also be used for a sweep with other frequencies near 1200 and 2200 MHz, where the unit makes small level steps
- Wizard Antenna or input match: the best match takes the directivity of the bridge into account, with the sign "at least" where the bridge is the limit
- Wizard Mixer: leaves out the points where the oscillator itself arrives; text for active mixers
- Wizard Filter: tells when the gain is above the edge again behind a dip
- Wizard Component: careful with values that depend on a few hundredths of a dB

**Changed**
- Response: "Stack" draws the curve of every next level some dB higher, with a note in the plot. "Wait initial" gives a device time to settle after the generator was switched on. The field Level is hidden when several levels are measured
- Power: a card Statistics with the number of readings that count. Fields that do nothing in the chosen mode are not shown. Reset and the waste bin for the plot are apart
- Signal: how many records count for the peak; k and M in the field Symbol rate; the spectrogram also works with many FFT points; the axes never change to automatic by themselves
- Time: the steps of the shown part go up to the whole memory
- Generator 1: the plot of the list is beside the table, and both the settings and the table can be hidden
- Unit: search in the options and in the settings that were found; selected lines can be copied
- Self-tests: Select all and Deselect all; the cables are asked before the start; results of both connectors; a PDF report
- Lists: a click between two items chooses one of them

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
