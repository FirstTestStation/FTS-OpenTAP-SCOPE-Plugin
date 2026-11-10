using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;
using System.Text.RegularExpressions;

namespace FTS_SCOPE
{
    // =========================================================================
    // Enums
    // =========================================================================

    public enum QueryCheckMode
    {
        [Display("String")] String,
        [Display("Regex")] Regex
    }

    public enum StringMatchMode
    {
        [Display("Contains")] Contains,
        [Display("Exact")] Exact,
        [Display("Starts With")] StartsWith,
        [Display("Ends With")] EndsWith
    }

    // =========================================================================
    // Test step
    // =========================================================================

    [Display("Scope Query", Groups: new[] { "FTS_SCOPE", "Utilities" },
        Description:
            "Sends a SCPI query to the oscilloscope and returns the raw response.\n\n" +
            "Two validation modes:\n\n" +
            "  String — simple text comparison:\n" +
            "    Contains / Exact / Starts With / Ends With\n\n" +
            "  Regex  — full .NET regular expression for advanced matching:\n" +
            "    Numeric range : ^(-?\\d+\\.?\\d*)$  with post-parse limit check\n" +
            "    One of        : ^(DC|AC|GND)$\n" +
            "    Any non-empty : \\S+\n" +
            "    Exact value   : ^1\\.0E3$\n\n" +
            "The raw response and its parsed numeric value are both available as outputs.")]
    public class ScopeQuery : BaseScopeTestStep
    {
        // =====================================================================
        // GROUP: Resources
        // =====================================================================

        [Display("Scope", Group: "Resources", Order: 1.0,
            Description: "Reference to the oscilloscope instrument to query.")]
        public GenericScope Scope { get; set; }

        private ScopeDefinition Def => ScopeScpiRepository.GetDefinition(Scope?.Model);

        // =====================================================================
        // GROUP: Command
        // =====================================================================

        [Display("Predefined Query", Group: "Command", Order: 2.1,
            Description:
                "Select a predefined query from the instrument XML definition.\n" +
                "Auto-fills the SCPI Query field.")]
        [AvailableValues(nameof(AvailableQueries))]
        [Browsable(true)]   // still set by plans saved before aliases
        [XmlIgnore]
        public string SelectedQuery
        {
            get
            {
                var item = FindItem(Def?.Queries, _selectedQueryAlias);
                return item != null ? $"{item.Scpi} — {item.Description}" : _selectedQueryAlias;
            }
            set
            {
                _selectedQueryAlias = QueryAliasOf(value);
                SyncQueryFromSelection();
            }
        }
        private string _selectedQueryAlias = "";

        // Saved in the TapPlan: the alias of the predefined query (standard name).
        [Browsable(false)]
        public string SelectedQueryAlias
        {
            get => _selectedQueryAlias;
            set => _selectedQueryAlias = value;
        }

        private string QueryAliasOf(string display)
        {
            if (string.IsNullOrWhiteSpace(display)) return "";
            string scpi = display.Contains(" — ")
                ? display.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : display.Trim();
            var item = Def?.Queries?.FirstOrDefault(q => q.Scpi == scpi);
            return item != null ? item.Alias : display.Trim();
        }

        [Display("SCPI Query", Group: "Command", Order: 2.2,
            Description:
                "The SCPI query string to send.\n" +
                "Auto-filled from the predefined selection, or enter a custom query.")]
        public string ScpiQuery { get; set; } = "";

        // =====================================================================
        // GROUP: Verdict Logic
        // =====================================================================

        [Display("Check Response", Group: "Verdict Logic", Order: 3.0,
            Description: "Enable to validate the response and set the step verdict.")]
        public bool CheckResponse { get; set; } = false;

        [Display("Check Mode", Group: "Verdict Logic", Order: 3.1,
            Description:
                "String — simple text comparison (Contains, Exact, Starts With, Ends With).\n" +
                "Regex  — full .NET regular expression for advanced matching.")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        public QueryCheckMode CheckMode { get; set; } = QueryCheckMode.String;

        // ── String mode ───────────────────────────────────────────────────────

        [Display("Match", Group: "Verdict Logic", Order: 3.2,
            Description:
                "How to compare the response against the expected string:\n" +
                "  Contains   — response contains the expected text (case-insensitive)\n" +
                "  Exact      — response equals the expected text (case-insensitive)\n" +
                "  Starts With — response starts with the expected text (case-insensitive)\n" +
                "  Ends With  — response ends with the expected text (case-insensitive)")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsStringMode), true, HideIfDisabled = true)]
        public StringMatchMode StringMatch { get; set; } = StringMatchMode.Contains;

        [Display("Expected", Group: "Verdict Logic", Order: 3.3,
            Description: "The string to match against the response.")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsStringMode), true, HideIfDisabled = true)]
        public string ExpectedString { get; set; } = "";

        [Display("Units", Group: "Verdict Logic", Order: 3.45,
    Description: "Optional. Units label for the expected value (e.g. V, Hz, s, Ω).\n" +
                 "Used for logging and result reporting only.")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        public string Units { get; set; } = "";


        // ── Regex mode ────────────────────────────────────────────────────────

        [Display("Pattern", Group: "Verdict Logic", Order: 3.4,
            Description:
                "A .NET regular expression. The step passes if the response matches.\n\n" +
                "Examples:\n" +
                "  One of values : ^(DC|AC|GND)$\n" +
                "  Starts with   : ^HBAR\n" +
                "  Ends with     : VOLTS$\n" +
                "  Any number    : ^-?[\\d.E]+$\n" +
                "  Exact text    : ^SAMPLE$\n" +
                "  Non-empty     : \\S+")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRegexMode), true, HideIfDisabled = true)]
        public string RegexPattern { get; set; } = "";

        [Display("Case Sensitive", Group: "Verdict Logic", Order: 3.5,
            Description: "When enabled the regex match is case-sensitive. Default is case-insensitive.")]
        [EnabledIf(nameof(CheckResponse), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsRegexMode), true, HideIfDisabled = true)]
        public bool CaseSensitive { get; set; } = false;

        // =====================================================================
        // GROUP: Output
        // =====================================================================

        [Output]
        [Display("Response", Group: "Output", Order: 4.0,
            Description: "Raw string returned by the oscilloscope.")]
        public string Response { get; private set; } = "";

        [Output]
        [Display("Numeric Value", Group: "Output", Order: 4.1,
            Description:
                "Response parsed as a double.\n" +
                "NaN if the response cannot be parsed as a number.")]
        public double NumericValue { get; private set; } = double.NaN;

        // =====================================================================
        // Visibility helpers
        // =====================================================================

        [Browsable(false)] public bool IsStringMode => CheckMode == QueryCheckMode.String;
        [Browsable(false)] public bool IsRegexMode => CheckMode == QueryCheckMode.Regex;

        // =====================================================================
        // Available queries
        // =====================================================================

        [Browsable(false)]
        public IEnumerable<string> AvailableQueries
        {
            get
            {
                var list = new List<string> { "" };
                var queries = ScopeScpiRepository.GetDefinition(Scope?.Model)?.Queries;
                if (queries != null)
                    list.AddRange(queries.Select(q => $"{q.Scpi} — {q.Description}"));
                return list;
            }
        }

        // =====================================================================
        // Run
        // =====================================================================


        public override void Run()
        {
            if (Scope == null)
                throw new ArgumentNullException(nameof(Scope), "Scope instrument not assigned.");

            // A predefined query is stored as its alias: send this model's SCPI for it (portable between
            // instruments). Clear the predefined selection to send a custom query.
            string scpi = FindItem(Def?.Queries, _selectedQueryAlias)?.Scpi ?? ScpiQuery;

            if (string.IsNullOrWhiteSpace(scpi))
            {
                Log.Warning("No SCPI query specified — step skipped.");
                UpgradeVerdict(Verdict.Pass);
                return;
            }

            // ── Send query ─────────────────────────────────────────────────
            string raw = Scope.ExecuteCommand(scpi, expectQuery: true) ?? "";
            Response = raw.Trim();
            NumericValue = TryParseDouble(Response);

            // Round numeric output using XML definition
            var def = ScopeScpiRepository.GetDefinition(Scope.Model);
            int? decimals = def?.CommonCommands?.NbDecimalAfterPoint;
            if (decimals.HasValue && !double.IsNaN(NumericValue))
                NumericValue = Math.Round(NumericValue, decimals.Value);

            Log.Info($"Query    : {scpi}");
            Log.Info($"Response : '{Response}'");
            if (!double.IsNaN(NumericValue))
            {
                string unitSuffix = string.IsNullOrWhiteSpace(Units)
                    ? ""
                    : $" {Units.Trim()}";
                Log.Info($"Numeric  : {NumericValue}{unitSuffix}");
            }

            if (!CheckResponse)
            {
                UpgradeVerdict(Verdict.Pass);
                return;
            }

            // ── Validate ───────────────────────────────────────────────────
            bool pass;
            string detail;

            switch (CheckMode)
            {
                case QueryCheckMode.String:
                    pass = EvaluateString(Response, StringMatch, ExpectedString, out detail);
                    break;

                case QueryCheckMode.Regex:
                    pass = EvaluateRegex(Response, RegexPattern, CaseSensitive, out detail);
                    break;

                default:
                    pass = false;
                    detail = $"Unknown check mode '{CheckMode}'.";
                    break;
            }

            Verdict v = pass ? Verdict.Pass : Verdict.Fail;
            UpgradeVerdict(v);

            if (pass)
                Log.Info($"PASS — {detail}");
            else
                Log.Error($"FAIL — {detail}");

            string expectedValue = CheckMode == QueryCheckMode.String
                ? ExpectedString
                : RegexPattern;

            // Publie les vraies unités
            PublishString(
                scpi,
                Response,
                expectedValue,
                Units,
                v);

        }

        // =====================================================================
        // Helpers
        // =====================================================================

        private static bool EvaluateString(string response, StringMatchMode mode,
            string expected, out string detail)
        {
            bool pass;
            StringComparison cmp = StringComparison.OrdinalIgnoreCase;

            switch (mode)
            {
                case StringMatchMode.Contains:
                    pass = response.IndexOf(expected, cmp) >= 0;
                    detail = $"Contains '{expected}' → response='{response}'";
                    break;
                case StringMatchMode.Exact:
                    pass = string.Equals(response, expected, cmp);
                    detail = $"Exact '{expected}' → response='{response}'";
                    break;
                case StringMatchMode.StartsWith:
                    pass = response.StartsWith(expected, cmp);
                    detail = $"Starts with '{expected}' → response='{response}'";
                    break;
                case StringMatchMode.EndsWith:
                    pass = response.EndsWith(expected, cmp);
                    detail = $"Ends with '{expected}' → response='{response}'";
                    break;
                default:
                    pass = false;
                    detail = $"Unknown string match mode '{mode}'.";
                    break;
            }

            return pass;
        }

        private static bool EvaluateRegex(string response, string pattern,
            bool caseSensitive, out string detail)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                detail = "Regex pattern is empty — check skipped, treated as fail.";
                return false;
            }

            try
            {
                RegexOptions opts = caseSensitive
                    ? RegexOptions.None
                    : RegexOptions.IgnoreCase;

                bool pass = Regex.IsMatch(response, pattern, opts);
                detail = $"Pattern '{pattern}' {(pass ? "matched" : "did not match")} response '{response}'";
                return pass;
            }
            catch (ArgumentException ex)
            {
                detail = $"Invalid regex pattern '{pattern}': {ex.Message}";
                return false;
            }
        }

        private static double TryParseDouble(string s)
        {
            if (double.TryParse(s, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double v))
                return v;
            return double.NaN;
        }

        private void SyncQueryFromSelection()
        {
            if (string.IsNullOrWhiteSpace(SelectedQuery)) return;
            var def = ScopeScpiRepository.GetDefinition(Scope?.Model);
            if (def?.Queries == null) return;

            string scpi = SelectedQuery.Contains(" — ")
                ? SelectedQuery.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : SelectedQuery.Trim();

            var match = def.Queries.FirstOrDefault(q => q.Scpi == scpi);
            if (match != null)
                ScpiQuery = match.Scpi;
        }
    }
}
