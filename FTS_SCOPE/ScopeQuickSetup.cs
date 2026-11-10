using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_SCOPE
{
    [Display("0- Scope Quick Setup", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Combined oscilloscope setup step:\n" +
                     "  Horizontal — time base scale and position\n" +
                     "  Vertical   — channel scale, position, coupling, attenuation and bandwidth\n" +
                     "  Trigger    — type, source, level, slope and mode\n" +
                     "Available values are loaded from the instrument XML definition.")]
    public class ScopeQuickSetup : BaseScopeTestStep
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
                OnPropertyChanged(nameof(AvailableTimebaseDivisions));
                OnPropertyChanged(nameof(AvailableVoltageDivisions));
                OnPropertyChanged(nameof(AvailableCouplingModes));
                OnPropertyChanged(nameof(AvailableAttenuations));
                OnPropertyChanged(nameof(AvailableBandwidthStates));
                OnPropertyChanged(nameof(AvailableTriggerTypes));
                OnPropertyChanged(nameof(AvailableTriggerSources));
                OnPropertyChanged(nameof(AvailableTriggerSlopes));
                OnPropertyChanged(nameof(AvailableTriggerModes));
                OnPropertyChanged(nameof(IsTimebaseScaleSupported));
                OnPropertyChanged(nameof(IsTimebasePositionSupported));
                OnPropertyChanged(nameof(IsVerticalScaleSupported));
                OnPropertyChanged(nameof(IsVerticalPositionSupported));
                OnPropertyChanged(nameof(IsCouplingSupported));
                OnPropertyChanged(nameof(IsAttenuationSupported));
                OnPropertyChanged(nameof(IsChannelBandwidthSupported));
                OnPropertyChanged(nameof(IsChannelStateSupported));
                OnPropertyChanged(nameof(IsTriggerTypeSupported));
                OnPropertyChanged(nameof(IsTriggerSourceSupported));
                OnPropertyChanged(nameof(IsTriggerLevelSupported));
                OnPropertyChanged(nameof(IsTriggerSlopeSupported));
                OnPropertyChanged(nameof(IsTriggerModeSupported));
            }
        }

        private ScopeDefinition Def => ScopeScpiRepository.GetDefinition(_scope?.Model);

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers — Horizontal

        [Browsable(false)]
        public IEnumerable<string> AvailableTimebaseDivisions =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.TimebaseDivisions.Select(d => d.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public bool IsTimebaseScaleSupported =>
            !string.IsNullOrEmpty(CC?.TimebaseScaleCommand);

        [Browsable(false)]
        public bool IsTimebasePositionSupported =>
            !string.IsNullOrEmpty(CC?.TimebasePositionCommand);

        #endregion

        #region Visibility helpers — Vertical

        [Browsable(false)]
        public bool IsVerticalScaleSupported =>
            !string.IsNullOrEmpty(CC?.VerticalScaleCommand);

        [Browsable(false)]
        public bool IsVerticalPositionSupported =>
            !string.IsNullOrEmpty(CC?.VerticalPositionCommand);

        [Browsable(false)]
        public bool IsCouplingSupported =>
            !string.IsNullOrEmpty(CC?.CouplingCommand);

        [Browsable(false)]
        public bool IsAttenuationSupported =>
            !string.IsNullOrEmpty(CC?.ChannelProbeCommand);

        [Browsable(false)]
        public bool IsChannelBandwidthSupported =>
            !string.IsNullOrEmpty(CC?.ChannelBandwidthCommand);

        [Browsable(false)]
        public bool IsChannelStateSupported =>
            !string.IsNullOrEmpty(CC?.ChannelDisplayCommand);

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
        public IEnumerable<string> AvailableAttenuations =>
            ScopeScpiRepository.GetProbeAttenuation(_scope?.Model).Select(a => a.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableBandwidthStates =>
            ScopeScpiRepository.GetChannelBandwidthStates(_scope?.Model).Select(i => i.Name);

        #endregion

        #region Visibility helpers — Trigger

        [Browsable(false)]
        public bool IsTriggerTypeSupported =>
            !string.IsNullOrEmpty(CC?.TriggerTypeCommand);

        [Browsable(false)]
        public bool IsTriggerSourceSupported =>
            !string.IsNullOrEmpty(CC?.TriggerSourceCommand);

        [Browsable(false)]
        public bool IsTriggerLevelSupported =>
            !string.IsNullOrEmpty(CC?.TriggerLevelCommand);

        [Browsable(false)]
        public bool IsTriggerSlopeSupported =>
            !string.IsNullOrEmpty(CC?.TriggerSlopeCommand);

        [Browsable(false)]
        public bool IsTriggerModeSupported =>
            !string.IsNullOrEmpty(CC?.TriggerModeCommand);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerTypes =>
            ScopeScpiRepository.GetTriggerTypes(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerSources =>
            ScopeScpiRepository.GetTriggerSources(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerSlopes =>
            ScopeScpiRepository.GetTriggerSlopes(_scope?.Model).Select(i => i.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableTriggerModes =>
            ScopeScpiRepository.GetTriggerModes(_scope?.Model).Select(i => i.Name);

        #endregion

        #region Properties — Horizontal

        [Display("Set Timebase Scale", Group: "Timebase Scale", Order: 2,
            Description: "Enable to program the horizontal timebase scale (seconds per division).")]
        [EnabledIf(nameof(IsTimebaseScaleSupported), true, HideIfDisabled = true)]
        public bool SetTimebaseScale { get; set; } = true;

        [Display("Scale (s/div)", Group: "Timebase Scale", Order: 2.1,
            Description: "Horizontal scale selected from the instrument's supported timebase divisions.")]
        [EnabledIf(nameof(SetTimebaseScale), true)]
        [EnabledIf(nameof(IsTimebaseScaleSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTimebaseDivisions))]
        [Browsable(true)]   // still set by plans saved before aliases (XmlIgnore without Browsable would skip it)
        [XmlIgnore]
        public string TimebaseDivision
        {
            get => NameOfAlias(Def?.TimebaseDivisions, _timebaseDivisionAlias);
            set => _timebaseDivisionAlias = AliasOfName(Def?.TimebaseDivisions, value);
        }
        private string _timebaseDivisionAlias = "1 ms/div";

        // Saved in the TapPlan: the alias (standard name), whatever the instrument model.
        [Browsable(false)]
        public string TimebaseDivisionAlias
        {
            get => _timebaseDivisionAlias;
            set => _timebaseDivisionAlias = value;
        }

        [Display("Position (s)", Group: "Horizontal Position", Order: 3.0,
            Description: "Enable and set horizontal trigger position offset.")]
        [EnabledIf(nameof(IsTimebasePositionSupported), true, HideIfDisabled = true)]
        [Unit("s")]
        public Enabled<double> Position { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };

        #endregion

        #region Properties — Vertical

        [Display("Channel", Group: "Vertical", Order: 4,
            Description: "Oscilloscope channel to configure (e.g., CH1, CH2).")]
        [AvailableValues(nameof(AvailableChannels))]
        public string ChannelName { get; set; } = "CH1";

        [Display("Turn Off Other Channels If On", Group: "Vertical", Order: 4.1,
            Description: "Switches off every other channel on the instrument that is currently on, " +
                         "leaving only the selected channel active. Channels already off are left alone.")]
        [EnabledIf(nameof(IsChannelStateSupported), true, HideIfDisabled = true)]
        public bool TurnOffOtherChannelsIfOn { get; set; } = false;

        [Display("Scale (V/div)", Group: "Vertical", Order: 5,
            Description: "Enable and set the vertical scale.")]
        [EnabledIf(nameof(IsVerticalScaleSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableVoltageDivisions))]
        public Enabled<string> VertScale { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Position (div)", Group: "Vertical", Order: 6,
            Description: "Enable and set the vertical position in divisions.")]
        [EnabledIf(nameof(IsVerticalPositionSupported), true, HideIfDisabled = true)]
        public Enabled<double> VertPosition { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };

        [Display("Coupling", Group: "Vertical", Order: 7,
            Description: "Enable and set the coupling mode (AC, DC, GND).")]
        [EnabledIf(nameof(IsCouplingSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableCouplingModes))]
        public Enabled<string> Coupling { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Attenuation", Group: "Vertical", Order: 8,
            Description: "Enable and set the probe attenuation factor (e.g., 1X, 10X).")]
        [EnabledIf(nameof(IsAttenuationSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableAttenuations))]
        public Enabled<string> Attenuation { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Bandwidth", Group: "Vertical", Order: 9,
            Description: "Enable and set the bandwidth limit filter.")]
        [EnabledIf(nameof(IsChannelBandwidthSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableBandwidthStates))]
        public Enabled<string> Bandwidth { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        #endregion

        #region Properties — Trigger

        [Display("Type", Group: "Trigger", Order: 10,
            Description: "Enable and set trigger type (Edge, Pulse, etc.).")]
        [EnabledIf(nameof(IsTriggerTypeSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTriggerTypes))]
        public Enabled<string> TriggerType { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Source", Group: "Trigger", Order: 11,
            Description: "Enable and set trigger source channel.")]
        [EnabledIf(nameof(IsTriggerSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTriggerSources))]
        public Enabled<string> TriggerSource { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Level (V)", Group: "Trigger", Order: 12,
            Description: "Enable and set trigger level in volts.")]
        [EnabledIf(nameof(IsTriggerLevelSupported), true, HideIfDisabled = true)]
        public Enabled<double> TriggerLevel { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };

        [Display("Slope", Group: "Trigger", Order: 13,
            Description: "Enable and set trigger slope (Rise, Fall, Either).")]
        [EnabledIf(nameof(IsTriggerSlopeSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTriggerSlopes))]
        public Enabled<string> TriggerSlope { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        [Display("Mode", Group: "Trigger", Order: 14,
            Description: "Enable and set trigger mode (Auto, Normal, Single).")]
        [EnabledIf(nameof(IsTriggerModeSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableTriggerModes))]
        public Enabled<string> TriggerMode { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "" };

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var ch = FindItem(def.Channels, ChannelName)
                ?? throw new Exception($"Channel '{ChannelName}' not found for model '{Scope.Model}'.");

            bool ok = true;

            // ── Horizontal ─────────────────────────────────────────────────
            if (SetTimebaseScale)
                ok &= ApplyTimebaseScale(Scope, def, TimebaseDivision);

            if (Position.IsEnabled)
                ok &= ApplyTimebasePosition(Scope, def, Position.Value);

            // ── Vertical ───────────────────────────────────────────────────
            // Channel on first — nothing else applies if the channel is off.
            // Always done (no checkbox); only writes if the channel isn't already on.
            ok &= EnsureChannelOn(Scope, def, ch);

            if (TurnOffOtherChannelsIfOn)
                ok &= EnsureOtherChannelsOff(Scope, def, ch);

            // Probe first — attenuation affects scale range
            if (Attenuation.IsEnabled && !string.IsNullOrEmpty(Attenuation.Value))
                ok &= ApplyProbeAttenuation(Scope, def, ch, Attenuation.Value);

            if (VertScale.IsEnabled && !string.IsNullOrEmpty(VertScale.Value))
                ok &= ApplyVerticalScale(Scope, def, ch, VertScale.Value);

            if (VertPosition.IsEnabled)
                ok &= ApplyVerticalPosition(Scope, def, ch, VertPosition.Value);

            if (Coupling.IsEnabled && !string.IsNullOrEmpty(Coupling.Value))
                ok &= ApplyCoupling(Scope, def, ch, Coupling.Value);

            if (Bandwidth.IsEnabled && !string.IsNullOrEmpty(Bandwidth.Value))
                ok &= ApplyBandwidth(Scope, def, ch, Bandwidth.Value);

            // ── Trigger ────────────────────────────────────────────────────
            if (TriggerType.IsEnabled && !string.IsNullOrEmpty(TriggerType.Value))
                ok &= ApplyTriggerType(Scope, def, TriggerType.Value);

            if (TriggerSource.IsEnabled && !string.IsNullOrEmpty(TriggerSource.Value))
                ok &= ApplyTriggerSource(Scope, def, TriggerSource.Value);

            if (TriggerLevel.IsEnabled)
                ok &= ApplyTriggerLevel(Scope, def, TriggerLevel.Value);

            if (TriggerSlope.IsEnabled && !string.IsNullOrEmpty(TriggerSlope.Value))
                ok &= ApplyTriggerSlope(Scope, def, TriggerSlope.Value);

            if (TriggerMode.IsEnabled && !string.IsNullOrEmpty(TriggerMode.Value))
                ok &= ApplyTriggerMode(Scope, def, TriggerMode.Value);

            // ── Final verdict ──────────────────────────────────────────────
            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        /// <summary>
        /// Checks whether the given channel is currently on. If not, turns it on.
        /// If the instrument definition has no channel-state query, this falls back to
        /// unconditionally sending the "On" command (write-only instruments).
        /// </summary>
        private bool EnsureChannelOn(GenericScope scope, ScopeDefinition def, ScopeChannel ch)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelDisplayCommand))
                return true; // not supported on this model — nothing to do

            var onState = ScopeScpiRepository.GetChannelStates(scope.Model)
                .FirstOrDefault(s => s.Alias.IndexOf("On", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? throw new Exception($"No 'On' channel state defined for model '{scope.Model}'.");

            string expected = !string.IsNullOrEmpty(onState.QueryValue) ? onState.QueryValue : onState.ScpiValue;

            // If we can query current state, only write when the channel isn't already on.
            if (!string.IsNullOrEmpty(cc.ChannelDisplayQuery))
            {
                string qry = cc.ChannelDisplayQuery.Replace("{Ch}", ch.ScpiValue);
                try
                {
                    string current = scope.ScpiQuery(qry)?.Trim();
                    if (string.Equals(current, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        Log.Info($"Channel [{ch.Name}] already on — skipping.");
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"Could not query channel state for [{ch.Name}]: {ex.Message}. Sending On command anyway.");
                }
            }

            return ApplyChannelState(scope, def, ch, onState.Alias);
        }

        /// <summary>
        /// Turns off every channel on the instrument except <paramref name="keepOn"/>.
        /// Channels already off are skipped (no command sent) when a state query is available.
        /// </summary>
        private bool EnsureOtherChannelsOff(GenericScope scope, ScopeDefinition def, ScopeChannel keepOn)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelDisplayCommand))
                return true; // not supported on this model — nothing to do

            var offState = ScopeScpiRepository.GetChannelStates(scope.Model)
                .FirstOrDefault(s => s.Alias.IndexOf("Off", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? throw new Exception($"No 'Off' channel state defined for model '{scope.Model}'.");

            string expected = !string.IsNullOrEmpty(offState.QueryValue) ? offState.QueryValue : offState.ScpiValue;

            bool ok = true;

            foreach (var other in def.Channels.Where(c => c.Name != keepOn.Name))
            {
                if (!string.IsNullOrEmpty(cc.ChannelDisplayQuery))
                {
                    string qry = cc.ChannelDisplayQuery.Replace("{Ch}", other.ScpiValue);
                    try
                    {
                        string current = scope.ScpiQuery(qry)?.Trim();
                        if (string.Equals(current, expected, StringComparison.OrdinalIgnoreCase))
                        {
                            Log.Info($"Channel [{other.Name}] already off — skipping.");
                            continue;
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Warning($"Could not query channel state for [{other.Name}]: {ex.Message}. Sending Off command anyway.");
                    }
                }

                ok &= ApplyChannelState(scope, def, other, offState.Alias);
            }

            return ok;
        }

        #endregion
    }
}
