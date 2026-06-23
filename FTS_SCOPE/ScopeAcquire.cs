using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("1- Scope Acquire", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Controls the oscilloscope acquisition mode and state.")]
    public class ScopeAcquire : BaseScopeTestStep
    {
        #region Scope property + cache

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1,
            Description: "Reference to the Basic Scope instrument to control.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;

                OnPropertyChanged(nameof(AvailableAcquireModes));
                OnPropertyChanged(nameof(AvailableAcquireStates));
                OnPropertyChanged(nameof(AvailableStopAfterModes));
                OnPropertyChanged(nameof(AvailableAverageCounts));
                OnPropertyChanged(nameof(IsAcquireModeSupported));
                OnPropertyChanged(nameof(IsStopAfterSupported));
                OnPropertyChanged(nameof(IsAverageMode));

                var availableModes = ScopeScpiRepository.GetAcquireModes(_scope?.Model)
                    .Select(m => m.Name).ToList();
                if (availableModes.Any() && !availableModes.Contains(AcquireMode?.Value))
                    AcquireMode = new Enabled<string> { IsEnabled = AcquireMode?.IsEnabled ?? false, Value = availableModes.First() };

                var availableStates = ScopeScpiRepository.GetAcquireStates(_scope?.Model)
                    .Select(m => m.Name).ToList();
                if (availableStates.Any() && !availableStates.Contains(AcquireState?.Value))
                    AcquireState = new Enabled<string> { IsEnabled = AcquireState?.IsEnabled ?? true, Value = availableStates.First() };

                var availableStopAfter = ScopeScpiRepository.GetAcquireStopAfterModes(_scope?.Model)
                    .Select(m => m.Name).ToList();
                if (availableStopAfter.Any() && !availableStopAfter.Contains(StopAfter?.Value))
                    StopAfter = new Enabled<string> { IsEnabled = StopAfter?.IsEnabled ?? false, Value = availableStopAfter.First() };

                var availableAvg = ScopeScpiRepository.GetAverageNumber(_scope?.Model)
                    .Select(a => a.Name).ToList();
                if (availableAvg.Any() && !availableAvg.Contains(NumAverage?.Value))
                    NumAverage = new Enabled<string> { IsEnabled = NumAverage?.IsEnabled ?? false, Value = availableAvg.First() };
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public IEnumerable<string> AvailableAcquireModes =>
            ScopeScpiRepository.GetAcquireModes(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableAcquireStates =>
            ScopeScpiRepository.GetAcquireStates(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableStopAfterModes =>
            ScopeScpiRepository.GetAcquireStopAfterModes(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableAverageCounts =>
            ScopeScpiRepository.GetAverageNumber(_scope?.Model).Select(a => a.Name);

        [Browsable(false)]
        public bool IsAcquireModeSupported => !string.IsNullOrEmpty(CC?.AcquireModeCommand);

        [Browsable(false)]
        public bool IsStopAfterSupported => !string.IsNullOrEmpty(CC?.AcquireStopAfterCommand);

        [Browsable(false)]
        public bool IsAverageMode =>
            IsAcquireModeSupported &&
            AcquireMode?.IsEnabled == true &&
            AcquireMode?.Value == "Average";

        #endregion

        #region Properties

        // ── Acquire Action (Run / Stop) ────────────────────────────────────
        [Display("Action", Group: "Acquire", Order: 2,
            Description: "Run — starts acquisition. Stop — halts acquisition.")]
        [AvailableValues(nameof(AvailableAcquireStates))]
        public Enabled<string> AcquireState
        {
            get => _acquireState;
            set
            {
                _acquireState = value ?? new Enabled<string> { IsEnabled = true, Value = "Run" };
                OnPropertyChanged(nameof(IsAverageMode));
            }
        }
        private Enabled<string> _acquireState = new Enabled<string> { IsEnabled = true, Value = "Run" };

        // ── Stop After (RunStop / Sequence) ───────────────────────────────
        [Display("Stop After", Group: "Acquire", Order: 3,
            Description: "RunStop — continuous acquisition. Sequence — stop after one complete acquisition.")]
        [EnabledIf(nameof(IsStopAfterSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableStopAfterModes))]
        public Enabled<string> StopAfter
        {
            get => _stopAfter;
            set => _stopAfter = value ?? new Enabled<string> { IsEnabled = false, Value = "RunStop" };
        }
        private Enabled<string> _stopAfter = new Enabled<string> { IsEnabled = false, Value = "RunStop" };

        // ── Acquire Mode (Sample / Peak Detect / Average) ──────────────────
        [Display("Mode", Group: "Acquire Mode", Order: 1.5,
            Description: "Sample — first sampled value. Peak Detect — high/low range. Average — average of N acquisitions.")]
        [EnabledIf(nameof(IsAcquireModeSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableAcquireModes))]
        public Enabled<string> AcquireMode
        {
            get => _acquireMode;
            set
            {
                _acquireMode = value ?? new Enabled<string> { IsEnabled = false, Value = "Sample" };
                OnPropertyChanged(nameof(IsAverageMode));
            }
        }
        private Enabled<string> _acquireMode = new Enabled<string> { IsEnabled = false, Value = "Sample" };

        // ── Average Count ──────────────────────────────────────────────────
        [Display("Count", Group: "Acquire Mode", Order: 1.6,
            Description: "Number of waveform acquisitions used to compute the average.")]
        [EnabledIf(nameof(IsAverageMode), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableAverageCounts))]
        public Enabled<string> NumAverage
        {
            get => _numAverage;
            set => _numAverage = value ?? new Enabled<string> { IsEnabled = false, Value = "4" };
        }
        private Enabled<string> _numAverage = new Enabled<string> { IsEnabled = false, Value = "4" };

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null) throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;
            bool ok = true;

            // ── 1. Set Acquire Mode ────────────────────────────────────────
            if (AcquireMode.IsEnabled && !string.IsNullOrEmpty(cc.AcquireModeCommand))
            {
                var modeItem = def.AcquireModes.FirstOrDefault(m => m.Name == AcquireMode.Value)
                    ?? throw new Exception($"Acquire mode '{AcquireMode.Value}' not found for model '{Scope.Model}'.");

                string cmd = cc.AcquireModeCommand.Replace("{Mode}", modeItem.ScpiValue);
                ok &= Scope.ScpiCommandValidated(cmd, cc.AcquireModeQuery, modeItem.ScpiValue);
            }

            // ── 2. Set Average Count (only when Average mode is enabled) ───
            if (AcquireMode.IsEnabled && IsAverageMode &&
                NumAverage.IsEnabled && !string.IsNullOrEmpty(cc.AcquireNumAvgCommand))
            {
                var avgItem = def.AverageNumber.FirstOrDefault(a => a.Name == NumAverage.Value)
                    ?? throw new Exception($"Average count '{NumAverage.Value}' not found for model '{Scope.Model}'.");

                string cmd = cc.AcquireNumAvgCommand.Replace("{Count}", avgItem.ScpiValue);
                ok &= Scope.ScpiCommandValidated(cmd, cc.AcquireNumAvgQuery, avgItem.ScpiValue);
            }

            // ── 3. Set Stop After (RunStop / Sequence) ─────────────────────
            if (StopAfter.IsEnabled && !string.IsNullOrEmpty(cc.AcquireStopAfterCommand))
            {
                var stopItem = def.AcquireStopAfterModes.FirstOrDefault(m => m.Name == StopAfter.Value)
                    ?? throw new Exception($"StopAfter mode '{StopAfter.Value}' not found for model '{Scope.Model}'.");

                string cmd = cc.AcquireStopAfterCommand.Replace("{Value}", stopItem.ScpiValue);
                ok &= Scope.ScpiCommandValidated(cmd, cc.AcquireStopAfterQuery, stopItem.ScpiValue);
            }

            // ── 4. Set Acquire State (Run / Stop) ──────────────────────────
            // NoOpc="true" in XML — ExecuteCommand skips *OPC? automatically
            if (AcquireState.IsEnabled && !string.IsNullOrEmpty(cc.AcquireStateCommand))
            {
                var stateItem = def.AcquireStates.FirstOrDefault(s => s.Name == AcquireState.Value)
                    ?? throw new Exception($"Acquire state '{AcquireState.Value}' not found for model '{Scope.Model}'.");

                string cmd = cc.AcquireStateCommand.Replace("{Mode}", stateItem.ScpiValue);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"Acquire state set to: {AcquireState.Value}");

                // Query back actual state for logging
                if (!string.IsNullOrEmpty(cc.AcquireStateQuery))
                {
                    TapThread.Sleep(200);
                    string response = Scope.ExecuteCommand(cc.AcquireStateQuery, expectQuery: true) ?? "";
                    Log.Info($"ACQ:STATE? → '{response}'");
                }
            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}
