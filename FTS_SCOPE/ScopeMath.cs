using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("Scope Math", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Configures the oscilloscope Math waveform (CH1±CH2 arithmetic).")]
    public class ScopeMath : BaseScopeTestStep
    {
        #region Scope + cache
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
                OnPropertyChanged(nameof(AvailableMathDefinitions));
                OnPropertyChanged(nameof(AvailableMathDisplayStates));
                OnPropertyChanged(nameof(AvailableMathDivisions));
                OnPropertyChanged(nameof(IsMathSupported));
                OnPropertyChanged(nameof(IsMathDisplaySupported));

                var available = ScopeScpiRepository.GetDefinition(_scope?.Model)
                                    ?.MathDivisions.Select(d => d.Name).ToList()
                                ?? new List<string>();
                if (available.Any() && !available.Contains(SetMathVerticalScale.Value))
                    SetMathVerticalScale.Value = available.First();
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;
        #endregion

        #region Support flags
        [Browsable(false)]
        public bool IsMathSupported =>
            !string.IsNullOrEmpty(CC?.MathDefineCommand);

        [Browsable(false)]
        public bool IsMathDisplaySupported =>
            !string.IsNullOrEmpty(CC?.MathDisplayCommand);
        #endregion

        #region Available value lists
        [Browsable(false)]
        public IEnumerable<string> AvailableMathDisplayStates =>
            ScopeScpiRepository.GetMathDisplayStates(_scope?.Model).Select(d => d.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableMathDivisions =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)
                ?.MathDivisions.Select(d => d.Name)
            ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableMathDefinitions =>
            ScopeScpiRepository.GetMathDefinitions(_scope?.Model).Select(d => d.Name);
        #endregion

        #region Properties
        [Display("Display State", Group: "Math Function", Order: 2.1,
            Description: "Turn the Math waveform on or off.")]
        [EnabledIf(nameof(IsMathDisplaySupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableMathDisplayStates))]
        public Enabled<string> SetMathDisplay { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "On" };

        [Display("Operation", Group: "Math — Setup", Order: 3.1,
            Description: "Enable to set the arithmetic operation applied to the two channels.")]
        [EnabledIf(nameof(IsMathSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableMathDefinitions))]
        public Enabled<string> SetMathDefine { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "CH1 - CH2" };

        [Display("Vertical Scale (V/div)", Group: "Math — Setup", Order: 4.1,
            Description: "Enable and set Math waveform vertical scale.")]
        [EnabledIf(nameof(IsMathSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableMathDivisions))]
        [Unit("V")]
        public Enabled<string> SetMathVerticalScale { get; set; }
            = new Enabled<string> { IsEnabled = false, Value = "1 V/div" };

        [Display("Vertical Position (div)", Group: "Math — Setup", Order: 4.3,
            Description: "Enable and set Math waveform vertical position (±8 divisions).")]
        [EnabledIf(nameof(IsMathSupported), true, HideIfDisabled = true)]
        public Enabled<double> SetMathVerticalPosition { get; set; }
            = new Enabled<double> { IsEnabled = false, Value = 0.0 };
        #endregion

        #region Run
        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            bool ok = true;

            if (SetMathDisplay.IsEnabled && !string.IsNullOrEmpty(SetMathDisplay.Value))
                ok &= ApplyMathDisplay(Scope, def, SetMathDisplay.Value);

            if (SetMathDefine.IsEnabled && !string.IsNullOrEmpty(SetMathDefine.Value))
                ok &= ApplyMathDefine(Scope, def, SetMathDefine.Value);

            if (SetMathVerticalScale.IsEnabled && !string.IsNullOrEmpty(SetMathVerticalScale.Value))
                ok &= ApplyMathVerticalScale(Scope, def, SetMathVerticalScale.Value);

            if (SetMathVerticalPosition.IsEnabled)
                ok &= ApplyMathVerticalPosition(Scope, def, SetMathVerticalPosition.Value);

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }
        #endregion
    }
}