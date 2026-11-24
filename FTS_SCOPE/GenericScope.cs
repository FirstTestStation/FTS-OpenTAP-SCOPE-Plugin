using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;

namespace FTS_SCOPE
{
    [Display("Basic Scope", Group: "FTS_SCOPE",
        Description: "Driver to communicate with a SCPI-based Oscilloscope.")]
    public class GenericScope : ScpiInstrument
    {
        #region Private fields
        private bool _UseOpcSync;
        #endregion

        #region Active state (shared with test steps)
        [Browsable(false)] public string ActiveChannel { get; set; } = "CH1";
        [Browsable(false)] public double ActiveTimebase { get; set; } = 1e-3;
        [Browsable(false)] public double ActiveVoltScale { get; set; } = 1.0;
        #endregion

        #region Properties

        [Display("Scope Model", Group: "Setup", Order: 1,
            Description: "The exact model name (e.g., 'TBS1052B') used to look up command definitions in the XML repository.")]
        [AvailableValues(nameof(AvailableModelNames))]
        public string Model
        {
            get => _model;
            set { _model = value; OnPropertyChanged(nameof(Model)); }
        }
        private string _model;

        [Browsable(false)]
        public IEnumerable<string> AvailableModelNames => ScopeScpiRepository.GetModels();

        [Display("Send Remote on Open", Group: "Connection", Order: 1.1,
            Description: "Puts the instrument into remote control state when the connection opens.")]
        public bool SendRemoteOnOpen { get; set; } = true;

        [Display("Send Local on Close", Group: "Connection", Order: 1.2,
            Description: "Returns the instrument to local (front panel) control when the connection closes.")]
        public bool SendLocalOnClose { get; set; } = true;

        #endregion

        #region Constructor
        public GenericScope()
        {
            Name = "Scope";
            InitializeRepository();
        }
        #endregion

        #region Repository initialization
        private void InitializeRepository()
        {
            try
            {
                string pluginDir = Path.GetDirectoryName(typeof(GenericScope).Assembly.Location);
                string folderPath = Path.Combine(pluginDir ?? AppDomain.CurrentDomain.BaseDirectory, "ScopeModels");

                if (!Directory.Exists(folderPath))
                {
                    Log.Warning($"ScopeModels folder not found: {folderPath}. Creating directory.");
                    Directory.CreateDirectory(folderPath);
                    return;
                }

                ScopeScpiRepository.Initialize(folderPath);
            }
            catch (Exception ex)
            {
                Log.Error("Failed to initialize Scope Repository: " + ex.Message);
            }
        }
        #endregion

        #region Open / Close
        public override void Open()
        {
            base.Open();

            var definition = ScopeScpiRepository.GetDefinition(Model);
            if (definition == null)
                throw new Exception($"Model '{Model}' not found in ScopeModels folder.");

            var comm = definition.CommSettings;
            _UseOpcSync = comm?.UseOpcSync ?? false;

            if (SendRemoteOnOpen)
            {
                var cmd = definition.CommonCommands.RemoteCommand;
                if (!string.IsNullOrEmpty(cmd))
                {
                    Log.Info("Setting Scope to Remote mode.");
                    ExecuteCommand(cmd, expectQuery: false);
                }
            }

            // Diagnostic: shows which commands are sent without *OPC? (empty list = NoOpc attribute not read from the XML).
            Log.Debug("[Open] NoOpc commands for '{0}': {1}", Model,
                definition.NoOpcCommands.Any() ? string.Join(" | ", definition.NoOpcCommands) : "(none)");

            Log.Info($"[Open] Scope '{Model}' ready.");
        }

        public override void Close()
        {
            if (SendLocalOnClose)
            {
                var cmd = ScopeScpiRepository.GetDefinition(Model)?.CommonCommands.LocalCommand;
                if (!string.IsNullOrEmpty(cmd))
                {
                    Log.Info("Setting Scope to Local mode.");
                    ExecuteCommand(cmd, expectQuery: false);
                }
            }
            base.Close();
        }
        #endregion

        #region Execution helpers

        /// <summary>
        /// Sends a command and queries back to validate the instrument accepted it.
        /// Uses tolerance from XML for numeric comparisons.
        /// </summary>
        public bool ScpiCommandValidated(string setCommand, string validateQuery, string expectedValue)
        {
            if (string.IsNullOrEmpty(setCommand)) return true;

            ExecuteCommand(setCommand, expectQuery: false);

            if (string.IsNullOrEmpty(validateQuery)) return true;

            TapThread.Sleep(200);
            string actual = ExecuteCommand(validateQuery, expectQuery: true);

            double tolerance = ScopeScpiRepository.GetDefinition(Model)
                                   ?.CommonCommands.ValidationTolerance ?? 1e-3;

            bool match = ScpiHelper.ValuesMatch(expectedValue, actual, tolerance);
            if (!match)
            {
                Log.Error("Validation Failed — Cmd: {0} | Expected: {1} | Got: {2}",
                          setCommand, expectedValue, actual);
                return false;
            }

            Log.Info("Validation Passed for {0}", setCommand);
            return true;
        }

        public string ExecuteCommand(string command, bool expectQuery = false)
        {
            string response = null;
            if (expectQuery)
            {
                response = ScpiQuery(command).Trim();
            }
            else
            {
                if (_UseOpcSync && !IsNoOpcCommand(command))
                {
                    try
                    {
                        ScpiCommand(command, false);
                        Thread.Sleep(10);
                        string opcResponse = ScpiQuery("*OPC?").Trim();

                        if (opcResponse != "1")
                            Log.Warning("OPC Sync failed for command '{0}'. Received: '{1}'", command, opcResponse);
                    }
                    catch (TimeoutException)
                    {
                        Log.Error("Timeout waiting for *OPC? on command '{0}'.", command);
                        throw;
                    }
                }
                else
                {
                    ScpiCommand(command, false);
                    if (IsNoOpcCommand(command))
                        Log.Debug("NoOpc command sent bare (no *OPC?): '{0}'", command);
                }
            }
            return response;
        }




        public void ExecuteCommandWithoutSync(string command)
        {
            if (string.IsNullOrWhiteSpace(command))
            {
                Log.Warning("ExecuteCommandWithoutSync called with null or empty command — skipped.");
                return;
            }

            try
            {
                ScpiCommand(command, false);
            }
            catch (TimeoutException)
            {
                Log.Error("Timeout sending command '{0}' (no OPC sync).", command);
                throw;
            }
            catch (Exception ex)
            {
                Log.Error("Error sending command '{0}': {1}", command, ex.Message);
                throw;
            }
        }

        public void WaitForIdle()
        {
            try
            {
                string result = ExecuteCommand("*OPC?", expectQuery: true);
                if (result?.Trim() != "1")
                    Log.Warning("Scope did not return '1' for *OPC? — status uncertain.");
            }
            catch (Exception ex)
            {
                Log.Error($"WaitForIdle failed: {ex.Message}");
            }
        }

        public void SendRawBytes(byte[] data)
        {
            try
            {
                var io = ((IScpiInstrument)this).IO;

                int bytesWritten = 0;
                // Parameter 1: The data segment
                // Parameter 2: The number of bytes to write (data.Length)
                // Parameter 3: A reference to an integer to receive the actual count written
                io.Write(new ArraySegment<byte>(data), data.Length, ref bytesWritten);

                if (bytesWritten != data.Length)
                {
                    // Log warning: Not all data was pushed to the buffer
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Raw IO Write failed.", ex);
            }
        }

        private bool IsNoOpcCommand(string scpi)
        {
            var definition = ScopeScpiRepository.GetDefinition(Model);
            if (definition == null) return false;

            string sent = scpi.TrimStart();

            return definition.NoOpcCommands.Any(noOpc =>
            {
                if (string.IsNullOrWhiteSpace(noOpc)) return false;

                // The XML lists the command TEMPLATE ("ACQ:STATE {Mode}", "ACQ:STOPA {Value}"), while the command
                // actually sent has the placeholder replaced ("ACQ:STATE ON"). Compare only the fixed part
                // before the first placeholder, otherwise a template never matches what was sent.
                string template = noOpc.Trim();
                int brace = template.IndexOf('{');
                string prefix = (brace >= 0 ? template.Substring(0, brace) : template).Trim();
                if (prefix.Length == 0) return false;

                return sent.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            });
        }

        #endregion
    }
}
