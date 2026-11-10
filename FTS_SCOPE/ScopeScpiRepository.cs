using OpenTap;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.Intrinsics.Arm;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FTS_SCOPE
{
    public static class ScopeScpiRepository
    {
        private static readonly Dictionary<string, ScopeDefinition> _cache =
            new Dictionary<string, ScopeDefinition>(StringComparer.OrdinalIgnoreCase);

        // ── Initialization ────────────────────────────────────────────────────

        public static void Initialize(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;

            _cache.Clear();
            foreach (var file in Directory.GetFiles(folderPath, "*.xml"))
            {
                try
                {
                    foreach (var node in XDocument.Load(file).Descendants("Scope"))
                    {
                        var def = ParseScopeNode(node);
                        if (def != null && !string.IsNullOrEmpty(def.Model))
                            _cache[def.Model] = def;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ScopeRepo] Failed to load {file}: {ex.Message}");
                }
            }
        }

        // ── Public accessors ──────────────────────────────────────────────────


        public static IEnumerable<string> GetModels() => _cache.Keys;

        public static ScopeDefinition GetDefinition(string model) =>
            string.IsNullOrEmpty(model) ? null :
            _cache.TryGetValue(model, out var d) ? d : null;

        public static IEnumerable<ScopeChannel> GetChannels(string model) =>
            GetDefinition(model)?.Channels ?? Enumerable.Empty<ScopeChannel>();

        public static IEnumerable<ScopeRefMemory> GetRefMemories(string model) =>
            GetDefinition(model)?.RefMemories ?? Enumerable.Empty<ScopeRefMemory>();

        public static IEnumerable<ScopeXmlItem> GetTriggerSources(string model) =>
            GetDefinition(model)?.TriggerSources ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetTriggerSlopes(string model) =>
            GetDefinition(model)?.TriggerSlopes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetTriggerModes(string model) =>
            GetDefinition(model)?.TriggerModes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetTriggerCouplings(string model) =>
    GetDefinition(model)?.TriggerCouplings ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetCouplingModes(string model) =>
            GetDefinition(model)?.CouplingModes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetMeasureParameters(string model) =>
            GetDefinition(model)?.MeasureParameters ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetTriggerTypes(string model) =>
    GetDefinition(model)?.TriggerTypes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetPulseTriggerPolarities(string model) =>
            GetDefinition(model)?.PulseTriggerPolarities ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetPulseTriggerWhens(string model) =>
            GetDefinition(model)?.PulseTriggerWhens ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetVideoTriggerSyncs(string model) =>
            GetDefinition(model)?.VideoTriggerSyncs ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetVideoTriggerPolarities(string model) =>
            GetDefinition(model)?.VideoTriggerPolarities ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetVideoStandards(string model) =>
            GetDefinition(model)?.VideoStandards ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetMathDefinitions(string model) =>
    GetDefinition(model)?.MathDefinitions ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetMathDisplayStates(string model) =>
GetDefinition(model)?.MathDisplayStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetRefDisplayStates(string model) =>
GetDefinition(model)?.RefDisplayStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetFftDisplayStates(string model) =>
GetDefinition(model)?.FftDisplayStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetFftWindows(string model) =>
            GetDefinition(model)?.FftWindows ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetFftVerticalUnits(string model) =>
            GetDefinition(model)?.FftVerticalUnits ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetZoomFactor(string model) =>
        GetDefinition(model)?.ZoomFactor ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetZoomMode(string model) =>
GetDefinition(model)?.ZoomMode ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetZoomState(string model) =>
GetDefinition(model)?.ZoomState ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetFftZoomFactors(string model) =>
    GetDefinition(model)?.FftZoomFactors ?? Enumerable.Empty<ScopeXmlItem>();

           public static IEnumerable<ScopeXmlItem> GetFftSourceWfm(string model) => 
            GetDefinition(model)?.FftSourceWfm ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetCursorFunctions(string model) =>
    GetDefinition(model)?.CursorFunctions ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetCursorSources(string model) =>
            GetDefinition(model)?.CursorSources ?? Enumerable.Empty<ScopeXmlItem>();
        public static IEnumerable<ScopeXmlItem> GetVBarUnits(string model) =>   
            GetDefinition(model)?.VBarUnits ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetAverageNumber(string model) =>
GetDefinition(model)?.AverageNumber ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetAcquireModes(string model) =>
GetDefinition(model)?.AcquireModes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetAcquireStates(string model) =>
GetDefinition(model)?.AcquireStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetAcquireStopAfterModes(string model) =>
GetDefinition(model)?.AcquireStopAfterModes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetDisplayTypes(string model) =>
            GetDefinition(model)?.DisplayTypes ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetDisplayPersists(string model) =>
            GetDefinition(model)?.DisplayPersists ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetDisplayFormats(string model) =>
            GetDefinition(model)?.DisplayFormats ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetChannelInvertStates(string model) =>
    GetDefinition(model)?.ChannelInvertStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetChannelBandwidthStates(string model) =>
GetDefinition(model)?.ChannelBandwidthStates  ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetProbeAttenuation(string model) =>
GetDefinition(model)?.ProbeAttenuation ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetLimitChannels(string model) =>
GetDefinition(model)?.LimitChannels ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetChannelStates(string model) =>
    GetDefinition(model)?.ChannelStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetCounterChannels(string model) =>
  GetDefinition(model)?.CounterChannels ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetCounterStates(string model) =>
GetDefinition(model)?.CounterStates ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetSelectSources(string model) =>
GetDefinition(model)?.SelectSources ?? Enumerable.Empty<ScopeXmlItem>();

        public static IEnumerable<ScopeXmlItem> GetTrendPlotChannels(string model) =>
            GetDefinition(model)?.TrendPlotChannels ?? Enumerable.Empty<ScopeXmlItem>();
        public static IEnumerable<ScopeXmlItem> GetTrendPlotSources(string model) =>
            GetDefinition(model)?.TrendPlotSources ?? Enumerable.Empty<ScopeXmlItem>();
        public static IEnumerable<ScopeXmlItem> GetTrendPlotTypes(string model) =>
            GetDefinition(model)?.TrendPlotTypes ?? Enumerable.Empty<ScopeXmlItem>();
        public static IEnumerable<ScopeXmlItem> GetTrendPlotStates(string model) =>
            GetDefinition(model)?.TrendPlotStates ?? Enumerable.Empty<ScopeXmlItem>();


  

        // ── XML Parser ────────────────────────────────────────────────────────

        private static ScopeDefinition ParseScopeNode(XElement node)
        {
            var def = new ScopeDefinition
            {
                Model = node.Attribute("Model")?.Value
            };

            // Communication settings
            var comm = node.Element("CommunicationSettings");
            if (comm != null)
            {
                def.CommSettings.SuccessPrompt = comm.Element("SuccessPrompt")?.Value;
                def.CommSettings.CommandErrorPrompt = comm.Element("CommandErrorPrompt")?.Value;
                def.CommSettings.ExecutionErrorPrompt = comm.Element("ExecutionErrorPrompt")?.Value;
                def.CommSettings.UseOpcSync = bool.TryParse(comm.Element("UseOpcSync")?.Value, out bool opc) && opc;
            }

            // Common commands
            var cc = node.Element("CommonCommands");
            if (cc != null)
            {
                def.CommonCommands.RemoteCommand = cc.Element("RemoteCommand")?.Value;
                def.CommonCommands.LocalCommand = cc.Element("LocalCommand")?.Value;
                def.CommonCommands.WaitCommand = cc.Element("WaitCommand")?.Value;

                def.CommonCommands.ValidationTolerance =
                    double.TryParse(cc.Element("ValidationTolerance")?.Value,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out double tol) ? tol : 1e-3;

                def.CommonCommands.NbDecimalAfterPoint = int.TryParse(
                     cc.Element("NbDecimalAfterPoint")?.Value,
                     out int decimals) ? decimals : (int?)null;

                // Channel display
                def.CommonCommands.ChannelDisplayCommand = cc.Element("ChannelDisplayCommand")?.Value;
                def.CommonCommands.ChannelDisplayQuery = cc.Element("ChannelDisplayQuery")?.Value;

                // Vertical
                def.CommonCommands.VerticalScaleCommand = cc.Element("VerticalScaleCommand")?.Value;
                def.CommonCommands.VerticalScaleQuery = cc.Element("VerticalScaleQuery")?.Value;
                def.CommonCommands.VerticalPositionCommand = cc.Element("VerticalPositionCommand")?.Value;
                def.CommonCommands.VerticalPositionQuery = cc.Element("VerticalPositionQuery")?.Value;
                def.CommonCommands.CouplingCommand = cc.Element("CouplingCommand")?.Value;
                def.CommonCommands.CouplingQuery = cc.Element("CouplingQuery")?.Value;
                def.CommonCommands.ChannelInvertCommand = cc.Element("ChannelInvertCommand")?.Value;
                def.CommonCommands.ChannelInvertQuery = cc.Element("ChannelInvertQuery")?.Value;
                def.CommonCommands.ChannelBandwidthCommand = cc.Element("ChannelBandwidthCommand")?.Value;
                def.CommonCommands.ChannelBandwidthQuery = cc.Element("ChannelBandwidthQuery")?.Value;
                def.CommonCommands.ChannelProbeCommand = cc.Element("ChannelProbeCommand")?.Value;
                def.CommonCommands.ChannelProbeQuery = cc.Element("ChannelProbeQuery")?.Value;


                // Horizontal
                def.CommonCommands.TimebaseScaleCommand = cc.Element("TimebaseScaleCommand")?.Value;
                def.CommonCommands.TimebaseScaleQuery = cc.Element("TimebaseScaleQuery")?.Value;
                def.CommonCommands.TimebasePositionCommand = cc.Element("TimebasePositionCommand")?.Value;
                def.CommonCommands.TimebasePositionQuery = cc.Element("TimebasePositionQuery")?.Value;

                // Trigger
                def.CommonCommands.TriggerSourceCommand = cc.Element("TriggerSourceCommand")?.Value;
                def.CommonCommands.TriggerSourceQuery = cc.Element("TriggerSourceQuery")?.Value;
                def.CommonCommands.TriggerSlopeCommand = cc.Element("TriggerSlopeCommand")?.Value;
                def.CommonCommands.TriggerSlopeQuery = cc.Element("TriggerSlopeQuery")?.Value;
                def.CommonCommands.TriggerLevelCommand = cc.Element("TriggerLevelCommand")?.Value;
                def.CommonCommands.TriggerLevelQuery = cc.Element("TriggerLevelQuery")?.Value;
                def.CommonCommands.TriggerModeCommand = cc.Element("TriggerModeCommand")?.Value;
                def.CommonCommands.TriggerModeQuery = cc.Element("TriggerModeQuery")?.Value;
                def.CommonCommands.TriggerCouplingCommand = cc.Element("TriggerCouplingCommand")?.Value;
                def.CommonCommands.TriggerCouplingQuery = cc.Element("TriggerCouplingQuery")?.Value;
                def.CommonCommands.TriggerHoldoffCommand = cc.Element("TriggerHoldoffCommand")?.Value;
                def.CommonCommands.TriggerHoldoffQuery = cc.Element("TriggerHoldoffQuery")?.Value;

                // Trigger Type
                def.CommonCommands.TriggerTypeCommand = cc.Element("TriggerTypeCommand")?.Value;
                def.CommonCommands.TriggerTypeQuery = cc.Element("TriggerTypeQuery")?.Value;

                // Pulse Width Trigger
                def.CommonCommands.TriggerPulseSourceCommand = cc.Element("TriggerPulseSourceCommand")?.Value;
                def.CommonCommands.TriggerPulseSourceQuery = cc.Element("TriggerPulseSourceQuery")?.Value;
                def.CommonCommands.TriggerPulsePolarityCommand = cc.Element("TriggerPulsePolarityCommand")?.Value;
                def.CommonCommands.TriggerPulsePolarityQuery = cc.Element("TriggerPulsePolarityQuery")?.Value;
                def.CommonCommands.TriggerPulseWhenCommand = cc.Element("TriggerPulseWhenCommand")?.Value;
                def.CommonCommands.TriggerPulseWhenQuery = cc.Element("TriggerPulseWhenQuery")?.Value;
                def.CommonCommands.TriggerPulseWidthCommand = cc.Element("TriggerPulseWidthCommand")?.Value;
                def.CommonCommands.TriggerPulseWidthQuery = cc.Element("TriggerPulseWidthQuery")?.Value;
                def.CommonCommands.TriggerPulseLevelCommand = cc.Element("TriggerPulseLevelCommand")?.Value;
                def.CommonCommands.TriggerPulseLevelQuery = cc.Element("TriggerPulseLevelQuery")?.Value;

                // Video Trigger
                def.CommonCommands.TriggerVideoSourceCommand = cc.Element("TriggerVideoSourceCommand")?.Value;
                def.CommonCommands.TriggerVideoSourceQuery = cc.Element("TriggerVideoSourceQuery")?.Value;
                def.CommonCommands.TriggerVideoSyncCommand = cc.Element("TriggerVideoSyncCommand")?.Value;
                def.CommonCommands.TriggerVideoSyncQuery = cc.Element("TriggerVideoSyncQuery")?.Value;
                def.CommonCommands.TriggerVideoPolarityCommand = cc.Element("TriggerVideoPolarityCommand")?.Value;
                def.CommonCommands.TriggerVideoPolarityQuery = cc.Element("TriggerVideoPolarityQuery")?.Value;
                def.CommonCommands.TriggerVideoLineCommand = cc.Element("TriggerVideoLineCommand")?.Value;
                def.CommonCommands.TriggerVideoLineQuery = cc.Element("TriggerVideoLineQuery")?.Value;
                def.CommonCommands.TriggerVideoStandardCommand = cc.Element("TriggerVideoStandardCommand")?.Value;
                def.CommonCommands.TriggerVideoStandardQuery = cc.Element("TriggerVideoStandardQuery")?.Value;


                // Acquire
                def.CommonCommands.AcquireStateCommand = cc.Element("AcquireStateCommand")?.Value;
                def.CommonCommands.AcquireStateQuery = cc.Element("AcquireStateQuery")?.Value;
                def.CommonCommands.AcquireStopAfterCommand = cc.Element("AcquireStopAfterCommand")?.Value;
                def.CommonCommands.AcquireStopAfterQuery = cc.Element("AcquireStopAfterQuery")?.Value;
                def.CommonCommands.AcquireModeCommand = cc.Element("AcquireModeCommand")?.Value;
                def.CommonCommands.AcquireModeQuery = cc.Element("AcquireModeQuery")?.Value;
                def.CommonCommands.AcquireNumAvgCommand = cc.Element("AcquireNumAvgCommand")?.Value;
                def.CommonCommands.AcquireNumAvgQuery = cc.Element("AcquireNumAvgQuery")?.Value;


                // Measurement
                def.CommonCommands.MeasureSourceCommand = cc.Element("MeasureSourceCommand")?.Value;
                def.CommonCommands.MeasureTypeCommand = cc.Element("MeasureTypeCommand")?.Value;
                def.CommonCommands.MeasureValueQuery = cc.Element("MeasureValueQuery")?.Value;
                def.CommonCommands.MeasureUnitsQuery = cc.Element("MeasureUnitsQuery")?.Value;

                // Waveform Transfer
                def.CommonCommands.WaveformSourceCommand = cc.Element("WaveformSourceCommand")?.Value;
                def.CommonCommands.WaveformSourceQuery = cc.Element("WaveformSourceQuery")?.Value;
                def.CommonCommands.WaveformStartCommand = cc.Element("WaveformStartCommand")?.Value;
                def.CommonCommands.WaveformStopCommand = cc.Element("WaveformStopCommand")?.Value;
                def.CommonCommands.WaveformStartUploadCommand = cc.Element("WaveformStartUploadCommand")?.Value;
                def.CommonCommands.WaveformStopUploadCommand = cc.Element("WaveformStopUploadCommand")?.Value;

                def.CommonCommands.WaveformPreambleQuery = cc.Element("WaveformPreambleQuery")?.Value;
                def.CommonCommands.WaveformDataQuery = cc.Element("WaveformDataQuery")?.Value;
                def.CommonCommands.WaveformUploadAsciiCommand = cc.Element("WaveformUploadAsciiCommand")?.Value;
                def.CommonCommands.WaveformUploadBinaryCommand = cc.Element("WaveformUploadBinaryCommand")?.Value;

                def.CommonCommands.WaveformDestCommand = cc.Element("WaveformDestCommand")?.Value;
                def.CommonCommands.WaveformAsciiEncodingCommand = cc.Element("WaveformAsciiEncodingCommand")?.Value;
                def.CommonCommands.WaveformAsciiWidthCommand = cc.Element("WaveformAsciiWidthCommand")?.Value;
                def.CommonCommands.WaveformBinaryEncodingCommand = cc.Element("WaveformBinaryEncodingCommand")?.Value;
                def.CommonCommands.WaveformBinaryWidthCommand = cc.Element("WaveformBinaryWidthCommand")?.Value;

                // Math (Arithmetic)
                def.CommonCommands.MathDisplayCommand = cc.Element("MathDisplayCommand")?.Value;
                def.CommonCommands.MathDisplayQuery = cc.Element("MathDisplayQuery")?.Value;
                def.CommonCommands.MathDefineCommand = cc.Element("MathDefineCommand")?.Value;
                def.CommonCommands.MathDefineQuery = cc.Element("MathDefineQuery")?.Value;
                def.CommonCommands.MathVerticalScaleCommand = cc.Element("MathVerticalScaleCommand")?.Value;
                def.CommonCommands.MathVerticalScaleQuery = cc.Element("MathVerticalScaleQuery")?.Value;
                def.CommonCommands.MathVerticalPositionCommand = cc.Element("MathVerticalPositionCommand")?.Value;
                def.CommonCommands.MathVerticalPositionQuery = cc.Element("MathVerticalPositionQuery")?.Value;

                // FFT
                def.CommonCommands.FftDisplayCommand = cc.Element("FftDisplayCommand")?.Value;
                def.CommonCommands.FftDisplayQuery = cc.Element("FftDisplayQuery")?.Value;
                def.CommonCommands.FftSourceCommand = cc.Element("FftSourceCommand")?.Value;
                def.CommonCommands.FftSourceQuery = cc.Element("FftSourceQuery")?.Value;
                def.CommonCommands.FftWindowCommand = cc.Element("FftWindowCommand")?.Value;
                def.CommonCommands.FftWindowQuery = cc.Element("FftWindowQuery")?.Value;
                def.CommonCommands.FftVerticalUnitCommand = cc.Element("FftVerticalUnitCommand")?.Value;
                def.CommonCommands.FftVerticalUnitQuery = cc.Element("FftVerticalUnitQuery")?.Value;
                def.CommonCommands.FftVerticalPositionCommand = cc.Element("FftVerticalPositionCommand")?.Value;
                def.CommonCommands.FftVerticalPositionQuery = cc.Element("FftVerticalPositionQuery")?.Value;
                def.CommonCommands.FftSourceWaveformCommand = cc.Element("FftSourceWaveformCommand")?.Value;
                def.CommonCommands.FftSourceWaveformQuery = cc.Element("FftSourceWaveformQuery")?.Value;
                def.CommonCommands.FftVerticalScaleCommand = cc.Element("FftVerticalScaleCommand")?.Value;
                def.CommonCommands.FftVerticalScaleQuery = cc.Element("FftVerticalScaleQuery")?.Value;
                def.CommonCommands.FftHorizontalScaleCommand = cc.Element("FftHorizontalScaleCommand")?.Value;
                def.CommonCommands.FftHorizontalScaleQuery = cc.Element("FftHorizontalScaleQuery")?.Value;
                def.CommonCommands.FftHorizontalPositionCommand = cc.Element("FftHorizontalPositionCommand")?.Value;
                def.CommonCommands.FftHorizontalPositionQuery = cc.Element("FftHorizontalPositionQuery")?.Value;
                def.CommonCommands.FftVerticalPositionCommand = cc.Element("FftVerticalPositionCommand")?.Value;
                def.CommonCommands.FftVerticalPositionQuery = cc.Element("FftVerticalPositionQuery")?.Value;

                def.CommonCommands.ZoomStateCommand = cc.Element("ZoomStateCommand")?.Value;
                def.CommonCommands.ZoomStateQuery = cc.Element("ZoomStateQuery")?.Value;    
                def.CommonCommands.ZoomModeCommand = cc.Element("ZoomModeCommand")?.Value;
                def.CommonCommands.ZoomModeQuery = cc.Element("ZoomModeQuery")?.Value;
                def.CommonCommands.ZoomFactorCommand = cc.Element("ZoomFactorCommand")?.Value;
                def.CommonCommands.ZoomFactorQuery = cc.Element("ZoomFactorQuery")?.Value;  
                def.CommonCommands.ZoomHorizontalPositionCommand = cc.Element("ZoomHorizontalPositionCommand")?.Value;
                def.CommonCommands.ZoomHorizontalPositionQuery = cc.Element("ZoomHorizontalPositionQuery")?.Value;
                def.CommonCommands.ZoomHorizontalScaleQuery = cc.Element("ZoomHorizontalScaleQuery")?.Value;



                // Reference Waveform
                def.CommonCommands.RefSaveCommand = cc.Element("RefSaveCommand")?.Value;
                def.CommonCommands.RefDisplayCommand = cc.Element("RefDisplayCommand")?.Value;
                def.CommonCommands.RefDisplayQuery = cc.Element("RefDisplayQuery")?.Value;
                def.CommonCommands.RefSourceCommand = cc.Element("RefSourceCommand")?.Value;

                // Cursor
                def.CommonCommands.CursorFunctionCommand = cc.Element("CursorFunctionCommand")?.Value;
                def.CommonCommands.CursorFunctionQuery = cc.Element("CursorFunctionQuery")?.Value;
                def.CommonCommands.CursorSourceCommand = cc.Element("CursorSourceCommand")?.Value;
                def.CommonCommands.CursorSourceQuery = cc.Element("CursorSourceQuery")?.Value;
                def.CommonCommands.CursorVBar1PositionCommand = cc.Element("CursorVBar1PositionCommand")?.Value;
                def.CommonCommands.CursorVBar1PositionQuery = cc.Element("CursorVBar1PositionQuery")?.Value;
                def.CommonCommands.CursorVBar2PositionCommand = cc.Element("CursorVBar2PositionCommand")?.Value;
                def.CommonCommands.CursorVBar2PositionQuery = cc.Element("CursorVBar2PositionQuery")?.Value;
                def.CommonCommands.CursorVBarDeltaTimeQuery = cc.Element("CursorVBarDeltaTimeQuery")?.Value;
                def.CommonCommands.CursorVBarDeltaFreqQuery = cc.Element("CursorVBarDeltaFreqQuery")?.Value;
                def.CommonCommands.CursorHBar1PositionCommand = cc.Element("CursorHBar1PositionCommand")?.Value;
                def.CommonCommands.CursorHBar1PositionQuery = cc.Element("CursorHBar1PositionQuery")?.Value;
                def.CommonCommands.CursorHBar2PositionCommand = cc.Element("CursorHBar2PositionCommand")?.Value;
                def.CommonCommands.CursorHBar2PositionQuery = cc.Element("CursorHBar2PositionQuery")?.Value;
                def.CommonCommands.CursorHBarDeltaQuery = cc.Element("CursorHBarDeltaQuery")?.Value;
                def.CommonCommands.CursorFftAmplitude1Query = cc.Element("CursorFftAmplitude1Query")?.Value;
                def.CommonCommands.CursorFftAmplitude2Query = cc.Element("CursorFftAmplitude2Query")?.Value;
                def.CommonCommands.CursorFftDeltaFreqQuery = cc.Element("CursorFftDeltaFreqQuery")?.Value;
                def.CommonCommands.CursorFftDeltaAmpQuery = cc.Element("CursorFftDeltaAmpQuery")?.Value;

                def.CommonCommands.CursorHBarUnitsQuery = cc.Element("CursorHBarUnitsQuery")?.Value;
                def.CommonCommands.CursorVBarUnitsQuery = cc.Element("CursorVBarUnitsQuery")?.Value;
                def.CommonCommands.CursorVBarUnitsCommand = cc.Element("CursorVBarUnitsCommand")?.Value;
                def.CommonCommands.CursorQuery = cc.Element("CursorQuery")?.Value;
                def.CommonCommands.CursorHBarsQuery = cc.Element("CursorHBarsQuery")?.Value;
                def.CommonCommands.CursorVBarsQuery = cc.Element("CursorVBarsQuery")?.Value;

        // Limit Test
        def.CommonCommands.LimitTestEnableCommand = cc.Element("LimitTestEnableCommand")?.Value;
                def.CommonCommands.LimitTestDisableCommand = cc.Element("LimitTestDisableCommand")?.Value;
                def.CommonCommands.LimitTestStateQuery = cc.Element("LimitTestStateQuery")?.Value;
                def.CommonCommands.LimitTestSourceCommand = cc.Element("LimitTestSourceCommand")?.Value;
                def.CommonCommands.LimitTestCompareCommand = cc.Element("LimitTestCompareCommand")?.Value;
                def.CommonCommands.LimitTestVerticalCommand = cc.Element("LimitTestVerticalCommand")?.Value;
                def.CommonCommands.LimitTestHorizontalCommand = cc.Element("LimitTestHorizontalCommand")?.Value;
                def.CommonCommands.LimitTestSaveSourceCommand = cc.Element("LimitTestSaveSourceCommand")?.Value;
                def.CommonCommands.LimitTestTemplateSourceCommand = cc.Element("LimitTestTemplateSourceCommand")?.Value;
                def.CommonCommands.LimitTestPassQuery = cc.Element("LimitTestPassQuery")?.Value;
                def.CommonCommands.LimitTestFailQuery = cc.Element("LimitTestFailQuery")?.Value;
                def.CommonCommands.LimitTestTotalQuery = cc.Element("LimitTestTotalQuery")?.Value;
                def.CommonCommands.LimitTestTemplateApplyCommand = cc.Element("LimitTestTemplateApplyCommand")?.Value;
                def.CommonCommands.LimitTestTemplateDisplayOnCommand = cc.Element("LimitTestTemplateDisplayOnCommand")?.Value;
                def.CommonCommands.LimitTestTemplateDisplayOffCommand = cc.Element("LimitTestTemplateDisplayOffCommand")?.Value;
                def.CommonCommands.LimitTestTemplateDisplayQuery = cc.Element("LimitTestTemplateDisplayQuery")?.Value;
                def.CommonCommands.LimitTestVerticalQuery = cc.Element("LimitTestVerticalQuery")?.Value;
                def.CommonCommands.LimitTestHorizontalQuery = cc.Element("LimitTestHorizontalQuery")?.Value;
                def.CommonCommands.LimitTestCompareCommand = cc.Element("LimitTestCompareCommand")?.Value;
                def.CommonCommands.LimitTestCompareQuery = cc.Element("LimitTestCompareQuery")?.Value;
                def.CommonCommands.LimitTestTemplateDestinationCommand = cc.Element("LimitTestTemplateDestinationCommand")?.Value;
                def.CommonCommands.LimitTestTemplateDestinationQuery = cc.Element("LimitTestTemplateDestinationQuery")?.Value;
                def.CommonCommands.LimitTestDualSourceCommand = cc.Element("LimitTestDualSourceCommand")?.Value;
                def.CommonCommands.LimitTestSaveSecSourceCommand = cc.Element("LimitTestSaveSecSourceCommand")?.Value;
                def.CommonCommands.LimitTestSaveFirstSourceCommand = cc.Element("LimitTestSaveFirstSourceCommand")?.Value;

                // Display Control
                def.CommonCommands.DisplayTypeCommand = cc.Element("DisplayTypeCommand")?.Value;
                def.CommonCommands.DisplayTypeQuery = cc.Element("DisplayTypeQuery")?.Value;
                def.CommonCommands.DisplayPersistCommand = cc.Element("DisplayPersistCommand")?.Value;
                def.CommonCommands.DisplayPersistQuery = cc.Element("DisplayPersistQuery")?.Value;
                def.CommonCommands.DisplayFormatCommand = cc.Element("DisplayFormatCommand")?.Value;
                def.CommonCommands.DisplayFormatQuery = cc.Element("DisplayFormatQuery")?.Value;


                // Counter
                def.CommonCommands.CounterFreqQuery = cc.Element("CounterFreqQuery")?.Value;
                def.CommonCommands.CounterStateCommand = cc.Element("CounterStateCommand")?.Value;    
                def.CommonCommands.CounterStateQuery = cc.Element("CounterStateQuery")?.Value;
                def.CommonCommands.CounterLevelCommand = cc.Element("CounterLevelCommand")?.Value;
                def.CommonCommands.CounterLevelQuery = cc.Element("CounterLevelQuery")?.Value;
                def.CommonCommands.CounterValueQuery = cc.Element("CounterValueQuery")?.Value;

                def.CommonCommands.SetupSaveInternalCommand = cc.Element("SetupSaveInternalCommand")?.Value;
                def.CommonCommands.SetupRecallInternalCommand = cc.Element("SetupRecallInternalCommand")?.Value;
                def.CommonCommands.SetupSaveUsbCommand = cc.Element("SetupSaveUsbCommand")?.Value;
                def.CommonCommands.SetupRecallUsbCommand = cc.Element("SetupRecallUsbCommand")?.Value;

                def.CommonCommands.SelectCommandTemplate = cc.Element("SelectCommandTemplate")?.Value;
                def.CommonCommands.SelectQueryTemplate = cc.Element("SelectQueryTemplate")?.Value;

                def.CommonCommands.TrendPlotStateCommand = cc.Element("TrendPlotStateCommand")?.Value;
                def.CommonCommands.TrendPlotStateQuery = cc.Element("TrendPlotStateQuery")?.Value;
                def.CommonCommands.TrendPlotTimeQuery = cc.Element("TrendPlotTimeQuery")?.Value;
                def.CommonCommands.TrendPlotSourceCommand = cc.Element("TrendPlotSourceCommand")?.Value;
                def.CommonCommands.TrendPlotSourceQuery = cc.Element("TrendPlotSourceQuery")?.Value;
                def.CommonCommands.TrendPlotTypeCommand = cc.Element("TrendPlotTypeCommand")?.Value;
                def.CommonCommands.TrendPlotTypeQuery = cc.Element("TrendPlotTypeQuery")?.Value;
                def.CommonCommands.TrendPlotAvgQuery = cc.Element("TrendPlotAvgQuery")?.Value;
                def.CommonCommands.TrendPlotMinQuery = cc.Element("TrendPlotMinQuery")?.Value;
                def.CommonCommands.TrendPlotMaxQuery = cc.Element("TrendPlotMaxQuery")?.Value;
                def.CommonCommands.TrendPlotScaleQuery = cc.Element("TrendPlotScaleQuery")?.Value;
                def.CommonCommands.TrendPlotScaleMaxQuery = cc.Element("TrendPlotScaleMaxQuery")?.Value;
                def.CommonCommands.TrendPlotScaleMinQuery = cc.Element("TrendPlotScaleMinQuery")?.Value;
                def.CommonCommands.TrendPlotUnitsQuery = cc.Element("TrendPlotUnitsQuery")?.Value;

                // Auto-register any command tagged NoOpc="true"
                foreach (var el in cc.Elements())
                {
                    if (el.Attribute("NoOpc")?.Value?.Equals("true",
                        StringComparison.OrdinalIgnoreCase) == true
                        && !string.IsNullOrWhiteSpace(el.Value))
                    {
                        def.NoOpcCommands.Add(el.Value.Trim());
                        System.Diagnostics.Debug.WriteLine($"[NoOpc] {el.Value.Trim()}");
                    }
                }

            }

            // Channels
            foreach (var ch in node.Elements("Channels").Elements("Channel"))
                def.Channels.Add(new ScopeChannel
                {
                    Name = ch.Attribute("Name")?.Value,
                    Alias = ch.Attribute("Alias")?.Value,
                    ScpiValue = ch.Attribute("ScpiValue")?.Value
                });

            // Reference memories
            foreach (var r in node.Elements("RefMemories").Elements("Ref"))
                def.RefMemories.Add(new ScopeRefMemory
                {
                    Name = r.Attribute("Name")?.Value,
                    Alias = r.Attribute("Alias")?.Value,
                    ScpiValue = r.Attribute("ScpiValue")?.Value,
                    Description = r.Attribute("Description")?.Value
                });

            // Enumerable lists
            def.TimebaseDivisions = ParseXmlItems(node, "TimebaseDivisions", "Division");
            def.VoltageDivisions = ParseXmlItems(node, "VoltageDivisions", "Division");
            def.MathDivisions = ParseXmlItems(node, "MathDivisions", "Division");
            def.TriggerSources = ParseXmlItems(node, "TriggerSources", "Source");
            def.TriggerSlopes = ParseXmlItems(node, "TriggerSlopes", "Slope");
            def.TriggerModes = ParseXmlItems(node, "TriggerModes", "Mode");
            def.TriggerCouplings = ParseXmlItems(node, "TriggerCouplings", "Coupling");
            def.CouplingModes = ParseXmlItems(node, "CouplingModes", "Mode");
            def.MeasureParameters = ParseXmlItems(node, "MeasureParameters", "Parameter");
            def.FftDisplayStates = ParseXmlItems(node, "FftDisplayStates", "Definition");
            def.FftWindows = ParseXmlItems(node, "FftWindows", "Window");
            def.FftVerticalUnits = ParseXmlItems(node, "FftVerticalUnits", "Unit");
            def.TriggerTypes = ParseXmlItems(node, "TriggerTypes", "Type");
            def.PulseTriggerPolarities = ParseXmlItems(node, "PulseTriggerPolarities", "Polarity");
            def.PulseTriggerWhens = ParseXmlItems(node, "PulseTriggerWhens", "When");
            def.VideoTriggerSyncs = ParseXmlItems(node, "VideoTriggerSyncs", "Sync");
            def.VideoTriggerPolarities = ParseXmlItems(node, "VideoTriggerPolarities", "Polarity");
            def.VideoStandards = ParseXmlItems(node, "VideoStandards", "Standard");
            def.MathDisplayStates = ParseXmlItems(node, "MathDisplayStates", "Definition");
            def.MathDefinitions = ParseXmlItems(node, "MathDefinitions", "Definition");
            def.RefDisplayStates = ParseXmlItems(node, "RefDisplayStates", "Definition");
            def.ZoomFactor = ParseXmlItems(node, "ZoomFactor", "Unit");
            def.ZoomMode = ParseXmlItems(node, "ZoomMode", "Mode");
            def.ZoomState = ParseXmlItems(node, "ZoomState", "Mode");
            def.FftZoomFactors = ParseXmlItems(node, "FftZoomFactors", "Factor");
            def.FftSourceWfm = ParseXmlItems(node, "FftSourceWfm", "Mode");
            def.CursorFunctions = ParseXmlItems(node, "CursorFunctions", "Function");
            def.CursorSources = ParseXmlItems(node, "CursorSources", "Source");
            def.VBarUnits = ParseXmlItems(node, "VBarUnits", "Unit");
            def.AverageNumber = ParseXmlItems(node, "AverageNumber", "Unit");
            def.AcquireModes = ParseXmlItems(node, "AcquireModes", "Mode");
            def.AcquireStates = ParseXmlItems(node, "AcquireStates", "State");
            def.AcquireStopAfterModes = ParseXmlItems(node, "AcquireStopAfterModes", "Mode");
            def.DisplayTypes = ParseXmlItems(node, "DisplayTypes", "Definition");
            def.DisplayPersists = ParseXmlItems(node, "DisplayPersists", "Definition");
            def.DisplayFormats = ParseXmlItems(node, "DisplayFormats", "Definition");
            def.ChannelInvertStates = ParseXmlItems(node, "ChannelInvertStates", "Definition");
            def.ChannelBandwidthStates = ParseXmlItems(node, "ChannelBandwidthStates", "Definition");
            def.ChannelStates = ParseXmlItems(node, "ChannelStates", "Definition");
            def.CounterChannels = ParseXmlItems(node, "CounterChannels", "Channel");
            def.LimitChannels = ParseXmlItems(node, "LimitChannels", "Channel");
            def.CounterStates = ParseXmlItems(node, "CounterStates", "Definition");
            def.ProbeAttenuation = ParseXmlItems(node, "ProbeAttenuation", "Unit");
            def.SelectSources = ParseXmlItems(node, "SelectSources", "Source");

            def.TrendPlotChannels = ParseXmlItems(node, "TrendPlotChannels", "Channel");
            def.TrendPlotSources = ParseXmlItems(node, "TrendPlotSources", "Source");
            def.TrendPlotTypes = ParseXmlItems(node, "TrendPlotTypes", "Type");
            def.TrendPlotStates = ParseXmlItems(node, "TrendPlotStates", "Definition");


        



            // Predefined commands
            foreach (var cmd in node.Elements("Commands").Elements("Command"))
                def.Commands.Add(new ScopeCommandDef
                {
                    Name = cmd.Attribute("Name")?.Value,
                    Alias = cmd.Attribute("Alias")?.Value,
                    Scpi = cmd.Attribute("Scpi")?.Value,
                    Description = cmd.Attribute("Description")?.Value
                });

            // Parameterized commands
            foreach (var cmd in node.Elements("CommandsWithParam").Elements("Command"))
                def.CommandsWithParam.Add(new ScopeParamCommand
                {
                    Name = cmd.Attribute("Name")?.Value,
                    Alias = cmd.Attribute("Alias")?.Value,
                    Scpi = cmd.Attribute("Scpi")?.Value,
                    Description = cmd.Attribute("Description")?.Value,
                    ParamLabel = cmd.Attribute("ParamLabel")?.Value,
                    ParamLabel2 = cmd.Attribute("ParamLabel2")?.Value
                });

            // Queries
            foreach (var qry in node.Elements("Queries").Elements("Query"))
                def.Queries.Add(new ScopeQueryDef
                {
                    Name = qry.Attribute("Name")?.Value,
                    Alias = qry.Attribute("Alias")?.Value,
                    Scpi = qry.Attribute("Scpi")?.Value,
                    Description = qry.Attribute("Description")?.Value
                });

            return def;
        }

        private static List<ScopeXmlItem> ParseXmlItems(XElement root, string section, string element)
        {
            var list = new List<ScopeXmlItem>();
            foreach (var item in root.Elements(section).Elements(element))
                list.Add(new ScopeXmlItem
                {
                    Name = item.Attribute("Name")?.Value,
                    Alias = item.Attribute("Alias")?.Value,
                    ScpiValue = item.Attribute("ScpiValue")?.Value,
                    QueryValue = item.Attribute("QueryValue")?.Value,
                    Description = item.Attribute("Description")?.Value,
                });
            return list;
        }
    }
}
