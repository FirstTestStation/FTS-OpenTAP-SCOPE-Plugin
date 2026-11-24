using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    // =========================================================================
    // Test step
    // =========================================================================

    [Display("8- Scope Cursor Meas", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description:
            "Places oscilloscope cursors on a time-domain or FFT waveform and reads\n" +
            "back measurements via cursors")]
    public class ScopeCursor : BaseScopeTestStep
    {
        // =====================================================================
        // Instrument reference + CC cache
        // =====================================================================

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 0.0,
            Description: "Reference to the oscilloscope instrument.")]
        public GenericScope Scope
        {
            get => _scope;
            set { _scope = value; _cc = null; NotifyAll(); }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        // =====================================================================
        // Visibility helpers
        // =====================================================================

        [Browsable(false)]
        public IEnumerable<string> AvailableCursorFunctions =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.CursorFunctions
                .Select(f => f.Name) ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableCursorSources =>
            ScopeScpiRepository.GetCursorSources(_scope?.Model)?.Select(s => s.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)] public bool IsCursorSupported => !string.IsNullOrEmpty(CC?.CursorFunctionCommand);
        [Browsable(false)] public bool IsCursorSourceSupported => !string.IsNullOrEmpty(CC?.CursorSourceCommand);
        [Browsable(false)] public bool IsVBarSupported => !string.IsNullOrEmpty(CC?.CursorVBar1PositionCommand);
        [Browsable(false)] public bool IsVBarUnitsSupported => !string.IsNullOrEmpty(CC?.CursorVBarUnitsCommand);
        [Browsable(false)] public bool IsHBarSupported => !string.IsNullOrEmpty(CC?.CursorHBar1PositionCommand);

        [Browsable(false)]
        public IEnumerable<string> AvailableVBarUnits =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.VBarUnits
                .Select(u => u.Name) ?? Enumerable.Empty<string>();

        // IsVBarUnitsSupported also requires at least one entry in VBarUnits XML list
        [Browsable(false)]
        public bool HasVBarUnitsChoices =>
            AvailableVBarUnits.Any();

        // Compound query support flags
        [Browsable(false)] public bool IsCursorQuerySupported => !string.IsNullOrEmpty(CC?.CursorQuery);
        [Browsable(false)] public bool IsVBarsQuerySupported => !string.IsNullOrEmpty(CC?.CursorVBarsQuery);
        [Browsable(false)] public bool IsHBarsQuerySupported => !string.IsNullOrEmpty(CC?.CursorHBarsQuery);

        // Readback is possible with the compound query (Tektronix: CURSor:VBArs?) or, when the model has none
        // (Keysight), by assembling the same fields from the individual position queries.
        [Browsable(false)]
        public bool IsVBarsReadSupported => IsVBarsQuerySupported ||
            (!string.IsNullOrEmpty(CC?.CursorVBar1PositionQuery) && !string.IsNullOrEmpty(CC?.CursorVBar2PositionQuery));
        [Browsable(false)]
        public bool IsHBarsReadSupported => IsHBarsQuerySupported ||
            (!string.IsNullOrEmpty(CC?.CursorHBar1PositionQuery) && !string.IsNullOrEmpty(CC?.CursorHBar2PositionQuery));

        // Resolved against the XML CursorFunctions ScpiValue so the check is
        // model-generic — no hardcoded "VBars" / "HBars" strings here.
        [Browsable(false)]
        public bool IsVBarMode =>
            FindItem(ScopeScpiRepository.GetDefinition(_scope?.Model)?.CursorFunctions, CursorFunction)?.Alias == "VBars";

        [Browsable(false)]
        public bool IsHBarMode =>
            FindItem(ScopeScpiRepository.GetDefinition(_scope?.Model)?.CursorFunctions, CursorFunction)?.Alias == "HBars";

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(AvailableCursorFunctions));
            OnPropertyChanged(nameof(AvailableCursorSources));
            OnPropertyChanged(nameof(AvailableVBarUnits));
            OnPropertyChanged(nameof(IsCursorSupported));
            OnPropertyChanged(nameof(IsCursorSourceSupported));
            OnPropertyChanged(nameof(IsVBarSupported));
            OnPropertyChanged(nameof(IsVBarUnitsSupported));
            OnPropertyChanged(nameof(HasVBarUnitsChoices));
            OnPropertyChanged(nameof(IsHBarSupported));
            OnPropertyChanged(nameof(IsCursorQuerySupported));
            OnPropertyChanged(nameof(IsVBarsQuerySupported));
            OnPropertyChanged(nameof(IsHBarsQuerySupported));
            OnPropertyChanged(nameof(IsVBarMode));
            OnPropertyChanged(nameof(IsHBarMode));
        }

        // =====================================================================
        // GROUP: Cursor — Setup
        // =====================================================================

        [Display("Cursor Function", Group: "Cursor — Setup", Order: 1.0,
            Description:
                "Cursor mode to activate (VBars, HBars, etc.).\n" +
                "Available functions come from CursorFunctions in the instrument XML.\n" +
                "Selecting VBars hides all HBar controls; selecting HBars hides all VBar controls.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCursorFunctions))]
        public string CursorFunction
        {
            get => _cursorFunction;
            set { _cursorFunction = value; NotifyAll(); }
        }
        private string _cursorFunction = "VBars";

        // ── Cursor Source ────────────────────────────────────────────
        [Display("Cursor Source", Group: "Cursor — Setup", Order: 1.1,
            Description: "Enable and set cursor waveform source.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsCursorSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCursorSources))]
        public Enabled<string> CursorSource { get; set; }
            = new Enabled<string>
            {
                IsEnabled = false,
                Value = "Ch1"
            };

        // =====================================================================
        // GROUP: Cursor — Vertical Bars
        // =====================================================================

        // ── VBar Units ───────────────────────────────────────────────
        [Display("VBar Units", Group: "Cursor — Vertical Bars", Order: 2.0,
            Description: "Enable and set vertical bar cursor units.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarUnitsSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(HasVBarUnitsChoices), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableVBarUnits))]
        public Enabled<string> VBarUnits { get; set; }
            = new Enabled<string>
            {
                IsEnabled = false,
                Value = "Seconds"
            };

        [Display("Set VBar Positions", Group: "Cursor — Vertical Bars", Order: 2.2,
            Description:
                "Enable to position the two vertical bar cursors.\n" +
                "Seconds mode : positions in seconds relative to trigger.\n" +
                "Hertz mode   : positions in Hz (FFT frequency axis).\n" +
                "Only shown if CursorVBar1PositionCommand is present in the XML.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarSupported), true, HideIfDisabled = true)]
        public bool SetVBarPositions { get; set; } = true;

        [Display("VBar 1 Position", Group: "Cursor — Vertical Bars", Order: 2.3,
            Description: "Position of vertical bar cursor 1 (s or Hz depending on VBar Units).")]
        [EnabledIf(nameof(SetVBarPositions), true)]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarSupported), true, HideIfDisabled = true)]
        public double VBar1Position { get; set; } = -0.0005;

        [Display("VBar 2 Position", Group: "Cursor — Vertical Bars", Order: 2.4,
            Description: "Position of vertical bar cursor 2 (s or Hz depending on VBar Units).")]
        [EnabledIf(nameof(SetVBarPositions), true)]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarSupported), true, HideIfDisabled = true)]
        public double VBar2Position { get; set; } = 0.0005;

        [Display("Read VBar Results", Group: "Cursor — Vertical Bars", Order: 2.5,
            Description:
                "Query CURSor:VBArs? after positioning and parse the compound response:\n" +
                "  CURSor:VBArs? → {units};{pos1};{pos2}\n\n" +
                "ΔT   = pos2 − pos1  (unit = s or Hz from field[0])\n" +
                "1/ΔT = 1 / |ΔT|    (reciprocal unit)\n\n" +
                "Both values are written to the ΔT and 1/ΔT output fields.\n" +
                "Models without this compound query (Keysight) get the same three fields from\n" +
                "CursorVBarUnitsQuery, CursorVBar1PositionQuery and CursorVBar2PositionQuery.\n" +
                "Only shown if CursorVBarsQuery or the two VBar position queries are in the XML.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVBarsReadSupported), true, HideIfDisabled = true)]
        public bool ReadVBarsResult { get; set; } = true;

        // =====================================================================
        // GROUP: Cursor — Horizontal Bars
        // =====================================================================

        [Display("Set HBar Positions", Group: "Cursor — Horizontal Bars", Order: 3.0,
            Description:
                "Enable to position the two horizontal bar cursors.\n" +
                "Units depend on the source waveform (V, div, dB, A …).\n" +
                "Only shown if CursorHBar1PositionCommand is present in the XML.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarSupported), true, HideIfDisabled = true)]
        public bool SetHBarPositions { get; set; } = false;

        [Display("HBar 1 Position", Group: "Cursor — Horizontal Bars", Order: 3.1,
            Description: "Position of horizontal bar cursor 1 in source-waveform units.")]
        [EnabledIf(nameof(SetHBarPositions), true)]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarSupported), true, HideIfDisabled = true)]
        public double HBar1Position { get; set; } = -1.0;

        [Display("HBar 2 Position", Group: "Cursor — Horizontal Bars", Order: 3.2,
            Description: "Position of horizontal bar cursor 2 in source-waveform units.")]
        [EnabledIf(nameof(SetHBarPositions), true)]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarSupported), true, HideIfDisabled = true)]
        public double HBar2Position { get; set; } = 1.0;

        [Display("Read HBar Results", Group: "Cursor — Horizontal Bars", Order: 3.3,
            Description:
                "Query CURSor:HBArs? after positioning and parse the compound response:\n" +
                "  CURSor:HBArs? → {units};{amp@c1};{amp@c2}\n\n" +
                "HBar Units  = field[0]  (VOLTS → V, DECIBELS → dB, DIVS → div, AMPS → A …)\n" +
                "Amplitude 1 = field[1]  — amplitude at cursor 1 position\n" +
                "Amplitude 2 = field[2]  — amplitude at cursor 2 position\n" +
                "ΔV          = |amp@c1 − amp@c2|  (magnitude: independent of which cursor is higher)\n\n" +
                "Available in both VBars and HBars modes:\n" +
                "  VBars / FFT  : reads spectral amplitude at each frequency cursor.\n" +
                "  HBars        : reads amplitude at each horizontal bar position.\n" +
                "Models without this compound query (Keysight) get the same three fields from\n" +
                "CursorHBarUnitsQuery, CursorHBar1PositionQuery and CursorHBar2PositionQuery.\n" +
                "Only shown if CursorHBarsQuery or the two HBar position queries are in the XML.")]
        [EnabledIf(nameof(IsCursorSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsHBarsReadSupported), true, HideIfDisabled = true)]
        public bool ReadHBarsResult { get; set; } = false;

        // =====================================================================
        // GROUP: Limits
        //
        // All unit labels are resolved at runtime from the compound query
        // responses — never hardcoded.
        //
        //   VBar units  "HERTZ"   → ΔT label = "Hz",  1/ΔT label = "s"
        //   VBar units  "SECONDS" → ΔT label = "s",   1/ΔT label = "Hz"
        //   HBar units            → ΔV / Amp labels from NormaliseHBarUnit()
        // =====================================================================

        [Display("Validate ΔX", Group: "Limits", Order: 10.0,
            Description:
                "Validate pos2 − pos1.\n" +
                "SECONDS mode → ΔT in seconds.\n" +
                "HERTZ mode   → ΔFreq in Hz.")]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ReadVBarsResult), true, HideIfDisabled = true)]
        public bool ValidateDeltaTime { get; set; } = false;

        [Display("ΔX Low", Group: "Limits", Order: 10.1,
            Description: "Lower limit. Seconds mode → s.  Hertz mode → Hz.")]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ReadVBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateDeltaTime), true)]
        public double DeltaTimeLow { get; set; } = 0.0;

        [Display("ΔX High", Group: "Limits", Order: 10.2,
            Description: "Upper limit. Seconds mode → s.  Hertz mode → Hz.")]
        [EnabledIf(nameof(IsVBarMode), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ReadVBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateDeltaTime), true)]
        public double DeltaTimeHigh { get; set; } = 0.01;

        [Display("Validate Amplitude @ Cursor 1", Group: "Limits", Order: 10.6,
            Description:
                "Validate the amplitude at cursor 1 (field[1] of CURSor:HBArs? response).\n" +
                "Unit is derived from field[0] of that response at runtime\n" +
                "(V, dB, div, A …).\n" +
                "Requires ReadHBarsResult to be enabled — hidden otherwise.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        public bool ValidateAmp1 { get; set; } = false;

        [Display("Amp 1 Low", Group: "Limits", Order: 10.7,
            Description: "Lower limit for amplitude at cursor 1. Use the same unit as the scope reports.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateAmp1), true)]
        public double Amp1Low { get; set; } = -80.0;

        [Display("Amp 1 High", Group: "Limits", Order: 10.8,
            Description: "Upper limit for amplitude at cursor 1.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateAmp1), true)]
        public double Amp1High { get; set; } = 0.0;

        [Display("Validate Amplitude @ Cursor 2", Group: "Limits", Order: 10.9,
            Description:
                "Validate the amplitude at cursor 2 (field[2] of CURSor:HBArs? response).\n" +
                "Unit is derived from field[0] of that response at runtime.\n" +
                "Requires ReadHBarsResult to be enabled — hidden otherwise.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        public bool ValidateAmp2 { get; set; } = false;

        [Display("Amp 2 Low", Group: "Limits", Order: 11.0,
            Description: "Lower limit for amplitude at cursor 2.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateAmp2), true)]
        public double Amp2Low { get; set; } = -80.0;

        [Display("Amp 2 High", Group: "Limits", Order: 11.1,
            Description: "Upper limit for amplitude at cursor 2.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateAmp2), true)]
        public double Amp2High { get; set; } = 0.0;

        [Display("Validate ΔV / ΔAmplitude", Group: "Limits", Order: 11.2,
            Description:
                "Validate ΔV = |Amp@C1 − Amp@C2| (computed from the HBars readback fields).\n" +
                "Unit is derived from field[0] of that response at runtime.\n" +
                "Requires ReadHBarsResult to be enabled — hidden otherwise.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        public bool ValidateDeltaV { get; set; } = false;

        [Display("ΔV Low", Group: "Limits", Order: 11.3,
            Description: "Lower limit for ΔV. Use the same unit as the scope reports.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateDeltaV), true)]
        public double DeltaVLow { get; set; } = 0.0;

        [Display("ΔV High", Group: "Limits", Order: 11.4,
            Description: "Upper limit for ΔV.")]
        [EnabledIf(nameof(ReadHBarsResult), true, HideIfDisabled = true)]
        [EnabledIf(nameof(ValidateDeltaV), true)]
        public double DeltaVHigh { get; set; } = 5.0;

        // =====================================================================
        // GROUP: Outputs
        // =====================================================================

        [Output]
        [Display("ΔX (pos2 − pos1)", Group: "Output", Order: 20.0,
            Description:
                "pos2 − pos1 from CURSor:VBArs? response.\n" +
                "SECONDS mode → result is ΔT in seconds.\n" +
                "HERTZ mode   → result is ΔFreq in Hz.\n" +
                "NaN if ReadVBarsResult is disabled or query not in XML.")]
        public double DeltaX { get; private set; } = double.NaN;

        [Output]
        [Display("Amplitude @ Cursor 1", Group: "Output", Order: 20.2,
            Description:
                "field[1] of CURSor:HBArs? response.\n" +
                "Time-domain: voltage at cursor 1.  FFT: spectral amplitude at cursor 1 frequency.\n" +
                "NaN if ReadHBarsResult is disabled or query not in XML.")]
        public double Amplitude1 { get; private set; } = double.NaN;

        [Output]
        [Display("Amplitude @ Cursor 2", Group: "Output", Order: 20.3,
            Description:
                "field[2] of CURSor:HBArs? response.\n" +
                "NaN if ReadHBarsResult is disabled or query not in XML.")]
        public double Amplitude2 { get; private set; } = double.NaN;

        [Output]
        [Display("ΔV / ΔAmplitude", Group: "Output", Order: 20.4,
            Description:
                "|Amp@C1 − Amp@C2| computed from the HBars readback fields.\n" +
                "NaN if ReadHBarsResult is disabled.")]
        public double DeltaV { get; private set; } = double.NaN;

        [Output]
        [Display("VBar Units (scope)", Group: "Output", Order: 20.5,
            Description:
                "field[0] of CURSor:VBArs? response: SECONDS or HERTZ.\n" +
                "Empty if ReadVBarsResult is disabled or query not in XML.")]
        public string VBarUnitsReadback { get; private set; } = string.Empty;

        [Output]
        [Display("HBar Units (scope)", Group: "Output", Order: 20.6,
            Description:
                "field[0] of CURSor:HBArs? response, normalised to short label.\n" +
                "e.g. V, dB, div, A.\n" +
                "Empty if ReadHBarsResult is disabled or query not in XML.")]
        public string HBarUnitsReadback { get; private set; } = string.Empty;

        // =====================================================================
        // Run
        // =====================================================================

        public override void Run()
        {

            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            // ── Reset outputs ──────────────────────────────────────────────
            DeltaX = double.NaN;
            Amplitude1 = double.NaN;
            Amplitude2 = double.NaN;
            DeltaV = double.NaN;
            VBarUnitsReadback = string.Empty;
            HBarUnitsReadback = string.Empty;

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception(
                    $"No SCPI definition found for scope model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            int? decimals = cc.NbDecimalAfterPoint;

            if (!IsCursorSupported)
            {
                Log.Error(
                    $"Cursor commands are not defined for model '{Scope.Model}'. " +
                    "Add CursorFunctionCommand to the instrument XML definition.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            bool ok = true;

            // ── 1. Set cursor source ───────────────────────────────────────
            if (CursorSource.IsEnabled && !string.IsNullOrEmpty(cc.CursorSourceCommand))
            {
                var srcDef = FindItem(def.CursorSources, CursorSource.Value)
                    ?? throw new Exception(
                        $"Cursor source '{CursorSource.Value}' not found in CursorSources. " +
                        $"Available: {string.Join(", ", def.CursorSources.Select(s => s.Name))}");

                ok &= Scope.ScpiCommandValidated(
                    cc.CursorSourceCommand.Replace("{Value}", srcDef.ScpiValue),
                    cc.CursorSourceQuery,
                    srcDef.ScpiValue);

                Log.Info($"Cursor source → '{CursorSource}' (SCPI: {srcDef.ScpiValue}).");
            }

            // ── 2. Set cursor function ─────────────────────────────────────
            var funcDef = FindItem(def.CursorFunctions, CursorFunction)
                ?? throw new Exception(
                    $"Cursor function '{CursorFunction}' not found in XML. " +
                    $"Available: {string.Join(", ", def.CursorFunctions.Select(f => f.Name))}");

            ok &= Scope.ScpiCommandValidated(
                cc.CursorFunctionCommand.Replace("{Value}", funcDef.ScpiValue),
                cc.CursorFunctionQuery,
                funcDef.ScpiValue);

            Log.Info($"Cursor function → '{CursorFunction}' (SCPI: {funcDef.ScpiValue}).");

            // ── 3. Set VBar units ──────────────────────────────────────────
            if (VBarUnits.IsEnabled && !string.IsNullOrEmpty(cc.CursorVBarUnitsCommand))
            {
                var unitDef = FindItem(def.VBarUnits, VBarUnits.Value)
                    ?? throw new Exception(
                        $"VBar unit '{VBarUnits.Value}' not found in VBarUnits definition. " +
                        $"Available: {string.Join(", ", def.VBarUnits.Select(u => u.Name))}");

                ok &= Scope.ScpiCommandValidated(
                    cc.CursorVBarUnitsCommand.Replace("{Value}", unitDef.ScpiValue),
                    cc.CursorVBarUnitsQuery,
                    unitDef.ScpiValue);

                Log.Info($"VBar units → '{VBarUnits}' (SCPI: {unitDef.ScpiValue}).");
            }

            // ── 4. Set VBar positions ──────────────────────────────────────
            if (SetVBarPositions && IsVBarMode)
            {
                if (!string.IsNullOrEmpty(cc.CursorVBar1PositionCommand))
                {
                    string p1 = VBar1Position.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.CursorVBar1PositionCommand.Replace("{Value}", p1),
                        cc.CursorVBar1PositionQuery, p1);
                    Log.Info($"VBar1 → {p1}");
                }
                else
                    Log.Warning("CursorVBar1PositionCommand not defined in XML — skipped.");

                if (!string.IsNullOrEmpty(cc.CursorVBar2PositionCommand))
                {
                    string p2 = VBar2Position.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.CursorVBar2PositionCommand.Replace("{Value}", p2),
                        cc.CursorVBar2PositionQuery, p2);
                    Log.Info($"VBar2 → {p2}");
                }
                else
                    Log.Warning("CursorVBar2PositionCommand not defined in XML — skipped.");
            }

            // ── 5. Set HBar positions ──────────────────────────────────────
            if (SetHBarPositions && IsHBarMode)
            {
                if (!string.IsNullOrEmpty(cc.CursorHBar1PositionCommand))
                {
                    string h1 = HBar1Position.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.CursorHBar1PositionCommand.Replace("{Value}", h1),
                        cc.CursorHBar1PositionQuery, h1);
                    Log.Info($"HBar1 → {h1}");
                }
                else
                    Log.Warning("CursorHBar1PositionCommand not defined in XML — skipped.");

                if (!string.IsNullOrEmpty(cc.CursorHBar2PositionCommand))
                {
                    string h2 = HBar2Position.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.CursorHBar2PositionCommand.Replace("{Value}", h2),
                        cc.CursorHBar2PositionQuery, h2);
                    Log.Info($"HBar2 → {h2}");
                }
                else
                    Log.Warning("CursorHBar2PositionCommand not defined in XML — skipped.");
            }

            // ── 6. Read CURSor:VBArs? ──────────────────────────────────────
            // Response: {units};{pos1};{pos2}
            // ΔX computed from RAW positions — never pre-rounded, so small
            // (µs/ms-scale) deltas aren't clipped to 0 before being published
            // or validated. `decimals` only affects the formatted log string.
            if (ReadVBarsResult && IsVBarMode)
            {
                string raw = ReadCompound(cc.CursorVBarsQuery, cc.CursorVBarUnitsQuery,
                    cc.CursorVBar1PositionQuery, cc.CursorVBar2PositionQuery, NormaliseVBarUnit);

                if (raw.Length == 0)
                {
                    Log.Warning("CursorVBarsQuery and the VBar position queries are not defined in XML — VBar readback skipped.");
                }
                else
                {
                    Log.Info($"VBars readback → '{raw}'");

                    var f = raw.Split(';');
                    if (f.Length >= 3)
                    {
                        VBarUnitsReadback = f[0].Trim().ToUpperInvariant();

                        if (TryParseDouble(f[1], out double pos1) &&
                            TryParseDouble(f[2], out double pos2))
                        {
                            DeltaX = pos2 - pos1;

                            bool isHz = VBarUnitsReadback == "HERTZ";
                            Log.Info(
                                $"VBar units = {VBarUnitsReadback}  " +
                                $"pos1 = {FormatForLog(pos1, decimals)}  pos2 = {FormatForLog(pos2, decimals)}  " +
                                $"ΔX = {FormatForLog(DeltaX, decimals)} {(isHz ? "Hz" : "s")}");
                        }
                        else
                            Log.Warning($"Could not parse VBar positions from '{raw}'.");
                    }
                    else
                        Log.Warning($"Unexpected CURSor:VBArs? response format: '{raw}' (expected 3 fields).");
                }
            }

            // ── 7. Read CURSor:HBArs? ──────────────────────────────────────
            // Response: {units};{amp@c1};{amp@c2}
            // Covers both HBar ΔV (time-domain) and FFT amplitude at cursor (FFT mode).
            // Amplitudes/ΔV kept at full precision — same rationale as step 6.
            if (ReadHBarsResult)
            {
                string raw = ReadCompound(cc.CursorHBarsQuery, cc.CursorHBarUnitsQuery,
                    cc.CursorHBar1PositionQuery, cc.CursorHBar2PositionQuery, u => u);

                if (raw.Length == 0)
                {
                    Log.Warning("CursorHBarsQuery and the HBar position queries are not defined in XML — HBar readback skipped.");
                }
                else
                {
                    Log.Info($"HBars readback → '{raw}'");

                    var f = raw.Split(';');
                    if (f.Length >= 3)
                    {
                        HBarUnitsReadback = NormaliseHBarUnit(f[0].Trim().ToUpperInvariant());

                        if (TryParseDouble(f[1], out double amp1) &&
                            TryParseDouble(f[2], out double amp2))
                        {
                            Amplitude1 = amp1;
                            Amplitude2 = amp2;
                            // Magnitude: the sign only says which cursor sits higher. With a signed amp1 − amp2, HBar1 = −2 /
                            // HBar2 = +2 (the step defaults and the plan) gave −4 V and failed the limits [3, 5].
                            DeltaV = Math.Abs(amp1 - amp2);

                            Log.Info(
                                $"HBar units={HBarUnitsReadback}  " +
                                $"Amp@C1={FormatForLog(Amplitude1, decimals)}  Amp@C2={FormatForLog(Amplitude2, decimals)}  " +
                                $"ΔV={FormatForLog(DeltaV, decimals)}");
                        }
                        else
                            Log.Warning($"Could not parse HBar amplitudes from '{raw}'.");
                    }
                    else
                        Log.Warning($"Unexpected CURSor:HBArs? response format: '{raw}' (expected 3 fields).");
                }
            }

            // ── 8. Validate limits ─────────────────────────────────────────
            //
            // Unit strings resolved from live scope readbacks:
            //   VBar "HERTZ"   → ΔT = Hz,  1/ΔT = s
            //   VBar "SECONDS" → ΔT = s,   1/ΔT = Hz
            //   HBar           → Amp / ΔV unit from NormaliseHBarUnit()
            //
            bool vbarIsHz = VBarUnitsReadback == "HERTZ";
            string unitDeltaX = vbarIsHz ? "Hz" : "s";
            string labelDeltaX = vbarIsHz ? "DeltaFreq" : "DeltaT";
            string unitHBar = string.IsNullOrEmpty(HBarUnitsReadback) ? "V" : HBarUnitsReadback;

            ok &= Validate(labelDeltaX, DeltaX, ValidateDeltaTime, DeltaTimeLow, DeltaTimeHigh, unitDeltaX);

            // HBars-dependent validations: only meaningful when ReadHBarsResult is enabled.
            // If the readback was skipped, the values are NaN — warn and skip rather than error.
            if (!ReadHBarsResult && (ValidateAmp1 || ValidateAmp2 || ValidateDeltaV))
                Log.Warning(
                    "Amp@C1 / Amp@C2 / ΔV validation skipped — ReadHBarsResult is disabled. " +
                    "Enable ReadHBarsResult to populate these values before validating.");
            else
            {
                ok &= Validate("Amp@C1", Amplitude1, ValidateAmp1, Amp1Low, Amp1High, unitHBar);
                ok &= Validate("Amp@C2", Amplitude2, ValidateAmp2, Amp2Low, Amp2High, unitHBar);
                ok &= Validate("DeltaV", DeltaV, ValidateDeltaV, DeltaVLow, DeltaVHigh, unitHBar);
            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        // =====================================================================
        // Helpers
        // =====================================================================

        /// <summary>
        /// Returns the compound readback "{units};{value1};{value2}" that the parsing code expects.
        /// Tektronix answers it with one query (CURSor:VBArs? / CURSor:HBArs?). Keysight has no such query
        /// (one value per :MARKer query), so the same three fields are assembled from the individual
        /// units / position queries. Returns "" when neither form is defined in the XML.
        /// </summary>
        private string ReadCompound(string compoundQuery, string unitsQuery, string query1, string query2,
            Func<string, string> normaliseUnits)
        {
            if (!string.IsNullOrEmpty(compoundQuery))
                return Scope.ScpiQuery(compoundQuery).Trim();

            if (string.IsNullOrEmpty(query1) || string.IsNullOrEmpty(query2))
                return string.Empty;

            string units = string.IsNullOrEmpty(unitsQuery)
                ? string.Empty
                : normaliseUnits(Scope.ScpiQuery(unitsQuery).Trim());
            string v1 = Scope.ScpiQuery(query1).Trim();
            string v2 = Scope.ScpiQuery(query2).Trim();
            return $"{units};{v1};{v2}";
        }

        /// <summary>Keysight answers MARK:XUN? with SEC / HERT, Tektronix with SECONDS / HERTZ:
        /// the readback code only knows the long forms.</summary>
        private static string NormaliseVBarUnit(string raw) =>
            raw.StartsWith("HERT", StringComparison.OrdinalIgnoreCase) ? "HERTZ" :
            raw.StartsWith("SEC", StringComparison.OrdinalIgnoreCase) ? "SECONDS" :
            raw.ToUpperInvariant();

        private static bool TryParseDouble(string s, out double value) =>
            double.TryParse(s.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value);

        /// <summary>
        /// Formats a measurement value for log output only — never used for the
        /// stored/published value, so display precision can never destroy data.
        /// Uses fixed-point with <paramref name="decimals"/> decimal places when
        /// the magnitude is large enough to show meaningfully at that precision;
        /// switches to scientific notation otherwise (e.g. a 4 µs delta with
        /// decimals=3 would print as "0.000" in fixed notation — this shows
        /// "4.000E-06" instead). Falls back to 6 decimals if NbDecimalAfterPoint
        /// is not set in the XML.
        /// </summary>
        private static string FormatForLog(double value, int? decimals)
        {
            if (double.IsNaN(value)) return "NaN";

            int dec = decimals ?? 6;
            double abs = Math.Abs(value);
            double threshold = Math.Pow(10, -dec);

            return (abs == 0 || abs >= threshold)
                ? value.ToString("F" + dec, CultureInfo.InvariantCulture)
                : value.ToString("0." + new string('#', Math.Max(dec, 1)) + "E+00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Validates a measurement against low/high limits and publishes a result row.
        /// The unit string is resolved at runtime from the scope's own query responses.
        /// Returns true if validation is disabled or the value is within limits.
        /// </summary>
        private bool Validate(string name, double value, bool enabled,
            double low, double high, string unit)
        {
            if (!enabled) return true;

            if (double.IsNaN(value))
            {
                Log.Error(
                    $"Cannot validate '{name}' — value is NaN " +
                    "(readback disabled or response unparseable).");
                UpgradeVerdict(Verdict.Error);
                return false;
            }

            bool pass = value >= low && value <= high;
            Verdict v = pass ? Verdict.Pass : Verdict.Fail;

            UpgradeVerdict(v);
            PublishDouble(name, value, low, high, unit, v);

            if (!pass)
                Log.Error(
                    $"{name} FAIL: {value:G6} {unit}  outside " +
                    $"[{low:G6}, {high:G6}] {unit}.");

            return pass;
        }

        /// <summary>
        /// Normalises the verbose unit string from CURSor:HBArs? field[0]
        /// to a short label used in result rows and log messages.
        ///
        ///   VOLTS        → V      DIVS         → div
        ///   DECIBELS     → dB     AMPS         → A
        ///   VOLTSSQUARED → V²     AMPSSQUARED  → A²
        ///   VOLTSAMPS    → VA     UNKNOWN      → ?
        /// </summary>
        private static string NormaliseHBarUnit(string raw) =>
            string.IsNullOrEmpty(raw) ? string.Empty :
            raw.ToUpperInvariant() switch
            {
                "VOLTS" or "VOLT" => "V",
                "DIVS" => "div",
                "DECIBELS" => "dB",
                "AMPS" or "AMP" => "A",
                "VOLTSSQUARED" => "V²",
                "AMPSSQUARED" => "A²",
                "VOLTSAMPS" => "VA",
                "UNKNOWN" => "?",
                _ => raw
            };
    }
}
