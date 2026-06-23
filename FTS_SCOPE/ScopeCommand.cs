using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_SCOPE
{
    [Display("Scope Command", Groups: new[] { "FTS_SCOPE", "Utilities" },
        Description: "Sends a SCPI command to the oscilloscope. Select from a predefined list, " +
                     "enter a custom command, or use a parameterized command with value placeholders. " +
                     "An optional query-back validation can verify the instrument accepted the command.")]
    public class ScopeCommand : BaseScopeTestStep
    {
        #region Properties

        [Display("Scope", Group: "Resources", Order: 1,
            Description: "Reference to the Basic Scope instrument to communicate with.")]
        public GenericScope Scope { get; set; }

        // ── Fixed command ──────────────────────────────────────────────────

        [Display("Command", Group: "Command", Order: 2.1,
            Description: "Select a predefined command from the instrument XML definition.")]
        [AvailableValues(nameof(AvailableCommands))]
        public string SelectedCommand
        {
            get => _selectedCommand;
            set { _selectedCommand = value; SyncScpiFromSelection(); }
        }
        private string _selectedCommand = "";

        [Display("SCPI Command", Group: "Command", Order: 2.2,
            Description: "The SCPI command to send. Auto-filled from predefined selection, or enter a custom command.")]
        public string ScpiCommand { get; set; } = "";

        // ── Parameterized command ──────────────────────────────────────────

        [Display("Command w/ Parameter", Group: "Command w/ Parameter", Order: 3.1,
            Description: "Select a parameterized command — value field(s) will appear below.")]
        [AvailableValues(nameof(AvailableParamCommands))]
        public string SelectedParamCommand
        {
            get => _selectedParamCommand;
            set { _selectedParamCommand = value; SyncParamCommandFromSelection(); }
        }
        private string _selectedParamCommand = "";

        [Display("SCPI Template", Group: "Command w/ Parameter", Order: 3.2,
            Description: "SCPI template auto-filled from selection. Placeholders replaced by the values below.")]
        public string ScpiParamTemplate { get; set; } = "";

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
            Description: "Select a predefined query from the instrument XML definition.")]
        [AvailableValues(nameof(AvailableQueries))]
        public string SelectedQuery
        {
            get => _selectedQuery;
            set { _selectedQuery = value; SyncQueryFromSelection(); }
        }
        private string _selectedQuery = "";

        [EnabledIf(nameof(Validate), true)]
        [Display("Validation Query", Group: "Validation", Order: 4.3,
            Description: "SCPI query to verify state. Auto-filled from predefined selection, or enter a custom query.")]
        public string ValidationQuery { get; set; } = "";

        [EnabledIf(nameof(Validate), true)]
        [Display("Expected Response", Group: "Validation", Order: 4.4,
            Description: "Expected string returned by the validation query. Step verdict set to Pass or Fail.")]
        public string ExpectedResponse { get; set; } = "";

        #endregion

        #region Available value lists
        [Browsable(false)]
        public IEnumerable<string> AvailableCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = ScopeScpiRepository.GetDefinition(Scope?.Model)?.Commands;
                if (cmds != null)
                    list.AddRange(cmds.Select(c => $"{c.Scpi} — {c.Description}"));
                return list;
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableParamCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = ScopeScpiRepository.GetDefinition(Scope?.Model)?.CommandsWithParam;
                if (cmds != null)
                    list.AddRange(cmds.Select(c => $"{c.Name} — {c.Description}"));
                return list;
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableQueries
        {
            get
            {
                var list    = new List<string> { "" };
                var queries = ScopeScpiRepository.GetDefinition(Scope?.Model)?.Queries;
                if (queries != null)
                    list.AddRange(queries.Select(q => $"{q.Scpi} — {q.Description}"));
                return list;
            }
        }

        [Browsable(false)] public bool HasParamCommand => !string.IsNullOrWhiteSpace(ScpiParamTemplate);
        [Browsable(false)] public bool HasTwoParams    => HasParamCommand && ScpiParamTemplate.Contains("{Value2}");
        #endregion

        #region Run

        public override void Run()
        {
            if (Scope == null) throw new ArgumentNullException("Scope instrument not assigned.");

            string commandToSend = ResolveCommand();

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
                if (string.IsNullOrWhiteSpace(ValidationQuery))
                {
                    Log.Error("Validation enabled but no Validation Query specified.");
                    UpgradeVerdict(Verdict.Error);
                    return;
                }

                string actual    = (Scope.ExecuteCommand(ValidationQuery, expectQuery: true) ?? "").Trim();
                double tolerance = ScopeScpiRepository.GetDefinition(Scope.Model)?.CommonCommands.ValidationTolerance ?? 1e-3;
                bool   isMatch   = ScpiHelper.ValuesMatch(ExpectedResponse, actual, tolerance);
                Verdict verdict  = isMatch ? Verdict.Pass : Verdict.Fail;
                UpgradeVerdict(verdict);

                if (isMatch)
                    Log.Info($"VERDICT PASS: '{ValidationQuery}' returned '{actual}' (Matches: '{ExpectedResponse}')");
                else
                    Log.Error($"VERDICT FAIL: '{ValidationQuery}' returned '{actual}', expected '{ExpectedResponse}'");

                PublishString(commandToSend ?? "QueryOnly", actual, ExpectedResponse, "ValueCheck", verdict);
            }
            else
            {
                UpgradeVerdict(Verdict.Pass);
            }
        }
        #endregion

        #region Private helpers
        private string ResolveCommand()
        {
            if (!string.IsNullOrWhiteSpace(ScpiParamTemplate))
                return ScpiParamTemplate
                    .Replace("{Value1}", ParameterValue?.Trim()  ?? "")
                    .Replace("{Value2}", ParameterValue2?.Trim() ?? "")
                    .Replace("{Value}",  ParameterValue?.Trim()  ?? "");

            return ScpiCommand?.Trim() ?? "";
        }

        private void SyncScpiFromSelection()
        {
            if (string.IsNullOrWhiteSpace(SelectedCommand)) return;
            var def = ScopeScpiRepository.GetDefinition(Scope?.Model);
            if (def?.Commands == null) return;
            string scpi  = SplitLabel(SelectedCommand);
            var    match = def.Commands.FirstOrDefault(c => c.Scpi == scpi);
            if (match != null) ScpiCommand = match.Scpi;
        }

        private void SyncParamCommandFromSelection()
        {
            if (string.IsNullOrWhiteSpace(SelectedParamCommand)) { ScpiParamTemplate = ""; return; }
            var def = ScopeScpiRepository.GetDefinition(Scope?.Model);
            if (def?.CommandsWithParam == null) return;
            string name  = SplitLabel(SelectedParamCommand);
            var    match = def.CommandsWithParam.FirstOrDefault(c => c.Name == name);
            if (match != null) ScpiParamTemplate = match.Scpi;
        }

        private void SyncQueryFromSelection()
        {
            if (string.IsNullOrWhiteSpace(SelectedQuery)) return;
            var def = ScopeScpiRepository.GetDefinition(Scope?.Model);
            if (def?.Queries == null) return;
            string scpi  = SplitLabel(SelectedQuery);
            var    match = def.Queries.FirstOrDefault(q => q.Scpi == scpi);
            if (match != null) ValidationQuery = match.Scpi;
        }

        private static string SplitLabel(string label) =>
            label.Contains(" — ")
                ? label.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : label.Trim();
        #endregion
    }
}
