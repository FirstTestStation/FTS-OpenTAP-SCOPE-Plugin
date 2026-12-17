# FTS_SCOPE OpenTAP Plugin 800-1120-xxx

An [OpenTAP](https://www.opentap.io/) plugin providing test steps and instrument definitions for SCPI Digital Storage Oscilloscopes. Designed for automated waveform acquisition, measurement, and validation in production test plans.

---

## Supported Instruments

| Model | Interface | Bandwidth | Sample Rate | XML Definition | Validation status |
|---|---|---|---|---|---|
| Tektronix TBS1052B | USB / RS-232 (USBTMC) | 50 MHz | 1 GS/s | `Tektronix_TBS1052B.xml` | Verified |
| Keysight EDUX1052A | USB (USBTMC) | 50 MHz | 1 GS/s | `Keysight_EDUX1052A.xml` | Simulated |

Adding support for a new model requires only a new XML definition file — no C# code changes.

---

## Test Steps

The plugin exposes twenty test steps in the **FTS_SCOPE** group within the OpenTAP Editor. A typical sequence starts with **Scope Vertical** and **Scope Horizontal** to configure channel and timebase settings, followed by **Scope Trigger** and **Scope Acquire** to capture a waveform, then **Scope Measure** or **Scope Query** to read back and validate results. Specialized steps cover cursors, math, FFT, counters, trend plots, limit testing, waveform transfer/comparison, save/recall, and direct SCPI access.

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

## Installation

To install the `FTS_SCOPE` plugin, two methods are available: download the TapPackage from the **Releases** section of this repository, or, if modifications are required, clone the repository and build it.

### Method 1: Download from Releases

1. **Download the Package**:
    - Go to the [Releases](https://github.com/FirstTestStation/FTS-OpenTAP-SCOPE-Plugin/releases) section of the repository.
    - Download the latest `FTS_SCOPE.<version>.TapPackage` file from the **Assets** list.

2. **Install the Package using the OpenTAP Package Manager**:
    - Launch the OpenTAP Package Manager.
    - Click on the **`+`** button to open the file explorer, navigate to the downloaded file, and select the **TapPackage** to install.
    - Once the installation is complete, close the Package Manager.

### Method 2: Clone and Build

1. **Clone the Repository**:
    ```sh
    git clone https://github.com/FirstTestStation/FTS-OpenTAP-SCOPE-Plugin.git
    ```

2. **Build and Pack** the project in Visual Studio (see the *Build* section).

3. **Install the Package using the OpenTAP Package Manager**:
    - Launch the OpenTAP Package Manager.
    - Click on the **`+`** button to open the file explorer, navigate to the cloned directory (`bin/release/*.TapPackage`), and select the **TapPackage** to install.
    - Once the installation is complete, close the Package Manager.

---

## Validation

The OpenTAP plugin test steps have been verified by running a validation TapPlan. No other instrument was required to perform the validation.

The validation of the test steps does not verify the functionality of the instrument; it only verifies that the test steps execute the commands and provide the expected answers.

The validation TapPlan must not be considered a selftest of the instrument.

The package ships the validation plans, the bench settings they need and the log of the validation run. They are installed under `Packages/FTS_SCOPE/Validation/` (the log is in the `Logs/` sub-folder).

| File | Purpose | Status |
|---|---|---|
| `Tektronix_TBS1052B_Validation_(Verified).TapPlan` | Validation plan for the Tektronix TBS1052B | Verified |
| `Tektronix_TBS1052B_Validation_(Simulated).TapPlan` | Validation plan for the Tektronix TBS1052B, run against the FTS Simulator | Simulated |
| `Keysight_EDUX1052A_Validation_(Simulated).TapPlan` | Validation plan for the Keysight EDUX1052A, run against the FTS Simulator | Simulated |
| `Scope.TapSettings` | Bench settings: the `Scope` instrument entry (VISA alias `Oscilloscope`) that the plans reference | — |
| `Logs/Tektronix_TBS1052B-<date>.txt` | Log of the validation run on the real Tektronix TBS1052B, kept as the evidence behind the **Verified** status | — |

The main plan is organized into 19 sequences — Reset, Preparation, Acquire, Vertical, Horizontal, Trigger, Display, Measure, Select Source, Math, FFT, Zoom, Cursor, Counter, Waveform RW, Save and Recall, Limit Test, Trend Plot, and Final Reset — totaling 256 steps. Within each sequence, every parameter of the corresponding test step is swept across its full range of supported values (every vertical scale, every timebase division, every probe attenuation factor, every trigger type and acquire mode, etc.) and checked either against the instrument's own readback or against a known reference signal.

The Keysight EDUX1052A plan follows the same structure in 16 sequences (the Limit Test and Trend Plot sequences are left out because the model has no mask/limit test and no trend plot), totaling 205 steps.

Use this plan as a regression check after modifying the plugin, after upgrading OpenTAP, or as a template for how each test step's parameters are typically configured in practice.

### Validation status

Each validation plan and each supported instrument has one of three statuses:

| Status | Meaning |
|---|---|
| **Verified** | The validation TapPlan was run against the real instrument and every step ended with a **PASS** verdict. |
| **Simulated** | The validation TapPlan was run against a simulated instrument only ([FTS Simulator](https://github.com/FirstTestStation/FTS_Simulator)). Not yet run against the real instrument, and a **PASS** on each step is not guaranteed. |
| **Not Tested** | No validation TapPlan has been run for this instrument. |

The status is shown in three places: the *Validation status* column of *Supported Instruments*, the *Status* column above, and the name of the root step of the TapPlan, for example `Tektronix TBS1052B [Verified]`.

> **Note:** The Keysight EDUX1052A has been validated against the [FTS Simulator](https://github.com/FirstTestStation/FTS_Simulator) only. Its XML definition has been developed but has not yet been validated on the real instrument. The model has no segmented memory, mask/limit test or trend plot, so the corresponding commands are left empty in `Keysight_EDUX1052A.xml` and the **Scope Limit Test** and **Scope Trend Plot** steps are not supported on it.

> **Note:** A physical or simulated oscilloscope needs to be present to run the validation plan. With a simulated instrument, a **PASS** on each test step is not guaranteed.

### Preparation

Before running the validation plan, the instrument must be defined in **Keysight Connection Expert**:

1. Connect the oscilloscope to the computer (USB or RS-232).
2. Open **Keysight Connection Expert** and check that the instrument is detected under *Devices and Interfaces*, with its communication settings matching the instrument configuration.
3. Define the alias **`Oscilloscope`** for the instrument address. This is the address name already selected in the imported `Scope.TapSettings`, so the plans work without any change in the instrument settings. In Keysight Connection Expert, the alias is set in the instrument properties as the VISA alias.
4. Test the communication with **Interactive IO**: send the `*IDN?` query and check that the instrument returns its identification string.
5. Connect a jumper wire between **probe Comp** (5 V peak-to-peak, 1 kHz) and CH1 (CH2 may be left open or tied to the same source). The plan prompts for this at startup via a dialog step, and uses it as the reference for the amplitude, frequency, and trend-plot checks throughout the rest of the run.

> **Note:** Connection Expert is used here as an example. Any other tool that can define the resource and test the communication can be used instead, such as NI-MAX or a Python script (for example with PyVISA).

If the instrument is not defined, or if its alias differs from the one selected in the instrument settings, the plugin cannot open the connection and the validation plan will fail on the first step.

### Using them

1. In the Bench Settings window (*Settings → Bench*), add a `Scope` instrument, select the model (`TBS1052B`) and the alias defined in Keysight Connection Expert.
2. Load the validation plan in the OpenTAP Editor: select **File → Open** (or `Ctrl+O`), go to the `Packages/FTS_SCOPE/Validation/` folder of the OpenTAP installation, and open `Tektronix_TBS1052B_Validation.TapPlan` (or any other plan of this folder).
3. Assign the `Scope` instrument reference of the steps to your `Generic Scope` instrument. If a step shows a warning icon, the instrument was not found in the bench settings (see step 1).
4. Click **Run** to start the plan and check that every step ends with a **PASS** verdict.

---

## XML Instrument Definition

Each instrument is described by one XML file in the `ScopeModels/` folder. The driver loads all XML files at runtime, so the instrument behaviour is **configurable without touching the C# code**: edit the XML, rebuild the package, and the change is available in the test steps.

An XML file can define:

- **Model:** the exact model string, matched against the **Scope Model** property of the instrument driver.
- **Communication:** the success, command-error and execution-error prompts returned by the instrument (left empty if the model uses none), and whether `*OPC?` synchronization is used.
- **Common commands:** the wait command, the validation tolerance, the global rounding of numeric results (`NbDecimalAfterPoint`), and the SCPI command and query pairs used by the specialized steps (vertical, timebase, trigger, measure, acquire, math, FFT, cursor, limit test, trend plot, and so on).
- **Channels, timebase divisions and voltage divisions:** the values offered in `Scope Vertical`, `Scope Horizontal` and the other steps.
- **Measure parameters:** the measurements offered in `Scope Measure` (Frequency, Period, Rise Time, and so on), each with its SCPI value and unit.
- **Commands, parameterized commands and queries:** any SCPI command or query of the instrument can be added to the XML. They then appear in the predefined lists of `Scope Command` and `Scope Query`, so new SCPI commands can be exposed without writing code. Queries can also carry their own units and number of decimal places.

Common commands use the placeholders `{Ch}` and `{Value}`; parameterized commands use `{Value}`, `{Value1}` and `{Value2}` in their SCPI string. In `Scope Command`, one input field appears per placeholder.

---
## Build

### Prerequisites
- Visual Studio 2022 or later with the .NET 9 SDK (`net9.0-windows`)
- OpenTAP 9.x (restored automatically through the `OpenTAP` NuGet package)
- Git, with the full history and the tags of the repository (no shallow clone)

### Versioning

The package version is computed by OpenTAP's *Git assisted versioning*:

- `package.xml` uses `Version="$(GitVersion)"`, and the DLL receives the same version.
- The `.gitversion` file at the root of the repository sets the first three numbers:
  ```
  version = 1.0.0
  ```
- The rest comes from the Git history:

| Build from | Resulting version |
|---|---|
| Commit with an **annotated tag** `vX.Y.Z` | `X.Y.Z` (release) |
| Branch `main` / `master` / `develop`, no tag | `X.Y.Z-beta.N+<hash>` |
| Any other branch | `X.Y.Z-alpha.N.M+<hash>.<branch>` |

Only **annotated** tags are recognized.

To preview the version, run from the project output folder (`FTS_SCOPE\bin\Release`):

```powershell
.\tap sdk gitversion
```

### Build and Pack (Visual Studio)

1. Check the version with `.\tap sdk gitversion`.
2. Set the configuration to **Release** (the package is only created in Release).
3. In Solution Explorer, right-click the project and select **Pack**.

This produces `FTS_SCOPE.<version>.TapPackage` containing the DLL, the XML definition files (`ScopeModels/`), the validation plans and settings (`Validation/`) and the validation logs (`Validation/Logs/`).

Every file added to `ScopeModels/` or `Validation/` is copied to the output folder automatically, and the logs are taken straight from `Validation/Logs/*.txt`. The files are included in the `.TapPackage` through the wildcards in `package.xml` (`ScopeModels/*.xml`, `Validation/*.*` and `Validation/Logs/*.txt`).

### Releasing a new version

1. Update `version` in `.gitversion` if the number changes, then commit all changes.
2. Create and push an annotated tag:
   ```sh
   git tag -a v1.0.0 -m "version 1.0.0"
   git push origin v1.0.0
   ```
3. Check that `.\tap sdk gitversion` returns exactly `1.0.0`, then build in **Release** and pack.
4. Attach the `.TapPackage` to a GitHub release.

> **Warning:** Never move or reuse a tag after a package has been published. Fix the problem in a new patch version instead.
---

## Adding a New Instrument Model

1. Create a new XML file in `ScopeModels/` following the structure above.
2. Set the `Model` attribute on the `<Scope>` element to the exact model string.
3. Define `CommonCommands`, `Channels`, `TimebaseDivisions`, `VoltageDivisions`, `MeasureParameters`, `Commands`, `CommandsWithParam`, and `Queries`, along with any of the trigger, math, FFT, cursor, limit test, or trend plot sections relevant to the instrument's capabilities.
4. Optionally set `NbDecimalAfterPoint` for global result rounding, and per-query `Units` / `DecimalPlaces` for finer control.
5. Add the file to `package.xml` under `<Files>` if it is not already covered by a wildcard.
6. Optionally add a validation plan in `Validation/` and its logs in `Validation/Logs/`.

No C# code changes required.

---

## License

MIT License — see [`LICENSE`](LICENSE) for details.