using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("4- Scope Trigger", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Configures oscilloscope trigger type (Edge, Pulse, Video) and all associated parameters. " +
                     "Each parameter can be individually enabled or disabled.")]
    public class ScopeTrigger : BaseScopeTestStep
    {
        #region Scope + cache

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1)]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableTriggerTypes));
                OnPropertyChanged(nameof(AvailableTriggerSources));
                OnPropertyChanged(nameof(AvailableTriggerSlopes));
                OnPropertyChanged(nameof(AvailableTriggerModes));
                OnPropertyChanged(nameof(AvailableTriggerCouplings));
                OnPropertyChanged(nameof(AvailablePulsePolarities));
                OnPropertyChanged(nameof(AvailablePulseWhens));
                OnPropertyChanged(nameof(AvailableVideoSyncs));
                OnPropertyChanged(nameof(AvailableVideoPolarities));
                OnPropertyChanged(nameof(AvailableVideoStandards));
                OnPropertyChanged(nameof(IsTriggerTypeSupported));
                OnPropertyChanged(nameof(IsTriggerSourceSupported));
                OnPropertyChanged(nameof(IsTriggerSlopeSupported));
                OnPropertyChanged(nameof(IsTriggerLevelSupported));
                OnPropertyChanged(nameof(IsTriggerModeSupported));
                OnPropertyChanged(nameof(IsTriggerCouplingSupported));
                OnPropertyChanged(nameof(IsTriggerHoldoffSupported));
                OnPropertyChanged(nameof(IsPulseTriggerSupported));
                OnPropertyChanged(nameof(IsVideoTriggerSupported));
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers — Support

        [Browsable(false)] public bool IsTriggerTypeSupported     => !string.IsNullOrEmpty(CC?.TriggerTypeCommand);
        [Browsable(false)] public bool IsTriggerSourceSupported   => !string.IsNullOrEmpty(CC?.TriggerSourceCommand);
        [Browsable(false)] public bool IsTriggerSlopeSupported    => !string.IsNullOrEmpty(CC?.TriggerSlopeCommand);
        [Browsable(false)] public bool IsTriggerLevelSupported    => !string.IsNullOrEmpty(CC?.TriggerLevelCommand);
        [Browsable(false)] public bool IsTriggerModeSupported     => !string.IsNullOrEmpty(CC?.TriggerModeCommand);
        [Browsable(false)] public bool IsTriggerCouplingSupported => !string.IsNullOrEmpty(CC?.TriggerCouplingCommand);
        [Browsable(false)] public bool IsTriggerHoldoffSupported  => !string.IsNullOrEmpty(CC?.TriggerHoldoffCommand);
        [Browsable(false)] public bool IsPulseTriggerSupported    => !string.IsNullOrEmpty(CC?.TriggerPulseSourceCommand);
        [Browsable(false)] public bool IsVideoTriggerSupported    => !string.IsNullOrEmpty(CC?.TriggerVideoSourceCommand);

        #endregion

        #region Visibility helpers — Type

        [Browsable(false)] public bool IsEdgeType      => TriggerType.Value == "Edge";
        [Browsable(false)] public bool IsPulseType     => TriggerType.Value == "Pulse";
        [Browsable(false)] public bool IsVideoType     => TriggerType.Value == "Video";
        [Browsable(false)] public bool IsVideoLineNum  => VideoSync.Value == "Line Num";

        #endregion

        #region Visibility helpers — Available lists

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerTypes =>
            ScopeScpiRepository.GetTriggerTypes(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerSources =>
            ScopeScpiRepository.GetTriggerSources(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerSlopes =>
            ScopeScpiRepository.GetTriggerSlopes(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerModes =>
            ScopeScpiRepository.GetTriggerModes(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerCouplings =>
            ScopeScpiRepository.GetTriggerCouplings(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailablePulsePolarities =>
            ScopeScpiRepository.GetPulseTriggerPolarities(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailablePulseWhens =>
            ScopeScpiRepository.GetPulseTriggerWhens(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableVideoSyncs =>
            ScopeScpiRepository.GetVideoTriggerSyncs(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableVideoPolarities =>
            ScopeScpiRepository.GetVideoTriggerPolarities(_scope?.Model).Select(x => x.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableVideoStandards =>
            ScopeScpiRepository.GetVideoStandards(_scope?.Model).Select(x => x.Name);

        #endregion

        #region Properties — Common

        [Display("Type", Group: "Trigger", Order: 1.0,
            Description: "Select trigger type (Edge, Pulse, or Video).")]
        [AvailableValues(nameof(AvailableTriggerTypes))]
        [EnabledIf(nameof(IsTriggerTypeSupported), true, HideIfDisabled = true)]
        public Enabled<string> TriggerType { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "Edge" };

        [Display("Source", Group: "Trigger", Order: 1.1,
            Description: "Input channel used as trigger source.")]
        [AvailableValues(nameof(AvailableTriggerSources))]
        [EnabledIf(nameof(IsTriggerSourceSupported), true, HideIfDisabled = true)]
        public Enabled<string> TriggerSource { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "CH1" };

        [Display("Mode", Group: "Trigger", Order: 1.2,
            Description: "Trigger operating mode (Auto, Normal, Single).")]
        [AvailableValues(nameof(AvailableTriggerModes))]
        [EnabledIf(nameof(IsTriggerModeSupported), true, HideIfDisabled = true)]
        public Enabled<string> TriggerMode { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "Auto" };

        [Display("Level (V)", Group: "Trigger", Order: 1.3,
            Description: "Trigger threshold level used for Edge, Pulse, and Video trigger systems.")]
        [Unit("V")]
        [EnabledIf(nameof(IsTriggerLevelSupported), true, HideIfDisabled = true)]
        public Enabled<double> TriggerLevel { get; set; }
            = new Enabled<double> { IsEnabled = true, Value = 0.0 };

        [Display("Holdoff (s)", Group: "Trigger", Order: 1.4,
            Description: "Minimum delay between trigger events.")]
        [Unit("s")]
        [EnabledIf(nameof(IsTriggerHoldoffSupported), true, HideIfDisabled = true)]
        public Enabled<double> TriggerHoldoff { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 20e-9 };

        #endregion

        #region Properties — Edge

        [Display("Slope", Group: "Type -- Edge", Order: 3.0,
            Description: "Select rising or falling edge trigger.")]
        [AvailableValues(nameof(AvailableTriggerSlopes))]
        [EnabledIf(nameof(IsEdgeType), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsTriggerSlopeSupported), true, HideIfDisabled = true)]
        public Enabled<string> TriggerSlope { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "Rise" };

        [Display("Coupling", Group: "Type -- Edge", Order: 3.1,
            Description: "Signal coupling mode for trigger detection.")]
        [AvailableValues(nameof(AvailableTriggerCouplings))]
        [EnabledIf(nameof(IsEdgeType), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsTriggerCouplingSupported), true, HideIfDisabled = true)]
        public Enabled<string> TriggerCoupling { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "DC" };

        #endregion

        #region Properties — Pulse

        [Display("Coupling", Group: "Type -- Pulse", Order: 5.0,
            Description: "Input coupling used for pulse trigger detection.")]
        [AvailableValues(nameof(AvailableTriggerCouplings))]
        [EnabledIf(nameof(IsPulseType), true, HideIfDisabled = true)]
        public Enabled<string> PulseCoupling { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "DC" };

        [Display("Polarity", Group: "Type -- Pulse", Order: 5.1,
            Description: "Defines positive or negative pulse detection.")]
        [AvailableValues(nameof(AvailablePulsePolarities))]
        [EnabledIf(nameof(IsPulseType), true, HideIfDisabled = true)]
        public Enabled<string> PulsePolarity { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("When", Group: "Type -- Pulse", Order: 5.2,
            Description: "Condition that defines valid pulse width range.")]
        [AvailableValues(nameof(AvailablePulseWhens))]
        [EnabledIf(nameof(IsPulseType), true, HideIfDisabled = true)]
        public Enabled<string> PulseWhen { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Width (s)", Group: "Type -- Pulse", Order: 5.3,
            Description: "Pulse width threshold for trigger condition.")]
        [Unit("s")]
        [EnabledIf(nameof(IsPulseType), true, HideIfDisabled = true)]
        public Enabled<double> PulseWidth { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 1e-3 };

        #endregion

        #region Properties — Video

        [Display("Standard", Group: "Type -- Video", Order: 6.0,
            Description: "Video standard (NTSC, PAL, SECAM).")]
        [AvailableValues(nameof(AvailableVideoStandards))]
        [EnabledIf(nameof(IsVideoType), true, HideIfDisabled = true)]
        public Enabled<string> VideoStandard { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "NTSC" };

        [Display("Polarity", Group: "Type -- Video", Order: 6.1,
            Description: "Sync polarity of video signal.")]
        [AvailableValues(nameof(AvailableVideoPolarities))]
        [EnabledIf(nameof(IsVideoType), true, HideIfDisabled = true)]
        public Enabled<string> VideoPolarity { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "Normal" };

        [Display("Sync", Group: "Type -- Video", Order: 6.2,
            Description: "Defines sync event (frame, field, or line).")]
        [AvailableValues(nameof(AvailableVideoSyncs))]
        [EnabledIf(nameof(IsVideoType), true, HideIfDisabled = true)]
        public Enabled<string> VideoSync { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "All Lines" };

        [Display("Line Number", Group: "Type -- Video", Order: 6.3,
            Description: "Specific line used when Sync = Line Num.")]
        [EnabledIf(nameof(IsVideoType), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsVideoLineNum), true, HideIfDisabled = true)]
        public Enabled<int> VideoLineNumber { get; set; }
            = new Enabled<int> { IsEnabled = true, Value = 1 };

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            bool ok = true;

            // ── Common ─────────────────────────────────────────────────────
            if (TriggerType.IsEnabled && !string.IsNullOrEmpty(TriggerType.Value))
                ok &= ApplyTriggerType(Scope, def, TriggerType.Value);

            if (TriggerSource.IsEnabled && !string.IsNullOrEmpty(TriggerSource.Value))
                ok &= ApplyTriggerSource(Scope, def, TriggerSource.Value);

            if (TriggerLevel.IsEnabled)
                ok &= ApplyTriggerLevel(Scope, def, TriggerLevel.Value);

            // ── Edge ───────────────────────────────────────────────────────
            if (TriggerType.Value == "Edge")
            {
                if (TriggerSlope.IsEnabled && !string.IsNullOrEmpty(TriggerSlope.Value))
                    ok &= ApplyTriggerSlope(Scope, def, TriggerSlope.Value);

                if (TriggerCoupling.IsEnabled && !string.IsNullOrEmpty(TriggerCoupling.Value))
                    ok &= ApplyTriggerCoupling(Scope, def, TriggerCoupling.Value);
            }

            // ── Pulse ──────────────────────────────────────────────────────
            else if (TriggerType.Value == "Pulse")
            {
                if (PulseCoupling.IsEnabled && !string.IsNullOrEmpty(PulseCoupling.Value))
                    ok &= ApplyTriggerCoupling(Scope, def, PulseCoupling.Value);

                if (PulsePolarity.IsEnabled && !string.IsNullOrEmpty(PulsePolarity.Value))
                    ok &= ApplyPulsePolarity(Scope, def, PulsePolarity.Value);

                if (PulseWhen.IsEnabled && !string.IsNullOrEmpty(PulseWhen.Value))
                    ok &= ApplyPulseWhen(Scope, def, PulseWhen.Value);

                if (PulseWidth.IsEnabled)
                    ok &= ApplyPulseWidth(Scope, def, PulseWidth.Value, PulseWhen.IsEnabled ? PulseWhen.Value : null);
            }

            // ── Video ──────────────────────────────────────────────────────
            else if (TriggerType.Value == "Video")
            {
                if (VideoStandard.IsEnabled && !string.IsNullOrEmpty(VideoStandard.Value))
                    ok &= ApplyVideoStandard(Scope, def, VideoStandard.Value);

                if (VideoPolarity.IsEnabled && !string.IsNullOrEmpty(VideoPolarity.Value))
                    ok &= ApplyVideoPolarity(Scope, def, VideoPolarity.Value);

                if (VideoSync.IsEnabled && !string.IsNullOrEmpty(VideoSync.Value))
                    ok &= ApplyVideoSync(Scope, def, VideoSync.Value);

                if (VideoSync.Value == "Line Num" && VideoLineNumber.IsEnabled)
                    ok &= ApplyVideoLineNumber(Scope, def, VideoLineNumber.Value);
            }

            // ── Common (fin) ───────────────────────────────────────────────
            if (TriggerMode.IsEnabled && !string.IsNullOrEmpty(TriggerMode.Value))
                ok &= ApplyTriggerMode(Scope, def, TriggerMode.Value);

            if (TriggerHoldoff.IsEnabled)
                ok &= ApplyTriggerHoldoff(Scope, def, TriggerHoldoff.Value);

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}
