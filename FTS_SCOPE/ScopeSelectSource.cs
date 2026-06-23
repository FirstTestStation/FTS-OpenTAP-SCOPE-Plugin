using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("5- Scope Select Source", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Turns one or more waveform sources ON or OFF on the oscilloscope display\n" +
                     "via the SCPI SELect command.")]
    public class ScopeSelectSource : BaseScopeTestStep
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
                OnPropertyChanged(nameof(AvailableSources));
                OnPropertyChanged(nameof(AvailableChannelStates));
                OnPropertyChanged(nameof(IsSelectSupported));
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public bool IsSelectSupported =>
            !string.IsNullOrEmpty(CC?.SelectCommandTemplate);

        [Browsable(false)]
        public IEnumerable<string> AvailableSources =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.SelectSources.Select(s => s.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableChannelStates =>
            ScopeScpiRepository.GetChannelStates(_scope?.Model).Select(s => s.Name);

        #endregion

        #region Properties

        [Display("Sources", Group: "Select — Setup", Order: 1.0,
            Description: "Sources to apply the ON/OFF state to.\n" +
                         "All sources listed here receive the same state.")]
        [EnabledIf(nameof(IsSelectSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableSources))]
        public List<string> SelectedSources { get; set; } = new List<string>();

        [Display("State", Group: "Select — Setup", Order: 1.1,
            Description: "Turn the selected sources ON or OFF.\n" +
                         "Toggle the checkbox to enable/disable sending the command at all.")]
        [EnabledIf(nameof(IsSelectSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannelStates))]
        public Enabled<string> SetState { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "On" };

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception(
                    $"No SCPI definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            if (!IsSelectSupported)
            {
                Log.Error(
                    $"SELect commands not defined for model '{Scope.Model}'. " +
                    "Add SelectCommandTemplate to the instrument XML.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            // ── State command disabled — nothing to do ─────────────────────
            if (!SetState.IsEnabled)
            {
                Log.Info("SetState disabled — no SELect commands sent.");
                UpgradeVerdict(Verdict.Pass);
                return;
            }

            // ── Resolve target state from XML ──────────────────────────────
            var target = def.ChannelStates.FirstOrDefault(s => s.Name == SetState.Value)
                ?? throw new Exception(
                    $"Channel state '{SetState.Value}' not found. " +
                    $"Available: {string.Join(", ", def.ChannelStates.Select(s => s.Name))}");

            bool ok = true;

            foreach (var srcName in SelectedSources)
            {
                var srcDef = def.SelectSources.FirstOrDefault(s => s.Name == srcName)
                    ?? throw new Exception(
                        $"Source '{srcName}' not found in XML definition. " +
                        $"Available: {string.Join(", ", def.SelectSources.Select(s => s.Name))}");

                string cmd = cc.SelectCommandTemplate
                    .Replace("{ScpiValue}", srcDef.ScpiValue)
                    .Replace("{Value}", target.ScpiValue);

                string qry = cc.SelectQueryTemplate
                    .Replace("{ScpiValue}", srcDef.ScpiValue);

                bool validated = Scope.ScpiCommandValidated(cmd, qry, target.QueryValue);

                if (validated)
                    Log.Info($"SELect:{srcDef.ScpiValue} → {target.ScpiValue} ✓");
                else
                {
                    Log.Error(
                        $"SELect:{srcDef.ScpiValue} verify FAIL — " +
                        $"expected '{target.QueryValue}'.");
                    ok = false;
                }
            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}
