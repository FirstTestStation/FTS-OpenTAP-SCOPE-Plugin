using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;
using System.Threading;

namespace FTS_SCOPE
{
    [Display("Scope Limit Test", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Uses the oscilloscope built-in Limit Test feature to validate a live " +
                     "DUT waveform against a template stored in scope reference memory.\n\n" +
                     "  Setup Template — saves the current source channel waveform as the " +
                     "                   limit template, sets tolerances, and applies it.\n" +
                     "  Run Test       — enables limit test, waits for the scope to accumulate\n" +
                     "                   the configured number of waveforms, then reads\n" +
                     "                   pass/fail/total counts.\n" +
                     "  Setup + Run    — performs both in sequence.\n")]
    public class ScopeLimitTest : BaseScopeTestStep
    {
        // ═══════════════════════════════════════════════════════════════════════
        #region Scope + cache
        // ═══════════════════════════════════════════════════════════════════════

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 0.0,
            Description: "Reference to the oscilloscope instrument.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                NotifyAll();
            }
        }

        private ScopeDefinition Def => ScopeScpiRepository.GetDefinition(_scope?.Model);

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(AvailableChannels));
            OnPropertyChanged(nameof(AvailableLimitChannels));
            OnPropertyChanged(nameof(AvailableRefMemories));
            OnPropertyChanged(nameof(IsCompareSupported));
            OnPropertyChanged(nameof(IsLimitTestSupported));
            OnPropertyChanged(nameof(IsTemplateSourceSupported));
            OnPropertyChanged(nameof(IsTemplateApplySupported));
            OnPropertyChanged(nameof(IsTemplateDisplaySupported));
            OnPropertyChanged(nameof(IsStateDisplaySupported));
            OnPropertyChanged(nameof(IsDualSourceSupported));
            OnPropertyChanged(nameof(IsSetupAction));
            OnPropertyChanged(nameof(IsRunAction));
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Visibility helpers
        // ═══════════════════════════════════════════════════════════════════════

        [Browsable(false)]
        public IEnumerable<string> AvailableChannels =>
            ScopeScpiRepository.GetChannels(_scope?.Model).Select(c => c.Name);

        /// <summary>
        /// Valid sources for limit test template (CH1, CH2, MATH — model-dependent).
        /// Populated from LimitChannels in the instrument XML via GetLimitChannels().
        /// </summary>
        [Browsable(false)]
        public IEnumerable<string> AvailableLimitChannels =>
            ScopeScpiRepository.GetLimitChannels(_scope?.Model).Select(c => c.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableRefMemories =>
            ScopeScpiRepository.GetRefMemories(_scope?.Model).Select(r => r.Name);

        [Browsable(false)]
        public bool IsLimitTestSupported =>
            !string.IsNullOrEmpty(CC?.LimitTestEnableCommand);

        [Browsable(false)]
        public bool IsCompareSupported =>
            !string.IsNullOrEmpty(CC?.LimitTestCompareCommand);

        [Browsable(false)]
        public bool IsTemplateSourceSupported =>
            !string.IsNullOrEmpty(CC?.LimitTestTemplateSourceCommand);

        [Browsable(false)]
        public bool IsTemplateApplySupported =>
            !string.IsNullOrEmpty(CC?.LimitTestTemplateApplyCommand);

        [Browsable(false)]
        public bool IsStateDisplaySupported =>
            !string.IsNullOrEmpty(CC?.LimitTestEnableCommand);

        [Browsable(false)]
        public bool IsTemplateDisplaySupported =>
            !string.IsNullOrEmpty(CC?.LimitTestTemplateDisplayOnCommand);

        /// <summary>
        /// True when the instrument XML defines LimitTestDualSourceCommand.
        /// Only available on TBS1000B models.
        /// </summary>
        [Browsable(false)]
        public bool IsDualSourceSupported =>
            !string.IsNullOrEmpty(CC?.LimitTestDualSourceCommand);

        [Browsable(false)]
        public bool IsSetupAction =>
            Action == LimitTestAction.SetupTemplate ||
            Action == LimitTestAction.SetupAndRun;

        [Browsable(false)]
        public bool IsRunAction =>
            Action == LimitTestAction.RunTest ||
            Action == LimitTestAction.SetupAndRun;

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Enums
        // ═══════════════════════════════════════════════════════════════════════

        public enum LimitTestAction
        {
            [Display("Setup Template")] SetupTemplate,
            [Display("Run Test")] RunTest,
            [Display("Setup + Run")] SetupAndRun
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Action
        // ═══════════════════════════════════════════════════════════════════════

        [Display("Action", Group: "Limit Test", Order: 1.0,
            Description: "Select setup, run, or both.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        public LimitTestAction Action
        {
            get => _action;
            set
            {
                _action = value;
                OnPropertyChanged(nameof(IsSetupAction));
                OnPropertyChanged(nameof(IsRunAction));
            }
        }
        private LimitTestAction _action = LimitTestAction.SetupAndRun;

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Source + Reference
        // ═══════════════════════════════════════════════════════════════════════

        [Display("Source", Group: "Limit Test", Order: 1.1,
            Description: "Primary input channel used for the limit test template (CH1, CH2, or MATH).")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableLimitChannels))]
        public string SourceChannel { get; set; } = "CH1";

        [Display("Dual Source", Group: "Limit Test", Order: 1.2,
            Description: "Optional second channel used by LIMit:TEMPlate:APPLY when deriving\n" +
                         "the template from a single source (TBS1000B only).\n" +
                         "Enable the checkbox and select CH1, CH2, or MATH.\n" +
                         "Only visible when LimitTestDualSourceCommand is defined in the XML.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsDualSourceSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsSetupAction), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableLimitChannels))]
        public Enabled<string> DualSource { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "CH2" };

        [Display("Reference", Group: "Limit Test", Order: 1.3,
            Description: "Golden waveform reference memory.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsCompareSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableRefMemories))]
        [Browsable(true)]   // still set by plans saved before aliases (XmlIgnore without Browsable would skip it)
        [XmlIgnore]
        public string CompareReference
        {
            get => NameOfAlias(Def?.RefMemories, _compareReferenceAlias);
            set => _compareReferenceAlias = AliasOfName(Def?.RefMemories, value);
        }
        private string _compareReferenceAlias = "REFA";

        // Saved in the TapPlan: the alias (standard name), whatever the instrument model.
        [Browsable(false)]
        public string CompareReferenceAlias
        {
            get => _compareReferenceAlias;
            set => _compareReferenceAlias = value;
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Template tolerances
        // ═══════════════════════════════════════════════════════════════════════

        [Display("Vertical Tolerance (mDiv)", Group: "Limit Test — Template", Order: 2.0,
            Description: "Enable and set vertical tolerance in milli-divisions.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsSetupAction), true, HideIfDisabled = true)]
        public Enabled<double> VerticalTolerance { get; set; }
            = new Enabled<double> { IsEnabled = true, Value = 50 };

        [Display("Horizontal Tolerance (mDiv)", Group: "Limit Test — Template", Order: 2.1,
            Description: "Enable and set horizontal timing tolerance in milli-divisions.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsSetupAction), true, HideIfDisabled = true)]
        public Enabled<double> HorizontalTolerance { get; set; }
            = new Enabled<double> { IsEnabled = true, Value = 50 };

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Run configuration
        // ═══════════════════════════════════════════════════════════════════════

        [Display("Wait for Waveforms", Group: "Limit Test — Run", Order: 3.0,
            Description: "When enabled, the step polls until the scope has accumulated at " +
                         "least 'Minimum Waveform Count' waveforms before reading results.\n" +
                         "Disable to read results immediately after enabling the limit test.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public bool WaitForWaveformCount { get; set; } = true;

        [Display("Minimum Waveform Count", Group: "Limit Test — Run", Order: 3.1,
            Description: "Number of waveforms the scope must accumulate before results are read.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        [EnabledIf(nameof(WaitForWaveformCount), true)]
        public int MinWaveformCount { get; set; } = 100;

        [Display("Poll Interval (ms)", Group: "Limit Test — Run", Order: 3.2,
            Description: "Milliseconds between waveform-count polls.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        [EnabledIf(nameof(WaitForWaveformCount), true)]
        public int PollIntervalMs { get; set; } = 200;

        [Display("Timeout (s)", Group: "Limit Test — Run", Order: 3.3,
            Description: "Maximum seconds to wait for the waveform count before aborting.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        [EnabledIf(nameof(WaitForWaveformCount), true)]
        public double TimeoutSeconds { get; set; } = 30.0;

        [Display("Disable Limit Test After Run", Group: "Limit Test — Run", Order: 3.4,
            Description: "Sends the disable command before reading results, freezing the " +
                         "counters so pass/fail/total are consistent.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public bool DisableAfterRun { get; set; } = true;

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Limits
        // ═══════════════════════════════════════════════════════════════════════

        [Display("Max Fail Count", Group: "Limits", Order: 4.0,
            Description: "Verdict is Fail if the scope reports more failures than this.\n" +
                         "Set to 0 to require zero failures (strict pass).")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public int MaxFailCount { get; set; } = 0;

        [Display("Max Fail Percentage (%)", Group: "Limits", Order: 4.1,
            Description: "Verdict is Fail if (fail / total) × 100 exceeds this value.\n" +
                         "Set to 100 to disable the percentage ceiling check.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public double MaxFailPercent { get; set; } = 100.0;

        [Display("Min Fail Count", Group: "Limits", Order: 4.2,
            Description: "Verdict is Fail if the scope reports fewer failures than this.\n" +
                         "Useful to verify the limit test is actually catching defects.\n" +
                         "Set to 0 to disable.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public int MinFailCount { get; set; } = 0;

        [Display("Min Fail Percentage (%)", Group: "Limits", Order: 4.3,
            Description: "Verdict is Fail if (fail / total) × 100 is below this value.\n" +
                         "Set to 0 to disable the percentage floor check.")]
        [EnabledIf(nameof(IsLimitTestSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRunAction), true, HideIfDisabled = true)]
        public double MinFailPercent { get; set; } = 0.0;

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Properties — Outputs
        // ═══════════════════════════════════════════════════════════════════════

        [Output]
        [Display("Pass Count", Group: "Output", Order: 10.0,
            Description: "Number of waveforms that passed the limit test.")]
        public int PassCount { get; private set; }

        [Output]
        [Display("Fail Count", Group: "Output", Order: 10.1,
            Description: "Number of waveforms that failed the limit test.")]
        public int FailCount { get; private set; }

        [Output]
        [Display("Total Count", Group: "Output", Order: 10.2,
            Description: "Total number of waveforms tested (Pass + Fail).")]
        public int TotalCount { get; private set; }

        [Output]
        [Display("Fail Percentage (%)", Group: "Output", Order: 10.3,
            Description: "Percentage of waveforms that failed: (fail / total) × 100.")]
        public double FailPercent { get; private set; } = double.NaN;

        [Output]
        [Display("Verified Vertical Tolerance (mDiv)", Group: "Output", Order: 10.4,
            Description: "Vertical tolerance read back from scope after setup. " +
                         "NaN if disabled or query not defined in XML.")]
        public double VerifiedVerticalTolerance { get; private set; } = double.NaN;

        [Output]
        [Display("Verified Horizontal Tolerance (mDiv)", Group: "Output", Order: 10.5,
            Description: "Horizontal tolerance read back from scope after setup. " +
                         "NaN if disabled or query not defined in XML.")]
        public double VerifiedHorizontalTolerance { get; private set; } = double.NaN;

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Run (entry point)
        // ═══════════════════════════════════════════════════════════════════════

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            // Reset outputs
            PassCount = 0;
            FailCount = 0;
            TotalCount = 0;
            FailPercent = double.NaN;
            VerifiedVerticalTolerance = double.NaN;
            VerifiedHorizontalTolerance = double.NaN;

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception(
                    $"No SCPI definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            if (!IsLimitTestSupported)
            {
                Log.Error(
                    $"Limit Test commands not defined for model '{Scope.Model}'. " +
                    "Add LimitTestEnableCommand to the instrument XML definition.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            // Resolve primary source channel from LimitChannels (CH1, CH2, MATH)
            var ch = FindItem(def.LimitChannels, SourceChannel)
                ?? throw new Exception(
                    $"Source channel '{SourceChannel}' not found in LimitChannels. " +
                    $"Available: {string.Join(", ", def.LimitChannels.Select(c => c.Name))}");

            // Resolve dual source channel (TBS1000B only — null when not supported or disabled)
            ScopeXmlItem dualCh = null;
            if (IsDualSourceSupported && DualSource.IsEnabled)
            {
                dualCh = FindItem(def.LimitChannels, DualSource.Value)
                    ?? throw new Exception(
                        $"Dual source channel '{DualSource.Value}' not found in LimitChannels. " +
                        $"Available: {string.Join(", ", def.LimitChannels.Select(c => c.Name))}");
                Log.Info($"Dual source → {DualSource.Value}");
            }

            // Resolve compare reference (only when model supports it)
            ScopeRefMemory refMem = null;
            if (IsCompareSupported)
            {
                refMem = FindItem(def.RefMemories, CompareReference)
                    ?? throw new Exception(
                        $"Reference '{CompareReference}' not found in definition. " +
                        $"Available: {string.Join(", ", def.RefMemories.Select(r => r.Name))}");
                Log.Info($"Compare reference → {CompareReference}");
            }

            if (IsSetupAction) RunSetup(cc, ch, dualCh, refMem);
            if (IsRunAction) RunTest(cc);
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Setup
        // ═══════════════════════════════════════════════════════════════════════

        private void RunSetup(ScopeCommonCommands cc,
                              ScopeXmlItem ch, ScopeXmlItem dualCh, ScopeRefMemory refMem)
        {
            Log.Info(
                $"Limit Test setup — " +
                $"source={SourceChannel}  " +
                $"dualSource={(dualCh != null ? DualSource.Value : "n/a")}  " +
                $"ref={CompareReference}  " +
                $"vtol={VerticalTolerance.Value} mDiv (enabled={VerticalTolerance.IsEnabled})  " +
                $"htol={HorizontalTolerance.Value} mDiv (enabled={HorizontalTolerance.IsEnabled})");

            // ── 1. Limit source channel ────────────────────────────────────────
            if (!string.IsNullOrEmpty(cc.LimitTestSourceCommand))
            {
                Scope.ExecuteCommand(
                    cc.LimitTestSourceCommand.Replace("{Ch}", ch.ScpiValue),
                    expectQuery: false);
                Log.Info($"Limit source → {SourceChannel}");
            }
            else
                Log.Warning("LimitTestSourceCommand not defined in XML — skipped.");

            // ── 2. Template source channel ─────────────────────────────────────
            if (!string.IsNullOrEmpty(cc.LimitTestTemplateSourceCommand))
            {
                Scope.ExecuteCommand(
                    cc.LimitTestTemplateSourceCommand.Replace("{Ch}", ch.ScpiValue),
                    expectQuery: false);
                Log.Info($"Template source → {SourceChannel}");
            }
            else
                Log.Warning("LimitTestTemplateSourceCommand not defined in XML — skipped.");

            // ── 2a. Save template from source waveform ──────────────────────────
            // Dual source (TBS1000B only): use SAVEFIRSource instead of SAVESOUrce
            if (dualCh != null)
            {
                if (!string.IsNullOrEmpty(cc.LimitTestSaveFirstSourceCommand))
                {
                    Scope.ExecuteCommand(cc.LimitTestSaveFirstSourceCommand, expectQuery: false);
                    Log.Info("Template saved from first source waveform (dual mode).");
                }
                else
                    Log.Warning("LimitTestSaveFirstSourceCommand not defined in XML — first source save skipped.");
            }
            else
            {
                if (!string.IsNullOrEmpty(cc.LimitTestSaveSourceCommand))
                {
                    Scope.ExecuteCommand(cc.LimitTestSaveSourceCommand, expectQuery: false);
                    Log.Info("Template saved from source waveform.");
                }
                else
                    Log.Warning("LimitTestSaveSourceCommand not defined in XML — skipped.");
            }


            // ── 3. Dual source channel (TBS1000B only) ─────────────────────────
            // LIMit:TEMPlate:DUALSOUrce {CH1|CH2|MATH}
            // Sets the second waveform source used by LIMit:TEMPLate:APPLY when
            // deriving the template from a single source. Skipped on all other models.
            if (dualCh != null)
            {
                if (!string.IsNullOrEmpty(cc.LimitTestDualSourceCommand))
                {
                    Scope.ExecuteCommand(
                        cc.LimitTestDualSourceCommand.Replace("{Ch}", dualCh.ScpiValue),
                        expectQuery: false);
                    Log.Info($"Dual source → {DualSource.Value}");
                }
                else
                    Log.Warning(
                        "IsDualSourceSupported is true but LimitTestDualSourceCommand " +
                        "is not defined in XML — dual source skipped.");

                // LIMit:TEMPLate:SAVESECSource
                // Saves the dual source waveform into the template. Must be sent after
                // DUALSOUrce is set and before APPLY so the template captures both sources.
                if (!string.IsNullOrEmpty(cc.LimitTestSaveSecSourceCommand))
                {
                    Scope.ExecuteCommand(cc.LimitTestSaveSecSourceCommand, expectQuery: false);
                    Log.Info("Dual source (secondary) template saved.");
                }
                else
                    Log.Warning(
                        "LimitTestSaveSecSourceCommand not defined in XML — " +
                        "secondary source template save skipped.");
            }

            // ── 4. Vertical tolerance ──────────────────────────────────────────
            if (VerticalTolerance.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.LimitTestVerticalCommand)
                    && !string.IsNullOrEmpty(cc.LimitTestVerticalQuery))
                {
                    string vt = VerticalTolerance.Value.ToString("G", CultureInfo.InvariantCulture);
                    Scope.ExecuteCommand(
                        cc.LimitTestVerticalCommand.Replace("{Value}", vt),
                        expectQuery: false);

                    // Read back the value actually stored by the scope — may differ from
                    // the requested value due to internal quantization or rounding.
                    VerifiedVerticalTolerance = QueryDouble(
                        cc.LimitTestVerticalQuery, "Vertical tolerance");

                    Log.Info(
                        $"Vertical tolerance set={vt} mDiv  " +
                        $"readback={VerifiedVerticalTolerance:G4} mDiv");

                    if (double.IsNaN(VerifiedVerticalTolerance))
                        Log.Warning("Vertical tolerance readback failed — scope returned unparseable value.");
                }
                else
                    Log.Warning(
                        $"LimitTestVerticalCommand='{cc.LimitTestVerticalCommand ?? "NULL"}'  " +
                        $"LimitTestVerticalQuery='{cc.LimitTestVerticalQuery ?? "NULL"}' — " +
                        "one or both not defined in XML, vertical tolerance skipped.");
            }
            else
                Log.Info("Vertical Tolerance disabled by user — skipped.");

            // ── 5. Horizontal tolerance ────────────────────────────────────────
            if (HorizontalTolerance.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.LimitTestHorizontalCommand)
                    && !string.IsNullOrEmpty(cc.LimitTestHorizontalQuery))
                {
                    string ht = HorizontalTolerance.Value.ToString("G", CultureInfo.InvariantCulture);
                    Scope.ExecuteCommand(
                        cc.LimitTestHorizontalCommand.Replace("{Value}", ht),
                        expectQuery: false);

                    // Read back the value actually stored by the scope — may differ from
                    // the requested value due to internal quantization or rounding.
                    VerifiedHorizontalTolerance = QueryDouble(
                        cc.LimitTestHorizontalQuery, "Horizontal tolerance");

                    Log.Info(
                        $"Horizontal tolerance set={ht} mDiv  " +
                        $"readback={VerifiedHorizontalTolerance:G4} mDiv");

                    if (double.IsNaN(VerifiedHorizontalTolerance))
                        Log.Warning("Horizontal tolerance readback failed — scope returned unparseable value.");
                }
                else
                    Log.Warning(
                        $"LimitTestHorizontalCommand='{cc.LimitTestHorizontalCommand ?? "NULL"}'  " +
                        $"LimitTestHorizontalQuery='{cc.LimitTestHorizontalQuery ?? "NULL"}' — " +
                        "one or both not defined in XML, horizontal tolerance skipped.");
            }
            else
                Log.Info("Horizontal Tolerance disabled by user — skipped.");

          

            // ── 7. Template destination ────────────────────────────────────────
            if (refMem != null && !string.IsNullOrEmpty(cc.LimitTestTemplateDestinationCommand))
            {
                bool ok = Scope.ScpiCommandValidated(
                    cc.LimitTestTemplateDestinationCommand.Replace("{Ref}", refMem.ScpiValue),
                    cc.LimitTestTemplateDestinationQuery,
                    refMem.ScpiValue);
                Log.Info($"Template destination → {CompareReference}  (verified: {ok})");
                if (!ok)
                    Log.Warning("Template destination verification failed.");
            }

            // ── 8. Compare reference ───────────────────────────────────────────
            if (refMem != null && !string.IsNullOrEmpty(cc.LimitTestCompareCommand))
            {
                bool ok = Scope.ScpiCommandValidated(
                    cc.LimitTestCompareCommand.Replace("{Ref}", refMem.ScpiValue),
                    cc.LimitTestCompareQuery,
                    refMem.ScpiValue);
                Log.Info($"Limit compare → {CompareReference}  (verified: {ok})");
                if (!ok)
                    Log.Warning("Compare reference verification failed.");
            }

            // ── 9. Apply template ──────────────────────────────────────────────
            if (!string.IsNullOrEmpty(cc.LimitTestTemplateApplyCommand))
            {
                Scope.ExecuteCommand(cc.LimitTestTemplateApplyCommand, expectQuery: false);
                Log.Info("Template applied.");
            }
            else
                Log.Warning("LimitTestTemplateApplyCommand not defined in XML — skipped.");

            Log.Info("Limit Test setup complete.");
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Run Test
        // ═══════════════════════════════════════════════════════════════════════

        private void RunTest(ScopeCommonCommands cc)
        {
            Log.Info(
                $"Limit Test run — minWaveforms={MinWaveformCount}  " +
                $"timeout={TimeoutSeconds} s  " +
                $"failCount=[{MinFailCount}, {MaxFailCount}]  " +
                $"failPct=[{MinFailPercent:F1}%, {MaxFailPercent:F1}%]");

            // ── 1. Enable limit test ───────────────────────────────────────────
            TapThread.Sleep(500);
            if (IsStateDisplaySupported && !string.IsNullOrEmpty(cc.LimitTestEnableCommand))
            {
                Scope.ScpiCommandValidated(
                    cc.LimitTestEnableCommand,
                    cc.LimitTestStateQuery,
                    "1");
                Log.Info("Limit test enabled.");
            }

            // ── 2. Wait for minimum waveform count ────────────────────────────
            if (WaitForWaveformCount && MinWaveformCount > 0)
            {
                if (string.IsNullOrEmpty(cc.LimitTestTotalQuery))
                {
                    Log.Warning(
                        "LimitTestTotalQuery not defined in XML — " +
                        "cannot poll waveform count. Waiting for full timeout instead.");
                    TapThread.Sleep((int)(TimeoutSeconds * 1000));
                }
                else
                {
                    var deadline = DateTime.UtcNow.AddSeconds(TimeoutSeconds);
                    int total = 0;

                    Log.Info(
                        $"Waiting for {MinWaveformCount} waveforms " +
                        $"(timeout {TimeoutSeconds} s, poll {PollIntervalMs} ms) ...");

                    while (total < MinWaveformCount)
                    {
                        if (DateTime.UtcNow > deadline)
                        {
                            Log.Error(
                                $"Timeout — only {total} waveforms accumulated " +
                                $"after {TimeoutSeconds} s (required {MinWaveformCount}).");
                            UpgradeVerdict(Verdict.Error);
                            DisableLimitTest(cc);
                            return;
                        }

                        TapThread.Sleep(PollIntervalMs);

                        string raw = Scope.ScpiQuery(cc.LimitTestTotalQuery).Trim();
                        if (int.TryParse(raw, out int count))
                            total = count;
                        else
                            Log.Warning($"Could not parse total count response: '{raw}'");
                    }

                    Log.Info($"Waveform count reached: {total}.");
                }
            }

            // ── 3. Freeze counters, then read results ──────────────────────────
            // Disable BEFORE querying so pass/fail/total are consistent.
            if (DisableAfterRun)
                DisableLimitTest(cc);

            PassCount = QueryInt(cc.LimitTestPassQuery, "Pass count");
            FailCount = QueryInt(cc.LimitTestFailQuery, "Fail count");
            TotalCount = QueryInt(cc.LimitTestTotalQuery, "Total count");

            // Use Pass+Fail as authoritative total (avoids off-by-one race condition)
            int effectiveTotal = PassCount + FailCount;
            if (effectiveTotal != TotalCount)
                Log.Warning(
                    $"Count mismatch: Pass({PassCount}) + Fail({FailCount}) = {effectiveTotal} " +
                    $"≠ Total({TotalCount}). Using Pass+Fail as effective total.");

            FailPercent = effectiveTotal > 0
                ? (double)FailCount / effectiveTotal * 100.0
                : double.NaN;

            Log.Info(
                $"Results — Pass={PassCount}  Fail={FailCount}  " +
                $"Total={TotalCount}  Fail%={FailPercent:F2}%");

            // ── 4. Validate against limits ─────────────────────────────────────
            bool countMaxOk = FailCount <= MaxFailCount;
            bool countMinOk = MinFailCount == 0 || FailCount >= MinFailCount;
            bool percentMaxOk = double.IsNaN(FailPercent) || FailPercent <= MaxFailPercent;
            bool percentMinOk = MinFailPercent <= 0.0
                                || (!double.IsNaN(FailPercent) && FailPercent >= MinFailPercent);

            bool countOk = countMaxOk && countMinOk;
            bool percentOk = percentMaxOk && percentMinOk;

            if (!countMaxOk)
                Log.Error($"FAIL: Fail count {FailCount} exceeds maximum {MaxFailCount}.");
            if (!countMinOk)
                Log.Error($"FAIL: Fail count {FailCount} is below minimum {MinFailCount}.");
            if (!percentMaxOk)
                Log.Error($"FAIL: Fail% {FailPercent:F2}% exceeds maximum {MaxFailPercent:F2}%.");
            if (!percentMinOk)
                Log.Error($"FAIL: Fail% {FailPercent:F2}% is below minimum {MinFailPercent:F2}%.");

            PublishDouble("Fail Count",
                FailCount, MinFailCount, MaxFailCount, "",
                countOk ? Verdict.Pass : Verdict.Fail);
            PublishDouble("Fail Percent",
                FailPercent, MinFailPercent, MaxFailPercent, "%",
                percentOk ? Verdict.Pass : Verdict.Fail);

            UpgradeVerdict(countOk && percentOk ? Verdict.Pass : Verdict.Fail);
        }

        #endregion

        // ═══════════════════════════════════════════════════════════════════════
        #region Helpers
        // ═══════════════════════════════════════════════════════════════════════

        private void DisableLimitTest(ScopeCommonCommands cc)
        {
            if (!string.IsNullOrEmpty(cc.LimitTestDisableCommand))
            {
                Scope.ExecuteCommand(cc.LimitTestDisableCommand, expectQuery: false);
                Log.Info("Limit test disabled.");
            }
        }

        /// <summary>
        /// Issues a SCPI query and parses the response as a double.
        /// Returns NaN and logs a warning if the query is null/empty or unparseable.
        /// </summary>
        private double QueryDouble(string query, string label)
        {
            if (string.IsNullOrEmpty(query))
            {
                Log.Warning($"{label} query not defined in instrument XML — skipped.");
                return double.NaN;
            }

            string raw = Scope.ScpiQuery(query).Trim();

            if (double.TryParse(raw, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double value))
            {
                Log.Info($"{label} = {value:G4}  (raw: '{raw}')");
                return value;
            }

            Log.Warning($"Could not parse {label} response: '{raw}'");
            return double.NaN;
        }

        /// <summary>
        /// Issues a SCPI query and parses the response as an int.
        /// Returns 0 and logs a warning if the query is null/empty or unparseable.
        /// </summary>
        private int QueryInt(string query, string label)
        {
            if (string.IsNullOrEmpty(query))
            {
                Log.Warning($"{label} query not defined in instrument XML — skipped.");
                return 0;
            }

            string raw = Scope.ScpiQuery(query).Trim();

            if (int.TryParse(raw, out int value))
            {
                Log.Info($"{label} = {value}  (raw: '{raw}')");
                return value;
            }

            Log.Warning($"Could not parse {label} response: '{raw}'");
            return 0;
        }

        #endregion
    }
}
