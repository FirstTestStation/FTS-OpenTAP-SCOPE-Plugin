using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace FTS_SCOPE
{
    [Display("Scope Waveform Compare", Groups: new[] { "FTS_SCOPE", "Extended" },
        Description: "Compares a golden reference waveform stored on the PC (CSV or binary) " +
                     "against a live DUT waveform downloaded from the oscilloscope.\n\n" +
                     "Both files contain calibrated volts produced by ScopeRefWaveform. " +
                     "No additional voltage conversion is applied in this step.\n\n" +
                     "Validates RMS error, peak deviation, and Pearson correlation against " +
                     "configurable limits. Both waveforms can be normalized (DC offset removed, " +
                     "amplitude scaled to unit range) before comparison. " +
                     "Cross-correlation alignment compensates for trigger jitter.")]
    public class ScopeWaveformCompare : BaseScopeTestStep
    {
        #region Hardware

        private GenericScope _scope;

        [Display("Scope", Group: "Hardware", Order: 1,
            Description: "Reference to the oscilloscope instrument to download the DUT waveform from.")]
        public GenericScope Scope
        {
            get => _scope;
            set
            {
                _scope = value;
                _cc = null;
                OnPropertyChanged(nameof(AvailableChannels));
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
        public string GoldenFilePath =>
            DutTransferFormat == WaveformTransferFormat.ASCII
                ? GoldenFilePathCsv
                : GoldenFilePathBin;

        #endregion

        #region DUT Waveform

        [Display("DUT Channel", Group: "DUT Waveform", Order: 2,
            Description: "Live oscilloscope channel carrying the DUT signal to download and verify.")]
        [AvailableValues(nameof(AvailableChannels))]
        public string ChannelName { get; set; } = "CH1";

        [Display("DUT Transfer Format", Group: "DUT Waveform", Order: 2.1,
            Description: "Transfer format used to download the DUT waveform from the scope.\n" +
                         "ASCII — human-readable, slower.\n" +
                         "Binary — signed 16-bit big-endian, faster.")]
        public WaveformTransferFormat DutTransferFormat { get; set; } = WaveformTransferFormat.ASCII;

        #endregion

        #region Golden Waveform

        [Display("Golden File Path", Group: "Golden Waveform", Order: 3,
            Description: "Full path to the golden CSV reference waveform file (calibrated volts).")]
        [FilePath(FilePathAttribute.BehaviorChoice.Open, "csv")]
        [EnabledIf(nameof(DutTransferFormat), WaveformTransferFormat.ASCII, HideIfDisabled = true)]
        public string GoldenFilePathCsv { get; set; } = @"waveform.csv";

        [Display("Golden File Path", Group: "Golden Waveform", Order: 3,
            Description: "Full path to the golden BIN reference waveform file (calibrated volts).")]
        [FilePath(FilePathAttribute.BehaviorChoice.Open, "bin")]
        [EnabledIf(nameof(DutTransferFormat), WaveformTransferFormat.Binary, HideIfDisabled = true)]
        public string GoldenFilePathBin { get; set; } = @"waveform.bin";

        #endregion

        #region Normalization

        [Display("Normalize Waveforms", Group: "Normalization", Order: 3.5,
            Description: "When enabled, removes DC offset and scales both waveforms to the same " +
                         "amplitude range before comparison.\n" +
                         "Each signal is shifted to zero mean then divided by its peak amplitude.\n" +
                         "Eliminates DC bias and gain differences so only shape errors are measured.\n" +
                         "When disabled, comparison is performed in calibrated volts.")]
        public bool NormalizeWaveforms { get; set; } = true;

        [Display("Transition Dead Band (samples)", Group: "Normalization", Order: 3.6,
            Description: "Number of samples to exclude on each side of a detected edge transition.\n" +
                         "Uses time-domain edge detection (large sample-to-sample delta on the golden).\n" +
                         "Prevents edge timing jitter from inflating RMS and Peak on square waves.\n" +
                         "Set to 0 to disable. Typical value for square waves: 3–5.\n" +
                         "At 3: excludes ±3 samples around each rising/falling edge.")]
        public double TransitionDeadBand { get; set; } = 0.0;

        #endregion

        #region Alignment

        [Display("Auto-Align Waveforms", Group: "Alignment", Order: 4,
            Description: "When enabled, shifts the DUT waveform to find the best correlation offset " +
                         "before computing error metrics. Compensates for small trigger jitter.")]
        public bool AutoAlign { get; set; } = false;

        [Display("Max Alignment Shift (samples)", Group: "Alignment", Order: 4.1,
            Description: "Maximum number of samples to search left or right when auto-aligning.")]
        [EnabledIf(nameof(AutoAlign), true)]
        public int MaxAlignmentShift { get; set; } = 50;

        #endregion

        #region Limits

        [Display("Failure Metric", Group: "Limits", Order: 5.0,
            Description: "Statistical method used to determine the Peak verdict:\n" +
                         "  Peak Deviation — strict maximum error (raw max of masked samples).\n" +
                         "  P99            — 99th percentile of masked samples; ignores worst 1%.\n" +
                         "  Outlier Count  — percentage of masked samples exceeding MaxPeakDeviation.")]
        public ComparisonMetric SelectedMetric { get; set; } = ComparisonMetric.Percentile99;

        [Display("Max RMS Error", Group: "Limits", Order: 5.1,
            Description: "Verdict is Fail if the RMS error of masked samples exceeds this limit.\n" +
                         "Dimensionless when normalization is enabled, volts otherwise.")]
        public double MaxRmsError { get; set; } = 0.05;

        [Display("Max Peak Deviation", Group: "Limits", Order: 5.2,
            Description: "Verdict is Fail if the selected peak metric exceeds this limit.\n" +
                         "Dimensionless when normalization is enabled, volts otherwise.")]
        public double MaxPeakDeviation { get; set; } = 0.1;

        [Display("Max Outlier %", Group: "Limits", Order: 5.3,
            Description: "Maximum percentage of masked samples allowed to exceed MaxPeakDeviation.\n" +
                         "Only used when Failure Metric is OutlierCount.")]
        [EnabledIf(nameof(SelectedMetric), ComparisonMetric.OutlierCount)]
        public double MaxOutlierPercent { get; set; } = 0.5;

        [Display("Min Correlation", Group: "Limits", Order: 5.4,
            Description: "Verdict is Fail if the Pearson correlation falls below this value.\n" +
                         "Range 0–1. Typical pass threshold: 0.99. Set to 0 to disable.")]
        public double MinCorrelation { get; set; } = 0.99;

        [Display("Enable Correlation Check", Group: "Limits", Order: 5.5,
            Description: "When disabled the Pearson correlation is still computed and published " +
                         "as an output but does not contribute to the step verdict.")]
        public bool EnableCorrelationCheck { get; set; } = true;

        #endregion

        #region Debug

        [Display("Save Debug CSV", Group: "Debug", Order: 9,
            Description: "When enabled, saves a side-by-side CSV of the golden, DUT, diff, and mask " +
                         "columns after each run. Reflects normalized signals and dead-band exclusions.")]
        public bool SaveDebugCsv { get; set; } = false;

        [Display("Debug CSV Path", Group: "Debug", Order: 9.1,
            Description: "Folder where the debug CSV will be saved.\n" +
                         "File is named: WaveformDebug_<timestamp>.csv")]
        [FilePath(FilePathAttribute.BehaviorChoice.Open, "csv")]
        [EnabledIf(nameof(SaveDebugCsv), true, HideIfDisabled = true)]
        public string DebugCsvPath { get; set; } = @"C:\ScopeDebug\debug.csv";

        #endregion

        #region Outputs

        private double _rmsError = double.NaN;
        [Output]
        [Display("RMS Error", Group: "Output", Order: 10,
            Description: "RMS error computed on masked samples — normalized units or volts.")]
        public double RmsError
        {
            get => _rmsError;
            private set => _rmsError = Math.Round(value, 4);
        }

        private double _peakDeviation = double.NaN;
        [Output]
        [Display("Peak Deviation (Outlier)", Group: "Output", Order: 11,
            Description: "Result of the selected peak metric (PeakDeviation / P99 / OutlierCount %) " +
                         "computed on masked samples.")]
        public double PeakDeviation
        {
            get => _peakDeviation;
            private set => _peakDeviation = Math.Round(value, 4);
        }

        private double _correlation = double.NaN;
        [Output]
        [Display("Correlation", Group: "Output", Order: 12,
            Description: "Pearson correlation coefficient computed on masked samples (0–1).")]
        public double Correlation
        {
            get => _correlation;
            private set => _correlation = Math.Round(value, 4);
        }

        [Output]
        [Display("DUT Sample Count", Group: "Output", Order: 13)]
        public int DutSampleCount { get; private set; }

        [Output]
        [Display("Golden Sample Count", Group: "Output", Order: 14)]
        public int GoldenSampleCount { get; private set; }

        [Output]
        [Display("Masked Sample Count", Group: "Output", Order: 14.1,
            Description: "Number of samples actually used for metric computation after dead-band exclusion.")]
        public int MaskedSampleCount { get; private set; }

        [Output]
        [Display("Alignment Shift (samples)", Group: "Output", Order: 15,
            Description: "Number of samples the DUT was shifted to best match the golden. " +
                         "0 if auto-align is disabled.")]
        public int AlignmentShift { get; private set; }

        private double _goldenDcOffset = double.NaN;
        [Output]
        [Display("Golden DC Offset (V)", Group: "Output", Order: 16,
            Description: "Mean voltage subtracted from the golden waveform during normalization. " +
                         "NaN when normalization is disabled.")]
        public double GoldenDcOffset
        {
            get => _goldenDcOffset;
            private set => _goldenDcOffset = Math.Round(value, 4);
        }

        private double _dutDcOffset = double.NaN;
        [Output]
        [Display("DUT DC Offset (V)", Group: "Output", Order: 17,
            Description: "Mean voltage subtracted from the DUT waveform during normalization. " +
                         "NaN when normalization is disabled.")]
        public double DutDcOffset
        {
            get => _dutDcOffset;
            private set => _dutDcOffset = Math.Round(value, 4);
        }

        #endregion

        #region Enum

        public enum ComparisonMetric
        {
            [Display("Peak Deviation")] PeakDeviation,
            [Display("99th Percentile")] Percentile99,
            [Display("Outlier Count")] OutlierCount
        }

        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope), "Scope instrument not assigned.");

            // ── Reset outputs ──────────────────────────────────────────────
            RmsError = double.NaN;
            PeakDeviation = double.NaN;
            Correlation = double.NaN;
            DutSampleCount = 0;
            GoldenSampleCount = 0;
            MaskedSampleCount = 0;
            AlignmentShift = 0;
            GoldenDcOffset = double.NaN;
            DutDcOffset = double.NaN;

            var def = ScopeScpiRepository.GetDefinition(Scope.Model)
                ?? throw new Exception($"No definition found for model '{Scope.Model}'.");

            var cc = def.CommonCommands;

            var ch = def.Channels.FirstOrDefault(c => c.Name == ChannelName)
                ?? throw new Exception($"Channel '{ChannelName}' not found.");

            // ── 1. Validate golden file ────────────────────────────────────
            if (string.IsNullOrWhiteSpace(GoldenFilePath))
                throw new Exception("No golden file path configured.");

            if (!File.Exists(GoldenFilePath))
                throw new Exception($"Golden file not found: '{GoldenFilePath}'.");

            // ── 2. Load golden waveform ────────────────────────────────────
            double[] golden = LoadGoldenFile(GoldenFilePath, out WaveformPreamble goldenPreamble);

            if (golden.Length == 0)
                throw new Exception($"No data loaded from golden file: '{GoldenFilePath}'.");

            GoldenSampleCount = golden.Length;
            Log.Info(
                $"Golden loaded: {GoldenSampleCount} samples from '{GoldenFilePath}' " +
                $"(XIncr={goldenPreamble.XIncr:G4} s  YMult={goldenPreamble.YMult:G4} V/count).");

            // ── 3. Enable channel display before download ──────────────────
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

            // ── 4. Download DUT waveform ───────────────────────────────────
            double[] dut = WaveformTransferHelper.Download(
                Scope, cc, ch.ScpiValue, DutTransferFormat, out WaveformPreamble dutPreamble);

            if (dut.Length == 0)
                throw new Exception($"No samples received from channel '{ChannelName}'.");

            DutSampleCount = dut.Length;
            Log.Info(
                $"DUT downloaded: {DutSampleCount} samples from {ChannelName} ({DutTransferFormat})  " +
                $"XIncr={dutPreamble.XIncr:G4} s  YMult={dutPreamble.YMult:G4} V/count.");

            // ── 5. Normalize (optional) ────────────────────────────────────
            if (NormalizeWaveforms)
            {
                GoldenDcOffset = golden.Average();
                DutDcOffset = dut.Average();

                (golden, double goldenVpp, double goldenAmp) = NormalizeSignal(golden);
                (dut, double dutVpp, double dutAmp) = NormalizeSignal(dut);

                Log.Info(
                    $"Normalization applied — " +
                    $"Golden: DC={GoldenDcOffset:G4} V  Vpp={goldenVpp:G4} V  Amp={goldenAmp:G4} V  |  " +
                    $"DUT:    DC={DutDcOffset:G4} V  Vpp={dutVpp:G4} V  Amp={dutAmp:G4} V.");
            }
            else
                Log.Info("Normalization disabled — comparing calibrated volt values.");

            // ── 6. Auto-align (optional) ───────────────────────────────────
            AlignmentShift = 0;
            if (AutoAlign)
            {
                AlignmentShift = FindBestAlignment(dut, golden, MaxAlignmentShift);
                if (AlignmentShift != 0)
                {
                    dut = ShiftArray(dut, AlignmentShift);
                    Log.Info($"Auto-align: DUT shifted by {AlignmentShift} samples.");
                }
                else
                    Log.Info("Auto-align: no beneficial shift found — signals already aligned.");
            }

            // ── 7. Trim to equal length ────────────────────────────────────
            int n = Math.Min(dut.Length, golden.Length);
            if (n < 10)
            {
                Log.Error(
                    $"Insufficient overlapping samples after alignment: {n} " +
                    $"(DUT={dut.Length}, Golden={golden.Length}).");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            double[] dutTrimmed = dut.Take(n).ToArray();
            double[] goldenTrimmed = golden.Take(n).ToArray();
            Log.Info($"Comparing {n} samples.");

            // ── 8. Build dead-band mask (time-domain edge exclusion) ───────
            // Detects edges by large sample-to-sample delta on the golden,
            // then excludes ±deadBandSamples indices around each crossing.
            // This correctly handles square waves where only 1–2 ramp samples
            // exist per transition — unlike amplitude-threshold approaches that
            // either exclude 70% of the waveform or miss edge samples entirely.
            int deadBandSamples = (int)Math.Round(TransitionDeadBand);
            bool[] included = Enumerable.Repeat(true, n).ToArray();

            if (deadBandSamples > 0)
            {
                // Find the largest sample-to-sample step in the golden
                double maxDelta = 0;
                for (int i = 1; i < n; i++)
                    maxDelta = Math.Max(maxDelta,
                        Math.Abs(goldenTrimmed[i] - goldenTrimmed[i - 1]));

                // Any step > 30% of max delta is a definite edge crossing
                double edgeThreshold = maxDelta * 0.3;

                for (int i = 1; i < n; i++)
                {
                    if (Math.Abs(goldenTrimmed[i] - goldenTrimmed[i - 1]) >= edgeThreshold)
                    {
                        int lo = Math.Max(0, i - deadBandSamples);
                        int hi = Math.Min(n - 1, i + deadBandSamples);
                        for (int k = lo; k <= hi; k++)
                            included[k] = false;
                    }
                }
            }

            int maskedCount = included.Count(b => b);
            MaskedSampleCount = maskedCount;

            Log.Info(
                $"Comparison mask: {maskedCount}/{n} samples used " +
                $"({n - maskedCount} excluded by dead band {deadBandSamples} samples).");

            if (maskedCount < 10)
            {
                Log.Error(
                    $"Dead band {deadBandSamples} samples excludes too many — " +
                    $"only {maskedCount} remain. Reduce TransitionDeadBand.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            // Extract masked sub-arrays used for RMS and Peak metrics
            double[] dutMasked = Enumerable.Range(0, n).Where(i => included[i]).Select(i => dutTrimmed[i]).ToArray();
            double[] goldenMasked = Enumerable.Range(0, n).Where(i => included[i]).Select(i => goldenTrimmed[i]).ToArray();
            double[] diffMasked = Enumerable.Range(0, maskedCount)
                                              .Select(i => dutMasked[i] - goldenMasked[i])
                                              .ToArray();

            // ── 9. Compute metrics ─────────────────────────────────────────
            double rmsError = Math.Sqrt(diffMasked.Average(d => d * d));

            // Correlation: fall back to full signal when the masked subset has
            // near-zero variance (e.g. dead band kept only flat DC regions of a
            // square wave — Pearson is undefined on a constant signal → returns 0).
            double goldenMaskedStd = StandardDeviation(goldenMasked);
            double corrCoef;
            if (goldenMaskedStd < 1e-3)
            {
                corrCoef = PearsonCorrelation(dutTrimmed, goldenTrimmed);
                Log.Info("Correlation computed on full signal (masked subset has near-zero variance).");
            }
            else
                corrCoef = PearsonCorrelation(dutMasked, goldenMasked);

            string unit = NormalizeWaveforms ? "(normalized)" : "V";

            // ── 10. Evaluate selected peak metric ──────────────────────────
            double[] sortedAbsDiff = diffMasked.Select(Math.Abs).OrderBy(d => d).ToArray();
            double peakResult;
            bool peakOk;

            switch (SelectedMetric)
            {
                case ComparisonMetric.PeakDeviation:
                    peakResult = sortedAbsDiff[sortedAbsDiff.Length - 1];
                    peakOk = peakResult <= MaxPeakDeviation;
                    Log.Info($"Peak (max of masked): {peakResult:G4} {unit}  (limit ≤ {MaxPeakDeviation})");
                    break;

                case ComparisonMetric.Percentile99:
                    int p99Idx = Math.Max(0, (int)Math.Ceiling(maskedCount * 0.99) - 1);
                    peakResult = sortedAbsDiff[p99Idx];
                    peakOk = peakResult <= MaxPeakDeviation;
                    Log.Info($"P99 (masked): {peakResult:G4} {unit}  (limit ≤ {MaxPeakDeviation})");
                    break;

                case ComparisonMetric.OutlierCount:
                    int outliers = diffMasked.Count(d => Math.Abs(d) > MaxPeakDeviation);
                    double outlierPct = (double)outliers / maskedCount * 100.0;
                    peakResult = outlierPct;
                    peakOk = outlierPct <= MaxOutlierPercent;
                    Log.Info($"Outliers (masked): {outliers}/{maskedCount} = {outlierPct:F2}%  (limit ≤ {MaxOutlierPercent}%)");
                    break;

                default:
                    peakResult = sortedAbsDiff[sortedAbsDiff.Length - 1];
                    peakOk = peakResult <= MaxPeakDeviation;
                    break;
            }

            RmsError = rmsError;
            PeakDeviation = peakResult;
            Correlation = corrCoef;

            // Round outputs using XML definition
            int? decimals = cc.NbDecimalAfterPoint;
            if (decimals.HasValue)
            {
                RmsError = Math.Round(RmsError, decimals.Value);
                PeakDeviation = Math.Round(PeakDeviation, decimals.Value);
                Correlation = Math.Round(Correlation, decimals.Value);
            }


            Log.Info(
                $"Metrics (masked) — RMS={RmsError} {unit}  " +
                $"{SelectedMetric}={PeakDeviation}  " +
                $"Correlation={Correlation}");

            // ── 11. Save debug CSV (optional) ──────────────────────────────
            if (SaveDebugCsv)
                SaveDebugFile(goldenTrimmed, dutTrimmed, included, AlignmentShift);

            // ── 12. Validate and publish results ───────────────────────────
            bool rmsOk = rmsError <= MaxRmsError;
            bool corrOk = !EnableCorrelationCheck || corrCoef >= MinCorrelation;

            if (!rmsOk)
                Log.Error($"FAIL RMS: {RmsError} {unit} exceeds limit {MaxRmsError}");
            if (!peakOk)
                Log.Error($"FAIL Peak ({SelectedMetric}): {PeakDeviation} exceeds limit {MaxPeakDeviation}");
            if (EnableCorrelationCheck && !corrOk)
                Log.Error($"FAIL Correlation: {Correlation} below minimum {MinCorrelation}");

            PublishDouble("RMS Error", RmsError, 0, MaxRmsError, unit, rmsOk ? Verdict.Pass : Verdict.Fail);
            PublishDouble("Peak Deviation", PeakDeviation, 0, MaxPeakDeviation, unit, peakOk ? Verdict.Pass : Verdict.Fail);
            PublishDouble("Correlation", Correlation, MinCorrelation, 1.0, "", corrOk ? Verdict.Pass : Verdict.Fail);

            UpgradeVerdict(rmsOk && peakOk && corrOk ? Verdict.Pass : Verdict.Fail);
        }

        #endregion

        #region Golden file loading

        private static double[] LoadGoldenFile(string path, out WaveformPreamble preamble)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".bin"
                ? LoadBinary(path, out preamble)
                : LoadAsciiCsv(path, out preamble);
        }

        private static double[] LoadAsciiCsv(string path, out WaveformPreamble preamble)
        {
            preamble = new WaveformPreamble();
            var voltages = new List<double>();

            foreach (var line in File.ReadLines(path, Encoding.UTF8))
            {
                if (line.StartsWith("# XIncr="))
                {
                    foreach (var token in line.TrimStart('#').Trim()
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
                            case "Points": preamble.Points = (int)val; break;
                        }
                    }
                    continue;
                }

                if (line.StartsWith("#") || line.StartsWith("Time") || line.StartsWith("Index"))
                    continue;

                var parts = line.Split(new[] { ',', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length >= 2 &&
                    double.TryParse(parts[1].Trim(), NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double v))
                    voltages.Add(v);
            }

            return voltages.ToArray();
        }

        private static double[] LoadBinary(string path, out WaveformPreamble preamble)
        {
            preamble = new WaveformPreamble();

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var br = new BinaryReader(fs);

            byte[] magic = br.ReadBytes(4);
            if (Encoding.ASCII.GetString(magic) != "FTSS")
                throw new Exception($"Invalid binary file '{path}' — missing FTSS header.");

            preamble = new WaveformPreamble
            {
                XIncr = br.ReadDouble(),
                YMult = br.ReadDouble(),
                YOff = br.ReadDouble(),
                YZero = br.ReadDouble(),
            };

            br.ReadDouble();
            int count = br.ReadInt32();

            double[] voltages = new double[count];
            for (int i = 0; i < count; i++)
                voltages[i] = br.ReadDouble();

            return voltages;
        }

        #endregion

        #region Signal processing

        private static (double[] normalized, double vpp, double amplitude)
            NormalizeSignal(double[] signal)
        {
            double mean = signal.Average();
            double[] zeroed = signal.Select(s => s - mean).ToArray();
            double min = zeroed.Min();
            double max = zeroed.Max();
            double vpp = max - min;
            double amp = vpp / 2.0;

            if (amp < 1e-12)
                return (zeroed, vpp, amp);

            return (zeroed.Select(s => s / amp).ToArray(), vpp, amp);
        }

        private static int FindBestAlignment(double[] dut, double[] golden, int maxShift)
        {
            int n = Math.Min(dut.Length, golden.Length);
            int halfWin = Math.Min(n / 4, maxShift);
            double best = double.MinValue;
            int bestShift = 0;

            for (int shift = -halfWin; shift <= halfWin; shift++)
            {
                double[] shifted = ShiftArray(dut, shift);
                int len = Math.Min(shifted.Length, golden.Length);
                if (len < 10) continue;

                double c = PearsonCorrelation(
                    shifted.Take(len).ToArray(),
                    golden.Take(len).ToArray());

                if (c > best) { best = c; bestShift = shift; }
            }

            return bestShift;
        }

        private static double[] ShiftArray(double[] src, int shift)
        {
            if (shift == 0) return src;
            int n = src.Length;
            double[] r = new double[n];

            if (shift > 0)
                for (int i = 0; i < n; i++)
                    r[i] = i + shift < n ? src[i + shift] : src[n - 1];
            else
            {
                int abs = -shift;
                for (int i = 0; i < n; i++)
                    r[i] = i - abs >= 0 ? src[i - abs] : src[0];
            }

            return r;
        }

        private static double PearsonCorrelation(double[] x, double[] y)
        {
            double mx = x.Average();
            double my = y.Average();
            double num = x.Zip(y, (xi, yi) => (xi - mx) * (yi - my)).Sum();
            double dx = Math.Sqrt(x.Sum(xi => (xi - mx) * (xi - mx)));
            double dy = Math.Sqrt(y.Sum(yi => (yi - my) * (yi - my)));
            double den = dx * dy;
            return den < 1e-12 ? 0.0 : num / den;
        }

        private static double StandardDeviation(double[] x)
        {
            double mean = x.Average();
            return Math.Sqrt(x.Average(v => (v - mean) * (v - mean)));
        }

        #endregion

        #region Debug export

        private void SaveDebugFile(double[] golden, double[] dut,
            bool[] included, int alignShift)
        {
            try
            {
                string dir = Path.GetDirectoryName(DebugCsvPath) ?? ".";
                Directory.CreateDirectory(dir);

                string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fullPath = Path.Combine(dir, $"WaveformDebug_{ts}.csv");
                var sb = new StringBuilder();

                sb.AppendLine($"# Generated:       {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"# DUT Channel:     {ChannelName}");
                sb.AppendLine($"# Format:          {DutTransferFormat}");
                sb.AppendLine($"# Golden File:     {GoldenFilePath}");
                sb.AppendLine($"# Normalized:      {NormalizeWaveforms}");
                sb.AppendLine($"# Golden DC (V):   {GoldenDcOffset:G6}");
                sb.AppendLine($"# DUT DC (V):      {DutDcOffset:G6}");
                sb.AppendLine($"# Dead Band:       {(int)Math.Round(TransitionDeadBand)} samples");
                sb.AppendLine($"# Align Shift:     {alignShift} samples");
                sb.AppendLine($"# Masked Samples:  {MaskedSampleCount}/{golden.Length}");
                sb.AppendLine($"# Failure Metric:  {SelectedMetric}");
                sb.AppendLine($"# RMS Error:       {RmsError:G6}");
                sb.AppendLine($"# Peak Result:     {PeakDeviation:G6}");
                sb.AppendLine($"# Correlation:     {Correlation:F6}");
                sb.AppendLine("#");
                sb.AppendLine("Index,Golden,DUT,Diff,AbsDiff,Included");

                int n = Math.Min(golden.Length, dut.Length);
                for (int i = 0; i < n; i++)
                {
                    double diff = dut[i] - golden[i];
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1:G8},{2:G8},{3:G8},{4:G8},{5}",
                        i, golden[i], dut[i], diff, Math.Abs(diff),
                        included[i] ? 1 : 0));
                }

                File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
                Log.Info($"Debug CSV saved: {fullPath}");
            }
            catch (Exception ex)
            {
                Log.Warning($"Failed to save debug CSV: {ex.Message}");
            }
        }

        #endregion
    }
}
