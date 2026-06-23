using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("2- Scope Vertical", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Configures a channel's vertical scale (V/div), vertical position, coupling mode, " +
                     "bandwidth, invert and probe attenuation. Each parameter can be individually enabled or disabled.")]
    public class ScopeVertical : BaseScopeTestStep
    {
        #region Scope property + cache

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1,
            Description: "Reference to the oscilloscope instrument to configure.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableChannels));
                OnPropertyChanged(nameof(AvailableVoltageDivisions));
                OnPropertyChanged(nameof(AvailableCouplingModes));
                OnPropertyChanged(nameof(AvailableChannelStates));
                OnPropertyChanged(nameof(AvailableInvertStates));
                OnPropertyChanged(nameof(AvailableBandwidthStates));
                OnPropertyChanged(nameof(AvailableProbeAttenuation));
                OnPropertyChanged(nameof(IsVerticalScaleSupported));
                OnPropertyChanged(nameof(IsVerticalPositionSupported));
                OnPropertyChanged(nameof(IsCouplingSupported));
                OnPropertyChanged(nameof(IsChannelStateSupported));
                OnPropertyChanged(nameof(IsChannelInvertSupported));
                OnPropertyChanged(nameof(IsChannelBandwidthSupported));
                OnPropertyChanged(nameof(IsProbeAttenuationSupported));

                var available = ScopeScpiRepository.GetDefinition(_scope?.Model)
                    ?.VoltageDivisions.Select(d => d.Name).ToList()
                    ?? new List<string>();

                if (available.Any() && !available.Contains(Scale?.Value))
                {
                    if (Scale == null) Scale = new Enabled<string>();
                    Scale.Value = available.First();
                }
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
        public IEnumerable<string> AvailableVoltageDivisions =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.VoltageDivisions.Select(d => d.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableCouplingModes =>
            ScopeScpiRepository.GetCouplingModes(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableChannelStates =>
            ScopeScpiRepository.GetChannelStates(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableInvertStates =>
            ScopeScpiRepository.GetChannelInvertStates(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableBandwidthStates =>
            ScopeScpiRepository.GetChannelBandwidthStates(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableProbeAttenuation =>
            ScopeScpiRepository.GetProbeAttenuation(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public bool IsVerticalScaleSupported    => !string.IsNullOrEmpty(CC?.VerticalScaleCommand);

        [Browsable(false)]
        public bool IsVerticalPositionSupported => !string.IsNullOrEmpty(CC?.VerticalPositionCommand);

        [Browsable(false)]
        public bool IsCouplingSupported         => !string.IsNullOrEmpty(CC?.CouplingCommand);

        [Browsable(false)]
        public bool IsChannelStateSupported     => !string.IsNullOrEmpty(CC?.ChannelDisplayCommand);

        [Browsable(false)]
        public bool IsChannelInvertSupported    => !string.IsNullOrEmpty(CC?.ChannelInvertCommand);

        [Browsable(false)]
        public bool IsChannelBandwidthSupported => !string.IsNullOrEmpty(CC?.ChannelBandwidthCommand);

        [Browsable(false)]
        public bool IsProbeAttenuationSupported => !string.IsNullOrEmpty(CC?.ChannelProbeCommand);

        #endregion

        #region Properties

        [Display("Channel", Group: "Setup", Order: 2,
            Description: "Oscilloscope channel to configure (e.g., CH1, CH2).")]
        [AvailableValues(nameof(AvailableChannels))]
        public string ChannelName { get; set; } = "CH1";

        [Display("Channel State", Group: "Channel State", Order: 2.5,
            Description: "Enable and set the channel display state.")]
        [EnabledIf(nameof(IsChannelStateSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannelStates))]
        public Enabled<string> ChannelStateSetting { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "ON" };

        [Display("Scale (V/div)", Group: "Vertical Setup", Order: 3,
            Description: "Enable and set the vertical scale.")]
        [EnabledIf(nameof(IsVerticalScaleSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableVoltageDivisions))]
        public Enabled<string> Scale { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "1 V/div" };

        [Display("Position (div)", Group: "Vertical Setup", Order: 4,
            Description: "Enable and set the vertical position.")]
        [EnabledIf(nameof(IsVerticalPositionSupported), true, HideIfDisabled = true)]
        public Enabled<double> PositionSetting { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };

        [Display("Coupling", Group: "Vertical Setup", Order: 5,
            Description: "Enable and set the coupling mode.")]
        [EnabledIf(nameof(IsCouplingSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCouplingModes))]
        public Enabled<string> Coupling { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "DC" };

        [Display("Bandwidth", Group: "Vertical Setup", Order: 6,
            Description: "Enable and set the bandwidth state.")]
        [EnabledIf(nameof(IsChannelBandwidthSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableBandwidthStates))]
        public Enabled<string> Bandwidth { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "Off" };

        [Display("Invert", Group: "Vertical Setup", Order: 7,
            Description: "Enable and set the invert state.")]
        [EnabledIf(nameof(IsChannelInvertSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableInvertStates))]
        public Enabled<string> Invert { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "Off" };

        [Display("Probe Attenuation", Group: "Vertical Setup", Order: 8,
            Description: "Enable and set the attenuation factor of the probe.")]
        [EnabledIf(nameof(IsProbeAttenuationSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableProbeAttenuation))]
        public Enabled<string> Probe { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "1X" };

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var ch = def.Channels.FirstOrDefault(c => c.Name == ChannelName)
                ?? throw new Exception($"Channel '{ChannelName}' not found for model '{Scope.Model}'.");

            bool ok = true;

            // Probe first — attenuation affects scale range
            if (Probe.IsEnabled && !string.IsNullOrEmpty(Probe.Value))
                ok &= ApplyProbeAttenuation(Scope, def, ch, Probe.Value);

            if (ChannelStateSetting.IsEnabled && !string.IsNullOrEmpty(ChannelStateSetting.Value))
                ok &= ApplyChannelState(Scope, def, ch, ChannelStateSetting.Value);

            if (Scale.IsEnabled && !string.IsNullOrEmpty(Scale.Value))
                ok &= ApplyVerticalScale(Scope, def, ch, Scale.Value);

            if (PositionSetting.IsEnabled)
                ok &= ApplyVerticalPosition(Scope, def, ch, PositionSetting.Value);

            if (Coupling.IsEnabled && !string.IsNullOrEmpty(Coupling.Value))
                ok &= ApplyCoupling(Scope, def, ch, Coupling.Value);

            if (Bandwidth.IsEnabled && !string.IsNullOrEmpty(Bandwidth.Value))
                ok &= ApplyBandwidth(Scope, def, ch, Bandwidth.Value);

            if (Invert.IsEnabled && !string.IsNullOrEmpty(Invert.Value))
                ok &= ApplyChannelInvert(Scope, def, ch, Invert.Value);

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}
