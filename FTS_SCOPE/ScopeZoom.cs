using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("Scope Zoom", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Controls the oscilloscope zoom window: on/off state, zoom mode " +
                     "(Scale or Position), magnification factor, and horizontal position.\n\n" +
                     "⚠ Zoom operates in time-domain (YT) mode only.")]
    public class ScopeZoom : BaseScopeTestStep
    {
        #region Scope + cache

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 0.0,
            Description: "Reference to the oscilloscope instrument to configure.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableZoomStates));
                OnPropertyChanged(nameof(AvailableZoomModes));
                OnPropertyChanged(nameof(AvailableZoomFactors));
                OnPropertyChanged(nameof(IsZoomStateSupported));
                OnPropertyChanged(nameof(IsZoomModeSupported));
                OnPropertyChanged(nameof(IsZoomFactorSupported));
                OnPropertyChanged(nameof(IsZoomHPositionSupported));
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Support flags

        [Browsable(false)]
        public bool IsZoomStateSupported =>
            !string.IsNullOrEmpty(CC?.ZoomStateCommand);

        [Browsable(false)]
        public bool IsZoomModeSupported =>
            !string.IsNullOrEmpty(CC?.ZoomModeCommand);

        [Browsable(false)]
        public bool IsZoomFactorSupported =>
            !string.IsNullOrEmpty(CC?.ZoomFactorCommand);

        [Browsable(false)]
        public bool IsZoomHPositionSupported =>
            !string.IsNullOrEmpty(CC?.ZoomHorizontalPositionCommand);

        #endregion

        #region Available value lists

        [Browsable(false)]
        public IEnumerable<string> AvailableZoomStates =>
            ScopeScpiRepository.GetZoomState(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableZoomModes =>
            ScopeScpiRepository.GetZoomMode(_scope?.Model).Select(m => m.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableZoomFactors =>
            ScopeScpiRepository.GetZoomFactor(_scope?.Model).Select(z => z.Name);

        #endregion

        #region Properties


        // ═══════════════════════════════════════════════════════════
        // ZOOM STATE  →  ZOOM:STATE ON|OFF
        // ═══════════════════════════════════════════════════════════
        [Display("Zoom State", Group: "Zoom — State", Order: 2.0,
    Description: "Enables or disables the oscilloscope zoom window.")]
        [AvailableValues(nameof(AvailableZoomStates))]
        [EnabledIf(nameof(IsZoomStateSupported), true, HideIfDisabled = true)]
        public Enabled<string> ZoomState { get; set; }
    = new Enabled<string> { IsEnabled = true, Value = "On" };


        // ═══════════════════════════════════════════════════════════
        // ZOOM MODE  →  ZOOM:MODE SCALE|POSITION
        // ═══════════════════════════════════════════════════════════

        [Display("Zoom Mode", Group: "Zoom Setup", Order: 3.0, Description: "Selects zoom operation mode: Scale adjusts magnification, Position moves the zoom window.")]
        [AvailableValues(nameof(AvailableZoomModes))]
        [EnabledIf(nameof(IsZoomModeSupported), true, HideIfDisabled = true)]
        public Enabled<string> ZoomMode { get; set; }
         = new Enabled<string> { IsEnabled = false, Value = "Scale" };

        // ═══════════════════════════════════════════════════════════
        // ZOOM FACTOR  →  ZOOM:FACTOR X1|X2|X5|X10
        // ═══════════════════════════════════════════════════════════

        [Display("Zoom Factor", Group: "Zoom Setup", Order: 4.0, Description: "Sets horizontal zoom magnification applied to the waveform")]
        [AvailableValues(nameof(AvailableZoomFactors))]
        [EnabledIf(nameof(IsZoomFactorSupported), true, HideIfDisabled = true)]
        public Enabled<string> ZoomFactor { get; set; }
       = new Enabled<string> { IsEnabled = false, Value = "X2" };

        // ═══════════════════════════════════════════════════════════
        // ZOOM HORIZONTAL POSITION  →  ZOOM:HORIZONTAL:POSITION 1–100
        // ═══════════════════════════════════════════════════════════

        [Display("Horizontal Position (%)", Group: "Zoom Setup", Order: 5.0,
             Description: "Defines the center position of the zoom window as a percentage of the full acquisition record (1 = left, 100 = right).")]
        [Unit("%")]
        [EnabledIf(nameof(IsZoomHPositionSupported), true, HideIfDisabled = true)]
        public Enabled<int> ZoomHorizontalPosition { get; set; }
       = new Enabled<int> { IsEnabled = false, Value = 50 };

        // ═══════════════════════════════════════════════════════════
        // ZOOM HORIZONTAL SCALE — output only (query, no set command)
        // ═══════════════════════════════════════════════════════════

        [Display("Horizontal Scale (s/div)", Group: "Zoom ReadBack", Order: 6.0,
              Description: "Read-only value representing the effective zoom time scale after magnification is applied.")]
       
        [Output]
        [Unit("s")]
        public double ZoomHorizontalScale { get; set; } = double.NaN;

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
            bool ok = true;

            // Reset output — never carry a stale value forward
            ZoomHorizontalScale = double.NaN;

            // ── Zoom State  (ZOOM:STATE ON|OFF) ────────────────────
            if (ZoomState.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.ZoomStateCommand))
                {
                    var state = FindItem(def.ZoomState, ZoomState.Value)
                        ?? throw new Exception(
                            $"Zoom state '{ZoomState.Value}' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.ZoomStateCommand.Replace("{Value}", state.ScpiValue),
                        cc.ZoomStateQuery,
                        state.ScpiValue);
                }
                else
                    Log.Warning(
                        $"ZOOM:STATE not supported for model '{Scope.Model}' — skipping.");
            }

            // ── Zoom Mode  (ZOOM:MODE SCALE|POSITION) ─────────────
            if (ZoomMode.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.ZoomModeCommand))
                {
                    var mode = FindItem(def.ZoomMode, ZoomMode.Value)
                        ?? throw new Exception(
                            $"Zoom mode '{ZoomMode.Value}' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.ZoomModeCommand.Replace("{Value}", mode.ScpiValue),
                        cc.ZoomModeQuery,
                        mode.ScpiValue);
                }
                else
                    Log.Warning(
                        $"ZOOM:MODE not supported for model '{Scope.Model}' — skipping.");
            }

            // ── Zoom Factor  (ZOOM:FACTOR X1|X2|X5|X10) ───────────
            if (ZoomFactor.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.ZoomFactorCommand))
                {
                    var factor = FindItem(def.ZoomFactor, ZoomFactor.Value)
                        ?? throw new Exception(
                            $"Zoom factor '{ZoomFactor}' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.ZoomFactorCommand.Replace("{Value}", factor.ScpiValue),
                        cc.ZoomFactorQuery,
                        factor.ScpiValue);
                }
                else
                    Log.Warning(
                        $"ZOOM:FACTOR not supported for model '{Scope.Model}' — skipping.");
            }

            // ── Zoom Horizontal Position  (1–100%) ─────────────────
            if (ZoomHorizontalPosition.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.ZoomHorizontalPositionCommand))
                {
                    int clamped = Math.Max(1, Math.Min(100, ZoomHorizontalPosition.Value));

                    if (clamped != ZoomHorizontalPosition.Value)
                        Log.Warning(
                            $"Zoom horizontal position {ZoomHorizontalPosition}% " +
                            $"is out of range — clamped to {clamped}% (valid: 1–100).");

                    string v = clamped.ToString(CultureInfo.InvariantCulture);

                    ok &= Scope.ScpiCommandValidated(
                        cc.ZoomHorizontalPositionCommand.Replace("{Value}", v),
                        cc.ZoomHorizontalPositionQuery,
                        v);
                }
                else
                    Log.Warning(
                        $"ZOOM:HORIZONTAL:POSITION not supported for " +
                        $"model '{Scope.Model}' — skipping.");
            }

            // ── Zoom Horizontal Scale read-back (query only) ───────
            // Queried whenever zoom state is ON — either because SetZoomState
            // was used and turned it on, or because zoom was already on and
            // factor / position were adjusted in this step.
            bool zoomIsOn = false;

            // Preferred: query scope state
            if (!string.IsNullOrEmpty(cc.ZoomStateQuery))
            {
                var stateRaw = Scope.ScpiQuery(cc.ZoomStateQuery);

                // "On" resolves to this model's own value (ON on Tektronix, WIND on Keysight)
                var onItem = FindItem(def.ZoomState, "On");
                string onValue = !string.IsNullOrEmpty(onItem?.QueryValue) ? onItem.QueryValue : onItem?.ScpiValue ?? "ON";
                zoomIsOn = stateRaw?.Trim().Equals(onValue, StringComparison.OrdinalIgnoreCase) == true;
            }

            if (zoomIsOn && !string.IsNullOrEmpty(cc.ZoomHorizontalScaleQuery))
            {
                var raw = Scope.ScpiQuery(cc.ZoomHorizontalScaleQuery);

                if (double.TryParse(raw, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double scaleVal))
                {
                    ZoomHorizontalScale = scaleVal;

                    Log.Info(
                        $"ZOOM:HORIZONTAL:SCALE = {scaleVal:G} s/div " +
                        "(scope computed: main timebase ÷ zoom factor).");
                }
                else
                {
                    ZoomHorizontalScale = double.NaN;

                    Log.Warning(
                        $"Invalid ZOOM:HORIZONTAL:SCALE response: '{raw}'.");
                }
            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);
        }

        #endregion
    }
}