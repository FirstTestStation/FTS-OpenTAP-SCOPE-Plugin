using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using System.Text;

namespace FTS_SCOPE
{
    [Display("Scope Waveform Transfert", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Upload/Download/Transfer waveforms on the oscilloscope")]
    public class ScopeWaveformRW : BaseScopeTestStep
    {
        public enum RefAction
        {
            SaveChannelToRef,    // CH → REFA/REFB  (on scope, no PC transfer)
            DownloadChToFile,    // CH → file on PC  (volts)
            DownloadRefToFile,   // REFA/REFB → file on PC  (volts)
            UploadFileToRef      // file on PC (volts) → REFA/REFB
        }

        #region Scope property + cache

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1,
            Description: "Reference to the oscilloscope instrument.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableChannels));
                OnPropertyChanged(nameof(AvailableRefMemories));
                OnPropertyChanged(nameof(AvailableRefDisplayStates));
                OnPropertyChanged(nameof(IsChannelActionVisible));
                OnPropertyChanged(nameof(IsRefSlotVisible));
                OnPropertyChanged(nameof(IsFileActionVisible));
                OnPropertyChanged(nameof(IsDisplayRefVisible));
            }
        }

        private ScopeDefinition Def => ScopeScpiRepository.GetDefinition(_scope?.Model);

        private ScopeCommonCommands _cc;
        private ScopeCommonCommands CC =>
            _cc ??= ScopeScpiRepository.GetDefinition(_scope?.Model)?.CommonCommands;

        #endregion

        #region Visibility helpers

        [Browsable(false)]
        public IEnumerable<string> AvailableChannels =>
            ScopeScpiRepository.GetChannels(_scope?.Model).Select(c => c.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableRefDisplayStates =>
            ScopeScpiRepository.GetRefDisplayStates(_scope?.Model).Select(d => d.Name);

        [Browsable(false)]
        public IEnumerable<string> AvailableRefMemories =>
            ScopeScpiRepository.GetRefMemories(_scope?.Model).Select(r => r.Name);

        [Browsable(false)]
        public bool IsChannelActionVisible =>
            Action == RefAction.SaveChannelToRef ||
            Action == RefAction.DownloadChToFile;

        [Browsable(false)]
        public bool IsRefSlotVisible =>
            Action == RefAction.SaveChannelToRef ||
            Action == RefAction.DownloadRefToFile ||
            Action == RefAction.UploadFileToRef;

        [Browsable(false)]
        public bool IsFileActionVisible =>
            Action == RefAction.DownloadChToFile ||
            Action == RefAction.DownloadRefToFile ||
            Action == RefAction.UploadFileToRef;

        [Browsable(false)]
        public bool IsDisplayRefVisible =>
            Action == RefAction.SaveChannelToRef ||
            Action == RefAction.UploadFileToRef;

        #endregion

        #region Properties

        [Display("Action", Group: "Setup", Order: 2,
            Description: "Operation to perform:\n" +
                         "  SaveChannelToRef  — capture live channel waveform into a scope ref slot.\n" +
                         "  DownloadChToFile  — download live channel waveform to a file on the PC (volts).\n" +
                         "  DownloadRefToFile — download a scope ref slot waveform to a file on the PC (volts).\n" +
                         "  UploadFileToRef   — upload a waveform file (volts) from the PC into a scope ref slot.")]
        public RefAction Action
        {
            get => _action;
            set
            {
                _action = value;
                OnPropertyChanged(nameof(IsChannelActionVisible));
                OnPropertyChanged(nameof(IsRefSlotVisible));
                OnPropertyChanged(nameof(IsFileActionVisible));
                OnPropertyChanged(nameof(IsDisplayRefVisible));
            }
        }
        private RefAction _action = RefAction.SaveChannelToRef;

        [Display("Source Channel", Group: "Setup", Order: 3,
            Description: "Channel whose live waveform will be used as source.")]
        [EnabledIf(nameof(IsChannelActionVisible), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannels))]
        public string ChannelName { get; set; } = "CH1";

        [Display("Reference Slot", Group: "Setup", Order: 4,
            Description: "Scope reference memory slot (REFA or REFB).")]
        [EnabledIf(nameof(IsRefSlotVisible), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableRefMemories))]
        [Browsable(true)]   // still set by plans saved before aliases (XmlIgnore without Browsable would skip it)
        [XmlIgnore]
        public string RefSlot
        {
            get => NameOfAlias(Def?.RefMemories, _refSlotAlias);
            set => _refSlotAlias = AliasOfName(Def?.RefMemories, value);
        }
        private string _refSlotAlias = "REFA";

        // Saved in the TapPlan: the alias (standard name), whatever the instrument model.
        [Browsable(false)]
        public string RefSlotAlias
        {
            get => _refSlotAlias;
            set => _refSlotAlias = value;
        }

        [Display("Display Reference", Group: "Setup", Order: 5,
            Description: "Turn the REF waveform display on or off after saving or uploading.\n" +
                         "Toggle the checkbox to enable/disable sending the command at all.")]
        [EnabledIf(nameof(IsDisplayRefVisible), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableRefDisplayStates))]
        public Enabled<string> SetRefDisplay { get; set; }
            = new Enabled<string> { IsEnabled = true, Value = "On" };

        // ── Transfer format ────────────────────────────────────────────────

        [Display("Transfer Format", Group: "File Transfer", Order: 6,
            Description: "ASCII  — human-readable CSV, column Voltage_V. Larger file, slower transfer.\n" +
                         "Binary — compact IEEE-754 doubles with FTSS header. Faster transfer.\n" +
                         "Both formats store calibrated volts — preamble fields are preserved\n" +
                         "in the file header so upload can reverse the conversion correctly.")]
        [EnabledIf(nameof(IsFileActionVisible), true, HideIfDisabled = true)]
        public WaveformTransferFormat TransferFormat { get; set; } = WaveformTransferFormat.ASCII;

        [Display("File Path", Group: "File Transfer", Order: 7,
            Description: "Full path for download (write) or upload (read).\n" +
                         "ASCII mode: .csv — Binary mode: .bin")]
        [EnabledIf(nameof(IsFileActionVisible), true, HideIfDisabled = true)]
        [FilePath]
        public string FilePath { get; set; } = @"C:\ScopeRef\waveform.csv";

        // ── Outputs ────────────────────────────────────────────────────────

        [Output]
        [Display("Sample Count", Group: "Output", Order: 10,
            Description: "Number of samples transferred.")]
        public int SampleCount { get; private set; }

        [Output]
        [Display("File Path Used", Group: "Output", Order: 11,
            Description: "Actual file path written or read.")]
        public string FilePathUsed { get; private set; } = "";

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope), "Scope instrument not assigned.");

            SampleCount = 0;
            FilePathUsed = "";

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            // ── Resolve channel ───────────────────────────────────────────
            ScopeChannel ch = null;
            if (IsChannelActionVisible)
            {
                ch = FindItem(def.Channels, ChannelName)
                    ?? throw new Exception(
                        $"Channel '{ChannelName}' not found in definition. " +
                        $"Available: {string.Join(", ", def.Channels.Select(c => c.Name))}");

                if (!string.IsNullOrEmpty(cc.ChannelDisplayCommand))
                {
                    var onItem = ScopeScpiRepository.GetChannelStates(Scope.Model)
                        .FirstOrDefault(i => i.ScpiValue == "ON");

                    if (onItem != null)
                    {
                        string selCmd = cc.ChannelDisplayCommand
                            .Replace("{Ch}", ch.ScpiValue)
                            .Replace("{Value}", onItem.ScpiValue);

                        Log.Info($"Enabling channel display: {selCmd}");
                        Scope.ExecuteCommand(selCmd, expectQuery: false);
                    }
                    else
                        Log.Warning("Channel ON state not found in XML ChannelStates list — skipped.");
                }
                else
                    Log.Warning("ChannelDisplayCommand not defined in XML — channel select skipped.");
            }

            // ── Resolve ref slot ──────────────────────────────────────────
            ScopeRefMemory ref_ = null;
            if (IsRefSlotVisible)
            {
                ref_ = FindItem(def.RefMemories, RefSlot)
                    ?? throw new Exception(
                        $"Reference slot '{RefSlot}' not found in definition. " +
                        $"Available: {string.Join(", ", def.RefMemories.Select(r => r.Name))}");

                // Enable ref display for read actions (download/upload source)
                if (Action == RefAction.DownloadRefToFile)
                {
                    if (!string.IsNullOrEmpty(cc.RefDisplayCommand))
                    {
                        var onState = def.RefDisplayStates.FirstOrDefault(d => d.ScpiValue == "ON")
                            ?? def.RefDisplayStates.FirstOrDefault();

                        if (onState != null)
                        {
                            string refSelCmd = cc.RefDisplayCommand
                                .Replace("{Ref}", ref_.ScpiValue)
                                .Replace("{Value}", onState.ScpiValue);

                            Log.Info($"Enabling ref display: {refSelCmd}");
                            Scope.ExecuteCommand(refSelCmd, expectQuery: false);
                        }
                        else
                            Log.Warning("No RefDisplayStates defined in XML — ref display skipped.");
                    }
                    else
                        Log.Warning("RefDisplayCommand not defined in XML — ref display skipped.");
                }
            }

            // ── Validate file path ────────────────────────────────────────
            if (IsFileActionVisible && string.IsNullOrWhiteSpace(FilePath))
                throw new Exception("File Path is required for this action.");

            if (Action == RefAction.UploadFileToRef && !File.Exists(FilePath))
                throw new Exception($"Upload file not found: '{FilePath}'");

            // ── Dispatch ──────────────────────────────────────────────────
            switch (Action)
            {
                case RefAction.SaveChannelToRef:
                    RunSaveChannelToRef(ch, cc, ref_, def);
                    break;

                case RefAction.DownloadChToFile:
                    RunDownloadChToFile(ch, cc);
                    break;

                case RefAction.DownloadRefToFile:
                    RunDownloadRefToFile(cc, ref_);
                    break;

                case RefAction.UploadFileToRef:
                    RunUploadFileToRef(cc, ref_, def);
                    break;

                default:
                    throw new Exception($"Unhandled RefAction value: '{Action}'.");
            }
        }

        #endregion

        #region SaveChannelToRef

        private void RunSaveChannelToRef(ScopeChannel ch, ScopeCommonCommands cc,
                                         ScopeRefMemory ref_, ScopeDefinition def)
        {
            if (string.IsNullOrEmpty(cc.RefSaveCommand))
                throw new Exception("RefSaveCommand not defined for this model.");

            string cmd = cc.RefSaveCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Ref}", ref_.ScpiValue);

            Log.Info($"Saving {ChannelName} → {RefSlot}: {cmd}");
            Scope.ExecuteCommand(cmd, expectQuery: false);
            Scope.WaitForIdle();

            // ── Ref Display on/off ────────────────────────────────────────
            ApplyRefDisplay(cc, ref_, def);

            SampleCount = 0;
            Log.Info($"Reference saved to {RefSlot}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion

        #region DownloadChToFile / DownloadRefToFile

        private void RunDownloadChToFile(ScopeChannel ch, ScopeCommonCommands cc)
        {
            RunDownloadToFile(ch.ScpiValue, ChannelName, cc);
        }

        private void RunDownloadRefToFile(ScopeCommonCommands cc, ScopeRefMemory ref_)
        {
            RunDownloadToFile(ref_.ScpiValue, RefSlot, cc);
        }

        private void RunDownloadToFile(string sourceScpiValue, string sourceLabel,
                                       ScopeCommonCommands cc)
        {
            Log.Info($"Downloading {sourceLabel} → file ({TransferFormat}): {FilePath}");

            double[] volts = WaveformTransferHelper.Download(
                Scope, cc, sourceScpiValue, TransferFormat, out WaveformPreamble preamble);

            if (volts.Length == 0)
                throw new Exception($"No samples received from '{sourceLabel}'.");

            Log.Info(
                $"Preamble — XIncr={preamble.XIncr:G4}  YMult={preamble.YMult:G4}  " +
                $"YOff={preamble.YOff:G4}  YZero={preamble.YZero:G4}  " +
                $"Samples={volts.Length}");

            SampleCount = volts.Length;
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath) ?? ".");

            if (TransferFormat == WaveformTransferFormat.ASCII)
                WriteAsciiCsv(FilePath, volts, preamble);
            else
                WriteBinary(FilePath, volts, preamble);

            FilePathUsed = FilePath;
            Log.Info($"Downloaded {SampleCount} samples from {sourceLabel} → {FilePath} (volts).");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion

        #region UploadFileToRef

        private void RunUploadFileToRef(ScopeCommonCommands cc, ScopeRefMemory ref_,
                                        ScopeDefinition def)
        {
            if (!File.Exists(FilePath))
                throw new Exception($"File not found: {FilePath}");

            Log.Info($"Uploading file ({TransferFormat}) → {RefSlot}: {FilePath}");

            double[] volts;
            WaveformPreamble preamble;

            if (TransferFormat == WaveformTransferFormat.ASCII)
                (volts, preamble) = ReadAsciiCsv(FilePath);
            else
                (volts, preamble) = ReadBinary(FilePath);

            if (volts.Length == 0)
                throw new Exception("No voltage data found in file.");

            Log.Info(
                $"Preamble — XIncr={preamble.XIncr:G4}  YMult={preamble.YMult:G4}  " +
                $"YOff={preamble.YOff:G4}  YZero={preamble.YZero:G4}  " +
                $"Samples={volts.Length}");

            WaveformTransferHelper.Upload(
                Scope, cc, ref_.ScpiValue, volts, TransferFormat, preamble);
            Scope.WaitForIdle();

            // ── Ref Display on/off ────────────────────────────────────────
            ApplyRefDisplay(cc, ref_, def);

            SampleCount = volts.Length;
            FilePathUsed = FilePath;
            Log.Info($"Uploaded {SampleCount} samples → {RefSlot}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion

        #region Ref display helper

        /// <summary>
        /// Applies the SetRefDisplay Enabled&lt;string&gt; setting to the scope — mirrors the
        /// FFT display pattern: only sends the command when IsEnabled is true and the
        /// command is defined, then validates the response with ScpiCommandValidated.
        /// </summary>
        private void ApplyRefDisplay(ScopeCommonCommands cc, ScopeRefMemory ref_,
                                     ScopeDefinition def)
        {
            if (!SetRefDisplay.IsEnabled || string.IsNullOrEmpty(cc.RefDisplayCommand))
                return;

            var displayState = FindItem(def.RefDisplayStates, SetRefDisplay.Value)
                ?? throw new Exception(
                    $"Ref display state '{SetRefDisplay.Value}' not found. " +
                    $"Available: {string.Join(", ", def.RefDisplayStates.Select(d => d.Name))}");

            bool ok = Scope.ScpiCommandValidated(
                cc.RefDisplayCommand.Replace("{Ref}", ref_.ScpiValue)
                                    .Replace("{Value}", displayState.ScpiValue),
                cc.RefDisplayQuery.Replace("{Ref}", ref_.ScpiValue),
                displayState.QueryValue);

            if (!ok)
                Log.Warning($"Ref display validation failed — scope did not confirm '{displayState.QueryValue}'.");
        }

        #endregion

        #region Voltage conversion helpers

        private static double[] AdcToVolts(double[] samples, WaveformPreamble p)
        {
            var volts = new double[samples.Length];
            for (int i = 0; i < samples.Length; i++)
                volts[i] = (samples[i] - p.YOff) * p.YMult + p.YZero;
            return volts;
        }

        private static double[] VoltsToAdc(double[] volts, WaveformPreamble p)
        {
            if (p.YMult == 0.0)
                throw new Exception(
                    "Cannot reverse voltage conversion — YMult is zero in preamble.");

            var samples = new double[volts.Length];
            for (int i = 0; i < volts.Length; i++)
                samples[i] = (volts[i] - p.YZero) / p.YMult + p.YOff;
            return samples;
        }

        #endregion

        #region File I/O helpers

        private static void WriteAsciiCsv(string path, double[] volts, WaveformPreamble p)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# FTS_SCOPE Waveform — ASCII CSV — values in volts");
            sb.AppendLine(
                $"# XIncr={p.XIncr:G8}  YMult={p.YMult:G8}  " +
                $"YOff={p.YOff:G8}  YZero={p.YZero:G8}  Points={volts.Length}");
            sb.AppendLine("Time_s,Voltage_V");
            for (int i = 0; i < volts.Length; i++)
                sb.AppendLine(
                    $"{(i * p.XIncr).ToString("G8", CultureInfo.InvariantCulture)}," +
                    $"{volts[i].ToString("G8", CultureInfo.InvariantCulture)}");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static void WriteBinary(string path, double[] volts, WaveformPreamble p)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs, Encoding.ASCII);

            bw.Write(Encoding.ASCII.GetBytes("FTSS"));
            bw.Write(p.XIncr);
            bw.Write(p.YMult);
            bw.Write(p.YOff);
            bw.Write(p.YZero);
            bw.Write((double)volts.Length);
            bw.Write(volts.Length);
            foreach (double v in volts)
                bw.Write(v);
        }

        private static (double[] volts, WaveformPreamble preamble) ReadAsciiCsv(string path)
        {
            var preamble = new WaveformPreamble();
            var volts = new List<double>();

            foreach (var line in File.ReadLines(path))
            {
                if (line.StartsWith("# XIncr="))
                {
                    foreach (var token in line.TrimStart('#')
                                              .Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var kv = token.Split('=');
                        if (kv.Length != 2) continue;
                        double.TryParse(kv[1], NumberStyles.Any,
                            CultureInfo.InvariantCulture, out double val);
                        switch (kv[0])
                        {
                            case "XIncr": preamble.XIncr = val; break;
                            case "YMult": preamble.YMult = val; break;
                            case "YOff": preamble.YOff = val; break;
                            case "YZero": preamble.YZero = val; break;
                        }
                    }
                    continue;
                }
                if (line.StartsWith("#") || line.StartsWith("Time")) continue;

                var parts = line.Split(new[] { ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 &&
                    double.TryParse(parts[1].Trim(), NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double v))
                    volts.Add(v);
            }

            return (volts.ToArray(), preamble);
        }

        private static (double[] volts, WaveformPreamble preamble) ReadBinary(string path)
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var br = new BinaryReader(fs);

            byte[] magic = br.ReadBytes(4);
            if (Encoding.ASCII.GetString(magic) != "FTSS")
                throw new Exception("Invalid binary file — missing FTSS magic header.");

            var preamble = new WaveformPreamble
            {
                XIncr = br.ReadDouble(),
                YMult = br.ReadDouble(),
                YOff = br.ReadDouble(),
                YZero = br.ReadDouble(),
            };
            br.ReadDouble();
            int count = br.ReadInt32();

            double[] volts = new double[count];
            for (int i = 0; i < count; i++)
                volts[i] = br.ReadDouble();

            return (volts, preamble);
        }

        #endregion
    }
}