using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("Scope FFT", Groups: new[] { "FTS_SCOPE","Extended" },
        Description: "Configures the oscilloscope built-in FFT display via SCPI commands " +
                     "defined in the instrument XML definition file.")]
    public class ScopeFft : BaseScopeTestStep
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
                NotifyAll();
            }
        }

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(AvailableChannels));
            OnPropertyChanged(nameof(AvailableFftDisplayStates));
            OnPropertyChanged(nameof(AvailableFftWindows));
            OnPropertyChanged(nameof(AvailableFftSourceWfm));
            OnPropertyChanged(nameof(AvailableFftVerticalUnits));
            OnPropertyChanged(nameof(AvailableFftZoomFactor));
            OnPropertyChanged(nameof(IsFftSupported));
            OnPropertyChanged(nameof(IsFftSourceWfmSupported));
            OnPropertyChanged(nameof(IsFftVerticalScaleSupported));
            OnPropertyChanged(nameof(IsFftVerticalPositionSupported));
            OnPropertyChanged(nameof(IsFftZoomHScaleSupported));
            OnPropertyChanged(nameof(IsFftZoomHPositionSupported));
            OnPropertyChanged(nameof(IsFftZoomVScaleSupported));
            OnPropertyChanged(nameof(IsFftZoomVPositionSupported));
            OnPropertyChanged(nameof(IsFftVerticalUnitSupported));
        }

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public IEnumerable<string> AvailableChannels =>
            ScopeScpiRepository.GetChannels(_scope?.Model).Select(c => c.Name);



        [Browsable(false)]
        public IEnumerable<string> AvailableFftDisplayStates =>
    ScopeScpiRepository.GetFftDisplayStates(_scope?.Model).Select(d => d.Name);


        [Browsable(false)]
        public IEnumerable<string> AvailableFftWindows =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.FftWindows
                .Select(w => w.Name) ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableFftSourceWfm =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.FftSourceWfm
                .Select(w => w.Name) ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableFftVerticalUnits =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.FftVerticalUnits
                .Select(u => u.Name) ?? Enumerable.Empty<string>();

        [Browsable(false)]
        public IEnumerable<string> AvailableFftZoomFactor =>
            ScopeScpiRepository.GetDefinition(_scope?.Model)?.FftZoomFactors
                .Select(u => u.Name) ?? Enumerable.Empty<string>();

        // ── Feature support — all gated by XML command presence ───

        [Browsable(false)]
        public bool IsFftSupported =>
            !string.IsNullOrEmpty(CC?.FftSourceCommand);

        [Browsable(false)]
        public bool IsFftDisplaySupported => !string.IsNullOrEmpty(CC?.FftDisplayCommand);

        [Browsable(false)]
        public bool IsFftSourceWfmSupported =>
            !string.IsNullOrEmpty(CC?.FftSourceWaveformCommand);

        [Browsable(false)]
        public bool IsFftVerticalScaleSupported =>
            !string.IsNullOrEmpty(CC?.FftVerticalScaleCommand);

        [Browsable(false)]
        public bool IsFftVerticalUnitSupported =>
    !string.IsNullOrEmpty(CC?.FftVerticalUnitCommand);

        [Browsable(false)]
        public bool IsFftVerticalPositionSupported =>
            !string.IsNullOrEmpty(CC?.FftVerticalPositionCommand);

        [Browsable(false)]
        public bool IsFftZoomHScaleSupported =>
            !string.IsNullOrEmpty(CC?.FftHorizontalScaleCommand);

        [Browsable(false)]
        public bool IsFftZoomHPositionSupported =>
            !string.IsNullOrEmpty(CC?.FftHorizontalPositionCommand);

        [Browsable(false)]
        public bool IsFftZoomVScaleSupported =>
            !string.IsNullOrEmpty(CC?.FftVerticalScaleCommand);

        [Browsable(false)]
        public bool IsFftZoomVPositionSupported =>
            !string.IsNullOrEmpty(CC?.FftVerticalPositionCommand);

        #endregion

        #region Properties

        // ═══════════════════════════════════════════════════════════
        // FFT — Display
        // ═══════════════════════════════════════════════════════════
        [Display("Display State", Group: "FFT Display", Order: 1.8,
          Description: "Turn the FFT waveform on or off.")]
        [EnabledIf(nameof(IsFftDisplaySupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftDisplayStates))]
        public Enabled<string> SetFftDisplay { get; set; }
          = new Enabled<string> { IsEnabled = true, Value = "On" };

        // ═══════════════════════════════════════════════════════════
        // FFT — Source
        // ═══════════════════════════════════════════════════════════

        [Display("Source", Group: "FFT — Source", Order: 2.0,
     Description: "Enable and select FFT source channel.")]
        [EnabledIf(nameof(IsFftSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannels))]
        public Enabled<string> FftSource { get; set; }
     = new Enabled<string>
     {
         IsEnabled = true,
         Value = "CH1"
     };

        [Display("Source Waveform", Group: "FFT — Source", Order: 2.2,
     Description: "Enable overlay of the time-domain waveform on FFT display.")]
        [EnabledIf(nameof(IsFftSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsFftSourceWfmSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftSourceWfm))]
        public Enabled<string> FftSourceWaveform { get; set; }
     = new Enabled<string>
     {
         IsEnabled = false,
         Value = "On"
     };

        // ═══════════════════════════════════════════════════════════
        // FFT — Spectrum
        // ═══════════════════════════════════════════════════════════

        [Display("Window Function", Group: "FFT — Spectrum", Order: 3.0,
     Description: "FFT window function applied before transform.")]
        [EnabledIf(nameof(IsFftSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftWindows))]
        public Enabled<string> FftWindow { get; set; }
     = new Enabled<string>
     {
         IsEnabled = true,
         Value = "Hanning"
     };

        [Display("Vertical Units", Group: "FFT — Spectrum", Order: 3.2,
      Description: "FFT vertical axis units.")]
        [EnabledIf(nameof(IsFftSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsFftVerticalUnitSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftVerticalUnits))]
        public Enabled<string> FftVerticalUnit { get; set; }
      = new Enabled<string>
      {
          IsEnabled = true,
          Value = "dBV RMS"
      };


        // ═══════════════════════════════════════════════════════════
        // FFT — Zoom Horizontal
        // ═══════════════════════════════════════════════════════════
        [Display("Horizontal Zoom", Group: "FFT — Zoom", Order: 4.0,
      Description: "Enable FFT horizontal zoom and select zoom factor.")]
        [EnabledIf(nameof(IsFftZoomHScaleSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftZoomFactor))]
        public Enabled<string> FftZoomHScale { get; set; }
      = new Enabled<string>
      {
          IsEnabled = false,
          Value = "1x"
      };

        [Display("Horizontal Position", Group: "FFT — Zoom", Order: 4.2,
            Description: "Enable FFT horizontal pan position (0–100%).")]
        [EnabledIf(nameof(IsFftZoomHPositionSupported), true, HideIfDisabled = true)]
        public Enabled<double> FftZoomHPosition { get; set; }
            = new Enabled<double>
            {
                IsEnabled = false,
                Value = 50.0
            };

        // ═══════════════════════════════════════════════════════════
        // FFT — Zoom Vertical
        // ═══════════════════════════════════════════════════════════

        [Display("Vertical Zoom", Group: "FFT — Zoom", Order: 4.4,
     Description: "Enable and set FFT vertical zoom factor.")]
        [EnabledIf(nameof(IsFftZoomVScaleSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableFftZoomFactor))]
        public Enabled<string> FftZoomVScale { get; set; }
     = new Enabled<string>
     {
         IsEnabled = false,
         Value = "1x"
     };


        [Display("Vertical Position", Group: "FFT — Zoom", Order: 4.6,
            Description: "Enable and set FFT vertical position (Div).")]
        [EnabledIf(nameof(IsFftZoomVPositionSupported), true, HideIfDisabled = true)]
        public Enabled<double> FftZoomVPosition { get; set; }
            = new Enabled<double>
            {
                IsEnabled = false,
                Value = 0.0
            };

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

            if (!IsFftSupported)
            {
                Log.Error(
                    $"FFT is not supported for model '{Scope.Model}'. " +
                    "Ensure FFT commands are defined in the instrument XML definition.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            bool ok = true;

            // ── 1. FFT Display on/off ──────────────────────────────
            if (SetFftDisplay.IsEnabled && !string.IsNullOrEmpty(cc.FftDisplayCommand))
            {
                var displayState = def.FftDisplayStates
                    .FirstOrDefault(d => d.Name == SetFftDisplay.Value)
                    ?? throw new Exception($"FFT display state '{SetFftDisplay.Value}' not found.");    
                ok &= Scope.ScpiCommandValidated(
                    cc.FftDisplayCommand.Replace("{Value}", displayState.ScpiValue),
                    cc.FftDisplayQuery  ,
                    displayState.QueryValue);
            }


            // ── 2. Source channel ──────────────────────────────────
            if (FftSource.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftSourceCommand))
                {
                    var ch = def.Channels.FirstOrDefault(c => c.Name == FftSource.Value)
                        ?? throw new Exception(
                            $"FFT source channel '{FftSource.Value}' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftSourceCommand.Replace("{Value}", ch.ScpiValue),
                        cc.FftSourceQuery,
                        ch.ScpiValue);
                }

            }

            // ── 3. Source waveform overlay ─────────────────────────
            // ScpiValue driven by FftSourceWfm XML list (e.g. "ON"/"OFF")
            // used for both the sent command and expected query response.
            if (FftSourceWaveform.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftSourceWaveformCommand))
                {
                    var wfmMode = def.FftSourceWfm.FirstOrDefault(
                        m => m.Name == FftSourceWaveform.Value)
                        ?? throw new Exception(
                            $"FftSourceWfm entry '{FftSourceWaveform.Value}' not found in XML. " +
                            $"Available: {string.Join(", ", def.FftSourceWfm.Select(m => m.Name))}");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftSourceWaveformCommand.Replace("{Value}", wfmMode.ScpiValue),
                        cc.FftSourceWaveformQuery,
                        wfmMode.ScpiValue);
                }

            }

            // ── 4. Window function ─────────────────────────────────
            if (FftWindow.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftWindowCommand))
                {
                    var win = def.FftWindows.FirstOrDefault(w => w.Name == FftWindow.Value)
                        ?? throw new Exception(
                            $"FFT window '{FftWindow.Value }' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftWindowCommand.Replace("{Value}", win.ScpiValue),
                        cc.FftWindowQuery,
                        win.ScpiValue);
                }

            }

            // ── 5. Vertical units ──────────────────────────────────
            if (FftVerticalUnit.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftVerticalUnitCommand))
                {
                    var unitDef = def.FftVerticalUnits.FirstOrDefault(
                        u => u.Name == FftVerticalUnit.Value)
                        ?? throw new Exception(
                            $"FFT vertical unit '{FftVerticalUnit.Value}' not found in definition.");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftVerticalUnitCommand.Replace("{Value}", unitDef.ScpiValue),
                        cc.FftVerticalUnitQuery,
                        unitDef.ScpiValue);
                }
            }


            // ── 6. Zoom — Horizontal scale (ZoomFactor list) ───────
            if (FftZoomHScale.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftHorizontalScaleCommand))
                {
                    var factor = def.FftZoomFactors.FirstOrDefault(
                        z => z.Name == FftZoomHScale.Value)
                        ?? throw new Exception(
                            $"Zoom factor '{FftZoomHScale.Value}' not found in ZoomFactor list. " +
                            $"Available: {string.Join(", ", def.ZoomFactor.Select(z => z.Name))}");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftHorizontalScaleCommand.Replace("{Value}", factor.ScpiValue),
                        cc.FftHorizontalScaleQuery,
                        factor.ScpiValue);

                    Log.Info($"FFT horizontal zoom → '{FftZoomHScale}' (SCPI: {factor.ScpiValue}).");
                }

            }

            // ── 7. Zoom — Horizontal position (%) ─────────────────
            if (FftZoomHPosition.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftHorizontalPositionCommand))
                {
                    double clamped = Math.Max(0.0, Math.Min(100.0, FftZoomHPosition.Value));
                    if (clamped != FftZoomHPosition.Value)
                        Log.Warning(
                            $"FftZoomHPosition {FftZoomHPosition.Value}% clamped to {clamped}%.");

                    string v = clamped.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.FftHorizontalPositionCommand.Replace("{Value}", v),
                        cc.FftHorizontalPositionQuery,
                        v);
                }

            }

            // ── 8. Zoom — Vertical scale (ZoomFactor list) ────────
            if (FftZoomVScale.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftVerticalScaleCommand))
                {
                    var factor = def.FftZoomFactors.FirstOrDefault(
                        z => z.Name == FftZoomVScale.Value)
                        ?? throw new Exception(
                            $"Zoom factor '{FftZoomVScale}' not found in ZoomFactor list. " +
                            $"Available: {string.Join(", ", def.ZoomFactor.Select(z => z.Name))}");

                    ok &= Scope.ScpiCommandValidated(
                        cc.FftVerticalScaleCommand.Replace("{Value}", factor.ScpiValue),
                        cc.FftVerticalScaleQuery,
                        factor.ScpiValue);

                    Log.Info($"FFT vertical zoom → '{FftZoomVScale}' (SCPI: {factor.ScpiValue}).");
                }

            }

            // ── 9. Zoom — Vertical position (%) ──────────────────
            if (FftZoomVPosition.IsEnabled)
            {
                if (!string.IsNullOrEmpty(cc.FftVerticalPositionCommand))
                {
                    double clamped = Math.Max(0.0, Math.Min(100.0, FftZoomVPosition.Value));
                    if (clamped != FftZoomVPosition.Value)
                        Log.Warning(
                            $"FftZoomVPosition {FftZoomVPosition.Value}% clamped to {clamped}%.");

                    string v = clamped.ToString("G", CultureInfo.InvariantCulture);
                    ok &= Scope.ScpiCommandValidated(
                        cc.FftVerticalPositionCommand.Replace("{Value}", v),
                        cc.FftVerticalPositionQuery,
                        v);
                }

            }

            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);

            if (!ok)
                Log.Error(
                    "One or more FFT SCPI configuration commands failed validation. " +
                    "Check instrument connection and XML definition.");
        }

        #endregion
    }
}
