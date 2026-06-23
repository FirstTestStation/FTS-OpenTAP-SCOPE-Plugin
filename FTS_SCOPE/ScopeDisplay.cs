using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace FTS_SCOPE
{
    [Display("6- Scope Display Control", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Controls oscilloscope display parameters:\n" +
                     "  Type      — waveform rendering style (Vectors, Dots, etc.)\n" +
                     "  Persist   — waveform persistence duration\n" +
                     "  Format    — display format (YT, XY)\n" +
                     "Available values for Type, Persist and Format are loaded\n" +
                     "from the instrument XML definition.")]
    public class ScopeDisplayControl : BaseScopeTestStep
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
                NotifyAll();
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(AvailableTypes));
            OnPropertyChanged(nameof(AvailablePersists));
            OnPropertyChanged(nameof(AvailableFormats));
            OnPropertyChanged(nameof(IsTypeSupported));
            OnPropertyChanged(nameof(IsPersistSupported));
            OnPropertyChanged(nameof(IsFormatSupported));
        }

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public bool IsTypeSupported =>
            !string.IsNullOrEmpty(CC?.DisplayTypeCommand);

        [Browsable(false)]
        public bool IsPersistSupported =>
            !string.IsNullOrEmpty(CC?.DisplayPersistCommand);

        [Browsable(false)]
        public bool IsFormatSupported =>
            !string.IsNullOrEmpty(CC?.DisplayFormatCommand);


        [Browsable(false)]

        public IEnumerable<string> AvailableTypes =>
    ScopeScpiRepository.GetDisplayTypes(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailablePersists =>
            ScopeScpiRepository.GetDisplayPersists(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableFormats =>
            ScopeScpiRepository.GetDisplayFormats(_scope?.Model).Select(i => i.Name);


        #endregion

        #region Properties

        // ── Display Type ──────────────────────────────────────────────
        // ── Display Type ──────────────────────────────────────────────
        [Display("Display Type", Group: "Display", Order: 1.0,
            Description: "Enable and set waveform rendering style.")]
        [EnabledIf(nameof(IsTypeSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTypes))]
        public Enabled<string> DisplayType { get; set; }
            = new Enabled<string>
            {
                IsEnabled = true,
                Value = ""
            };


        // ── Persistence ──────────────────────────────────────────────
        [Display("Persistence", Group: "Display", Order: 2.0,
            Description: "Enable and set waveform persistence duration.")]
        [EnabledIf(nameof(IsPersistSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailablePersists))]
        public Enabled<string> Persist { get; set; }
            = new Enabled<string>
            {
                IsEnabled = false,
                Value = ""
            };
        // ── Display Format ───────────────────────────────────────────
        [Display("Format", Group: "Display", Order: 3.0,
            Description: "Enable and set display format.")]
        [EnabledIf(nameof(IsFormatSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFormats))]
        public Enabled<string> Format { get; set; }
            = new Enabled<string>
            {
                IsEnabled = false,
                Value = ""
            };



        // ── Outputs ───────────────────────────────────────────────────
        [Output]
        [Display("Verified Display Type", Group: "Output", Order: 10.0,
            Description: "Display type read back from scope after setup. " +
                         "Empty if Set Display Type is disabled.")]
        public string VerifiedDisplayType { get; private set; } = string.Empty;

        [Output]
        [Display("Verified Persistence", Group: "Output", Order: 10.1,
            Description: "Persistence read back from scope after setup. " +
                         "Empty if Set Persistence is disabled.")]
        public string VerifiedPersist { get; private set; } = string.Empty;

        [Output]
        [Display("Verified Format", Group: "Output", Order: 10.2,
            Description: "Format read back from scope after setup. " +
                         "Empty if Set Format is disabled.")]
        public string VerifiedFormat { get; private set; } = string.Empty;

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            // ── Reset outputs ──────────────────────────────────────────
            VerifiedDisplayType = string.Empty;
            VerifiedPersist = string.Empty;
            VerifiedFormat = string.Empty;

            var cc = ScopeScpiRepository.GetDefinition(Scope.Model)?.CommonCommands
                ?? throw new Exception(
                    $"No SCPI definition found for model '{Scope.Model}'.");

            // ── Display Type ───────────────────────────────────────────────
            if (DisplayType.IsEnabled && !string.IsNullOrEmpty(DisplayType.Value)
     && !string.IsNullOrEmpty(cc.DisplayTypeCommand))
            {
                var item = ScopeScpiRepository.GetDisplayTypes(Scope.Model)
                    .FirstOrDefault(i => i.Name == DisplayType.Value);

                string scpiValue = item?.ScpiValue ?? DisplayType.Value;
                string queryValue = !string.IsNullOrEmpty(item?.QueryValue)
                    ? item.QueryValue
                    : scpiValue;

                bool ok = Scope.ScpiCommandValidated(
                    cc.DisplayTypeCommand.Replace("{Value}", scpiValue),
                    cc.DisplayTypeQuery,
                    queryValue);

                VerifiedDisplayType = ok ? DisplayType.Value : "VERIFY_FAILED";
                Log.Info($"Display Type → {DisplayType.Value    } " +
                         $"[sent: {scpiValue}  expected: {queryValue}]  (verified: {ok})");
                if (!ok) { Log.Warning("Display Type verification failed."); }

                UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
            }
            // ── Persistence ────────────────────────────────────────────────
            if (Persist.IsEnabled && !string.IsNullOrEmpty(Persist.Value)
                && !string.IsNullOrEmpty(cc.DisplayPersistCommand))
            {
                var item = ScopeScpiRepository.GetDisplayPersists(Scope.Model)
                    .FirstOrDefault(i => i.Name == Persist.Value);

                string scpiValue = item?.ScpiValue ?? Persist.Value;

                // Use QueryValue for validation if defined — scope may return
                // a different value than what was sent (e.g. INF → 99, OFF → 0)
                string queryValue = !string.IsNullOrEmpty(item?.QueryValue)
                    ? item.QueryValue
                    : scpiValue;

                bool ok = Scope.ScpiCommandValidated(
                    cc.DisplayPersistCommand.Replace("{Value}", scpiValue),
                    cc.DisplayPersistQuery,
                    queryValue);  // ← validate against QueryValue not ScpiValue

                VerifiedPersist = ok ? Persist.Value : "VERIFY_FAILED";
                Log.Info($"Persistence → {Persist} " +
                         $"[sent: {scpiValue}  expected: {queryValue}]  (verified: {ok})");
                if (!ok) { Log.Warning("Persistence verification failed."); }

                UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
            }

            // ── Format ─────────────────────────────────────────────────────
            if (Format.IsEnabled && !string.IsNullOrEmpty(Format.Value)
    && !string.IsNullOrEmpty(cc.DisplayFormatCommand))
            {
                var item = ScopeScpiRepository.GetDisplayFormats(Scope.Model)
                    .FirstOrDefault(i => i.Name == Format.Value);

                string scpiValue = item?.ScpiValue ?? Format.Value;
                string queryValue = !string.IsNullOrEmpty(item?.QueryValue)
                    ? item.QueryValue
                    : scpiValue;

                bool ok = Scope.ScpiCommandValidated(
                    cc.DisplayFormatCommand.Replace("{Value}", scpiValue),
                    cc.DisplayFormatQuery,
                    queryValue);

                VerifiedFormat = ok ? Format.Value : "VERIFY_FAILED";
                Log.Info($"Format → {Format} " +
                         $"[sent: {scpiValue}  expected: {queryValue}]  (verified: {ok})");
                if (!ok) { Log.Warning("Format verification failed."); }

                UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
            }

        }
        #endregion
    }
}