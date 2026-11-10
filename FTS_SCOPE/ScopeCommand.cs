using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_SCOPE
{
    [Display("Scope Command", Groups: new[] { "FTS_SCOPE", "Utilities" },
        Description: "Sends a SCPI command to the oscilloscope. Select from the predefined list of the scope (stored as a " +
                     "scope-independent alias in the TapPlan), enter a custom command, or use a parameterized command with " +
                     "value placeholders. An optional query-back validation can verify the instrument accepted the command.")]
    public class ScopeCommand : BaseScopeTestStep
    {
        #region Properties

        [Display("Scope", Group: "Resources", Order: 1,
            Description: "Reference to the Basic Scope instrument to communicate with.")]
        public GenericScope Scope { get; set; }

        private ScopeDefinition GetDef() => ScopeScpiRepository.GetDefinition(Scope?.Model);

        // ── Stored in the TapPlan: scope-independent ALIASES (hidden) ──────
        [Browsable(false)] public string CommandAlias { get; set; } = "";
        [Browsable(false)] public string ParamCommandAlias { get; set; } = "";
        [Browsable(false)] public string QueryAlias { get; set; } = "";

        // ── Fixed command ──────────────────────────────────────────────────

        [Display("Command", Group: "Command", Order: 2.1,
            Description: "Select a predefined command of the selected scope. Only its alias is saved in the TapPlan.")]
        [AvailableValues(nameof(AvailableCommands))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SelectedCommand
        {
            get
            {
                var c = FindCommand(CommandAlias);
                return c != null ? CommandLabel(c) : CommandAlias;
            }
            set => CommandAlias = ToAlias(GetDef()?.Commands, CommandLabel, value);
        }

        [Display("Custom SCPI Command", Group: "Command", Order: 2.2,
            Description: "Raw SCPI sent as-is (NOT portable between scopes). Used only when no predefined command is selected.")]
        [EnabledIf(nameof(NoAliasSelected), true)]
        public string ScpiCommand { get; set; } = "";

        [Display("Actual SCPI", Group: "Command", Order: 2.3,
            Description: "SCPI that will really be sent to the selected scope (read-only).")]
        [Browsable(true)]
        [XmlIgnore]
        public string ActualScpi
        {
            get
            {
                if (Scope == null) return "";
                return ResolveCommand(out string cmd, out string error) ? cmd : error;
            }
        }

        // ── Parameterized command ──────────────────────────────────────────

        [Display("Command w/ Parameter", Group: "Command w/ Parameter", Order: 3.1,
            Description: "Select a parameterized command — value field(s) will appear below.")]
        [AvailableValues(nameof(AvailableParamCommands))]
        [Browsable(true)]
        [XmlIgnore]
        public string SelectedParamCommand
        {
            get
            {
                var c = FindParamCommand(ParamCommandAlias);
                return c != null ? ParamCommandLabel(c) : ParamCommandAlias;
            }
            set => ParamCommandAlias = ToAlias(GetDef()?.CommandsWithParam, ParamCommandLabel, value);
        }

        // Read-only: resolved from the scope definition, never stored in the TapPlan
        [Display("SCPI Template", Group: "Command w/ Parameter", Order: 3.2,
            Description: "SCPI template of the selected scope (read-only). Placeholders are replaced by the values below.")]
        [Browsable(true)]
        [XmlIgnore]
        public string ScpiParamTemplate => FindParamCommand(ParamCommandAlias)?.Scpi ?? "";

        [EnabledIf(nameof(HasParamCommand), true, HideIfDisabled = true)]
        [Display("Parameter Value", Group: "Command w/ Parameter", Order: 3.3,
            Description: "Value substituted into the {Value} or {Value1} placeholder.")]
        public string ParameterValue { get; set; } = "";

        [EnabledIf(nameof(HasTwoParams), true, HideIfDisabled = true)]
        [Display("Parameter Value 2", Group: "Command w/ Parameter", Order: 3.4,
            Description: "Value substituted into the {Value2} placeholder (only for two-parameter commands).")]
        public string ParameterValue2 { get; set; } = "";

        // ── Validation ─────────────────────────────────────────────────────

        [Display("Validate?", Group: "Validation", Order: 4.1,
            Description: "Send a query after the command to verify the instrument accepted it.")]
        public bool Validate { get; set; } = false;

        [EnabledIf(nameof(Validate), true)]
        [Display("Predefined Query", Group: "Validation", Order: 4.2,
            Description: "Select a predefined query of the selected scope. Only its alias is saved in the TapPlan.")]
        [AvailableValues(nameof(AvailableQueries))]
        [Browsable(true)]
        [XmlIgnore]
        public string SelectedQuery
        {
            get
            {
                var q = FindQuery(QueryAlias);
                return q != null ? QueryLabel(q) : QueryAlias;
            }
            set => QueryAlias = ToAlias(GetDef()?.Queries, QueryLabel, value);
        }

        [EnabledIf(nameof(CanEditCustomQuery), true)]
        [Display("Custom Validation Query", Group: "Validation", Order: 4.3,
            Description: "Raw SCPI query (NOT portable between scopes). Used only when no predefined query is selected.")]
        public string ValidationQuery { get; set; } = "";

        [EnabledIf(nameof(Validate), true)]
        [Display("Expected Response", Group: "Validation", Order: 4.4,
            Description: "Expected string returned by the validation query. Step verdict set to Pass or Fail.")]
        public string ExpectedResponse { get; set; } = "";

        #endregion

        #region Available value lists (labels of the selected scope)
        [Browsable(false)]
        public IEnumerable<string> AvailableCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = GetDef()?.Commands;
                if (cmds != null) list.AddRange(cmds.Select(CommandLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableParamCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = GetDef()?.CommandsWithParam;
                if (cmds != null) list.AddRange(cmds.Select(ParamCommandLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableQueries
        {
            get
            {
                var list    = new List<string> { "" };
                var queries = GetDef()?.Queries;
                if (queries != null) list.AddRange(queries.Select(QueryLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)] public bool NoAliasSelected =>
            string.IsNullOrWhiteSpace(CommandAlias) && string.IsNullOrWhiteSpace(ParamCommandAlias);
        [Browsable(false)] public bool CanEditCustomQuery => Validate && string.IsNullOrWhiteSpace(QueryAlias);
        [Browsable(false)] public bool HasParamCommand => !string.IsNullOrWhiteSpace(ScpiParamTemplate);
        [Browsable(false)] public bool HasTwoParams    => HasParamCommand && ScpiParamTemplate.Contains("{Value2}");
        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null) throw new ArgumentNullException("Scope instrument not assigned.");

            // Resolve everything BEFORE sending, so an incompatible TapPlan sends nothing.
            if (!ResolveCommand(out string commandToSend, out string error))
            {
                Log.Error(error);
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            string validationQuery = "";
            if (Validate && !ResolveQuery(out validationQuery, out error))
            {
                Log.Error(error);
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            if (!string.IsNullOrWhiteSpace(commandToSend))
            {
                Log.Info($"Sending: {commandToSend}");
                Scope.ExecuteCommand(commandToSend, expectQuery: false);
            }
            else if (!Validate)
            {
                //Log.Warning("No command specified and Validation is disabled — step skipped.");
                return;
            }

            if (Validate)
            {
                if (string.IsNullOrWhiteSpace(validationQuery))
                {
                    Log.Error("Validation enabled but no Validation Query specified.");
                    UpgradeVerdict(Verdict.Error);
                    return;
                }

                string actual    = (Scope.ExecuteCommand(validationQuery, expectQuery: true) ?? "").Trim();
                double tolerance = ScopeScpiRepository.GetDefinition(Scope.Model)?.CommonCommands.ValidationTolerance ?? 1e-3;
                bool   isMatch   = ScpiHelper.ValuesMatch(ExpectedResponse, actual, tolerance);
                Verdict verdict  = isMatch ? Verdict.Pass : Verdict.Fail;
                UpgradeVerdict(verdict);

                if (isMatch)
                    Log.Info($"VERDICT PASS: '{validationQuery}' returned '{actual}' (Matches: '{ExpectedResponse}')");
                else
                    Log.Error($"VERDICT FAIL: '{validationQuery}' returned '{actual}', expected '{ExpectedResponse}'");

                // Alias in the result file so results are identical whatever the scope
                string resultName = !string.IsNullOrWhiteSpace(ParamCommandAlias) ? ParamCommandAlias
                                  : !string.IsNullOrWhiteSpace(CommandAlias) ? CommandAlias
                                  : string.IsNullOrWhiteSpace(commandToSend) ? "QueryOnly" : commandToSend;
                PublishString(resultName, actual, ExpectedResponse, "ValueCheck", verdict);
            }
            else
            {
                UpgradeVerdict(Verdict.Pass);
            }
        }
        #endregion

        #region Private helpers

        // ── Labels shown in the editor (same format as before) ─────────────
        private static string CommandLabel(ScopeCommandDef c)      => $"{c.Scpi} — {c.Description}";
        private static string ParamCommandLabel(ScopeParamCommand c) => $"{c.Name} — {c.Description}";
        private static string QueryLabel(ScopeQueryDef q)           => $"{q.Scpi} — {q.Description}";

        // "SCPI — Description" was the stored format before aliases existed: keep old TapPlans readable.
        private static string StripLegacy(string key) =>
            key != null && key.Contains(" — ")
                ? key.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : key?.Trim();

        // Alias first, then Name (FindItem), then raw SCPI
        private ScopeCommandDef FindCommand(string key)
        {
            key = StripLegacy(key);
            if (string.IsNullOrEmpty(key)) return null;
            var cmds = GetDef()?.Commands;
            return FindItem(cmds, key) ?? cmds?.FirstOrDefault(c => c.Scpi == key);
        }

        private ScopeParamCommand FindParamCommand(string key)
        {
            key = StripLegacy(key);
            return string.IsNullOrEmpty(key) ? null : FindItem(GetDef()?.CommandsWithParam, key);
        }

        private ScopeQueryDef FindQuery(string key)
        {
            key = StripLegacy(key);
            if (string.IsNullOrEmpty(key)) return null;
            var queries = GetDef()?.Queries;
            return FindItem(queries, key) ?? queries?.FirstOrDefault(q => q.Scpi == key);
        }

        /// <summary>Label picked in the editor -> alias to store. Unknown text is kept as is (treated as an alias).</summary>
        private static string ToAlias<T>(IEnumerable<T> items, Func<T, string> label, string value)
      where T : class, IScopeAliased
        {
            if (string.IsNullOrEmpty(value)) return "";
            var item = items?.FirstOrDefault(i => label(i) == value);
            if (item == null) return value;
            return string.IsNullOrWhiteSpace(item.Alias) ? item.Name : item.Alias;
        }

        // Parameterized alias > fixed alias > custom SCPI
        private bool ResolveCommand(out string command, out string error)
        {
            command = ""; error = null;

            if (!string.IsNullOrWhiteSpace(ParamCommandAlias))
            {
                var pc = FindParamCommand(ParamCommandAlias);
                if (pc == null)
                {
                    error = $"Command alias '{ParamCommandAlias}' is not available on {Scope?.Model}.";
                    return false;
                }
                command = pc.Scpi
                    .Replace("{Value1}", ParameterValue?.Trim()  ?? "")
                    .Replace("{Value2}", ParameterValue2?.Trim() ?? "")
                    .Replace("{Value}",  ParameterValue?.Trim()  ?? "")
                    .Trim();
                return true;
            }

            if (!string.IsNullOrWhiteSpace(CommandAlias))
            {
                var c = FindCommand(CommandAlias);
                if (c == null)
                {
                    error = $"Command alias '{CommandAlias}' is not available on {Scope?.Model}.";
                    return false;
                }
                command = c.Scpi?.Trim() ?? "";
                return true;
            }

            command = ScpiCommand?.Trim() ?? "";
            return true;
        }

        // Query alias > custom query
        private bool ResolveQuery(out string query, out string error)
        {
            query = ValidationQuery?.Trim() ?? ""; error = null;
            if (string.IsNullOrWhiteSpace(QueryAlias)) return true;

            var q = FindQuery(QueryAlias);
            if (q == null)
            {
                error = $"Query alias '{QueryAlias}' is not available on {Scope?.Model}.";
                return false;
            }
            query = q.Scpi?.Trim() ?? "";
            return true;
        }
        #endregion
    }
}
