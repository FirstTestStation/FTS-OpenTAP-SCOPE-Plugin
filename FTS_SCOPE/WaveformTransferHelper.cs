using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace FTS_SCOPE
{
    /// <summary>
    /// Transfer format used for all waveform download (scope → PC) and upload (PC → scope) operations.
    /// </summary>
    public enum WaveformTransferFormat
    {
        ASCII,   // DAT:ENC ASCII     — human-readable signed integers, slower, larger
        Binary   // DAT:ENC RIBINARY  — signed 16-bit big-endian, faster, compact
    }

    /// <summary>
    /// Preamble metadata extracted from WFMPRE? response.
    /// </summary>
    public class WaveformPreamble
    {
        public double XIncr  { get; set; } = 1.0;   // seconds per sample
        public double YMult  { get; set; } = 1.0;   // volts per ADC count
        public double YOff   { get; set; } = 0.0;   // ADC offset (counts)
        public double YZero  { get; set; } = 0.0;   // voltage offset (V)
        public int    Points { get; set; } = 0;      // number of points
        public string XUnit  { get; set; } = "s";
        public string YUnit  { get; set; } = "V";
    }

    /// <summary>
    /// Static helper for all waveform transfer operations.
    /// Every SCPI string is sourced from <see cref="ScopeCommonCommands"/> — no hardcoded commands.
    /// Used by ScopeWaveformAnalyze, ScopeFft, ScopeRefWaveform, ScopeWaveformCompare.
    /// </summary>
    public static class WaveformTransferHelper
    {
        // ── Download (scope → PC) ─────────────────────────────────────────

        /// <summary>
        /// Configures encoding on the scope, transfers CURVE? data, and converts to voltage samples.
        /// All SCPI commands come from <paramref name="cc"/>.
        /// </summary>
        public static double[] Download(GenericScope scope, ScopeCommonCommands cc,
                                        string source, WaveformTransferFormat format,
                                        out WaveformPreamble preamble)
        {
            preamble = new WaveformPreamble();

            if (cc == null) throw new ArgumentNullException(nameof(cc));

            // 1. Set data source — channel (DAT:SOU {Ch}) or reference slot (DAT:SOU {Ref})
            string srcCmd = source.StartsWith("REF", StringComparison.OrdinalIgnoreCase)
                ? cc.RefSourceCommand?.Replace("{Ref}", source)
                : cc.WaveformSourceCommand?.Replace("{Ch}", source);

            if (string.IsNullOrEmpty(srcCmd))
                throw new InvalidOperationException(
                    $"No source command defined in XML for source '{source}'.");

            scope.ExecuteCommand(srcCmd, expectQuery: false);

            // 2. Set encoding — all from XML
            ApplyEncoding(scope, cc, format);

            // 3. Set transfer window — start/stop from XML
            if (!string.IsNullOrEmpty(cc.WaveformStartCommand))
                scope.ExecuteCommand(cc.WaveformStartCommand, expectQuery: false);
            if (!string.IsNullOrEmpty(cc.WaveformStopCommand))
                scope.ExecuteCommand(cc.WaveformStopCommand, expectQuery: false);

            // 4. Read preamble — query from XML
            if (!string.IsNullOrEmpty(cc.WaveformPreambleQuery))
            {
                string pre = scope.ExecuteCommand(cc.WaveformPreambleQuery, expectQuery: true) ?? "";
                preamble = ParsePreamble(pre);
            }

            // 5. Transfer curve — query from XML
            if (string.IsNullOrEmpty(cc.WaveformDataQuery))
                throw new InvalidOperationException("WaveformDataQuery not defined in XML.");

            string raw = scope.ExecuteCommand(cc.WaveformDataQuery, expectQuery: true) ?? "";

            return format == WaveformTransferFormat.ASCII
                ? ParseAscii(raw, preamble)
                : ParseBinary(raw, preamble);
        }

        // ── Upload (PC → scope) ───────────────────────────────────────────

        /// <summary>
        /// Uploads voltage samples into scope reference memory.
        /// Converts voltages to ADC counts, then sends using the upload command from XML.
        /// All SCPI commands come from <paramref name="cc"/>.
        /// </summary>
        public static void Upload(GenericScope scope, ScopeCommonCommands cc,
                                  string refSlot, double[] voltages,
                                  WaveformTransferFormat format, WaveformPreamble preamble)
        {
            if (cc == null)      throw new ArgumentNullException(nameof(cc));
            if (voltages == null || voltages.Length == 0)
                throw new ArgumentException("Voltage array is empty.");

            // 1. Set destination — from XML
            string destCmd = cc.WaveformDestCommand?.Replace("{Ref}", refSlot);
            if (string.IsNullOrEmpty(destCmd))
                throw new InvalidOperationException("WaveformDestCommand not defined in XML.");

            scope.ExecuteCommand(destCmd, expectQuery: false);

            // 2. Set encoding — from XML
            ApplyEncoding(scope, cc, format);

            // 3. Set upload window — from XML ({Count} replaced with actual sample count)
            if (!string.IsNullOrEmpty(cc.WaveformStartUploadCommand))
                scope.ExecuteCommand(cc.WaveformStartUploadCommand, expectQuery: false);

            if (!string.IsNullOrEmpty(cc.WaveformStopUploadCommand))
                scope.ExecuteCommand(
                    cc.WaveformStopUploadCommand.Replace("{Count}",
                        voltages.Length.ToString(CultureInfo.InvariantCulture)),
                    expectQuery: false);

            // 4. Convert voltages → ADC counts
            double yMult = preamble.YMult > 1e-15 ? preamble.YMult : 1.0;
            short[] adcCounts = voltages
                .Select(v => (short)Math.Max(-32768, Math.Min(32767,
                    Math.Round((v - preamble.YZero) / yMult + preamble.YOff))))
                .ToArray();

            // 5. Send curve — command from XML
            if (format == WaveformTransferFormat.ASCII)
                UploadAscii(scope, cc, adcCounts);
            else
                UploadBinary(scope, cc, adcCounts);
        }

        // ── Encoding helper ───────────────────────────────────────────────

        private static void ApplyEncoding(GenericScope scope, ScopeCommonCommands cc,
                                           WaveformTransferFormat format)
        {
            if (format == WaveformTransferFormat.ASCII)
            {
                if (!string.IsNullOrEmpty(cc.WaveformAsciiEncodingCommand))
                    scope.ExecuteCommand(cc.WaveformAsciiEncodingCommand, expectQuery: false);
                if (!string.IsNullOrEmpty(cc.WaveformAsciiWidthCommand))
                    scope.ExecuteCommand(cc.WaveformAsciiWidthCommand, expectQuery: false);
            }
            else
            {
                if (!string.IsNullOrEmpty(cc.WaveformBinaryEncodingCommand))
                    scope.ExecuteCommand(cc.WaveformBinaryEncodingCommand, expectQuery: false);
                if (!string.IsNullOrEmpty(cc.WaveformBinaryWidthCommand))
                    scope.ExecuteCommand(cc.WaveformBinaryWidthCommand, expectQuery: false);
            }
        }

        // ── ASCII upload/parse ────────────────────────────────────────────

        /// <summary>
        /// Sends ADC counts as ASCII using WaveformUploadAsciiCommand from XML.
        /// The {Data} placeholder is replaced with the comma-separated values.
        /// </summary>
        private static void UploadAscii(GenericScope scope, ScopeCommonCommands cc, short[] adcCounts)
        {
            if (string.IsNullOrEmpty(cc.WaveformUploadAsciiCommand))
                throw new InvalidOperationException("WaveformUploadAsciiCommand not defined in XML.");

            string data    = string.Join(",", adcCounts.Select(v => v.ToString(CultureInfo.InvariantCulture)));
            string payload = cc.WaveformUploadAsciiCommand.Replace("{Data}", data);
            scope.ExecuteCommand(payload, expectQuery: false);
        }

        private static double[] ParseAscii(string raw, WaveformPreamble p)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<double>();
            return raw.Split(',')
                      .Select(t => t.Trim())
                      .Where(t => !string.IsNullOrEmpty(t))
                      .Select(t => double.TryParse(t, NumberStyles.Any,
                                   CultureInfo.InvariantCulture, out double adc)
                                   ? AdcToVoltage(adc, p) : double.NaN)
                      .Where(v => !double.IsNaN(v))
                      .ToArray();
        }

        // ── Binary upload/parse ───────────────────────────────────────────

        /// <summary>
        /// Sends ADC counts as IEEE 488.2 definite-length binary block.
        /// Uses WaveformUploadBinaryCommand from XML as the command prefix (e.g. "CURV").
        /// Block format: CURV #&lt;N&gt;&lt;digits&gt;&lt;data bytes&gt;
        /// </summary>
        private static void UploadBinary(GenericScope scope, ScopeCommonCommands cc, short[] adcCounts)
        {
            if (string.IsNullOrEmpty(cc.WaveformUploadBinaryCommand))
                throw new InvalidOperationException("WaveformUploadBinaryCommand not defined in XML.");

            // Build data bytes — big-endian signed 16-bit (RIBINARY)
            byte[] dataBytes = new byte[adcCounts.Length * 2];
            for (int i = 0; i < adcCounts.Length; i++)
            {
                dataBytes[i * 2]     = (byte)((adcCounts[i] >> 8) & 0xFF);
                dataBytes[i * 2 + 1] = (byte)(adcCounts[i]        & 0xFF);
            }

            // Build IEEE 488.2 block header: #<N><length digits>
            string lengthStr   = dataBytes.Length.ToString(CultureInfo.InvariantCulture);
            string blockHeader = $"#{lengthStr.Length}{lengthStr}";

            // Full payload: "<command> " + "#NNN..." + <binary data>
            string prefix      = cc.WaveformUploadBinaryCommand.TrimEnd() + " ";
            byte[] prefixBytes = Encoding.ASCII.GetBytes(prefix + blockHeader);
            byte[] payload     = prefixBytes.Concat(dataBytes).ToArray();

            scope.SendRawBytes(payload);
        }

        /// <summary>
        /// Parses IEEE 488.2 binary block response from CURVE? and converts to voltages.
        /// Falls back to ASCII parse if no binary block header is found.
        /// </summary>
        private static double[] ParseBinary(string raw, WaveformPreamble p)
        {
            if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<double>();

            int hashIdx = raw.IndexOf('#');
            if (hashIdx < 0)
                return ParseAscii(raw, p); // fallback

            try
            {
                int nDigits   = int.Parse(raw[hashIdx + 1].ToString(CultureInfo.InvariantCulture));
                int byteCount = int.Parse(raw.Substring(hashIdx + 2, nDigits),
                                          CultureInfo.InvariantCulture);
                byte[] rawBytes = Encoding.Latin1
                    .GetBytes(raw.Substring(hashIdx + 2 + nDigits, byteCount));

                int samples = rawBytes.Length / 2;
                double[] result = new double[samples];
                for (int i = 0; i < samples; i++)
                {
                    short adc = (short)((rawBytes[i * 2] << 8) | rawBytes[i * 2 + 1]);
                    result[i] = AdcToVoltage(adc, p);
                }
                return result;
            }
            catch
            {
                return ParseAscii(raw, p); // fallback on malformed block
            }
        }

        // ── Preamble parser ───────────────────────────────────────────────

        /// <summary>
        /// Parses the WFMPRE? semicolon-separated key:value response.
        /// Example fields: XINCR, YMULT, YOFF, YZERO, NR_PT, XUNIT, YUNIT.
        /// </summary>
        public static WaveformPreamble ParsePreamble(string raw)
        {
            var p = new WaveformPreamble();
            if (string.IsNullOrWhiteSpace(raw)) return p;

            int semiDbg = raw.IndexOf(';');
            string firstDbg = (semiDbg >= 0 ? raw.Substring(0, semiDbg) : raw).Trim();
            System.Diagnostics.Debug.WriteLine($"[ParsePreamble] firstToken='{firstDbg}'  isKV={IsKeyValueFormat(raw)}  raw='{raw}'");

            var field = raw.Split(';');
            for (int i = 0; i < field.Length; i++)
                System.Diagnostics.Debug.WriteLine($"  field[{i:D2}] = '{field[i]}'");

            // ── Detect format ─────────────────────────────────────────────────────
            // KEY:VALUE format looks like "XINCR:2.0E-6;YMULT:4.0E-1;..."
            // — every token before the first ';' must be "KEY:VALUE" with a known key.
            // Positional format (TBS1052B) starts with a plain integer (BYT_NR = "1").
            // Using raw.Contains(':') alone is unreliable because the WFID field (field 6)
            // contains ':' inside a quoted string like "Ch1, DC coupling, 2.0E0 V/div, ...".
            bool isKeyValue = IsKeyValueFormat(raw);

            if (isKeyValue)
            {
                foreach (var token in raw.Split(';'))
                {
                    var kv = token.Split(new[] { ':' }, 2);
                    if (kv.Length != 2) continue;
                    string key = kv[0].Trim().ToUpperInvariant();
                    string val = kv[1].Trim().Trim('"');
                    ApplyPreambleField(p, key, val);
                }
                return p;
            }

            // ── Positional format — TBS1052B / most Tektronix scopes ─────────────
            // WFMPRE? response field layout (0-based index after Split(';')):
            //   0  BYT_NR   1  BIT_NR   2  ENC      3  BN_FMT   4  BYT_OR
            //   5  NR_PT    6  WFID     7  PT_FMT   8  XINCR    9  PT_OFF
            //  10  XZERO   11  XUNIT   12  YMULT   13  YZERO   14  YOFF
            //  15  YUNIT
            var fields = raw.Split(';');

            TrySetDouble(fields, 8, v => p.XIncr = v);   // XINCR
            TrySetDouble(fields, 12, v => p.YMult = v);   // YMULT
            TrySetDouble(fields, 13, v => p.YZero = v);   // YZERO
            TrySetDouble(fields, 14, v => p.YOff = v);   // YOFF
            TrySetInt(fields, 5, v => p.Points = v);   // NR_PT
            TrySetString(fields, 11, v => p.XUnit = v);   // XUNIT
            TrySetString(fields, 15, v => p.YUnit = v);   // YUNIT

            return p;
        }

        /// <summary>
        /// Returns true only if the response is genuinely KEY:VALUE formatted.
        /// Tests the first token only — positional responses always start with
        /// a plain integer (BYT_NR), never with a known preamble key.
        /// </summary>
        private static bool IsKeyValueFormat(string raw)
        {
            // Take the first semicolon-delimited token only
            int semi = raw.IndexOf(';');
            string first = (semi >= 0 ? raw.Substring(0, semi) : raw).Trim();

            // Must contain exactly one ':' and the left side must be a known preamble key
            int colon = first.IndexOf(':');
            if (colon <= 0) return false;

            string key = first.Substring(0, colon).Trim().ToUpperInvariant();
            return key == "XINCR" || key == "YMULT" || key == "YOFF" ||
                   key == "YZERO" || key == "NR_PT" || key == "BYT_NR" ||
                   key == "BIT_NR" || key == "ENC" || key == "BN_FMT" ||
                   key == "BYT_OR" || key == "XUNIT" || key == "YUNIT";
        }

        // ── Shared field applier (used by KEY:VALUE path) ─────────────────────────
        private static void ApplyPreambleField(WaveformPreamble p, string key, string val)
        {
            switch (key)
            {
                case "XINCR":
                    if (double.TryParse(val, NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double xi)) p.XIncr = xi;
                    break;
                case "YMULT":
                    if (double.TryParse(val, NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double ym)) p.YMult = ym;
                    break;
                case "YOFF":
                    if (double.TryParse(val, NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double yo)) p.YOff = yo;
                    break;
                case "YZERO":
                    if (double.TryParse(val, NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double yz)) p.YZero = yz;
                    break;
                case "NR_PT":
                    if (int.TryParse(val, out int pts)) p.Points = pts;
                    break;
                case "XUNIT": p.XUnit = val; break;
                case "YUNIT": p.YUnit = val; break;
            }
        }

        // ── Positional field helpers ──────────────────────────────────────────────
        private static void TrySetDouble(string[] fields, int index, Action<double> setter)
        {
            if (index >= fields.Length) return;
            if (double.TryParse(fields[index].Trim().Trim('"'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out double v))
                setter(v);
        }

        private static void TrySetInt(string[] fields, int index, Action<int> setter)
        {
            if (index >= fields.Length) return;
            if (int.TryParse(fields[index].Trim().Trim('"'), out int v))
                setter(v);
        }

        private static void TrySetString(string[] fields, int index, Action<string> setter)
        {
            if (index >= fields.Length) return;
            string v = fields[index].Trim().Trim('"');
            if (!string.IsNullOrEmpty(v)) setter(v);
        }

        // ── ADC ↔ Voltage conversion ──────────────────────────────────────

        /// <summary>Converts raw ADC count to voltage: V = (adc − yOff) × yMult + yZero</summary>
        public static double AdcToVoltage(double adc, WaveformPreamble p) =>
            (adc - p.YOff) * p.YMult + p.YZero;
    }
}
