<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-the-generator"></a>

# The generator

[Reference](README.md) · [Help](../HELP.md)

[Generator (generator 1)](#ref-generator) · [Start or stop the generator (F4)](#ref-generator-on) · [Output of the generator](#ref-generator-output) · [Frequency](#ref-generator-frequency) · [Level](#ref-generator-level) · [Start or stop generator 2 (Shift + F4)](#ref-generator2-on) · [Page Generator 1](#ref-tab-generator) · [Page Generator 2](#ref-tab-generator2) · [Modulation](#ref-modulation) · [FM stereo](#ref-stereo) · [FM from AUX 1, live](#ref-live-fm) · [Frequency hopping](#ref-hopping) · [Pulse modulation](#ref-pulse-modulation) · [Signal quality](#ref-signal-quality) · [Generator 2](#ref-second-generator) · [Two tones](#ref-two-tones) · [List: steps through frequencies by itself](#ref-list-mode) · [I/Q and IF interface (option B17)](#ref-iq-interface) · [Clock at REF OUT 2](#ref-clock-output)

<a id="ref-generator"></a>

### Generator (generator 1)

The most used settings of the signal generator, on every page. All other functions are on its own page. When the program connects, it reads what the generator does now.

With the option B95 or B96 the unit has a second generator. Then the names are Generator 1 and Generator 2, and each one has its own button at the top, its own card and its own page.

#### Data sheet

|  | Value |
|---|---|
| Frequency | 100 kHz to 2.7 GHz, steps of 0.1 Hz |
| Error of the level, 20 to 35 °C | Less than 0.6 dB (0.8 dB above 2.2 GHz, and at RF 3 OUT below 450 MHz), from 10 MHz |
| Steps of the level | 0.1 dB, the same again within 0.01 dB |
| Harmonics | 20 to 30 dB below the signal: put a low-pass filter behind it when that matters |
| Other unwanted lines | More than 40 dB below the signal |
| Phase noise | Below −100 dBc/Hz from 20 kHz, −110 dBc/Hz from 250 kHz |
| Settles | In 0.4 ms after another frequency, 4 µs after another level |

#### Typical use

| Task | Output | Level |
|---|---|---|
| Receiver: is it still understandable? | RF 2 | −120 to −100 dBm |
| Receiver: signal in the middle of its range | RF 2 | −60 dBm |
| Filter or cable | RF 3 OUT | 0 dBm |
| Amplifier with 20 dB gain | RF 3 OUT | −30 dBm |
| Oscillator for a ring mixer | RF 3 OUT | +7 to +13 dBm |

**Never let anything send power back into an output.** Take care with a transceiver: a transmitter that is keyed by accident gives 5 W or more into the generator. Put an attenuator of 20 or 30 dB in between: then the power that comes back stays below the 2 W of RF 2, and its receiver test still works. Never connect it to RF 3 OUT.

#### Buttons

| Name | What it does |
|---|---|
| [Stop](#ref-generator-on) | Starts or stops generator 1 (F4) |
| One step up | The step is the last digit that you can choose in the list beside it. The same as the wheel of the mouse above the number. |
| One step down | The step is the last digit that you can choose in the list beside it. The same as the wheel of the mouse above the number. |

#### Settings

| Name | What it does |
|---|---|
| [Output](#ref-generator-output) | Connector with the signal of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| [Frequency](#ref-generator-frequency) | Range: 100 kHz … 2.7 GHz<br>Frequency of the generator. The unit sets it in steps of 0.1 Hz. |
| Step | Range: 100 mHz … 1 GHz<br>Size of a step of the frequency, for the buttons with minus and plus |
| [Level](#ref-generator-level) | Range: −90 … 13 dBm at RF3<br>Level at the output, after the external loss |
| [External loss](measuring.md#ref-external-loss) | Range: −50 … 90 dB<br>Loss of a cable or attenuator behind the output: the generator gives more, so the level is correct behind it |

<a id="ref-generator-on"></a>

### Start or stop the generator (F4)

The triangle starts the generator, the square stops it. The button is green when the output is on; the button at the top and the one in the card do the same.

During a frequency response the program controls the generator; afterwards it gets its own settings again. The program never starts a generator by itself when it opens or loads a setup.

#### Buttons

| Name | What it does |
|---|---|
| Generator 1 | Starts or stops generator 1 (F4). Frequency and level are in the panel at the left, everything else is on the page Generator 1. |
| Stop | Starts or stops generator 1 (F4) |

<a id="ref-generator-output"></a>

### Output of the generator

| Output | Up to 2.2 GHz | Above 2.2 GHz | Best for |
|---|---|---|---|
| RF 3 OUT | −90 to +13 dBm | to +5 dBm | Filters, amplifiers, mixers |
| RF 2 | −130 to −10 dBm | to −16 dBm | Receivers |
| RF 1 | −130 to −27 dBm | to −33 dBm | Receivers; it is the connector for strong signals too |

These are the levels that the data sheet guarantees. With the option U99, RF 1 has the levels of RF 2. The unit accepts more above 2.2 GHz (+13 dBm was still correct on one unit), but check it with the spectrum. The range below the fields is read from the unit. With modulation the highest level is lower, because the peaks of the signal need room.

RF 1 and RF 2 can be output and input at the same time: useful for a transceiver with one antenna connector. On the page Response and in the wizards they must be two different connectors, because the device is between them.

The match of the outputs is good: VSWR below 1.2 at RF 1 and RF 2, below 1.5 at RF 3 OUT (1.7 above 2.2 GHz). For very exact work put an attenuator of 6 or 10 dB at RF 3 OUT: its match is then better than 1.1.

#### Settings

| Name | What it does |
|---|---|
| Output | Connector with the signal of the generator. This unit:<br>RF 1: −137 to −27 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −137 to −10 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −90 to +13 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |

<a id="ref-generator-frequency"></a>

### Frequency

The arrows up and down, and the wheel of the mouse above the number, change the digit at the cursor. The usual channel distances: 12.5 kHz or 25 kHz (radio telephones), 100 kHz (FM broadcast), 9 kHz (AM broadcast), 8.33 kHz (aircraft).

100 kHz to 2.7 GHz, in steps of 0.1 Hz. A number without a letter is in Hz: 2.4G, 433.92M, 100k and 145000000 are all right. The arrow keys change the digit at the cursor. See [Typing a number](using-the-program-and-the-plots.md#ref-numbers).

#### Handy frequencies

| Frequency | Use |
|---|---|
| 455 kHz, 10.7 MHz, 21.4 MHz, 45 MHz | Intermediate frequencies of receivers |
| 87.5 to 108 MHz | FM broadcast |
| 144 to 146 MHz, 430 to 440 MHz | Amateur radio (2 m, 70 cm) |
| 433.92 MHz, 868.3 MHz | Remote controls, sensors |
| 1090 MHz | Aircraft (ADS-B) |
| 1575.42 MHz | GPS |
| 2400 to 2483.5 MHz | Wi-Fi, Bluetooth |

An antenna at the output transmits. That is only allowed at very low levels, or with a license for that frequency: use a cable, or a closed box.

#### Settings

| Name | What it does |
|---|---|
| Frequency | Range: 100 kHz … 2.7 GHz<br>Frequency of the generator. The unit sets it in steps of 0.1 Hz. |

<a id="ref-generator-level"></a>

### Level

The level in dBm at the connector, in 50 Ω. With an external loss it is the level behind the cable.

Below 300 kHz the generator of the unit gives less than it is told: 2.4 dB at 100 kHz, 1.1 dB at 150 kHz, 0.5 dB at 200 kHz (measured at RF 3 OUT of one unit). The program adds this for generator 1, so the level at the connector is right. The highest level is so much lower there.

| dBm | Voltage in 50 Ω | dBµV | Use |
|---|---|---|---|
| +13 | 1.0 V | 120 | Oscillator for a mixer |
| 0 | 224 mV | 107 | 1 mW: filters, cables |
| −20 | 22.4 mV | 87 | Amplifiers |
| −47 | 1 mV | 60 | Strong broadcast signal |
| −73 | 50 µV | 34 | S9 on short wave |
| −93 | 5 µV | 14 | S9 on VHF and UHF |
| −107 | 1 µV | 0 | Weak signal |
| −120 | 0.22 µV | −13 | Limit of a good FM receiver |

10 dB more is 10 times the power, 3 dB more is twice. 20 dB more is 10 times the voltage.

Below about −100 dBm the shield of the cables counts: the generator also leaks through a bad cable straight into a receiver.

#### Settings

| Name | What it does |
|---|---|
| Level | Range: −90 … 13 dBm at RF3<br>Level at the output, after the external loss |

<a id="ref-generator2-on"></a>

### Start or stop generator 2 (Shift + F4)

The triangle starts generator 2, the square stops it. It works with and without generator 1.

The unit has two limits; the program refuses such a start and tells the reason:

- Not while generator 1 makes FM, or steps through its list.
- Not with one generator at RF 1 and the other one at RF 3 OUT.

#### Buttons

| Name | What it does |
|---|---|
| Generator 2 | Starts or stops generator 2 (Shift+F4). Its frequency and level are in the panel at the left, everything else is on the page Generator 2. |
| Start | Starts or stops generator 2 (Shift+F4) |

<a id="ref-tab-generator"></a>

### Page Generator 1

All functions of the signal generator besides the ones in its card at the left: [Modulation](#ref-modulation), [Frequency hopping](#ref-hopping) and pulses, [Signal quality](#ref-signal-quality), and a [list of frequencies](#ref-list-mode). What this unit does not have is switched off, with the reason.

When the unit has two generators, the text at the right of every card tells for which one it is: "Generator 1 and 2" or "Only generator 1".

#### The boxes of this page

| Name | What it does |
|---|---|
| [Modulation](#ref-modulation) |   |
| [Hopping and pulses](#ref-hopping) |   |
| [Signal quality](#ref-signal-quality) |   |
| [List: steps through frequencies by itself](#ref-list-mode) |   |

#### Results

| Name | What it does |
|---|---|
| [Generator 1](#ref-generator) | On or off, and the kind of modulation. |
| [Frequency](#ref-generator-frequency) | The frequency of the signal, the generator or the tone, depending on the page. |
| [Level](#ref-generator-level) | The level at the output, and what it is behind the external loss. The highest value depends on the output. |

<a id="ref-tab-generator2"></a>

### Page Generator 2

The second generator (option B95 or B96). Its output, frequency, level and external loss are in its card at the left. This page has the rest: a help for [Two tones](#ref-two-tones), the ranges, and a table that tells which setting is for which generator.

The unit has one modulator for AM, DSB and SSB, so generator 2 always has the modulation of generator 1. FM, pulses, hopping and the list are only for generator 1.

#### The boxes of this page

| Name | What it does |
|---|---|
| Modulation: from generator 1 |   |
| [Two tones](#ref-two-tones) |   |
| Which setting is for which generator |   |
| [Levels and frequencies](#ref-second-generator) |   |

#### Results

| Name | What it does |
|---|---|
| [Generator 2](#ref-second-generator) | On or off, and its output. |
| [Frequency](#ref-second-generator) | The frequency of the signal, the generator or the tone, depending on the page. |
| [Level](#ref-second-generator) | The level of that highest point, also in volt and watt. |
| [From generator 1](#ref-two-tones) | The modulation that generator 2 takes over from generator 1. |

#### Buttons

| Name | What it does |
|---|---|
| Open Generator 1 | The modulation is set on the page Generator 1, for both generators |

#### Table

| Name | What it does |
|---|---|
| Columns | Setting, Generator 1, Generator 2 |

<a id="ref-modulation"></a>

### Modulation

The internal modulation of the generator, for example to test a receiver.

| Kind | What it is | Range |
|---|---|---|
| None (CW) | Only the carrier |   |
| AM | The level follows the tone | 0 to 100 %, tone up to 300 kHz |
| DSB | Two sidebands, no carrier | Tone up to 300 kHz |
| SSB | One line beside the carrier | −300 to +300 kHz |
| FM | The frequency follows the tone | Tone 1 Hz to 50 kHz, up to about 539 kHz deviation |
| FM stereo | Complete signal with pilot tone, option K14 | See [FM stereo](#ref-stereo) |
| FM from AUX 1 | Your own sound: a microphone, a PC or a player, option K29 | See [FM from AUX 1, live](#ref-live-fm) |

The data sheet guarantees FM from 10 to 440 kHz deviation with a tone of 100 Hz to 50 kHz: less than 5 % error and 2 % distortion.

#### Typical values

| Receiver | Kind | Tone | Depth or deviation |
|---|---|---|---|
| Aircraft, AM broadcast | AM | 1 kHz (or 400 Hz) | 30 % for sensitivity, 80 % for distortion |
| Radio telephone, 12.5 kHz channels | FM | 1 kHz | 1.5 kHz (at most 2.5 kHz) |
| Radio telephone, 25 kHz channels, amateur FM | FM | 1 kHz | 3 kHz (at most 5 kHz) |
| FM broadcast, mono | FM | 1 kHz | 22.5 or 75 kHz |
| SSB receiver, upper sideband | SSB | +1 kHz |   |
| Squelch tone (CTCSS) | FM | 67 to 254 Hz | 0.5 kHz |

A number without a letter is in Hz: type 1k for 1 kHz and 3k for 3 kHz.

#### Width of an FM signal

About 2 × (deviation + tone frequency), the rule of Carson. With 3 kHz deviation and a tone of 1 kHz that is 8 kHz; for broadcast with 75 kHz and 15 kHz it is 180 kHz. The [modulation filter](#ref-signal-quality) must be wider than this.

The list only has the kinds that the connected unit can make: without K14 no FM stereo, without K29 no FM from AUX 1.

After a change the unit needs about a quarter of a second. With AM the highest level is lower, because at 100 % the peaks are 6 dB above the carrier.

#### Settings

| Name | What it does |
|---|---|
| Kind | The internal modulation of the generator. FM stereo and FM from AUX 1 are only there when the unit has the option for it.<br>Choices: None (CW) · AM · DSB: two sidebands, no carrier · SSB: one sideband · FM · FM stereo · FM from AUX 1 |
| Offset | Range: −300 … 300 kHz<br>Distance of the line from the carrier frequency: −300 to +300 kHz, minus is the lower sideband |
| Mod. frequency | Range: 0 … 300 kHz<br>Modulation frequency, 0 to 300 kHz |
| Depth | Range: 0 … 100 %<br>Modulation depth of AM |
| Deviation ± | Range: 0 … 538.86 kHz<br>Peak deviation, 0 to 538.86 kHz |
| [Pilot deviation](#ref-stereo) | Range: 0 … 100 kHz<br>Deviation by the pilot tone of 19 kHz; 6.75 kHz is normal |
| [Audio frequency](#ref-stereo) | Range: 1 … 15 kHz<br>1 to 15 kHz |
| [Audio deviation](#ref-stereo) | Range: 0 … 100 kHz<br>Deviation by the tone; together with the pilot 75 kHz is the limit of a broadcast transmitter |
| [Tone in](#ref-stereo) | Choices: Both channels (mono) · Left · Right |

<a id="ref-stereo"></a>

### FM stereo

A test signal for FM receivers (option K14): a tone left, right, or in both channels, with a pilot tone of 19 kHz.

| Setting | Usual value |
|---|---|
| Pilot deviation | 6.75 kHz (9 % of 75 kHz) |
| Audio frequency | 1 kHz |
| Audio deviation | 67.5 kHz for full modulation, 40 kHz for a normal level |

Pilot and tone together must stay below 75 kHz: that is the limit of a broadcast transmitter.

#### Channel separation of a receiver

1. Tone in: Left. Measure the audio of the left and of the right output of the receiver, for example with AF IN and AUX 1 on the page Audio.
2. The difference in dB is the separation. A good receiver has 35 to 45 dB.
3. The same with Tone in: Right.

#### Settings

| Name | What it does |
|---|---|
| Pilot deviation | Range: 0 … 100 kHz<br>Deviation by the pilot tone of 19 kHz; 6.75 kHz is normal |
| Audio frequency | Range: 1 … 15 kHz<br>1 to 15 kHz |
| Audio deviation | Range: 0 … 100 kHz<br>Deviation by the tone; together with the pilot 75 kHz is the limit of a broadcast transmitter |
| Tone in | Choices: Both channels (mono) · Left · Right |

<a id="ref-live-fm"></a>

### FM from AUX 1, live

The sound at the connector **AUX 1** modulates generator 1: a microphone with an amplifier, the line output of a PC, or a music player. So you hear in a receiver what you say or play. It needs the option K29 (AMPS).

#### How to use it

1. Connect the sound to AUX 1 (not AF IN). The program does not hear it, so set its level yourself.
2. Modulation: FM from AUX 1. Type the deviation that you want; the text below tells the voltage that gives it.
3. Start the generator.

| Voltage at AUX 1 | Peak deviation |
|---|---|
| 0.05 V | 1.4 kHz |
| 0.1 V | 2.8 kHz |
| 0.18 V | 5 kHz |
| 0.7 V | 19.8 kHz: the most |

- The voltages are r.m.s. values of a sine wave. Above 0.7 V the tops are cut off.
- From 100 Hz to about 4 kHz: enough for speech, not for music in good quality.
- Distortion and noise are about 0.5 % (measured on one unit: SINAD 44 to 50 dB).

#### Not possible together

Generator 2, hopping, pulses and the list do not work with it. AF OUT is silent, and the page Audio cannot measure AUX 1 meanwhile. AF IN works: connect the loudspeaker output of the receiver there to measure it.

Do you want to measure a receiver? A steady tone is better for that: choose FM, or use the [wizard FM transceiver](wizards.md#ref-wizard-transceiver).

#### Settings

| Name | What it does |
|---|---|
| Deviation ± | Range: 100 Hz … 19.8 kHz<br>The peak deviation that you want. The program cannot set it: it tells the voltage at AUX 1 that gives it. |

<a id="ref-hopping"></a>

### Frequency hopping

The generator jumps between two frequencies every 577 µs. The time is fixed in the unit. "Hop to" is the distance of the second frequency; minus is below the carrier.

#### Use it for

- A receiver or a filter that must be fast: how does it settle after a jump?
- Your own synthesizer or AFC: does it follow?
- Two channels at nearly the same time, for example 1 MHz apart: on the page Spectrum with the maximum curve both lines are visible.

Look at a jump on the page [Signal](page-signal.md#ref-tab-signal) in the view Frequency, with a bandwidth that is wider than the hop.

#### Settings

| Name | What it does |
|---|---|
| Frequency hopping | The generator jumps between two frequencies<br>Two frequencies, one after the other, each a few milliseconds: for a test of a synthesizer or a receiver. |
| [Pulse modulation](#ref-pulse-modulation) | Switches the signal on for 577 µs and off for 577 µs, about 90 dB down<br>For the test of detectors, the trigger, or the rise time of a filter. |
| Hop to | Range: −2.6999 … 2.6999 GHz<br>Distance of the second frequency from the carrier; the result must be between 100 kHz and 2.7 GHz |

<a id="ref-pulse-modulation"></a>

### Pulse modulation

Switches the signal on for 577 µs and off for 577 µs, about 90 dB down. The time is fixed in the unit (it is the time slot of GSM).

The average power is then 3 dB lower than the power in the pulse.

#### Look at the pulses

On the page Power choose [Power against time](page-power.md#ref-burst) with:

| Setting | Value |
|---|---|
| Trigger | Power, wideband |
| Bandwidth | 1 MHz |
| Length | 2 ms |
| Start | −100 µs |

The spectrum of a pulsed signal has lines at a distance of 867 Hz (1 / 1.154 ms). With a resolution of 100 Hz you see each of them.

#### Settings

| Name | What it does |
|---|---|
| Pulse modulation | Switches the signal on for 577 µs and off for 577 µs, about 90 dB down<br>For the test of detectors, the trigger, or the rise time of a filter. |

<a id="ref-signal-quality"></a>

### Signal quality

- **Modulation filter**: 30 kHz, 300 kHz or off. A narrow filter takes away noise and unwanted lines beside the carrier. The modulation must fit in it, so the list only has filters that are wide enough. When a change makes the modulation wider than the filter, the program takes the next one and tells it.
- **Low spur mode**: reduces the phase noise of the generator. The unit is within its data sheet with and without it.

| Signal | Filter |
|---|---|
| No modulation, for a clean carrier | 30 kHz |
| AM, SSB with a tone up to 15 kHz | 30 kHz |
| Radio telephone FM (3 to 5 kHz) | 30 kHz |
| FM broadcast (75 kHz) | 300 kHz |
| FM with more than 100 kHz, your own I/Q signals | Off |

#### Settings

| Name | What it does |
|---|---|
| Modulation filter | Filter of the modulator: suppresses noise and unwanted lines at both sides of the carrier. Only the filters are there that let the whole modulation through: it needs twice the modulation frequency, with FM twice the sum of deviation and modulation frequency.<br>Use Off for your own I/Q signals that are wider than 300 kHz.<br>Choices: 300 kHz (normal) · 30 kHz · Off: broadband |
| Low spur mode | Reduces the phase noise of the generator. The unit is within its data sheet with and without it.<br>Listen or look which one is better for your measurement: less noise close to the carrier, or fewer weak lines beside it. |

<a id="ref-second-generator"></a>

### Generator 2

A second signal (option B95 or B96) from 350 to 550 MHz, 700 to 1100 MHz and 1400 to 2200 MHz, in steps of 2.5 kHz. The level has steps of 1 dB.

- At the same connector as generator 1 both signals are added: a [two-tone signal](#ref-two-tones) without a combiner.
- At another connector it can be the oscillator of a mixer. RF 1 together with RF 3 OUT is not possible.
- AM, DSB and SSB of generator 1 are also at generator 2; the highest level is then 8, 5 or 2 dB lower. With FM it cannot work.
- External loss: its own cable or attenuator. The output gives more, so the level is right behind it.

| Output | Range without modulation |
|---|---|
| RF 1 | −110 to −28 dBm |
| RF 2 | −90 to −14 dBm |
| RF 3 OUT | −70 to +9 dBm |

Its level is less accurate than that of generator 1: at one unit it was up to 5 dB too low below −22 dBm. Measure it with the spectrum when it matters. The wizard [Intermodulation](wizards.md#ref-wizard-intermodulation) makes both tones equal by itself.

#### Buttons

| Name | What it does |
|---|---|
| [Start](#ref-generator2-on) | Starts or stops generator 2 (Shift+F4) |
| One step up | The step is the last digit that you can choose in the list beside it. The same as the wheel of the mouse above the number. |
| One step down | The step is the last digit that you can choose in the list beside it. The same as the wheel of the mouse above the number. |

#### Settings

| Name | What it does |
|---|---|
| Output | Connector with the signal of generator 2. At the connector of generator 1 the two signals are added: a two-tone signal without a combiner. This unit:<br>RF 1: −110 to −28 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 2: −90 to −14 dBm. A signal from outside: at most 2 W (+33 dBm).<br>RF 3 OUT: −70 to +9 dBm. Only an output: never connect a signal here.<br>Choices: RF 1 · RF 2 · RF 3 OUT |
| Frequency | Range: 350 … 550 MHz, 700 … 1100 MHz or 1400 … 2200 MHz<br>Frequency of generator 2, in steps of 2.5 kHz. Between these three bands it cannot make a signal. |
| Step | Range: 2.5 kHz … 1 GHz<br>Size of a step of the frequency, for the buttons with minus and plus; a multiple of 2.5 kHz |
| Level | Range: −70 … 9 dBm at RF3<br>Level at the output of generator 2 after the external loss, in steps of 1 dB |
| [External loss](measuring.md#ref-external-loss) | Range: −50 … 90 dB<br>Loss of a cable or attenuator behind the output of generator 2: it gives more, so the level is correct behind it |

#### Table

| Name | What it does |
|---|---|
| Columns | Output, Level, Remark |

<a id="ref-two-tones"></a>

### Two tones

Gives generator 2 the output and the level of generator 1, and the frequency of generator 1 plus the distance. It does not start a generator.

#### What for?

Two clean tones at the input of a device that is not perfectly linear give new lines beside the tones: the third order products at 2 × f1 − f2 and 2 × f2 − f1. With tones at 1000 and 1001 MHz they are at 999 and 1002 MHz. Nothing can filter them away, because they are in the channel itself.

| Device | Distance |
|---|---|
| Receiver, two strong stations | 20 or 25 kHz |
| Power amplifier, SSB | 1 or 2 kHz is usual; the smallest here is 2.5 kHz |
| Wideband amplifier, mixer | 1 MHz |

For an amplifier, use the wizard [Intermodulation](wizards.md#ref-wizard-intermodulation): it measures the products and calculates the IP3.

#### Buttons

| Name | What it does |
|---|---|
| Set generator 2 | Gives generator 2 the output and the level of generator 1, and this distance in frequency. It does not start a generator.<br>Then switch both on: two equal tones, for the intermodulation of an amplifier. |

#### Settings

| Name | What it does |
|---|---|
| Distance | Range: −1.85 … 1.85 GHz<br>Frequency of generator 2 above that of generator 1; minus is below it |

<a id="ref-list-mode"></a>

### List: steps through frequencies by itself

The unit steps through a list of up to 500 frequencies with their levels, 0.5 to 100 ms each, much faster than with separate commands (option K47). At the end of the list it starts again.

#### How to use it

1. Fill the list: type From, To, the levels and the number of steps, and press "Fill the list". Or add steps with the plus, or load a CSV file with two columns: frequency and level.
2. Change single steps in the table itself, see below.
3. Choose the time per step.
4. Tick "Use the list instead of the fixed frequency". This is only possible with **at least one step in the list**.
5. Start the generator.

#### Change a step

Click on a frequency or a level in the table and type the new value. When the list is in use, the generator gets it at once.

| Key | What happens |
|---|---|
| Enter, arrow down | The value is used, and the same field of the next step opens |
| Arrow up | The same for the step above |
| Tab, Shift + Tab | The next or the previous field |
| Esc | The field closes without a change |

A click on the number of a step only selects it, for the plus and for the garbage can.

The plot is at the right of the table. The two buttons above it hide the settings of the list or the table, so there is more room for the plot; drag the space between them for other sizes.

#### Direction

| Direction | The list | 11 steps from 100 to 200 MHz |
|---|---|---|
| Upward | From low to high, then it jumps back | 11 steps |
| Downward | From high to low, then it jumps back | 11 steps |
| Upward and downward | Up and down again, without a jump | 20 steps: 11 up and 9 down |

Upward and downward needs more steps than you type, because the way back has steps too; both ends are in it once. The list has room for 500, so with this direction 251 steps is the most.

#### Spacing and level

- Equal steps: the same distance in Hz. Logarithmic: the same ratio, for a range of a decade or more.
- With different levels at both ends, the level changes evenly in dB. So you can correct a cable that loses more at high frequencies.

#### Examples

| Task | From, to | Steps | Time |
|---|---|---|---|
| Quick view of a filter, with the maximum curve of the spectrum | Its range | 200 | 5 ms |
| Does a receiver with scanner stop at a signal? | 144 to 146 MHz | 81 (25 kHz) | 100 ms |
| Slow sweep over a resonance, up and down | ±1 % | 100 | 20 ms |
| Test of a frequency counter | Any 3 frequencies | 3 | 100 ms |

For an exact curve of a filter, the page [Response](page-response.md#ref-tab-response) is better: there the receiver follows the generator.

For a step that is longer than 100 ms, put the same frequency in the list several times.

#### Buttons

| Name | What it does |
|---|---|
| Show the settings of the list | Without them there is more room for the table and the plot. |
| Show the table with the steps | Without it there is more room for the plot. |
| Fill the list | Replaces the list by these steps<br>The present list is replaced. |
| Add a step after the selected one | The new step gets the values of the selected one; its frequency opens at once, so you can type the new one. Without a selection it comes at the end. |
| Remove the selected step (Delete) | Click on a row first. The other steps move up. |
| Empty the list | Takes all steps away. The check mark that uses the list is then switched off, because a list needs at least one step. |
| Load a CSV file with frequency and level | Two columns: frequency in Hz and level in dBm. The units allow at most 500 steps. Files that were made with the button Save fit exactly. |
| [Copy or save the numbers (CSV) or the picture](using-the-program-and-the-plots.md#ref-export) | The menu: copy the picture, save it (PNG, JPEG, BMP, SVG), copy the numbers for a spreadsheet, or save them as a CSV file with all settings in its first lines. |

#### Settings

| Name | What it does |
|---|---|
| Use the list instead of the fixed frequency | Cannot be checked now: the list is empty.<br>First put at least 1 step in the list: with "Fill the list", with the plus, or from a file. With an empty list this cannot be checked.<br>Checked: while the generator is on, the unit steps through the list by itself and starts again at the end. Frequency and level of the card Generator are not used then. |
| Time per step | Range: 500 µs … 100 ms<br>Time that the generator stays at every step. For a longer step put the same frequency in the list several times. |
| From | Range: −90 … 13 dBm<br>Level at this frequency |
| To | Range: −90 … 13 dBm<br>Level at this frequency. Between the two ends the level changes evenly in dB. |
| Steps | Range: 1 … 500<br>Number of steps in one direction, both ends included. Upward and downward together need more steps: 11 steps up and 9 down again make 20.<br>The list has room for 500 steps. |
| Direction | The order of the frequencies.<br>Upward: from the lowest to the highest frequency. The list then starts again, so the frequency jumps back.<br>Downward: from the highest to the lowest.<br>Upward and downward: up, and then down again without a jump. This gives more steps than the number at Steps. The highest and the lowest frequency are there once, because the list starts again at once.<br>Choices: Upward · Downward · Upward and downward |
| Spacing | Equal steps: the same distance in Hz between two steps.<br>Logarithmic: the same ratio between two steps, for a range of a decade or more.<br>Choices: Equal steps · Logarithmic |

#### Table

| Name | What it does |
|---|---|
| Columns | No., Frequency, Level |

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

<a id="ref-iq-interface"></a>

### I/Q and IF interface (option B17)

The option B17 has connectors at the rear for the signals inside the unit. A unit without it does not show these functions.

| Choice | The unit becomes |
|---|---|
| Generator: I/Q inputs | A vector modulator for your own signals, up to 2.7 GHz |
| Receiver: also to the I/Q outputs | A down-converter to zero, for an oscilloscope or your own receiver |
| Receiver: I/Q inputs | An analyzer for your own I/Q demodulator |
| IF connectors | A receiver or generator with your own filter in its path |

#### Levels (data sheet)

| Connector | Value |
|---|---|
| I/Q inputs | ±0.5 V peak in 50 Ω, 0 to 2.5 MHz |
| I/Q outputs | ±1 V peak without load, 50 Ω, 0 to 2.5 MHz |
| IF 3 RX | 10.7 MHz; input up to +2 dBm, output up to +4 dBm |
| IF 3 TX | 13.85 MHz; input and output up to −5 dBm |

- The error between I and Q is below 2 %, the offset below 4 mV: the carrier is 40 dB down, the other sideband 40 to 45 dB.
- Below 1200.1 MHz I and Q change places inside the unit. When the spectrum is mirrored, swap the two cables.
- With the receiver at the I/Q or IF inputs, the page Spectrum cannot measure and a power trigger does not work. Use the page Signal, with the highest level at Fixed.

The wizard [I/Q and IF interface](wizards.md#ref-wizard-iq) shows how to connect everything.

#### Settings

| Name | What it does |
|---|---|
| Receiver | Where the signal of the receiver comes from, and where it also goes to (option B17)<br>Choices: RF input (normal) · RF input, also to the I/Q and IF outputs · I/Q inputs · IF input, through the I/Q connectors · IF output to IF input |
| Generator | Where the signal of the generator comes from, and where it also goes to (option B17)<br>Choices: RF output (normal) · RF output, also to the I/Q and IF outputs · I/Q inputs · IF input, through the I/Q connectors · IF output to IF input |

<a id="ref-clock-output"></a>

### Clock at REF OUT 2

A clock of 40 MHz divided by a whole number from 1 to 32: 40, 20, 13.33, 10, 8, 6.67, 5 MHz and so on, down to 1.25 MHz. More than 1 V peak to peak.

#### Use it for

- 10 MHz as a second reference output for another instrument.
- A clock for a logic circuit or a microcontroller under test, locked to the reference.
- A simple test signal: its edges are fast, so it also has harmonics up to some hundreds of MHz.

#### Settings

| Name | What it does |
|---|---|
| Clock | Frequency of the clock<br>Choices: 40 MHz (40 MHz / 1) · 20 MHz (40 MHz / 2) · 13.333 MHz (40 MHz / 3) · 10 MHz (40 MHz / 4) · 8 MHz (40 MHz / 5) · 6.6667 MHz (40 MHz / 6) … 1.25 MHz (40 MHz / 32) |
| On | A digital clock at the connector REF OUT 2, for example for a logic circuit |
