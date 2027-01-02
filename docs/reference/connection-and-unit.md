<!-- Made from the help file of the program by make-docs.py: change the texts in source/Cmu200Control/Help. MIT License, Copyright (c) 2026 Wim Huyghe. -->

<a id="refgroup-connection-and-unit"></a>

# Connection and unit

[Reference](README.md) · [Help](../HELP.md)

[Connection](#ref-connection) · [Virtual cables](#ref-simulator) · [Page Unit](#ref-tab-unit) · [Page Connections](#ref-tab-connections) · [Clock of the unit](#ref-unit-clock) · [Hard disk of the unit](#ref-unit-disk) · [Connectors](#ref-connectors) · [Signal routing at the rear](#ref-routing) · [Options](#ref-options) · [Settings found at the connection](#ref-found-settings) · [Self-tests](#ref-self-tests) · [Reference frequency](#ref-reference)

<a id="ref-connection"></a>

### Connection

The first button at the top left. "Connect" starts the connection. When the unit is connected the button is green and tells the address, for example "Disconnect: GPIB 20"; a click ends the connection. The gear wheel chooses the interface.

#### Which interface?

| Choice | For |
|---|---|
| VISA | The Keysight or Agilent 82357B and most other GPIB interfaces |
| NI-488.2 | Interfaces of National Instruments |
| Prologix | The GPIB-USB or GPIB-ETHERNET controller |
| RS-232 | A COM port of the computer, or a USB adapter, to the connector COM 1 of the unit |
| Simulator | Trying the program without the unit, with [virtual cables](#ref-simulator) |

#### Address

The unit has address 20 from the factory. It is in the unit under MENU SELECT, Setup, Remote. "Search" lists the addresses that are in use; it sends nothing to the instruments. The program also uses secondary addresses, for the RF part and for the audio part; that needs no setting.

#### What happens at the connection

The program reads the options, the ranges of all connectors and the settings of the generators and the audio part, and goes on with them. When it disconnects or closes, the unit keeps its settings, so nothing is lost when you connect again.

A generator or audio output that is on stays on; the message at the bottom tells it. The unit then stays in remote, because it switches all its outputs off as soon as it goes to local. With all outputs off, its front panel is free after disconnecting.

When the connection is lost, the program tries again every 5 seconds and goes on.

#### RS-232

No GPIB interface is needed, but the cable must be right: a null-modem cable with the control lines. These pins of the two 9-pin connectors belong together:

| Computer | Unit (COM 1) | Signal |
|---|---|---|
| 2 | 3 | Data to the computer |
| 3 | 2 | Data to the unit |
| 5 | 5 | Ground |
| 7 | 8 | RTS to CTS |
| 8 | 7 | CTS from RTS |
| 4 | 6 | DTR to DSR |
| 6 | 4 | DSR from DTR |

With only the pins 2, 3 and 5 the unit does not answer, or only now and then.

In the unit: SETUP, Remote must be at GPIB + Com 1, and SETUP, Comm. at 8 data bits, 1 stop bit, no parity and no protocol. The baud rate is found by itself. While connected the unit works at 115200 baud; afterwards it gets its own setting back. Everything works as with GPIB, but slower: about one spectrum per second.

#### It does not connect

1. Is the unit completely started? That takes about two minutes.
2. Does Search show the address? If not: the cable, or the driver of the interface.
3. Is another program using the interface? Close it.
4. Switch on "Write all commands in the log" in the [Settings](using-the-program-and-the-plots.md#ref-settings) and look in the log what is answered.

#### Buttons

| Name | What it does |
|---|---|
| Disconnect: Simulator | Connected. A click ends the connection and gives the unit back to its own keys. It keeps all its settings.<br>Simulator |
| Connection | The interface and the address of the unit |
| [Virtual cables](#ref-simulator) | Choose what is connected to the simulated unit (page Connections)<br>Only with the simulator. Opens the page Connections, where you choose what is connected. |
| Search | Lists the addresses in use at this interface; nothing is sent to the instruments<br>Takes a few seconds. The factory address of the unit is 20. |

#### Settings

| Name | What it does |
|---|---|
| Interface | Choices: VISA (Keysight / NI) · NI-488.2 · Prologix GPIB-USB · Prologix GPIB-ETHERNET · Simulator · RS-232 (COM port) |
| Interface number | Range: 0 … 20<br>0 for GPIB0; see the settings of the VISA library |
| Address of the CMU | Range: 0 … 30<br>Primary address: MENU SELECT, Setup, Remote; 20 from the factory |
| COM port | The COM port of this computer with the cable. A USB adapter has the number that Windows gave it.<br>Choices: This computer has none |
| Port | Range: 1 … 65535<br>1234 from the factory |

<a id="ref-simulator"></a>

### Virtual cables

Only with the simulator: what is connected to the simulated unit. Every line of this list on the page [Connections](#ref-tab-connections) is one cable, with its two ends, what is in it and its loss. So you can simulate a device of your own, and prepare a measurement while the unit is in use.

1. Press the plus. The new cable is at connectors that are free.
2. Choose where it starts (From) and where it ends (To).
3. Choose what is in it (Through), and its loss.

The cables are drawn between the connectors below the list. They work at once, also while the program measures, and they are stored with the settings and in a [setup file](using-the-program-and-the-plots.md#ref-setup).

#### Examples

| To simulate | From | Through | Loss | To |
|---|---|---|---|---|
| A good cable | RF 3 OUT | Only the cable | Usual cable | RF 2 |
| An attenuator of 30 dB | RF 3 OUT | Only the cable | 30 dB | RF 2 |
| An amplifier behind which an attenuator of 10 dB protects the input | RF 3 OUT | Amplifier 20 dB | 10 dB | RF 4 IN |
| Your own filter | RF 3 OUT | Only the cable | Table | RF 2 |
| Radio stations | Antenna | Only the cable | 0 dB | RF 4 IN |
| An audio amplifier | AF OUT | Small audio amplifier | 0 dB | AF IN |

#### The ends

- A cable starts at an output of the unit, or at a signal from outside: an antenna with radio stations, oscillators, transmitters on 433.92 MHz, or a noise source.
- It ends at an input that fits: audio cables only at AF IN and AUX 1.
- Between RF 1 and RF 2 a cable works in both directions, because both are input and output. With an amplifier, a mixer or a bridge in it, it works only from its start to its end.
- An input without a cable only has noise. The card CMU 200 in the panel at the left warns about it.

#### Loss

| Choice | What it is |
|---|---|
| Value | The same loss at every frequency. A negative number is a gain |
| Usual cable | 2 to 6 dB, more at high frequencies, with the small waves of its connectors |
| Table | Loss against frequency, for a device of your own |

The loss comes behind the part: an amplifier gets the whole signal of the generator, and is overloaded as without the loss.

It works like a real attenuator. Type the same value as [External loss](measuring.md#ref-external-loss) of the input, and the level is again the one in front of the cable.

#### A device of your own

A table can be typed, one frequency with its loss on each line, or come from:

- **A CSV or S2P file**: the sheet button. Of an S2P file the curve S21 is used; its gain becomes a loss with the other sign.
- **The program**: the button with the chain. It offers the external losses of the [Calibration](measuring.md#ref-calibration), the references of the page Response, and the stored curves in dB.

So a filter that you measured once with the real unit can stay in the simulator: store its curve on the page Response, and choose it here. Between two frequencies the program calculates the values. Below the first and above the last frequency the loss stays as at the ends; this is different from an external loss, which counts as 0 dB there.

#### One connector, one cable

When a cable is connected where another one is, the other one is taken off. It stays in the list without a check mark. So a direct connection and a device can be in the list at the same time, at the same connectors: one click on the check mark changes between them.

#### In the wizards

Every step of a wizard has an example in the simulator that fits. When you have a device of your own between the output and the input that are chosen in the wizard, it takes the place of the example. The line "Simulator:" below the drawing tells what it is. Afterwards your cables are connected again.

#### FM radio and stereo receiver

These two have several connections at the same time, for radio frequency and audio. The choice at the top puts one of them in the place of all cables of the list.

#### How real is it?

The simulator has the noise, the limits and the times of a real unit. Nothing in it can be damaged, so it is the best place to try what a setting does: change the resolution or the attenuator and look at the noise. Reflections between two parts are not simulated.

#### Buttons

| Name | What it does |
|---|---|
| Virtual cables | Choose what is connected to the simulated unit (page Connections)<br>Only with the simulator. Opens the page Connections, where you choose what is connected. |
| Add a virtual cable | Only with the simulator. The new cable is at connectors that are free; when all of them have a cable, it is not connected yet. |
| Remove this cable (Delete for the selected one) | Nothing is connected there any more. To keep it in the list, take its check mark away instead. |
| Open | A CSV or S2P file with the gain or the loss of a device. So the simulator has your own device. |
| From the program | An external loss of the calibration, a reference, or a stored curve of the page Response |

#### Settings

| Name | What it does |
|---|---|
| What is connected | What is connected to the simulated unit.<br>The cables of this list: every cable has its own ends, part and loss.<br>The two receivers have several connections (radio frequency and audio), so they take the place of the list.<br>Choices: The cables of this list · FM radio 433.5 MHz · Stereo receiver 98 MHz |
| Connected | Connected. Without the mark the cable stays in the list, but it is not connected: so you can change between a device and a direct connection.<br>A connector has one cable, so another cable at the same connector is taken off. |
| From | Where the cable starts: an output of the unit, or a signal from outside: an antenna with radio stations, a transmitter on 433.92 MHz, a crystal oscillator that warms up, or a noise source<br>Choices: RF 1 · RF 2 · RF 3 OUT · AF OUT · AUX 2 · Antenna · Oscillator 1 GHz · Crystal oscillator 10 MHz · Transmitter, QPSK · Transmitter, 16-QAM · Transmitter, FSK · Remote control (on-off) · Noise source · Noise source, off |
| Through | What is in the cable. "Only the cable" has nothing but the loss beside it. Every part has the response of a real one; the crystal, the inductor and the capacitor are in series. The loss comes behind the part.<br>Choices: Only the cable · Band-pass filter 900 MHz · Low-pass filter 500 MHz · Amplifier 20 dB · Mixer, oscillator 800 MHz · Quartz crystal 12 MHz · Inductor 100 nH · Capacitor 10 pF · Bridge, open end · Bridge, short · Bridge, 50 Ω load · Bridge, antenna 868 MHz |
| Loss | The external loss of this cable, with everything that is in it.<br>Value: the same at every frequency. 0 dB is an ideal cable, a negative number is a gain.<br>Usual cable: 2 to 6 dB, more at high frequencies, with the small waves of its connectors.<br>Table: loss against frequency, typed or from a file. So any device can be simulated.<br>Choices: Value · Usual cable · Table |
| To | The input of the unit where the cable ends. Between RF 1 and RF 2 a cable works in both directions, unless there is an amplifier, a mixer or a bridge in it.<br>Choices: RF 1 · RF 2 · RF 4 IN |
| Loss in dB | Range: −60 … 150 dB<br>Loss of the cable and of everything in it: for example 20 dB for an attenuator of 20 dB. A negative number is a gain. |
| Table | One point on each line: frequency and dB, for example<br>100 MHz 0.35<br>2.7 GHz 1.8<br>A table from a spreadsheet can be pasted; a number without unit is in Hz. |

<a id="ref-tab-unit"></a>

### Page Unit

Everything about the unit itself: model, firmware, temperature, options, and the settings that were found at the connection. The unit can also test itself here, its clock can be set, and files can be copied to and from its hard disk.

#### Good to know (data sheet)

- Accurate levels need 20 to 35 °C around the unit: then the error is smaller than 0.5 to 0.8 dB. Between 5 and 45 °C it is up to 1.5 dB.
- The better reference oscillator needs 5 minutes (B11) or 10 minutes (B12) to be within its tolerance. For levels, wait half an hour to an hour.
- The unit works from +5 to +45 °C. Keep the openings of the fans free.

#### The boxes of this page

| Name | What it does |
|---|---|
| Unit |   |
| [Details](#ref-options) |   |

#### Results

| Name | What it does |
|---|---|
| Unit | The model and the firmware. |
| Temperature | The temperature inside the unit. It is steady about an hour after switching on; measure accurate levels then. |
| [Reference](#ref-reference) | The oscillator that all frequencies come from. |
| [Options](#ref-options) | How many options the unit has. |

#### Buttons

| Name | What it does |
|---|---|
| Read temperature, reference and ranges again | The unit gives them only when it is asked. The program does it by itself at the connection. |
| [Set to PC time](#ref-unit-clock) | Gives the clock of the unit the date and the time of this computer. The unit writes them in its files and on its prints.<br>Useful after the battery of the unit was empty. |

<a id="ref-tab-connections"></a>

### Page Connections

What all connectors at the front and at the rear do now and what they can do, and the signals of the connectors at the rear: the reference frequency, the clock at REF OUT 2 and, with the option B17, the I/Q and IF connectors.

Look here first when a signal is not visible: the table shows at once whether the cable is at the connector that is in use.

With the simulator there are also the [virtual cables](#ref-simulator): you choose what is connected to the simulated unit.

#### The boxes of this page

| Name | What it does |
|---|---|
| [Signal routing at the rear](#ref-routing) |   |
| [Virtual cables](#ref-simulator) |   |
| [Connectors](#ref-connectors) |   |

#### Results

| Name | What it does |
|---|---|
| [Input](measuring.md#ref-input-connector) | The connector where the signal comes in, and the highest level that it can take. |
| [Generator 1](the-generator.md#ref-generator-output) | On or off, and the kind of modulation. |
| [Generator 2](the-generator.md#ref-second-generator) | On or off, and its output. |
| [Reference](#ref-reference) | The oscillator that all frequencies come from. |
| [REF OUT 2](the-generator.md#ref-clock-output) | The clock at the connector REF OUT 2 at the rear. |
| [AF OUT](page-audio.md#ref-audio-output) | What the audio output AF OUT gives now. |

<a id="ref-unit-clock"></a>

### Clock of the unit

The date and time of the unit, and the difference from the clock of the computer. "Set to PC time" makes them equal. The unit uses its clock for the date of its files and on its prints. The measurements of this program always have the time of the computer.

#### Buttons

| Name | What it does |
|---|---|
| Set to PC time | Gives the clock of the unit the date and the time of this computer. The unit writes them in its files and on its prints.<br>Useful after the battery of the unit was empty. |

<a id="ref-unit-disk"></a>

### Hard disk of the unit

The files on the disk of the unit: for example screenshots that were stored with the keys of the unit, or files that you want to put on it.

- A double click opens a folder. The arrow goes one folder up. The button with the picture opens the folder with the screenshots.
- Copy to the computer: the files with a check mark, or the selected one.
- Copy to the unit: with the button, or drop files on the list. The program asks before it replaces a file, and it reads the size afterwards to check that the file is complete.
- Names have at most 8 letters and an extension of 3, because the unit works with DOS. Longer names are made shorter.

#### Speed

| Way | 100 kB takes about |
|---|---|
| GPIB | 0.3 s |
| RS-232 | 10 s |

#### Take care

Everything outside the folder USERDATA belongs to the software of the unit. With a wrong file there it may not start any more: make a copy first. The program warns before it changes something there. It only copies files; it does not install firmware.

<a id="ref-connectors"></a>

### Connectors

All connectors at the front and at the rear: what they do now, and what they can do. A double click opens the page with the settings of the connector. The RF ranges are read from this unit; other units can have other ranges.

#### Front, RF (N connectors, 50 Ω)

| Connector | Use | Highest input | Output |
|---|---|---|---|
| RF 1 | Transmitters, strong signals | 50 W, or only 2 W: see below | Weak: up to −27 dBm |
| RF 2 | Normal signals, input and output | 2 W | Up to −10 dBm |
| RF 3 OUT | Only output: the strongest one | Nothing! | Up to +13 dBm |
| RF 4 IN | Most sensitive input | 0 dBm to measure, +13 dBm (20 mW) destroys it | None |

**RF 1 takes 50 W only when none of the options B95, B96 and U99 (or B99) is installed.** With one of them it takes 2 W (+33 dBm), like RF 2. The program reads the options at the connection and shows the value for this unit everywhere: in this table, at the choice of the connector, in the drawings of the wizards. Without a connection it shows the safe value, 2 W.

**Never connect a transmitter to RF 3 OUT or RF 4 IN.** A handheld radio gives 5 W: 250 times too much for RF 4 IN. The connector RF 1 becomes warm with high power; that is normal.

#### Front, other

- AF OUT and AUX 2: audio outputs, 0 to 5 V. AF IN and AUX 1: audio inputs, up to 30 V (option B41, page Audio).
- AUX 3: external trigger. Normally the signal goes to pin 8 and the ground to pin 1. Choose it as the [Trigger](page-signal.md#ref-trigger) on the page Spectrum, Signal, Power or Response.
- SPEECH, DATA 1, DATA 2: no function outside the tests of mobile phones. DATA 1 and 2 are only reserved by the maker.

#### Rear

- REF IN, REF OUT 1, REF OUT 2: see [Reference frequency](#ref-reference) and [Clock at REF OUT 2](the-generator.md#ref-clock-output).
- I/Q CH 1, IF 3 RX CH 1, IF 3 TX CH 1: only with the option B17, see [I/Q and IF interface (option B17)](the-generator.md#ref-iq-interface).
- COM 1: remote control with RS-232, see [Connection](#ref-connection).

#### What the unit cannot do

It has no command to send the demodulated AM or FM signal itself to a connector. AF OUT or AUX 2 can repeat its tone, and with the option B17 the received signal is at the rear as I and Q.

#### Buttons

| Name | What it does |
|---|---|
| Front | The connectors at the front<br>With the highest power at each connector of this unit. |
| Rear | The connectors at the rear<br>Reference, I/Q and IF connectors, with their pins. |

#### Table

| Name | What it does |
|---|---|
| Columns | Connector, Now, Range, Highest input, What it can do |

<a id="ref-routing"></a>

### Signal routing at the rear

- **Reference**: the oscillator of the unit, or an external one at REF IN. REF OUT 1 always gives the reference that is used. More: [Reference frequency](#ref-reference).
- **REF OUT 2**: a clock of 40 MHz divided by a whole number. More: [Clock at REF OUT 2](the-generator.md#ref-clock-output).
- **Receiver** and **Generator**: the way of the signal through the I/Q and IF connectors. Only with the option B17; without it these two are not shown. Orange text: the normal RF signal is replaced by the one at the rear. More: [I/Q and IF interface (option B17)](the-generator.md#ref-iq-interface).

Put Receiver and Generator back to "RF input (normal)" and "RF output (normal)" after such a measurement. Otherwise the RF connectors stay without a signal.

#### Settings

| Name | What it does |
|---|---|
| [Reference](#ref-reference) | The reference oscillator that all frequencies come from. An external one with 10 MHz from a GPS receiver or rubidium standard gives the most accurate frequencies.<br>Choices: Internal · External, at REF IN |
| [REF IN](#ref-reference) | Range: 10 kHz … 52 MHz<br>Frequency of the signal at REF IN; normally 10 MHz |
| [Clock](the-generator.md#ref-clock-output) | Frequency of the clock<br>Choices: 40 MHz (40 MHz / 1) · 20 MHz (40 MHz / 2) · 13.333 MHz (40 MHz / 3) · 10 MHz (40 MHz / 4) · 8 MHz (40 MHz / 5) · 6.6667 MHz (40 MHz / 6) … 1.25 MHz (40 MHz / 32) |
| [On](the-generator.md#ref-clock-output) | A digital clock at the connector REF OUT 2, for example for a logic circuit |
| [Receiver](the-generator.md#ref-iq-interface) | Where the signal of the receiver comes from, and where it also goes to (option B17)<br>Choices: RF input (normal) · RF input, also to the I/Q and IF outputs · I/Q inputs · IF input, through the I/Q connectors · IF output to IF input |
| [Generator](the-generator.md#ref-iq-interface) | Where the signal of the generator comes from, and where it also goes to (option B17)<br>Choices: RF output (normal) · RF output, also to the I/Q and IF outputs · I/Q inputs · IF input, through the I/Q connectors · IF output to IF input |

<a id="ref-options"></a>

### Options

The hardware and software options of this unit. "For this program" shows the ones that matter for general measurements. The other ones are for tests of mobile phones. The functions of B17 and B41, and generator 2, are not shown when the unit does not have the option.

#### What needs an option

| Option | What it is | Used for |
|---|---|---|
| B11, B12 | Better reference oscillator | Accurate frequencies everywhere |
| B17 | I/Q and IF interface | Choices Receiver and Generator on the page Connections, its wizard and self-test |
| B41 | Audio generator and analyzer | Page Audio, card Audio outputs, AF and AUX connectors |
| B95, B96 | Second generator | Generator 2, two tones, wizard Intermodulation |
| K14 | FM stereo | Stereo signals of the generator |
| K47 | List mode | The list of the generator |
| U65 | Wideband receiver | 3 and 5 MHz bandwidth on the page Signal |
| U99, B99 | RF 1 has the ranges of RF 2 | Weak signals at RF 1 |
| K29 | Tests of AMPS telephones | FM with the sound at the connector AUX 1, see [FM from AUX 1, live](the-generator.md#ref-live-fm) |

**Search** shows only the lines with the words that you type, in any column and any order. Click a line to select it, more lines with Ctrl or Shift; **Copy** or Ctrl+C takes them to the clipboard.

With B95, B96, U99 or B99 the connector RF 1 takes only 2 W, instead of 50 W: see [Connector of the input](measuring.md#ref-input-connector).

The page Signal and the wizard Phase noise do not need the option B17: they use the I/Q recorder of the receiver, which every unit has.

#### Buttons

| Name | What it does |
|---|---|
| For this program | Only the options that matter for general measurements<br>The ones that add functions here: audio, second generator, I/Q, better oscillators. |
| All options | Also the options for mobile radio tests<br>Options for GSM, CDMA and the like do not matter for this program, but tell what the unit can do by itself. |
| Settings found | The settings that the unit had when the program connected<br>Together with the state of the outputs: useful when somebody else used the unit. |
| Self-tests | Tests of the hardware of the unit: supply voltages, clocks, levels and memories of all boards |
| Hard disk | The files on the hard disk of the unit: copy them to or from the computer<br>For the pictures, protocols and settings that the unit has saved itself. System files are protected. |
| Copy the selected lines (Ctrl+C); without a selection all lines | Ctrl or Shift and a click selects several lines. |

#### Settings

| Name | What it does |
|---|---|
|   | Only the lines with these words are shown, in any column and any order. Esc: all lines again. |

#### Table

| Name | What it does |
|---|---|
| Columns | Option, State, What it is |

<a id="ref-found-settings"></a>

### Settings found at the connection

All settings that the unit had before the program changed something. The program does not put them back: the unit keeps the last settings when it disconnects.

Type one or more words in the field **Search**, for example level rf2: only the lines with all these words stay. Esc shows everything again. Ctrl+C copies the selected lines, or all lines when nothing is selected.

Use the list to see how somebody else had set the unit, or copy it before you start with an important measurement.

<a id="ref-self-tests"></a>

### Self-tests

The tests that the unit has in its menu Maintenance, started from here: supply voltages, clocks, levels and memories of all boards. Mark the tests and press "Run the tests". Select a test to see its measured values, the allowed values, and what to look at when it fails.

- **Select all** and **Deselect all** set all check marks at once.
- The measurement and the generators stop during the tests. Afterwards the unit gets its settings again.
- The tests with loops give weak signals at the RF connectors. Take antennas off first.
- "Not in this unit": the board of this test is not built in.

#### Tests with cables

| Test | Cables |
|---|---|
| RF connectors with two cables | RF 1 to RF 4 IN, and RF 3 OUT to RF 2 |
| Audio part | AF OUT to AF IN, or AUX 2 to AUX 1 |

Before these tests start, the program tells which cables must be connected. Use good cables without attenuators. Without the cables the result is "failed", also when the unit is in order.

The audio test belongs to this program. It also finds an audio part that is out of step: then only tones at multiples of 375 Hz are clean. Switch the unit off and on again to cure that.

#### When to use it

- A second-hand unit: run all tests once and keep the result as CSV or as a [PDF report](using-the-program-and-the-plots.md#ref-pdf-report).
- Levels that are wrong at every connector: the tests of the RF boards.
- After an hour of warming up, because some values depend on the temperature.

#### The report

The button with the sheet makes a PDF document: an overview with the result of every test, and below it the measured and allowed values. Choose which tests must be in it: those that failed, those that passed, or both; and whether the values within the limits are listed too.

Tests that write in the memory of the unit are not in the list. The calibrations of the unit are in the window [Calibration](measuring.md#ref-unit-calibrations).

<a id="ref-reference"></a>

### Reference frequency

All frequencies, of the generators and of the receiver, come from one crystal oscillator. Its error is in every frequency that you read.

#### How accurate? (data sheet)

| Oscillator | Error | At 1 GHz |
|---|---|---|
| Standard (TCXO) | 1 ppm | 1 kHz |
| B11 (OCXO) | 0.005 ppm per day | 5 Hz per day |
| B12 (OCXO) | 0.035 ppm per year | 35 Hz per year |
| GPS receiver at REF IN | About 0.0001 ppm or better | 0.1 Hz |

#### An external reference

1. Connect it to REF IN at the rear: 0.5 to 2 V, 50 Ω, normally a sine of 10 MHz. The unit accepts 1 to 52 MHz.
2. Choose External and type the frequency.
3. "Locked" must appear; otherwise all frequencies are wrong.

REF OUT 1 gives the 10 MHz that is in use, to let other instruments run at the same frequency. Do this for every measurement with a second generator: otherwise the two signals drift from each other.

The error of the internal oscillator can also be corrected by calculation: [Calibration](measuring.md#ref-calibration), Reference frequency.

#### Settings

| Name | What it does |
|---|---|
| Reference | The reference oscillator that all frequencies come from. An external one with 10 MHz from a GPS receiver or rubidium standard gives the most accurate frequencies.<br>Choices: Internal · External, at REF IN |
| REF IN | Range: 10 kHz … 52 MHz<br>Frequency of the signal at REF IN; normally 10 MHz |
