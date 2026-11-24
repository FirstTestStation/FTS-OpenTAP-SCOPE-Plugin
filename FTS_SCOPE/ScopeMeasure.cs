using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("7- Scope Measure", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Reads back an automatic measurement (e.g., Frequency, Period, Amplitude, RMS) " +
                     "from the oscilloscope and validates the value against Low/High limits. Result is published.")]
    public class ScopeMeasure : BaseScopeTestStep
    {
        #region Scope property + cache
        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1,
            Description: "Reference to the Basic Scope instrument to read from.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableChannels));
                OnPropertyChanged(nameof(AvailableMeasureParameters));
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;
        #endregion

        #region Visibility helpers
        [Browsable(false)]
        public IEnumerable<string> AvailableChannels =>
            ScopeScpiRepository.GetChannels(_scope?.Model).Select(c => c.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableMeasureParameters =>
            ScopeScpiRepository.GetMeasureParameters(_scope?.Model).Select(p => p.Name);
        #endregion

        #region Properties

        [Display("Channel", Group: "Hardware", Order: 2,
            Description: "Source channel for the measurement.")]
        [AvailableValues(nameof(AvailableChannels))]
        public string ChannelName { get; set; } = "CH1";

        [Display("Measure", Group: "Hardware", Order: 3,
            Description: "Measurement parameter to read back from the instrument.")]
        [AvailableValues(nameof(AvailableMeasureParameters))]
        public string MeasureParameter { get; set; } = "FREQ";

        [Display("Low Limit", Group: "Limits", Order: 10,
            Description: "Minimum acceptable value. Step verdict is Fail if the reading is below this value.")]
        public double LowLimit { get; set; } = 0.0;

        [Display("High Limit", Group: "Limits", Order: 11,
            Description: "Maximum acceptable value. Step verdict is Fail if the reading is above this value.")]
        public double HighLimit { get; set; } = 1e6;

        [Output]
        [Display("Measured Value", Group: "Output", Order: 20,
            Description: "Numeric value returned by the instrument.")]
        public double MeasuredValue { get; private set; }

        [Output]
        [Display("Measured Unit", Group: "Output", Order: 21,
            Description: "Engineering unit returned by the instrument (e.g., Hz, V, s).")]
        public string MeasuredUnit { get; private set; } = "";

        #endregion

        #region Run
        public override void Run()
        {
            if (Scope == null) throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;
            var ch = FindItem(def.Channels, ChannelName)
                ?? throw new Exception($"Channel '{ChannelName}' not found.");

            var param = FindItem(def.MeasureParameters, MeasureParameter)
                ?? throw new Exception($"Measure parameter '{MeasureParameter}' not found.");

            // Set measurement source and type
            if (!string.IsNullOrEmpty(cc.MeasureSourceCommand))
                Scope.ExecuteCommand(cc.MeasureSourceCommand.Replace("{Ch}", ch.ScpiValue), expectQuery: false);

            if (!string.IsNullOrEmpty(cc.MeasureTypeCommand))
                Scope.ExecuteCommand(cc.MeasureTypeCommand.Replace("{Value}", param.ScpiValue), expectQuery: false);

            TapThread.Sleep(300);

            // Read the measurement value
            if (string.IsNullOrEmpty(cc.MeasureValueQuery))
            {
                Log.Error($"MeasureValueQuery not defined for model '{Scope.Model}'.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            // {Value} is the measurement type on models whose query carries it (e.g. MEAS:{Value}?)
            string raw = Scope.ExecuteCommand(cc.MeasureValueQuery.Replace("{Value}", param.ScpiValue), expectQuery: true);

            if (string.IsNullOrWhiteSpace(raw))
            {
                Log.Error("Scope returned an empty measurement response.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            if (!double.TryParse(raw.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
            {
                Log.Error($"Could not parse numeric value from: '{raw}'");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            MeasuredValue = val;

            int? decimals = cc.NbDecimalAfterPoint;
            if (decimals.HasValue)
                MeasuredValue = RoundKeepingSmallValues(MeasuredValue, decimals.Value);

            // Read unit if supported
            if (!string.IsNullOrEmpty(cc.MeasureUnitsQuery))
                MeasuredUnit = (Scope.ExecuteCommand(cc.MeasureUnitsQuery, expectQuery: true) ?? "").Trim().Trim('"');
            else
                MeasuredUnit = param.Description ?? "";

            bool isPass = val >= LowLimit && val <= HighLimit;
            Verdict verdict = isPass ? Verdict.Pass : Verdict.Fail;
            UpgradeVerdict(verdict);

            PublishDouble(MeasureParameter, MeasuredValue, LowLimit, HighLimit, MeasuredUnit, verdict);
        }
        #endregion

        /// <summary>
        /// Rounds to at least <paramref name="decimals"/> decimals, but never wipes out a small value:
        /// a plain Math.Round(5E-4, 3) gives 0 (a 500 us pulse width read in seconds), so values below 1
        /// keep <paramref name="decimals"/> significant digits instead.
        /// </summary>
        private static double RoundKeepingSmallValues(double value, int decimals)
        {
            if (value == 0 || double.IsNaN(value) || double.IsInfinity(value)) return value;
            int magnitude = (int)Math.Floor(Math.Log10(Math.Abs(value)));
            int digits = Math.Max(decimals, decimals - magnitude);
            return Math.Round(value, Math.Min(digits, 15));
        }
    }
}
