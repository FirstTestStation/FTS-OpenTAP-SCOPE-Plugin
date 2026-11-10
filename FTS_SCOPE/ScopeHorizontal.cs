using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_SCOPE
{
    [Display("3- Scope Horizontal", Groups: new[] { "FTS_SCOPE", "Basics" },
        Description: "Configures the oscilloscope horizontal timebase scale (s/div) and horizontal position. " +
                     "Each parameter can be individually enabled or disabled.")]
    public class ScopeHorizontal : BaseScopeTestStep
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
                OnPropertyChanged(nameof(AvailableTimebaseDivisions));
                OnPropertyChanged(nameof(IsTimebaseScaleSupported));
                OnPropertyChanged(nameof(IsTimebasePositionSupported));

                var available = ScopeScpiRepository.GetDefinition(_scope?.Model)
                    ?.TimebaseDivisions.Select(d => d.Name).ToList()
                    ?? new List<string>();

                if (available.Any() && !available.Contains(TimebaseDivision))
                    TimebaseDivision = available.First();
            }
        }

        private ScopeDefinition Def => ScopeScpiRepository.GetDefinition(_scope?.Model);

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers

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

        #region Properties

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

        #region Run



        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException("Scope instrument not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            bool ok = true;

            if (SetTimebaseScale)
                ok &= ApplyTimebaseScale(Scope, def, TimebaseDivision);

            if (Position.IsEnabled)
                ok &= ApplyTimebasePosition(Scope, def, Position.Value);

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}
