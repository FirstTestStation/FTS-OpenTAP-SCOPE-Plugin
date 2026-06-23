using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    // ─────────────────────────────────────────────────────────────────────────
    // Mode enum
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Controls which phase of the trend-plot workflow this step executes.
    /// </summary>
    public enum TrendPlotMode
    {
        [Display("Setup only", Description: "Configure the trend plot (state, source, type) and return immediately.")]
        SetupOnly,

        [Display("Check results", Description: "Read elapsed time, statistics, and scale; validate limits.")]
        CheckResults
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Test step
    // ─────────────────────────────────────────────────────────────────────────

    [Display("Scope Trend Plot", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Records and reads an oscilloscope Trend Plot slot (TP1 or TP2).\n\n" +
                     "NOTE: State (Run / Stop) applies globally to both TP1 and TP2 simultaneously.\n\n" +
                     "Workflow:\n" +
                     "  1. Setup Only  (State = Run)  — start recording, configure source / type.\n" +
                     "  2. < other test steps >\n" +
                     "  3. Setup Only  (State = Stop) — freeze statistics on both channels.\n" +
                     "  4. Check Results              — read and validate statistics.")]
    public class ScopeTrendPlot : BaseScopeTestStep
    {
        // ─────────────────────────────────────────────────────────────────────
        // Scope + cache
        // ─────────────────────────────────────────────────────────────────────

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

                var def = ScopeScpiRepository.GetDefinition(_scope?.Model);

                var channels = def?.TrendPlotChannels.Select(c => c.Name).ToList() ?? new List<string>();
                if (channels.Any() && !channels.Contains(TrendPlotChannel))
                    TrendPlotChannel = channels.First();

                var sources = def?.TrendPlotSources.Select(s => s.Name).ToList() ?? new List<string>();
                if (sources.Any() && !sources.Contains(Source.Value))
                    Source = new Enabled<string> { IsEnabled = Source.IsEnabled, Value = sources.First() };

                var types = def?.TrendPlotTypes.Select(t => t.Name).ToList() ?? new List<string>();
                if (types.Any() && !types.Contains(MeasurementType.Value))
                    MeasurementType = new Enabled<string> { IsEnabled = MeasurementType.IsEnabled, Value = types.First() };

                NotifyAll();
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(IsTrendPlotSupported));
            OnPropertyChanged(nameof(IsSetupMode));
            OnPropertyChanged(nameof(IsCheckMode));
            OnPropertyChanged(nameof(AvailableChannels));
            OnPropertyChanged(nameof(AvailableSources));
            OnPropertyChanged(nameof(AvailableTypes));
            OnPropertyChanged(nameof(AvailableStates));
        }

        // ─────────────────────────────────────────────────────────────────────
        // Visibility helpers
        // ─────────────────────────────────────────────────────────────────────

        [Browsable(false)]
        public bool IsTrendPlotSupported =>
            !string.IsNullOrEmpty(CC?.TrendPlotStateCommand);

        [Browsable(false)]
        public bool IsSetupMode => IsTrendPlotSupported && Mode == TrendPlotMode.SetupOnly;

        [Browsable(false)]
        public bool IsCheckMode => IsTrendPlotSupported && Mode == TrendPlotMode.CheckResults;

        [Browsable(false)]
        public IEnumerable<string> AvailableChannels =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.TrendPlotChannels.Select(c => c.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableSources =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.TrendPlotSources.Select(s => s.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableTypes =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.TrendPlotTypes.Select(t => t.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableStates =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.TrendPlotStates.Select(s => s.Name)
            ?? Enumerable.Empty<string>();

        // ─────────────────────────────────────────────────────────────────────
        // Mode
        // ─────────────────────────────────────────────────────────────────────

        [Display("Mode", Group: "Trend Plot — Setup", Order: 0.5,
            Description: "Controls what this step does:\n" +
                         "  Setup Only    — writes state / source / type and returns immediately.\n" +
                         "                  Use State = Run to start, State = Stop to freeze.\n" +
                         "  Check Results — reads elapsed time, statistics, and scale; validates limits.")]
        [EnabledIf(nameof(IsTrendPlotSupported), true, HideIfDisabled = true)]
        public TrendPlotMode Mode
        {
            get => _mode;
            set
            {
                _mode = value;
                NotifyAll();
            }
        }
        private TrendPlotMode _mode = TrendPlotMode.SetupOnly;

        // Set to true when CheckResults executes — tells PostPlanRun to stop the trend plot.
        private bool _ranCheckResults;

        // ─────────────────────────────────────────────────────────────────────
        // Trend Plot — Channel  (all modes)
        // ─────────────────────────────────────────────────────────────────────

        [Display("Trend Plot Channel", Group: "Trend Plot — Setup", Order: 1.0,
            Description: "Trend plot slot to configure.\n" +
                         "Available slots are populated from TrendPlotChannels in the instrument XML.")]
        [EnabledIf(nameof(IsTrendPlotSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannels))]
        public string TrendPlotChannel { get; set; }

        // ─────────────────────────────────────────────────────────────────────
        // Trend Plot — State  (Setup only)
        // ─────────────────────────────────────────────────────────────────────

        [Display("State", Group: "Trend Plot — Setup", Order: 1.1,
            Description: "State to write to the trend plot.\n" +
                         "Check to write the state; uncheck to skip.\n" +
                         "Set to Run to start recording; set to Stop to freeze statistics.\n" +
                         "Available states are populated from TrendPlotStates in the instrument XML.")]
        [EnabledIf(nameof(IsSetupMode), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableStates))]
        public Enabled<string> State { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "Run" };

        // ─────────────────────────────────────────────────────────────────────
        // Trend Plot — Source  (Setup only)
        // ─────────────────────────────────────────────────────────────────────

        [Display("Source", Group: "Trend Plot — Source", Order: 2.0,
            Description: "Waveform source tracked by this trend plot slot.\n" +
                         "Check to write the source; uncheck to skip.\n" +
                         "Available sources are populated from TrendPlotSources in the instrument XML.\n" +
                         "Dual-source entries measure the relationship between two channels.")]
        [EnabledIf(nameof(IsSetupMode), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableSources))]
        public Enabled<string> Source { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "" };

        // ─────────────────────────────────────────────────────────────────────
        // Trend Plot — Measurement Type  (Setup only)
        // ─────────────────────────────────────────────────────────────────────

        [Display("Measurement Type", Group: "Trend Plot — Type", Order: 3.0,
            Description: "Measurement parameter recorded over time by the trend plot.\n" +
                         "Check to write the type; uncheck to skip.\n" +
                         "Available types are populated from TrendPlotTypes in the instrument XML.")]
        [EnabledIf(nameof(IsSetupMode), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTypes))]
        public Enabled<string> MeasurementType { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "" };

        // ─────────────────────────────────────────────────────────────────────
        // Trend Plot — Read  (Check Results only)
        // ─────────────────────────────────────────────────────────────────────

        [Display("Read Elapsed Time", Group: "Trend Plot — Read", Order: 4.0,
            Description: "Query the elapsed time since the trend plot was started.\n" +
                         "Uses the elapsed time query defined in the instrument XML.\n" +
                         "The result is stored in the Elapsed Time output in seconds.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ReadElapsedTime { get; set; } = false;

        [Display("Read Statistics", Group: "Trend Plot — Read", Order: 4.1,
            Description: "Query the statistical average, minimum, and maximum values\n" +
                         "accumulated by the selected trend plot slot.\n" +
                         "Uses the stat queries defined in the instrument XML.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ReadStats { get; set; } = true;

        [Display("Read Scale Info", Group: "Trend Plot — Read", Order: 4.2,
            Description: "Query the current per-division scale, display maximum, and display\n" +
                         "minimum for the selected trend plot slot.\n" +
                         "Uses the scale queries defined in the instrument XML.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ReadScale { get; set; } = false;

        // ─────────────────────────────────────────────────────────────────────
        // Limits  (Check Results only)
        // ─────────────────────────────────────────────────────────────────────

        [Display("Validate Average", Group: "Limits", Order: 10.0,
            Description: "Validate the statistical average against Low / High limits.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ValidateAvg { get; set; } = false;

        [Display("Average Low", Group: "Limits", Order: 10.1)]
        [EnabledIf(nameof(ValidateAvg), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double AvgLow { get; set; } = 0.0;

        [Display("Average High", Group: "Limits", Order: 10.2)]
        [EnabledIf(nameof(ValidateAvg), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double AvgHigh { get; set; } = 1.0;

        [Display("Validate Min", Group: "Limits", Order: 10.3,
            Description: "Validate the statistical minimum against Low / High limits.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ValidateMin { get; set; } = false;

        [Display("Min Low", Group: "Limits", Order: 10.4)]
        [EnabledIf(nameof(ValidateMin), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double MinLow { get; set; } = 0.0;

        [Display("Min High", Group: "Limits", Order: 10.5)]
        [EnabledIf(nameof(ValidateMin), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double MinHigh { get; set; } = 1.0;

        [Display("Validate Max", Group: "Limits", Order: 10.6,
            Description: "Validate the statistical maximum against Low / High limits.")]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public bool ValidateMax { get; set; } = false;

        [Display("Max Low", Group: "Limits", Order: 10.7)]
        [EnabledIf(nameof(ValidateMax), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double MaxLow { get; set; } = 0.0;

        [Display("Max High", Group: "Limits", Order: 10.8)]
        [EnabledIf(nameof(ValidateMax), true)]
        [EnabledIf(nameof(IsCheckMode), true, HideIfDisabled = true)]
        public double MaxHigh { get; set; } = 1.0;

        // ─────────────────────────────────────────────────────────────────────
        // Outputs
        // ─────────────────────────────────────────────────────────────────────

        [Output]
        [Display("Elapsed Time", Group: "Output", Order: 20.0,
            Description: "Time elapsed since trend plot started. NaN if not read.")]
        public double ElapsedTime { get; private set; } = double.NaN;

        [Output]
        [Display("Average", Group: "Output", Order: 20.1,
            Description: "Statistical average of all acquired measurements. NaN if not read.")]
        public double Average { get; private set; } = double.NaN;

        [Output]
        [Display("Minimum", Group: "Output", Order: 20.2,
            Description: "Statistical minimum of all acquired measurements. NaN if not read.")]
        public double Minimum { get; private set; } = double.NaN;

        [Output]
        [Display("Maximum", Group: "Output", Order: 20.3,
            Description: "Statistical maximum of all acquired measurements. NaN if not read.")]
        public double Maximum { get; private set; } = double.NaN;

        [Output]
        [Display("Scale", Group: "Output", Order: 20.4,
            Description: "Current per-division scale. NaN if not read.")]
        public double Scale { get; private set; } = double.NaN;

        [Output]
        [Display("Scale Max", Group: "Output", Order: 20.5,
            Description: "Maximum value of the display range. NaN if not read.")]
        public double ScaleMax { get; private set; } = double.NaN;

        [Output]
        [Display("Scale Min", Group: "Output", Order: 20.6,
            Description: "Minimum value of the display range. NaN if not read.")]
        public double ScaleMin { get; private set; } = double.NaN;

        [Output]
        [Display("Measured Unit", Group: "Output", Order: 20.7,
    Description: "Engineering unit returned by the instrument for this trend plot slot.")]
        public string MeasuredUnit { get; private set; } = "";

        // ─────────────────────────────────────────────────────────────────────
        // Run
        // ─────────────────────────────────────────────────────────────────────

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            // Reset outputs every run
            ElapsedTime = Average = Minimum = Maximum = double.NaN;
            Scale = ScaleMax = ScaleMin = double.NaN;
            _ranCheckResults = false;

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No SCPI definition found for model '{Scope.Model}'.");

            if (!IsTrendPlotSupported)
            {
                Log.Error(
                    $"Trend Plot commands not defined for model '{Scope.Model}'. " +
                    "Add TrendPlotStateCommand to the instrument XML. " +
                    "Note: TRENDPLOT is TBS1000B only.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            switch (Mode)
            {
                case TrendPlotMode.SetupOnly:
                    RunSetup(def);
                    break;

                case TrendPlotMode.CheckResults:
                    RunCheckResults(def);
                    break;
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Mode: Setup Only
        // ─────────────────────────────────────────────────────────────────────

        private void RunSetup(ScopeDefinition def)
        {
            var cc = def.CommonCommands;

            var chDef = def.TrendPlotChannels.FirstOrDefault(c => c.Name == TrendPlotChannel)
                ?? throw new Exception(
                    $"Trend plot channel '{TrendPlotChannel}' not found in XML. " +
                    $"Available: {string.Join(", ", def.TrendPlotChannels.Select(c => c.Name))}");

            string scpiValue = chDef.ScpiValue;
            bool ok = true;

            // ── Set State ─────────────────────────────────────────────────────
            if (State.IsEnabled)
            {
                var stateDef = def.TrendPlotStates.FirstOrDefault(s => s.Name == State.Value)
                    ?? throw new Exception($"Trend plot state '{State.Value}' not found in XML.");

                ok &= Scope.ScpiCommandValidated(
                    cc.TrendPlotStateCommand.Replace("{Value}", stateDef.ScpiValue),
                    cc.TrendPlotStateQuery,
                    stateDef.QueryValue);

                Log.Info($"Trend plot state → {stateDef.ScpiValue}.");
            }

            // ── Set Source ────────────────────────────────────────────────────
            if (Source.IsEnabled)
            {
                var srcDef = def.TrendPlotSources.FirstOrDefault(s => s.Name == Source.Value)
                    ?? throw new Exception($"Trend plot source '{Source.Value}' not found in XML.");

                ok &= Scope.ScpiCommandValidated(
                    Resolve(cc.TrendPlotSourceCommand, scpiValue, srcDef.ScpiValue),
                    Resolve(cc.TrendPlotSourceQuery, scpiValue),
                    srcDef.ScpiValue);

                Log.Info($"Trend plot source → {srcDef.ScpiValue}.");
            }

            // ── Set Measurement Type ──────────────────────────────────────────
            if (MeasurementType.IsEnabled)
            {
                var typeDef = def.TrendPlotTypes.FirstOrDefault(t => t.Name == MeasurementType.Value)
                    ?? throw new Exception($"Trend plot type '{MeasurementType.Value}' not found in XML.");

                ok &= Scope.ScpiCommandValidated(
                    Resolve(cc.TrendPlotTypeCommand, scpiValue, typeDef.ScpiValue),
                    Resolve(cc.TrendPlotTypeQuery, scpiValue),
                    typeDef.ScpiValue);

                Log.Info($"Trend plot measurement type → {typeDef.ScpiValue}.");
            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Mode: Check Results
        // ─────────────────────────────────────────────────────────────────────

       

        private void RunCheckResults(ScopeDefinition def)
        {
            _ranCheckResults = true;
            var cc = def.CommonCommands;

            int? decimals = cc.NbDecimalAfterPoint;

            var chDef = def.TrendPlotChannels.FirstOrDefault(c => c.Name == TrendPlotChannel)
                ?? throw new Exception(
                    $"Trend plot channel '{TrendPlotChannel}' not found in XML. " +
                    $"Available: {string.Join(", ", def.TrendPlotChannels.Select(c => c.Name))}");

            string scpiValue = chDef.ScpiValue;
            bool ok = true;

            // ── Read Elapsed Time ─────────────────────────────────────────────
            if (ReadElapsedTime)
                ElapsedTime = QueryTimeSpanAsSeconds(cc.TrendPlotTimeQuery, "Elapsed Time");
            if (decimals.HasValue && !double.IsNaN(ElapsedTime))
                ElapsedTime = Math.Round(ElapsedTime, decimals.Value);

            // ── Read Statistics ───────────────────────────────────────────────
            if (ReadStats)
            {
                Average = QueryDouble(Resolve(cc.TrendPlotAvgQuery, scpiValue), $"{scpiValue} Avg");
                Minimum = QueryDouble(Resolve(cc.TrendPlotMinQuery, scpiValue), $"{scpiValue} Min");
                Maximum = QueryDouble(Resolve(cc.TrendPlotMaxQuery, scpiValue), $"{scpiValue} Max");

                if (decimals.HasValue)
                {
                    if (!double.IsNaN(Average)) Average = Math.Round(Average, decimals.Value);
                    if (!double.IsNaN(Minimum)) Minimum = Math.Round(Minimum, decimals.Value);
                    if (!double.IsNaN(Maximum)) Maximum = Math.Round(Maximum, decimals.Value);
                }
            }

            // ── Read Scale ────────────────────────────────────────────────────
            if (ReadScale)
            {
                Scale = QueryDouble(Resolve(cc.TrendPlotScaleQuery, scpiValue), $"{scpiValue} Scale");
                ScaleMax = QueryDouble(Resolve(cc.TrendPlotScaleMaxQuery, scpiValue), $"{scpiValue} ScaleMax");
                ScaleMin = QueryDouble(Resolve(cc.TrendPlotScaleMinQuery, scpiValue), $"{scpiValue} ScaleMin");

                if (decimals.HasValue)
                {
                    if (!double.IsNaN(Scale)) Scale = Math.Round(Scale, decimals.Value);
                    if (!double.IsNaN(ScaleMax)) ScaleMax = Math.Round(ScaleMax, decimals.Value);
                    if (!double.IsNaN(ScaleMin)) ScaleMin = Math.Round(ScaleMin, decimals.Value);
                }
            }

            // ── Read Unit ─────────────────────────────────────────────────────
            MeasuredUnit = "";
            if (!string.IsNullOrEmpty(cc.TrendPlotUnitsQuery))
                MeasuredUnit = (Scope.ScpiQuery(Resolve(cc.TrendPlotUnitsQuery, scpiValue)) ?? "")
              .Trim().Trim('"');
            else
            {
                var typeDef = def.TrendPlotTypes.FirstOrDefault(t => t.Name == MeasurementType.Value);
                MeasuredUnit = typeDef?.Description ?? "";
            }

            Log.Info($"Measured Unit → '{MeasuredUnit}'");

            // ── Validate ──────────────────────────────────────────────────────
            ok &= Validate("Average", Average, ValidateAvg, AvgLow, AvgHigh, "");
            ok &= Validate("Minimum", Minimum, ValidateMin, MinLow, MinHigh, "");
            ok &= Validate("Maximum", Maximum, ValidateMax, MaxLow, MaxHigh, "");

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);


     

        }

        // ─────────────────────────────────────────────────────────────────────
        // PostPlanRun — stop only when Check Results was the last mode run
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// If this step instance ran in CheckResults mode during the plan,
        /// sends TRENDPLOT:STATE STOP on plan completion (pass, fail, or abort).
        /// If the step last ran as Setup Only, the trend plot is left in whatever
        /// state the user set — no automatic interference.
        /// </summary>
        public override void PostPlanRun()
        {
            base.PostPlanRun();

            if (!_ranCheckResults || Scope == null) return;

            try
            {
                var def = ScopeScpiRepository.GetDefinition(Scope.Model);
                var cc = def?.CommonCommands;

                if (cc == null || string.IsNullOrEmpty(cc.TrendPlotStateCommand))
                    return;

                var stopDef = def.TrendPlotStates.FirstOrDefault(s => s.Name == "Stop");
                if (stopDef == null)
                {
                    Log.Warning("TrendPlotStates 'Stop' not found in XML — PostPlanRun cleanup skipped.");
                    return;
                }

                string cmd = cc.TrendPlotStateCommand.Replace("{Value}", stopDef.ScpiValue);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"PostPlanRun: TRENDPLOT:STATE → {stopDef.ScpiValue} (cleanup after Check Results).");
            }
            catch (Exception ex)
            {
                // Never throw from PostPlanRun — log and continue.
                Log.Warning($"PostPlanRun: failed to stop trend plot: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────────────────

        private static string Resolve(string template, string scpiValue, string value = "")
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            return template
                .Replace("{ScpiValue}", scpiValue)
                .Replace("{Value}", value);
        }

        private double QueryTimeSpanAsSeconds(string query, string label)
        {
            if (string.IsNullOrEmpty(query))
            {
                Log.Warning($"{label} query not defined in instrument XML — skipped.");
                return double.NaN;
            }

            // Scope returns a quoted "HH:MM:SS" string e.g. "00:00:30" — strip quotes first.
            string raw = Scope.ScpiQuery(query).Trim().Trim('"');

            if (TimeSpan.TryParseExact(raw, @"hh\:mm\:ss",
                    CultureInfo.InvariantCulture, out TimeSpan ts))
            {
                double seconds = ts.TotalSeconds;
                Log.Info($"{label} = {seconds:G6} s  (raw: '{raw}')");
                return seconds;
            }

            Log.Warning($"Could not parse {label} as HH:MM:SS: '{raw}'");
            return double.NaN;
        }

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
                Log.Info($"{label} = {value:G6}  (raw: '{raw}')");
                return value;
            }

            Log.Warning($"Could not parse {label} response: '{raw}'");
            return double.NaN;
        }

        private bool Validate(string name, double value, bool enabled,
            double low, double high, string unit)
        {
            if (!enabled) return true;

            if (double.IsNaN(value))
            {
                Log.Error($"Cannot validate '{name}' — value is NaN.");
                UpgradeVerdict(Verdict.Error);
                return false;
            }

            bool pass = value >= low && value <= high;
            Verdict v = pass ? Verdict.Pass : Verdict.Fail;

            UpgradeVerdict(v);
            PublishDouble(name, value, low, high, unit, v);

            if (!pass)
                Log.Error($"{name} FAIL: {value:G6} outside [{low:G6}, {high:G6}].");

            return pass;
        }
    }
}
