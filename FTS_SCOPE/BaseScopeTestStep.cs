using OpenTap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FTS_SCOPE
{
    public abstract class BaseScopeTestStep : TestStep
    {
        // ══════════════════════════════════════════════════════════════════════
        // RESULT PUBLISHING
        // ══════════════════════════════════════════════════════════════════════


        private string GetMeta(string key)
        {
            var p = PlanRun?.Parameters.FirstOrDefault(x => x.Name == key);
            return p?.Value?.ToString() ?? "";
        }

        private void PublishResult(string param, IConvertible value, IConvertible low, IConvertible high,
                                   string unit, Verdict verdict)
        {
                
            var columns = new List<string>();
            var values = new List<IConvertible>();

            AddMeta("SerialNumber", columns, values);
            AddMeta("ProductName", columns, values);
            AddMeta("ProductNumber", columns, values);
            AddMeta("FixtureName", columns, values);
            AddMeta("FixtureNumber", columns, values);
            AddMeta("FixtureSerial", columns, values);
            AddMeta("ID", columns, values);

            columns.AddRange(new[] { "StepName", "Parameter", "Value", "LowerLimit", "UpperLimit", "Units", "Status" });

            values.AddRange(new IConvertible[]
             {
               Name,
               param,
                value,
                low,
                high,
               unit ?? "",
                verdict.ToString()
            });

            Results.Publish("TestResults", columns, values.ToArray());
        }

       

        private void AddMeta(string key, List<string> columns, List<IConvertible> values)
        {
            string v = GetMeta(key);
            if (string.IsNullOrEmpty(v)) return;
            columns.Add(key);
            values.Add(v);
        }

        protected void PublishDouble(string param, double value, double low, double high,
                                     string unit, Verdict verdict)
        {
            Log.Info($"[{Name}] {param} = {value} ({unit}) | Limits [{low}, {high}] | {verdict}");
            PublishResult(param, value, low, high, unit, verdict);
        }

        protected void PublishString(string param, string actual, string expected,
                                     string unit, Verdict verdict)
        {
            Log.Info($"[{Name}] {param} = '{actual}' | Expected '{expected}' | {verdict}");
            PublishResult(param, actual, expected, "", unit, verdict);
        }

        // ══════════════════════════════════════════════════════════════════════
        // SHARED SCOPE EXECUTION HELPERS
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Applies horizontal timebase scale. Returns false if verification fails.
        /// Updates scope.ActiveTimebase on success.
        /// </summary>
        protected bool ApplyTimebaseScale(
            GenericScope scope,
            ScopeDefinition def,
            string divisionName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TimebaseScaleCommand)) return true;

            var division = def.TimebaseDivisions
                .FirstOrDefault(d => d.Name == divisionName)
                ?? throw new Exception($"Timebase division '{divisionName}' not found.");

            string cmd = cc.TimebaseScaleCommand.Replace("{Value}", division.ScpiValue);
            bool ok = scope.ScpiCommandValidated(cmd, cc.TimebaseScaleQuery, division.ScpiValue);

            if (ok && double.TryParse(division.ScpiValue,
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double scaleVal))
                scope.ActiveTimebase = scaleVal;

            Log.Info($"Timebase Scale → {divisionName}  (verified: {ok})");
            if (!ok) Log.Warning("Timebase Scale verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies horizontal position offset. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTimebasePosition(
            GenericScope scope,
            ScopeDefinition def,
            double positionSeconds)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TimebasePositionCommand)) return true;

            string val = positionSeconds.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            string cmd = cc.TimebasePositionCommand.Replace("{Value}", val);
            bool ok = scope.ScpiCommandValidated(cmd, cc.TimebasePositionQuery, val);

            Log.Info($"Horiz Position → {val} s  (verified: {ok})");
            if (!ok) Log.Warning("Horiz Position verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies vertical scale for a channel. Returns false if verification fails.
        /// Updates scope.ActiveVoltScale on success.
        /// </summary>
        protected bool ApplyVerticalScale(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string divisionName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.VerticalScaleCommand)) return true;

            var division = def.VoltageDivisions
                .FirstOrDefault(d => d.Name == divisionName)
                ?? throw new Exception($"Voltage division '{divisionName}' not found.");

            string cmd = cc.VerticalScaleCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", division.ScpiValue);

            string qry = cc.VerticalScaleQuery?.Replace("{Ch}", ch.ScpiValue);
            bool ok = scope.ScpiCommandValidated(cmd, qry, division.ScpiValue);

            if (ok && double.TryParse(division.ScpiValue,
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double voltVal))
                scope.ActiveVoltScale = voltVal;

            Log.Info($"Vert Scale [{ch.Name}] → {divisionName}  (verified: {ok})");
            if (!ok) Log.Warning("Vert Scale verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies vertical position for a channel. Returns false if verification fails.
        /// </summary>
        protected bool ApplyVerticalPosition(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            double positionDiv)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.VerticalPositionCommand)) return true;

            string val = positionDiv.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            string cmd = cc.VerticalPositionCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", val);

            string qry = cc.VerticalPositionQuery?.Replace("{Ch}", ch.ScpiValue);
            bool ok = scope.ScpiCommandValidated(cmd, qry, val);

            Log.Info($"Vert Position [{ch.Name}] → {val} div  (verified: {ok})");
            if (!ok) Log.Warning("Vert Position verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies coupling mode for a channel. Returns false if verification fails.
        /// </summary>
        protected bool ApplyCoupling(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string couplingName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.CouplingCommand)) return true;

            var mode = def.CouplingModes
                .FirstOrDefault(m => m.Name == couplingName)
                ?? throw new Exception($"Coupling mode '{couplingName}' not found.");

            string cmd = cc.CouplingCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", mode.ScpiValue);

            string qry = cc.CouplingQuery?.Replace("{Ch}", ch.ScpiValue);
            bool ok = scope.ScpiCommandValidated(cmd, qry, mode.ScpiValue);

            Log.Info($"Coupling [{ch.Name}] → {couplingName}  (verified: {ok})");
            if (!ok) Log.Warning("Coupling verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies probe attenuation for a channel. Returns false if verification fails.
        /// </summary>
        protected bool ApplyProbeAttenuation(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string attenuationName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelProbeCommand)) return true;

            var item = ScopeScpiRepository.GetProbeAttenuation(scope.Model)
                .FirstOrDefault(a => a.Name == attenuationName)
                ?? throw new Exception($"Probe attenuation '{attenuationName}' not found.");

            string cmd = cc.ChannelProbeCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", item.ScpiValue);

            string qry = cc.ChannelProbeQuery?.Replace("{Ch}", ch.ScpiValue);
            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(cmd, qry, queryValue);

            Log.Info($"Probe Attenuation [{ch.Name}] → {attenuationName}  (verified: {ok})");
            if (!ok) Log.Warning("Probe Attenuation verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies bandwidth limit for a channel. Returns false if verification fails.
        /// </summary>
        protected bool ApplyBandwidth(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string bandwidthName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelBandwidthCommand)) return true;

            var item = ScopeScpiRepository.GetChannelBandwidthStates(scope.Model)
                .FirstOrDefault(i => i.Name == bandwidthName)
                ?? throw new Exception($"Bandwidth state '{bandwidthName}' not found.");

            string cmd = cc.ChannelBandwidthCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", item.ScpiValue);

            string qry = cc.ChannelBandwidthQuery?.Replace("{Ch}", ch.ScpiValue);
            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(cmd, qry, queryValue);

            Log.Info($"Bandwidth [{ch.Name}] → {bandwidthName}  (verified: {ok})");
            if (!ok) Log.Warning("Bandwidth verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies channel invert state. Returns false if verification fails.
        /// </summary>
        protected bool ApplyChannelInvert(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string invertName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelInvertCommand)) return true;

            var item = ScopeScpiRepository.GetChannelInvertStates(scope.Model)
                .FirstOrDefault(i => i.Name == invertName)
                ?? throw new Exception($"Invert state '{invertName}' not found.");

            string cmd = cc.ChannelInvertCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", item.ScpiValue);

            string qry = cc.ChannelInvertQuery?.Replace("{Ch}", ch.ScpiValue);
            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(cmd, qry, queryValue);

            Log.Info($"Invert [{ch.Name}] → {invertName}  (verified: {ok})");
            if (!ok) Log.Warning("Invert verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies channel display state (ON/OFF). Returns false if verification fails.
        /// </summary>
        protected bool ApplyChannelState(
            GenericScope scope,
            ScopeDefinition def,
            ScopeChannel ch,
            string stateName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.ChannelDisplayCommand)) return true;

            var item = ScopeScpiRepository.GetChannelStates(scope.Model)
                .FirstOrDefault(i => i.Name == stateName)
                ?? throw new Exception($"Channel state '{stateName}' not found.");

            string cmd = cc.ChannelDisplayCommand
                .Replace("{Ch}", ch.ScpiValue)
                .Replace("{Value}", item.ScpiValue);

            string qry = cc.ChannelDisplayQuery?.Replace("{Ch}", ch.ScpiValue);
            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(cmd, qry, queryValue);

            Log.Info($"Channel State [{ch.Name}] → {stateName}  (verified: {ok})");
            if (!ok) Log.Warning("Channel State verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger type. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerType(
            GenericScope scope,
            ScopeDefinition def,
            string triggerTypeName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerTypeCommand)) return true;

            var item = ScopeScpiRepository.GetTriggerTypes(scope.Model)
                .FirstOrDefault(i => i.Name == triggerTypeName)
                ?? throw new Exception($"Trigger type '{triggerTypeName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerTypeCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerTypeQuery,
                queryValue);

            Log.Info($"Trigger Type → {triggerTypeName}  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Type verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger source. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerSource(
            GenericScope scope,
            ScopeDefinition def,
            string triggerSourceName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerSourceCommand)) return true;

            var item = ScopeScpiRepository.GetTriggerSources(scope.Model)
                .FirstOrDefault(i => i.Name == triggerSourceName)
                ?? throw new Exception($"Trigger source '{triggerSourceName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerSourceCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerSourceQuery,
                queryValue);

            Log.Info($"Trigger Source → {triggerSourceName}  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Source verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger level in volts. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerLevel(
            GenericScope scope,
            ScopeDefinition def,
            double levelVolts)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerLevelCommand)) return true;

            string val = levelVolts.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            bool ok = scope.ScpiCommandValidated(
                cc.TriggerLevelCommand.Replace("{Value}", val),
                cc.TriggerLevelQuery,
                val);

            Log.Info($"Trigger Level → {val} V  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Level verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger slope. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerSlope(
            GenericScope scope,
            ScopeDefinition def,
            string triggerSlopeName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerSlopeCommand)) return true;

            var item = ScopeScpiRepository.GetTriggerSlopes(scope.Model)
                .FirstOrDefault(i => i.Name == triggerSlopeName)
                ?? throw new Exception($"Trigger slope '{triggerSlopeName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerSlopeCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerSlopeQuery,
                queryValue);

            Log.Info($"Trigger Slope → {triggerSlopeName}  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Slope verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger mode. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerMode(
            GenericScope scope,
            ScopeDefinition def,
            string triggerModeName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerModeCommand)) return true;

            var item = ScopeScpiRepository.GetTriggerModes(scope.Model)
                .FirstOrDefault(i => i.Name == triggerModeName)
                ?? throw new Exception($"Trigger mode '{triggerModeName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerModeCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerModeQuery,
                queryValue);

            Log.Info($"Trigger Mode → {triggerModeName}  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Mode verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger coupling (Edge or Pulse). Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerCoupling(
            GenericScope scope,
            ScopeDefinition def,
            string couplingName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerCouplingCommand)) return true;

            var item = def.TriggerCouplings
                .FirstOrDefault(c => c.Name == couplingName)
                ?? throw new Exception($"Trigger coupling '{couplingName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerCouplingCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerCouplingQuery,
                queryValue);

            Log.Info($"Trigger Coupling → {couplingName}  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Coupling verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies trigger holdoff in seconds. Returns false if verification fails.
        /// </summary>
        protected bool ApplyTriggerHoldoff(
            GenericScope scope,
            ScopeDefinition def,
            double holdoffSeconds)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerHoldoffCommand)) return true;

            string val = holdoffSeconds.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            bool ok = scope.ScpiCommandValidated(
                cc.TriggerHoldoffCommand.Replace("{Value}", val),
                cc.TriggerHoldoffQuery,
                val);

            Log.Info($"Trigger Holdoff → {val} s  (verified: {ok})");
            if (!ok) Log.Warning("Trigger Holdoff verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies pulse trigger polarity. Returns false if verification fails.
        /// </summary>
        protected bool ApplyPulsePolarity(
            GenericScope scope,
            ScopeDefinition def,
            string polarityName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerPulsePolarityCommand)) return true;

            var item = def.PulseTriggerPolarities
                .FirstOrDefault(p => p.Name == polarityName)
                ?? throw new Exception($"Pulse polarity '{polarityName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerPulsePolarityCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerPulsePolarityQuery,
                queryValue);

            Log.Info($"Pulse Polarity → {polarityName}  (verified: {ok})");
            if (!ok) Log.Warning("Pulse Polarity verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies pulse trigger when condition. Returns false if verification fails.
        /// </summary>
        protected bool ApplyPulseWhen(
            GenericScope scope,
            ScopeDefinition def,
            string whenName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerPulseWhenCommand)) return true;

            var item = def.PulseTriggerWhens
                .FirstOrDefault(w => w.Name == whenName);

            if (item == null)
            {
                Log.Warning($"Pulse when '{whenName}' not found — skipped.");
                return true;
            }

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerPulseWhenCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerPulseWhenQuery,
                queryValue);

            Log.Info($"Pulse When → {whenName}  (verified: {ok})");
            if (!ok) Log.Warning("Pulse When verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies pulse trigger width in seconds. Returns false if verification fails.
        /// </summary>
        protected bool ApplyPulseWidth(
            GenericScope scope,
            ScopeDefinition def,
            double widthSeconds)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerPulseWidthCommand)) return true;

            string val = widthSeconds.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            bool ok = scope.ScpiCommandValidated(
                cc.TriggerPulseWidthCommand.Replace("{Value}", val),
                cc.TriggerPulseWidthQuery,
                val);

            Log.Info($"Pulse Width → {val} s  (verified: {ok})");
            if (!ok) Log.Warning("Pulse Width verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies video trigger standard. Returns false if verification fails.
        /// </summary>
        protected bool ApplyVideoStandard(
            GenericScope scope,
            ScopeDefinition def,
            string standardName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerVideoStandardCommand)) return true;

            var item = def.VideoStandards
                .FirstOrDefault(s => s.Name == standardName)
                ?? throw new Exception($"Video standard '{standardName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerVideoStandardCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerVideoStandardQuery,
                queryValue);

            Log.Info($"Video Standard → {standardName}  (verified: {ok})");
            if (!ok) Log.Warning("Video Standard verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies video trigger polarity. Returns false if verification fails.
        /// </summary>
        protected bool ApplyVideoPolarity(
            GenericScope scope,
            ScopeDefinition def,
            string polarityName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerVideoPolarityCommand)) return true;

            var item = def.VideoTriggerPolarities
                .FirstOrDefault(p => p.Name == polarityName)
                ?? throw new Exception($"Video polarity '{polarityName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerVideoPolarityCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerVideoPolarityQuery,
                queryValue);

            Log.Info($"Video Polarity → {polarityName}  (verified: {ok})");
            if (!ok) Log.Warning("Video Polarity verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies video trigger sync. Returns false if verification fails.
        /// </summary>
        protected bool ApplyVideoSync(
            GenericScope scope,
            ScopeDefinition def,
            string syncName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerVideoSyncCommand)) return true;

            var item = def.VideoTriggerSyncs
                .FirstOrDefault(s => s.Name == syncName)
                ?? throw new Exception($"Video sync '{syncName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.TriggerVideoSyncCommand.Replace("{Value}", item.ScpiValue),
                cc.TriggerVideoSyncQuery,
                queryValue);

            Log.Info($"Video Sync → {syncName}  (verified: {ok})");
            if (!ok) Log.Warning("Video Sync verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies video trigger line number (only when Sync = Line Num).
        /// Returns false if verification fails.
        /// </summary>
        protected bool ApplyVideoLineNumber(
            GenericScope scope,
            ScopeDefinition def,
            int lineNumber)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.TriggerVideoLineCommand)) return true;

            string val = lineNumber.ToString(
                System.Globalization.CultureInfo.InvariantCulture);

            bool ok = scope.ScpiCommandValidated(
                cc.TriggerVideoLineCommand.Replace("{Value}", val),
                cc.TriggerVideoLineQuery,
                val);

            Log.Info($"Video Line Number → {val}  (verified: {ok})");
            if (!ok) Log.Warning("Video Line Number verification failed.");
            return ok;
        }
    

    /// <summary>
/// Applies Math display state (On/Off). Returns false if verification fails.
/// </summary>
protected bool ApplyMathDisplay(
    GenericScope scope,
    ScopeDefinition def,
    string displayStateName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.MathDisplayCommand)) return true;

            var item = def.MathDisplayStates
                .FirstOrDefault(d => d.Name == displayStateName)
                ?? throw new Exception($"Math display state '{displayStateName}' not found.");

            string queryValue = !string.IsNullOrEmpty(item.QueryValue) ? item.QueryValue : item.ScpiValue;
            bool ok = scope.ScpiCommandValidated(
                cc.MathDisplayCommand.Replace("{Value}", item.ScpiValue),
                cc.MathDisplayQuery,
                queryValue);

            Log.Info($"Math Display → {displayStateName}  (verified: {ok})");
            if (!ok) Log.Warning("Math Display verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies Math arithmetic operation. Returns false if verification fails.
        /// </summary>
        protected bool ApplyMathDefine(
            GenericScope scope,
            ScopeDefinition def,
            string definitionName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.MathDefineCommand)) return true;

            var item = def.MathDefinitions
                .FirstOrDefault(d => d.Name == definitionName)
                ?? throw new Exception($"Math definition '{definitionName}' not found.");

            bool ok = scope.ScpiCommandValidated(
                cc.MathDefineCommand.Replace("{Value}", $"\"{item.ScpiValue}\""),
                cc.MathDefineQuery,
                item.ScpiValue);

            Log.Info($"Math Define → {definitionName}  (verified: {ok})");
            if (!ok) Log.Warning("Math Define verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies Math vertical scale. Returns false if verification fails.
        /// Updates scope.ActiveVoltScale on success.
        /// </summary>
        protected bool ApplyMathVerticalScale(
            GenericScope scope,
            ScopeDefinition def,
            string divisionName)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.MathVerticalScaleCommand)) return true;

            var division = def.MathDivisions
                .FirstOrDefault(d => d.Name == divisionName)
                ?? throw new Exception($"Math division '{divisionName}' not found.");

            bool ok = scope.ScpiCommandValidated(
                cc.MathVerticalScaleCommand.Replace("{Value}", division.ScpiValue),
                cc.MathVerticalScaleQuery,
                division.ScpiValue);

            if (ok && double.TryParse(division.ScpiValue,
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double scaleVal))
                scope.ActiveVoltScale = scaleVal;

            Log.Info($"Math Vert Scale → {divisionName}  (verified: {ok})");
            if (!ok) Log.Warning("Math Vert Scale verification failed.");
            return ok;
        }

        /// <summary>
        /// Applies Math vertical position in divisions. Returns false if verification fails.
        /// </summary>
        protected bool ApplyMathVerticalPosition(
            GenericScope scope,
            ScopeDefinition def,
            double positionDiv)
        {
            var cc = def.CommonCommands;
            if (string.IsNullOrEmpty(cc.MathVerticalPositionCommand)) return true;

            string val = positionDiv.ToString("G",
                System.Globalization.CultureInfo.InvariantCulture);

            bool ok = scope.ScpiCommandValidated(
                cc.MathVerticalPositionCommand.Replace("{Value}", val),
                cc.MathVerticalPositionQuery,
                val);

            Log.Info($"Math Vert Position → {val} div  (verified: {ok})");
            if (!ok) Log.Warning("Math Vert Position verification failed.");
            return ok;
        }
    }
}

