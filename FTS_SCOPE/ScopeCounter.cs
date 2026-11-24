using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace FTS_SCOPE
{
    [Display("Scope Counter", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Configures and reads the hardware frequency counter via SCPI COUNTERFreq commands.")]
    public class ScopeCounter : BaseScopeTestStep
    {
        #region Scope + cache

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

                var available = ScopeScpiRepository.GetDefinition(_scope?.Model)
                                    ?.CounterChannels.Select(c => c.Name).ToList()
                                ?? new List<string>();

                if (available.Any() && !available.Contains(CounterChannel))
                    CounterChannel = available.First();

                OnPropertyChanged(nameof(AvailableCounterChannels));
                OnPropertyChanged(nameof(AvailableCounterStates));
                OnPropertyChanged(nameof(IsCounterSupported));
                OnPropertyChanged(nameof(HasCounterState));
                OnPropertyChanged(nameof(HasCounterLevel));
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers

        // The step is usable as soon as the frequency can be read (CounterValueQuery). Models where the
        // counter is a plain measurement (e.g. Keysight EDUX1052A: MEAS:COUN?) have no on/off state
        // and no counter trigger level, so those two are optional and checked separately below.
        [Browsable(false)]
        public bool IsCounterSupported =>
            !string.IsNullOrEmpty(CC?.CounterValueQuery);

        [Browsable(false)]
        public bool HasCounterState =>
            !string.IsNullOrEmpty(CC?.CounterStateCommand);

        [Browsable(false)]
        public bool HasCounterLevel =>
            !string.IsNullOrEmpty(CC?.CounterLevelCommand);

        [Browsable(false)]
        public IEnumerable<string> AvailableCounterChannels =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.CounterChannels.Select(c => c.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableCounterStates =>
            ScopeScpiRepository.GetCounterStates(_scope?.Model).Select(d => d.Name);

        #endregion

        #region Properties

        [Display("Channel", Group: "Counter — Setup", Order: 1.1,
            Description: "Channel to configure. Sources are populated from CounterChannels\n" +
                         "in the instrument XML definition (Ch1, Ch2, …).")]
        [EnabledIf(nameof(IsCounterSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCounterChannels))]
        public string CounterChannel
        {
            get => _counterChannel;
            set { _counterChannel = value; }
        }
        private string _counterChannel;

        [Display("Counter Display", Group: "Counter — Setup", Order: 1.0,
            Description: "Turn the counter on or off for the selected channel.")]
        [EnabledIf(nameof(HasCounterState), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCounterStates))]
        public Enabled<string> SetCounterDisplay { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "On" };

        [Display("Trigger Level (V)", Group: "Counter — Trigger Level", Order: 2.0,
            Description: "Enable and set counter trigger voltage level.")]
        [EnabledIf(nameof(HasCounterLevel), true, HideIfDisabled = true)]
        [Unit("V")]
        public Enabled<double> TriggerLevel { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };

        [Display("Settle Time (ms)", Group: "Counter — Trigger Level", Order: 2.2,
            Description: "Time to wait after setting a new trigger level.")]
        [EnabledIf(nameof(TriggerLevel), true)]
        [Unit("ms")]
        public int SettleTimeMs { get; set; } = 500;

        [Display("Read Frequency", Group: "Counter — Read", Order: 3.0,
            Description: "Read frequency from the counter.")]
        [EnabledIf(nameof(IsCounterSupported), true, HideIfDisabled = true)]
        public bool ReadFrequency { get; set; } = true;

        [Display("Validate Frequency", Group: "Limits", Order: 10.0,
            Description: "Validate the measured frequency against Low / High limits.")]
        public bool ValidateFrequency { get; set; } = false;

        [Display("Frequency Low (Hz)", Group: "Limits", Order: 10.1)]
        [EnabledIf(nameof(ValidateFrequency), true)]
        [Unit("Hz")]
        public double FrequencyLow { get; set; } = 0.0;

        [Display("Frequency High (Hz)", Group: "Limits", Order: 10.2)]
        [EnabledIf(nameof(ValidateFrequency), true)]
        [Unit("Hz")]
        public double FrequencyHigh { get; set; } = 1e6;

        [Output]
        [Display("Measured Frequency (Hz)", Group: "Output", Order: 20.0,
            Description: "Frequency measured by the hardware counter on the selected channel.")]
        [Unit("Hz")]
        public double MeasuredFrequency { get; private set; } = double.NaN;

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope), "Scope instrument is not assigned.");

            MeasuredFrequency = double.NaN;

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No SCPI definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            if (!IsCounterSupported)
            {
                Log.Error($"CounterValueQuery not defined for model '{Scope.Model}'.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            var chDef = FindItem(def.CounterChannels, CounterChannel)
                ?? throw new Exception(
                    $"Counter channel '{CounterChannel}' not found in XML. " +
                    $"Available: {string.Join(", ", def.CounterChannels.Select(c => c.Name))}");

            string scpiValue = chDef.ScpiValue;
            bool ok = true;

            // ── 1. Counter State ───────────────────────────────────────────
            if (SetCounterDisplay.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.CounterStateCommand))
                {
                    var stateDef = FindItem(def.CounterStates, SetCounterDisplay.Value)
                        ?? throw new Exception($"Counter state '{SetCounterDisplay.Value}' not found.");

                    ok &= Scope.ScpiCommandValidated(
                        Resolve(cc.CounterStateCommand, scpiValue, stateDef.ScpiValue),
                        Resolve(cc.CounterStateQuery, scpiValue),
                        stateDef.QueryValue);
                    Log.Info($"{CounterChannel} counter → {stateDef.ScpiValue}.");
                }
                else
                    Log.Warning("CounterStateCommand not defined in XML — state skipped.");
            }

            // ── 2. Trigger Level ───────────────────────────────────────────
            if (TriggerLevel.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.CounterLevelCommand))
                {
                    string lvl = TriggerLevel.Value.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        Resolve(cc.CounterLevelCommand, scpiValue, lvl),
                        Resolve(cc.CounterLevelQuery, scpiValue),
                        lvl);
                    Log.Info($"{CounterChannel} trigger level → {lvl} V.");

                    if (SettleTimeMs > 0)
                    {
                        Log.Debug($"Settling {SettleTimeMs} ms after trigger level change.");
                        TapThread.Sleep(SettleTimeMs);
                    }
                }
                else
                    Log.Warning("CounterLevelCommand not defined in XML — level skipped.");
            }

            // ── 3. Read Frequency ──────────────────────────────────────────
            if (ReadFrequency)
            {
                if (SetCounterDisplay.IsEnabled && SetCounterDisplay.Value == "Off")
                    Log.Warning($"{CounterChannel} counter is disabled — frequency read skipped.");
                else if (!string.IsNullOrEmpty(cc.CounterValueQuery))
                {
                    string qry = Resolve(cc.CounterValueQuery, scpiValue);
                    MeasuredFrequency = QueryDouble(qry, $"{CounterChannel} Frequency");
                    // Round using XML definition
                    int? decimals = cc.NbDecimalAfterPoint;
                    if (decimals.HasValue && !double.IsNaN(MeasuredFrequency))
                        MeasuredFrequency = Math.Round(MeasuredFrequency, decimals.Value);
                }
                else
                    Log.Warning("CounterValueQuery not defined in XML — read skipped.");
            }

            // ── 4. Validate ────────────────────────────────────────────────
            ok &= Validate("Frequency", MeasuredFrequency,
                ValidateFrequency, FrequencyLow, FrequencyHigh, "Hz");

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion

        #region Helpers

        private static string Resolve(string template, string scpiValue, string value = "")
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;
            return template
                .Replace("{ScpiValue}", scpiValue)
                .Replace("{Value}", value);
        }

        private double QueryDouble(string query, string label)
        {
            if (string.IsNullOrEmpty(query))
            {
                Log.Warning($"{label} query not defined — skipped.");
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
                Log.Error($"{name} FAIL: {value:G6} {unit} outside [{low:G6}, {high:G6}] {unit}.");

            return pass;
        }

        #endregion
    }
}
