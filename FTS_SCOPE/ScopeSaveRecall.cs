using OpenTap;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("Scope Save Recall", Groups: new[] { "FTS_SCOPE","Utilities" },
        Description: "Saves or recalls the oscilloscope front-panel setup via SCPI.\n\n" )]

    public class ScopeSaveRecall : BaseScopeTestStep
    {
        public enum SaveRecallAction { Save, Recall }
        public enum StorageTarget { InternalMemory, UsbFile }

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
            OnPropertyChanged(nameof(IsInternalMemorySupported));
            OnPropertyChanged(nameof(IsUsbFileSupported));
            OnPropertyChanged(nameof(IsInternalTarget));
            OnPropertyChanged(nameof(IsUsbTarget));
        }

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public bool IsInternalMemorySupported =>
            !string.IsNullOrEmpty(CC?.SetupSaveInternalCommand);

        [Browsable(false)]
        public bool IsUsbFileSupported =>
            !string.IsNullOrEmpty(CC?.SetupSaveUsbCommand);

        [Browsable(false)]
        public bool IsInternalTarget =>
            Target == StorageTarget.InternalMemory && IsInternalMemorySupported;

        [Browsable(false)]
        public bool IsUsbTarget =>
            Target == StorageTarget.UsbFile && IsUsbFileSupported;

        #endregion

        #region Properties

        // ═══════════════════════════════════════════════════════════
        // Action
        // ═══════════════════════════════════════════════════════════

        [Display("Action", Group: "Setup", Order: 1.0,
            Description: "Save — writes the current oscilloscope setup to the selected target.\n" +
                         "Recall — restores a previously saved setup from the selected target.")]
        public SaveRecallAction Action { get; set; } = SaveRecallAction.Save;

        // ═══════════════════════════════════════════════════════════
        // Target
        // ═══════════════════════════════════════════════════════════

        [Display("Storage Target", Group: "Setup", Order: 1.1,
            Description: "InternalMemory —  Save And Recall with a slot number (1–10).\n" +
                         "UsbFile        — uses Save and Recall with a file path on the USB drive.")]
        public StorageTarget Target
        {
            get => _target;
            set
            {
                _target = value;
                NotifyAll();
            }
        }
        private StorageTarget _target = StorageTarget.InternalMemory;

        // ═══════════════════════════════════════════════════════════
        // Internal Memory — slot number
        // ═══════════════════════════════════════════════════════════

        [Display("Memory Slot", Group: "Internal Memory", Order: 4.0,
            Description: "Nonvolatile memory slot number (1–10)")]
        [EnabledIf(nameof(IsInternalTarget), true, HideIfDisabled = true)]
        public int MemorySlot
        {
            get => _memorySlot;
            set => _memorySlot = Math.Clamp(value, 1, 10);
        }
        private int _memorySlot = 1;

        // ═══════════════════════════════════════════════════════════
        // USB File — file path
        // ═══════════════════════════════════════════════════════════

        [Display("File Path", Group: "USB File", Order: 3.0,
            Description: "Full path on the USB flash drive, including filename and extension.\n" +
                         "Example: E:/SETUPS/MYSETUP.SET\n" +
                         "The drive letter depends on your oscilloscope firmware.\n" +
                         "Only shown when Storage Target is UsbFile.")]
        [EnabledIf(nameof(IsUsbTarget), true, HideIfDisabled = true)]
        public string FilePath { get; set; } = "E:/SETUP1.SET";

        // ═══════════════════════════════════════════════════════════
        // Post-recall settle time
        // ═══════════════════════════════════════════════════════════

        [Display("Post-Action Delay (ms)", Group: "Setup", Order: 4.2,
            Description: "Delay after the save or recall command before the step completes.\n" +
                         "A recall changes the oscilloscope hardware state — allow time for the\n" +
                         "scope to settle before subsequent steps send further SCPI commands.\n" +
                         "Set to 0 to skip the delay.")]
        [Unit("ms")]
        public int PostActionDelayMs { get; set; } = 500;

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope),
                    "Scope instrument is not assigned.");

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No SCPI definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            switch (Target)
            {
                case StorageTarget.InternalMemory:
                    RunInternal(cc);
                    break;

                case StorageTarget.UsbFile:
                    RunUsb(cc);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown storage target: {Target}");
            }

            // Post-action settle
            if (PostActionDelayMs > 0)
            {
                Log.Debug($"Post-{Action} delay: {PostActionDelayMs} ms.");
                TapThread.Sleep(PostActionDelayMs);
            }

            UpgradeVerdict(Verdict.Pass);
        }

        // ── Internal memory (*SAV / *RCL) ─────────────────────────
        private void RunInternal(ScopeCommonCommands cc)
        {
            if (!IsInternalMemorySupported)
                throw new Exception(
                    $"Internal memory Save/Recall not defined for model '{Scope.Model}'. " +
                    "Add SetupSaveInternalCommand / SetupRecallInternalCommand to the XML.");

            string slot = MemorySlot.ToString(CultureInfo.InvariantCulture);

            if (Action == SaveRecallAction.Save)
            {
                // *SAV 1
                string cmd = cc.SetupSaveInternalCommand.Replace("{Value}", slot);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"Setup saved to internal memory slot {slot}.");
            }
            else
            {
                // *RCL 1
                string cmd = cc.SetupRecallInternalCommand.Replace("{Value}", slot);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"Setup recalled from internal memory slot {slot}.");
            }
        }

        // ── USB file (SAVe:SETUp / RECAll:SETUp) ──────────────────
        private void RunUsb(ScopeCommonCommands cc)
        {
            if (!IsUsbFileSupported)
                throw new Exception(
                    $"USB file Save/Recall not defined for model '{Scope.Model}'. " +
                    "Add SetupSaveUsbCommand / SetupRecallUsbCommand to the XML.");

            if (string.IsNullOrWhiteSpace(FilePath))
                throw new Exception("File Path must not be empty for USB file Save/Recall.");

            // Wrap path in quotes as required by SCPI string argument convention
            string quotedPath = $"\"{FilePath.Trim('"')}\"";

            if (Action == SaveRecallAction.Save)
            {
                // SAVe:SETUp "E:/SETUP1.SET"
                string cmd = cc.SetupSaveUsbCommand.Replace("{Value}", quotedPath);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"Setup saved to USB file: {FilePath}");
            }
            else
            {
                // RECAll:SETUp "E:/SETUP1.SET"
                string cmd = cc.SetupRecallUsbCommand.Replace("{Value}", quotedPath);
                Scope.ExecuteCommand(cmd, expectQuery: false);
                Log.Info($"Setup recalled from USB file: {FilePath}");
            }
        }

        #endregion
    }
}
