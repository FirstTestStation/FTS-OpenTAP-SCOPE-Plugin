# FTS_SCOPE

An [OpenTAP](https://www.opentap.io/) plugin providing test steps and instrument definitions for SCPI Digital Storage Oscilloscopes. Designed for automated waveform acquisition, measurement, and validation in production test plans.

---

## Supported Instruments

| Model | Interface | Bandwidth | Sample Rate | XML Definition |
|---|---|---|---|---|
| Tektronix TBS1052B | USB / RS-232 (USBTMC) | 50 MHz | 1 GS/s | `Tektronix_TBS1052B.xml` |

Adding support for a new model requires only a new XML definition file — no C# code changes.

---

## Features

All Test Steps required to control a supported oscilloscope have been grouped under the **FTS_SCOPE** group in the OpenTAP Editor:

- **FTS_SCOPE**: Group of Test Steps to configure vertical, horizontal, trigger, acquire, math, FFT, cursor, and zoom settings; perform measurements, counter readings, trend plots, limit tests, and waveform transfer/comparison; save and recall instrument setups; and send or query any SCPI command directly.
- **Validation**: An included OpenTAP test plan (`Tektronix_TBS1052B_Validation.TapPlan`) exercises every test step against a real TBS1052B across 256 steps — see [Validation](#validation).
- **Pre-built Package**: Released `.TapPackage` files are published on the GitHub Releases page, ready to install without building from source — see [Build](#build).

---

## Test Steps Reference

### FTS_SCOPE

A typical sequence starts with **Scope Vertical** and **Scope Horizontal** to configure channel and timebase settings, followed by **Scope Trigger** and **Scope Acquire** to capture a waveform, then **Scope Measure** or **Scope Query** to read back and validate results. Specialized steps cover cursors, math, FFT, counters, trend plots, limit testing, waveform transfer/comparison, save/recall, and direct SCPI access.

| Step Name | Description |
|-----------|-------------|
| **Scope Vertical** | Configures channel vertical scale, position, coupling, bandwidth limit, invert, and probe attenuation. Each parameter can be individually enabled or disabled. |
| **Scope Horizontal** | Configures the oscilloscope horizontal timebase scale (s/div) and horizontal trigger position. |
| **Scope Trigger** | Configures trigger type (Edge, Pulse, Video), source, slope, level, mode, coupling, holdoff, and type-specific parameters (pulse width/polarity/when, video sync/polarity/standard/line). |
| **Scope Acquire** | Controls acquisition state (Run/Stop), stop-after mode, acquire mode (Sample, Peak Detect, Average), and number of averages. |
| **Scope Channel Display / Select Source** | Enables or disables display of a channel, math, FFT, or reference waveform source. |
| **Scope Measure** | Sets the immediate measurement source and type, reads back the measured value and unit, and validates against Low/High limits. |
| **Scope Query** | Sends a SCPI query to the oscilloscope and returns the raw response. Supports String (Contains/Exact/Starts With/Ends With) or Regex validation modes, with an optional Units field for reporting. The parsed numeric value is available as an output. |
| **Scope Command** | Sends a SCPI command to the oscilloscope. Supports predefined commands, custom commands, and parameterized commands, with optional post-command validation. |
| **Scope Cursor** | Configures cursor function (VBars/HBars), source, and positions; reads back delta time, frequency, or amplitude measurements between cursors. |
| **Scope Math** | Configures the math waveform display state, arithmetic definition (e.g., CH1 + CH2), vertical scale, and vertical position. |
| **Scope FFT** | Configures FFT display state, source, window function, vertical/horizontal scale and position, and source waveform display. |
| **Scope Zoom** | Configures the zoom window state, mode, horizontal scale factor, and horizontal position. |
| **Scope Counter** | Configures the frequency counter display state and trigger level for a channel, and reads back the measured frequency. |
| **Scope Trend Plot** | Configures trend plot run/stop state, source, and measurement type per trend channel; reads back elapsed time, average/min/max statistics, vertical scale, and units. |
| **Scope Limit Test** | Configures mask/limit testing: source channel, vertical/horizontal tolerance, template source/destination, and reads back pass/fail/total counts. |
| **Scope Waveform Read/Write** | Transfers waveform data to or from the oscilloscope (ASCII or binary encoding) and saves it to a reference memory slot or file. |
| **Scope Waveform Compare** | Compares a live or reference waveform against another waveform, computing RMS error, peak deviation, and correlation coefficient. |
| **Scope Save/Recall** | Saves or recalls an instrument setup to/from internal nonvolatile memory slots or a USB flash drive file. |
| **Scope Quick Setup** | Applies a predefined combination of vertical, horizontal, and trigger settings in a single step for common test scenarios. |
| **Scope Display Control** | Configures waveform display type (Vectors/Dots), persistence, and display format (YT/XY). |

---

#### Scope Vertical — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |
| Channel | Channel to configure (e.g., CH1, CH2). |

**Vertical Scale**

| Parameter | Default | Description |
|-----------|---------|-------------|
| Set Vertical Scale | ✅ Enabled | Enable to program the channel vertical scale (volts per division). |
| Scale (V/div) | — | Selected from the instrument's supported voltage divisions. |

**Coupling / Bandwidth / Invert / Probe**

| Parameter | Description |
|-----------|-------------|
| Coupling | DC, AC, or GND coupling mode. |
| Bandwidth Limit | On (20 MHz) or Off (full bandwidth). |
| Invert | On or Off — inverts the channel vertically. |
| Probe Attenuation | X1, X10, X20, X50, X100, X500, or X1000. |

---

#### Scope Horizontal — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Timebase Scale**

| Parameter | Default | Description |
|-----------|---------|-------------|
| Set Timebase Scale | ✅ Enabled | Enable to program the horizontal timebase scale. |
| Scale (s/div) | 1 ms/div | Selected from the instrument's supported timebase divisions. |

**Horizontal Position**

| Parameter | Description |
|-----------|-------------|
| Position (s) | Enable and set horizontal trigger position offset. |

---

#### Scope Trigger — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Trigger Setup**

| Parameter | Description |
|-----------|-------------|
| Trigger Type | Edge, Pulse, or Video. |
| Source | CH1, CH2, EXT, EXT/5, or AC Line. |
| Slope | Rise or Fall (Edge type). |
| Level (V) | Trigger threshold voltage. |
| Mode | Auto, Normal, or Single. |
| Coupling | DC, AC, HF Rej, LF Rej, or Noise Rej. |
| Holdoff (s) | Minimum time before the next trigger is recognized. |

**Pulse / Video Trigger (type-specific)**

| Parameter | Description |
|-----------|-------------|
| Pulse Polarity | Positive or Negative. |
| Pulse When | Equal, Not Equal, Inside, or Outside. |
| Pulse Width (s) | Reference pulse width for the When condition. |
| Video Standard | NTSC or PAL. |
| Video Sync | All Lines, All Fields, Odd Field, Even Field, or Line Num. |
| Video Polarity | Normal or Inverted. |
| Video Line Number | Specific line to trigger on (when Sync = Line Num). |

---

#### Scope Acquire — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Acquisition**

| Parameter | Description |
|-----------|-------------|
| State | Run or Stop. |
| Stop After | RunStop (continuous) or Sequence (single acquisition). |
| Mode | Sample, Peak Detect, or Average. |
| Number of Averages | 4, 16, 64, or 128 (Average mode only). |

---

#### Scope Measure — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to read from. |
| Channel | Source channel for the measurement. |
| Measure Parameter | Selects which parameter to read back (Frequency, Period, Rise Time, Pos/Neg Width, Pos/Neg Duty Cycle, Amplitude, RMS, Peak-Peak, and others defined in the XML). |

**Limits**

| Parameter | Description |
|-----------|-------------|
| Low Limit | Minimum acceptable value. Step verdict is `Fail` if the reading is below this value. |
| High Limit | Maximum acceptable value. Step verdict is `Fail` if the reading is above this value. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Measured Value | Output — numeric reading returned by the instrument, rounded per the XML's `NbDecimalAfterPoint` setting. |
| Measured Unit | Output — engineering unit of the reading (e.g., `Hz`, `s`, `%`, `V`). |

---

#### Scope Query — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to query. |

**Command**

| Parameter | Description |
|-----------|-------------|
| Predefined Query | Select a predefined query from the instrument XML definition. Auto-fills the SCPI Query field. |
| SCPI Query | The SCPI query string to send. Auto-filled from the predefined selection, or enter a custom query. |

**Verdict Logic**

| Parameter | Description |
|-----------|-------------|
| Check Response? | When enabled, validates the response and sets the step verdict. |
| Check Mode | `String` — Contains, Exact, Starts With, Ends With. `Regex` — full .NET regular expression. |
| Expected / Pattern | The string or regex pattern to match against the response. |
| Units | Optional label (e.g., `V`, `Hz`, `s/div`) reported alongside the result; does not affect validation. |
| Case Sensitive | Regex mode only — when enabled, the match is case-sensitive. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Response | Output — raw string returned by the oscilloscope. |
| Numeric Value | Output — response parsed as a double, rounded per the XML's `NbDecimalAfterPoint` setting. `NaN` if unparsable. |

---

#### Scope Command — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to communicate with. |

**Command**

| Parameter | Description |
|-----------|-------------|
| Predefined Command | Select a predefined command from the instrument XML definition. Auto-fills the SCPI Command field. |
| SCPI Command | The SCPI string to send. Auto-filled from the predefined selection, or enter a custom command directly. |

**Validation**

| Parameter | Description |
|-----------|-------------|
| Validate? | When enabled, sends a follow-up query after the command to verify the instrument accepted it. |
| Validation Query | SCPI query to verify state. |
| Expected Response | Expected string from the validation query. Step verdict is set to `Pass` or `Fail` based on the comparison. |

---

#### Scope Cursor — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument. |

**Cursor — Setup**

| Parameter | Description |
|-----------|-------------|
| Cursor Function | Cursor mode to activate (VBars, HBars, etc.), loaded from the XML. Selecting VBars hides all HBar controls and vice versa. |
| Cursor Source | Enable and set the cursor waveform source. |

**Cursor — Vertical Bars** (VBars mode)

| Parameter | Description |
|-----------|-------------|
| VBar Units | Enable and set vertical bar cursor units (Seconds for time-domain, Hertz for FFT). |
| Set VBar Positions | Enable to position the two vertical bar cursors. |
| VBar 1 / VBar 2 Position | Cursor position in seconds (Seconds mode) or Hz (Hertz mode). |
| Read VBar Results | Queries `CURSor:VBArs?` and parses the compound response (`{units};{pos1};{pos2}`) into ΔX. |

**Cursor — Horizontal Bars** (HBars mode)

| Parameter | Description |
|-----------|-------------|
| Set HBar Positions | Enable to position the two horizontal bar cursors (units depend on source waveform: V, div, dB, A). |
| HBar 1 / HBar 2 Position | Cursor position in source-waveform units. |
| Read HBar Results | Queries `CURSor:HBArs?` and parses the compound response into Amplitude 1, Amplitude 2, and ΔV. Available in both VBars/FFT mode (spectral amplitude) and HBars mode. |

**Limits**

| Parameter | Description |
|-----------|-------------|
| Validate ΔX | Validates pos2 − pos1 (ΔT in Seconds mode, ΔFreq in Hertz mode). |
| Validate Amplitude @ Cursor 1 / 2 | Validates amplitude readbacks from the HBars query (requires Read HBar Results enabled). |
| Validate ΔV / ΔAmplitude | Validates Amp@C1 − Amp@C2. |

**Output**

| Parameter | Description |
|-----------|-------------|
| ΔX (pos2 − pos1) | Output — ΔT in seconds or ΔFreq in Hz, depending on VBar Units. NaN if Read VBar Results is disabled. |
| Amplitude @ Cursor 1 / 2 | Output — values from the HBars compound query. NaN if Read HBar Results is disabled. |
| ΔV / ΔAmplitude | Output — Amp@C1 − Amp@C2. |
| VBar Units (scope) | Output — raw units string from the scope (SECONDS or HERTZ). |
| HBar Units (scope) | Output — normalized unit label from the scope (V, dB, div, A, V², A², VA). |

All numeric outputs are rounded per the XML's `NbDecimalAfterPoint` setting.

---

#### Scope Math — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Math Setup**

| Parameter | Description |
|-----------|-------------|
| Display | On or Off. |
| Definition | Arithmetic operation (e.g., CH1 + CH2, CH1 - CH2, CH2 - CH1, CH1 x CH2). |
| Vertical Scale | Math waveform vertical scale (V/div). |
| Vertical Position | Math waveform vertical position (divisions). |

---

#### Scope FFT — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**FFT — Display**

| Parameter | Description |
|-----------|-------------|
| Display State | On or Off — turns the FFT waveform on or off. |

**FFT — Source**

| Parameter | Description |
|-----------|-------------|
| Source | Enable and select the FFT source channel. |
| Source Waveform | Enable overlay of the time-domain waveform on the FFT display. |

**FFT — Spectrum**

| Parameter | Description |
|-----------|-------------|
| Window Function | FFT window function applied before transform (Rectangular, Hanning, Flattop). |
| Vertical Units | FFT vertical axis units (dBV RMS or Linear RMS). |
| Vertical Scale / Position | FFT vertical scale and position. |
| Horizontal Scale / Position | FFT horizontal scale and position. |

---

#### Scope Zoom — Parameters

Zoom operates in time-domain (YT) mode only.

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Zoom — State**

| Parameter | Description |
|-----------|-------------|
| Zoom State | Enables or disables the oscilloscope zoom window. |

**Zoom Setup**

| Parameter | Description |
|-----------|-------------|
| Zoom Mode | Scale (adjusts magnification) or Position (moves the zoom window). |
| Zoom Factor | Horizontal zoom magnification applied to the waveform (X1, X2, X5, X10). |
| Horizontal Position (%) | Center position of the zoom window as a percentage of the full acquisition record (1 = left, 100 = right). Out-of-range values are clamped. |

**Zoom Readback**

| Parameter | Description |
|-----------|-------------|
| Horizontal Scale (s/div) | Output — read-only effective zoom time scale after magnification is applied (main timebase ÷ zoom factor). Queried only when zoom state is confirmed ON; NaN otherwise. |

---

#### Scope Counter — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |
| Counter Channel | Ch1 or Ch2. |

**Setup**

| Parameter | Description |
|-----------|-------------|
| Set Counter Display | On or Off — enables or disables the counter display. |
| Trigger Level (V) | Counter trigger threshold voltage. |
| Settle Time (ms) | Delay after a trigger level change before reading. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Read Frequency | Enable to read back the measured frequency. |
| Measured Frequency | Output — frequency reading, rounded per the XML's `NbDecimalAfterPoint` setting. |

---

#### Scope Trend Plot — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |
| Trend Plot Channel | TP1 or TP2. |

**Setup**

| Parameter | Description |
|-----------|-------------|
| State | Run or Stop. |
| Source | Ch1, Ch2, Math, or channel combinations (e.g., Ch1+Ch2). |
| Measurement Type | Frequency, Period, Mean, Peak-to-Peak, RMS, and other parameters defined in the XML. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Elapsed Time | Output — trend plot elapsed time in seconds. |
| Average / Minimum / Maximum | Output — trend statistics, rounded per the XML's `NbDecimalAfterPoint` setting. |
| Scale / ScaleMax / ScaleMin | Output — trend plot vertical scale settings. |
| Measured Unit | Output — engineering unit of the measurement type. |

---

#### Scope Limit Test — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument. |

**Limit Test**

| Parameter | Description |
|-----------|-------------|
| Action | Setup Template (saves the current source channel waveform as the limit template, sets tolerances, and applies it), Run Test (enables limit test, waits for accumulation, reads pass/fail/total counts), or Setup + Run (both in sequence). |
| Source Channel | Available limit channels from the XML (Ch1, Ch2, Math). |
| Vertical / Horizontal Tolerance | Allowed deviation from the template in the vertical and horizontal axes. |
| Template Source | Channel used to build the limit mask. |
| Dual Source | Model-dependent (TBS1000B only) — second source for dual-channel limit comparison. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Pass Count / Fail Count / Total Count | Output — limit test result counters read back from the instrument. |

---

#### Scope Waveform Read/Write — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument. |

**Setup**

| Parameter | Description |
|-----------|-------------|
| Action | SaveChannelToRef (capture live channel into a scope ref slot), DownloadChToFile (live channel → PC file, in volts), DownloadRefToFile (scope ref slot → PC file), or UploadFileToRef (PC file → scope ref slot). |
| Source Channel | Channel whose live waveform is used as source. Shown for SaveChannelToRef and DownloadChToFile. |
| Reference Slot | Scope reference memory slot (REFA or REFB). Shown for actions involving a ref slot. |
| Display Reference | Enable to turn the REF waveform display on or off after saving or uploading. |

**File Transfer**

| Parameter | Description |
|-----------|-------------|
| Transfer Format | ASCII (human-readable CSV with a Voltage_V column) or Binary (compact IEEE-754 doubles with an FTSS header). Both store calibrated volts; preamble fields are preserved in the file header so upload can reverse the conversion correctly. |
| File Path | Full path for download (write) or upload (read). `.csv` for ASCII mode, `.bin` for Binary mode. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Sample Count | Output — number of samples transferred. |
| File Path Used | Output — actual file path written or read. |

---

#### Scope Waveform Compare — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to read from. |

**DUT Waveform / Golden Waveform**

| Parameter | Description |
|-----------|-------------|
| DUT Channel | Live channel on the scope to capture as the device-under-test waveform. |
| DUT Transfer Format | Waveform transfer encoding used to pull the DUT waveform. |
| Golden File Path | Path to the reference (golden) waveform file, in CSV or binary format. |

**Normalization / Alignment**

| Parameter | Description |
|-----------|-------------|
| Normalize Waveforms | Enable amplitude/offset normalization before comparison. |
| Transition Dead Band (samples) | Number of samples around signal transitions excluded from comparison. |
| Auto-Align Waveforms | Enable automatic time-shift alignment between DUT and golden waveforms. |
| Max Alignment Shift (samples) | Maximum samples to search left or right when auto-aligning. |

**Limits**

| Parameter | Description |
|-----------|-------------|
| Failure Metric | Peak Deviation, 99th Percentile, or Outlier Count — determines which peak-error statistic is checked against its limit. |
| Max RMS Error | Maximum allowed RMS error between waveforms. |
| Max Peak Deviation | Maximum allowed peak deviation (used with the selected Failure Metric). |
| Max Outlier % | Maximum percentage of masked samples allowed to exceed Max Peak Deviation. |
| Min Correlation / Enable Correlation Check | Minimum acceptable Pearson correlation coefficient between waveforms. |

**Output**

| Parameter | Description |
|-----------|-------------|
| RMS Error | Output — root-mean-square error between the two waveforms. |
| Peak Deviation (Outlier) | Output — result of the selected Failure Metric (Peak Deviation / P99 / Outlier Count %). |
| Correlation | Output — Pearson correlation coefficient between the two waveforms. |
| DUT / Golden Sample Count | Output — number of samples in each waveform. |
| Masked Sample Count | Output — number of samples excluded by the dead-band mask. |
| Alignment Shift (samples) | Output — time shift applied during auto-alignment. |
| Golden / DUT DC Offset (V) | Output — DC offset measured on each waveform. |

---

#### Scope Save/Recall — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument. |

**Setup**

| Parameter | Description |
|-----------|-------------|
| Action | Save (writes the current setup) or Recall (restores a previously saved setup). |
| Storage Target | InternalMemory (nonvolatile slot 1–10) or UsbFile (file path on a USB drive). |
| Memory Slot | Nonvolatile memory slot number (1–10), shown when Storage Target is InternalMemory. |
| File Path | Full path on the USB flash drive, e.g. `E:/SETUPS/MYSETUP.SET`, shown when Storage Target is UsbFile. |
| Post-Action Delay (ms) | Delay after the save or recall command before the step completes, allowing the scope to settle. |

---

#### Scope Quick Setup — Parameters

Combines Horizontal, Vertical, and Trigger configuration into a single step, with each parameter individually enableable.

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument to configure. |

**Timebase Scale / Horizontal Position**

| Parameter | Description |
|-----------|-------------|
| Set Timebase Scale | Enable to program the horizontal timebase scale. |
| Scale (s/div) | Selected from the instrument's supported timebase divisions. |
| Position (s) | Enable and set horizontal trigger position offset. |

**Vertical**

| Parameter | Description |
|-----------|-------------|
| Channel | Oscilloscope channel to configure. |
| Scale (V/div) | Enable and set the vertical scale. |
| Position (div) | Enable and set the vertical position in divisions. |
| Coupling | Enable and set coupling mode (AC, DC, GND). |
| Attenuation | Enable and set the probe attenuation factor. |
| Bandwidth | Enable and set the bandwidth limit filter. |

**Trigger**

| Parameter | Description |
|-----------|-------------|
| Type | Enable and set trigger type (Edge, Pulse, etc.). |
| Source | Enable and set trigger source channel. |
| Level (V) | Enable and set trigger level in volts. |
| Slope | Enable and set trigger slope (Rise, Fall). |
| Mode | Enable and set trigger mode (Auto, Normal, Single). |

---

#### Scope Display Control — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| Scope | Reference to the oscilloscope instrument. |

**Display**

| Parameter | Description |
|-----------|-------------|
| Display Type | Enable and set waveform rendering style (Vectors, Dots, etc.), loaded from the XML. |
| Persistence | Enable and set waveform persistence duration. |
| Format | Enable and set display format (YT, XY). |

**Output**

| Parameter | Description |
|-----------|-------------|
| Verified Display Type / Persistence / Format | Output — value read back from the scope after setup to confirm it was accepted. Empty if the corresponding setting was disabled. |

---

## Instrument Driver — Generic Scope

The `Generic Scope` instrument driver is the SCPI communication layer shared by all test steps.

| Parameter | Description |
|-----------|-------------|
| Scope Model | The exact model name (e.g., `TBS1052B`) used to look up command definitions in the XML repository. |
| Active Timebase | Cached horizontal scale (s/div) from the last applied **Scope Horizontal** step. |
| Active Volt Scale | Cached vertical scale (V/div) from the last applied **Scope Vertical** or **Scope Math** step. |

---

## Result Publishing

All test steps publish results to the `TestResults` table via the shared `PublishResult`/`PublishDouble`/`PublishString` helpers in `BaseScopeTestStep`. Published columns include `StepName`, `Parameter`, `Value`, `LowerLimit`, `UpperLimit`, `Units`, and `Status`, along with any configured metadata (`SerialNumber`, `ProductName`, `ProductNumber`, `FixtureName`, `FixtureNumber`, `FixtureSerial`, `ID`).

Numeric values are automatically rounded according to the `NbDecimalAfterPoint` setting in the instrument's XML definition, ensuring consistent precision in both the OpenTAP output parameters and the published `TestResults` table.

---

## Project Structure

```
FTS_SCOPE/
├── FTS_SCOPE.csproj
├── ScopeDataModels.cs         — Data model classes (ScopeDefinition, ScopeChannel, ScopeCommonCommands, etc.)
├── ScopeScpiRepository.cs     — XML loader — parses instrument definitions at runtime
├── BaseScopeTestStep.cs       — Base class with result publishing helpers and shared SCPI execution methods
├── GenericScope.cs            — Instrument driver (ScpiInstrument)
├── ScopeVertical.cs           — Configure channel vertical scale, position, coupling, bandwidth, invert, probe
├── ScopeHorizontal.cs         — Configure horizontal timebase scale and position
├── ScopeTrigger.cs            — Configure trigger type, source, slope, level, mode, coupling, holdoff
├── ScopeAcquire.cs            — Control acquisition state, stop-after mode, and averaging
├── ScopeSelectSource.cs       — Enable/disable display of channels, math, FFT, or reference sources
├── ScopeMeasure.cs            — Read back immediate measurement parameter with Low/High limits check
├── ScopeQuery.cs              — Send any SCPI query with String or Regex response validation
├── ScopeCommand.cs            — Send any SCPI command (predefined, custom, or parameterized)
├── ScopeCursor.cs             — Configure and read back cursor (VBars/HBars) measurements
├── ScopeMath.cs                — Configure math waveform display, definition, scale, and position
├── ScopeFft.cs                 — Configure FFT display, source, window, scale, and position
├── ScopeZoom.cs                — Configure zoom window state, mode, factor, and position
├── ScopeCounter.cs             — Configure and read back frequency counter measurements
├── ScopeTrendplot.cs           — Configure and read back trend plot statistics
├── ScopeLimitTest.cs           — Configure and read back mask/limit test results
├── ScopeWaveformRW.cs          — Save/download/upload waveforms to/from REF slots or PC files (ASCII/Binary)
├── ScopeWaveformCompare.cs     — Compare DUT waveform against a golden CSV/binary reference (RMS error, peak deviation, correlation)
├── ScopeSaveRecall.cs          — Save/recall instrument setup (internal memory or USB)
├── ScopeQuickSetup.cs          — Apply predefined combinations of common settings
├── ScopeDisplay.cs             — Configure display type, persistence, and format
├── ScpiHelper.cs               — Low-level SCPI command/query helper utilities
├── WaveformTransferHelper.cs   — Shared waveform encoding/decoding utilities
└── ScopeModels/
    └── Tektronix_TBS1052B.xml — Tektronix TBS1052B instrument definition
```

---

## XML Instrument Definition

Each instrument is defined in a single XML file placed in the `ScopeModels/` folder. The driver loads all XML files at runtime — no hardcoded paths.

### Structure Overview

```xml
<ScopeModels>
  <Scope Model="TBS1052B">

    <CommunicationSettings>
      <SuccessPrompt></SuccessPrompt>
      <CommandErrorPrompt></CommandErrorPrompt>
      <ExecutionErrorPrompt></ExecutionErrorPrompt>
      <UseOpcSync>true</UseOpcSync>
    </CommunicationSettings>

    <CommonCommands>
      <WaitCommand>*OPC?</WaitCommand>
      <ValidationTolerance>0.05</ValidationTolerance>
      <NbDecimalAfterPoint>3</NbDecimalAfterPoint>  <!-- Global rounding for all numeric results -->

      <VerticalScaleCommand>{Ch}:SCA {Value}</VerticalScaleCommand>
      <VerticalScaleQuery>{Ch}:SCA?</VerticalScaleQuery>
      <TimebaseScaleCommand>HOR:SCA {Value}</TimebaseScaleCommand>
      <TimebaseScaleQuery>HOR:SCA?</TimebaseScaleQuery>
      <TriggerLevelCommand>TRIG:MAIN:LEV {Value}</TriggerLevelCommand>
      <TriggerLevelQuery>TRIG:MAIN:LEV?</TriggerLevelQuery>
      <MeasureValueQuery>MEASU:IMM:VAL?</MeasureValueQuery>
      <MeasureUnitsQuery>MEASU:IMM:UNI?</MeasureUnitsQuery>
      <!-- ...additional command/query pairs for acquire, trigger, math, FFT, cursor, limit test, trend plot, etc. -->
    </CommonCommands>

    <Channels>
      <Channel Name="CH1" ScpiValue="CH1" Description="Channel name for vertical setup"/>
      <Channel Name="CH2" ScpiValue="CH2" Description="Channel name for vertical setup"/>
    </Channels>

    <TimebaseDivisions>
      <Division Name="1 ms/div" ScpiValue="1E-3" Description="1 millisecond per division" />
      <!-- ... -->
    </TimebaseDivisions>

    <VoltageDivisions>
      <Division Name="1 V/div" ScpiValue="1" Description="1 volt per division. Range +/- 50 divs" />
      <!-- ... -->
    </VoltageDivisions>

    <MeasureParameters>
      <Parameter Name="Frequency" ScpiValue="FREQuency" Description="Hz"/>
      <Parameter Name="Period"    ScpiValue="PERIod"    Description="s"/>
      <!-- ... -->
    </MeasureParameters>

    <Commands>
      <Command Name="*RST" Scpi="*RST" Description="Reset to factory defaults" />
      <!-- ... -->
    </Commands>

    <CommandsWithParam>
      <Command Name="HorizontalScale" Scpi="HOR:SCA {Value}"
               Description="Set horizontal timebase scale (s/div)" ParamLabel="Scale (s/div, e.g. 1E-3)" />
      <!-- ... -->
    </CommandsWithParam>

    <Queries>
      <Query Name="HOR:SCA?" Scpi="HOR:SCA?" Description="Query horizontal scale" Units="s/div" DecimalPlaces="6" />
      <!-- ... -->
    </Queries>

  </Scope>
</ScopeModels>
```

---

## Build

### Pre-built Package

Released versions (e.g. `FTS_SCOPE.1.0.0.TapPackage`) are published on this repository's [GitHub Releases](../../releases) page. Download the `.TapPackage` file for the version you need and skip straight to [Install](#install) — no build required.

### Prerequisites
- .NET 6+
- OpenTAP 9.x

### Build the Plugin

```bash
dotnet build -c Release
```

### Create the OpenTAP Package

```bash
tap package create package.xml
```

### Install

```bash
tap package install FTS_SCOPE.TapPackage
```

---

## Validation

A full validation [`Tektronix_TBS1052B_Validation.TapPlan`](Tektronix_TBS1052B_Validation.TapPlan) is included to exercise every test step in this package against a real TBS1052B.

The plan is organized into 19 sequences — Reset, Preparation, Acquire, Vertical, Horizontal, Trigger, Display, Measure, Select Source, Math, FFT, Zoom, Cursor, Counter, Waveform RW, Save and Recall, Limit Test, Trend Plot, and Final Reset — totaling 256 steps. Within each sequence, every parameter of the corresponding test step is swept across its full range of supported values (every vertical scale, every timebase division, every probe attenuation factor, every trigger type and acquire mode, etc.) and checked either against the instrument's own readback or against a known reference signal.

**Required test setup:** connect a 5 V peak-to-peak, 1 kHz square wave to CH1 (CH2 may be left open or tied to the same source). The plan prompts for this at startup via a dialog step, and uses it as the reference for the amplitude, frequency, and trend-plot checks throughout the rest of the run.

**Running the plan**
- **OpenTAP Editor / GUI** — open the `.TapPlan` file, assign the `Scope` instrument reference to your connected `Generic Scope` instrument, and click Run.
- **CLI**:
  ```bash
  tap run Tektronix_TBS1052B_Validation.TapPlan
  ```

Use this plan as a regression check after modifying the plugin, after upgrading OpenTAP, or as a template for how each test step's parameters are typically configured in practice.

---

## Adding a New Instrument Model

1. Create a new XML file in `ScopeModels/` following the structure above.
2. Set the `Model` attribute on the `<Scope>` element to the exact model string.
3. Define `CommonCommands`, `Channels`, `TimebaseDivisions`, `VoltageDivisions`, `MeasureParameters`, `Commands`, `CommandsWithParam`, and `Queries`, along with any of the trigger, math, FFT, cursor, limit test, or trend plot sections relevant to the instrument's capabilities.
4. Optionally set `NbDecimalAfterPoint` for global result rounding, and per-query `Units` / `DecimalPlaces` for finer control.
5. Add the file to `package.xml` under `<Files>`.

No C# code changes required.

---

## License

MIT License — see [`LICENSE`](../LICENSE) for details.
