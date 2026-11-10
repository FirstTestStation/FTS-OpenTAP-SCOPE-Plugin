using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace FTS_SCOPE
{
    /// <summary>XML item selectable in a TapPlan: the Alias is what the plan stores.</summary>
    public interface IScopeAliased
    {
        string Name { get; }
        string Alias { get; }
    }

    public class ScopeDefinition
    {
        public string Model { get; set; }
        public ScopeCommSettings CommSettings { get; set; } = new ScopeCommSettings();
        public ScopeCommonCommands CommonCommands { get; set; } = new ScopeCommonCommands();
        public List<ScopeChannel> Channels { get; set; } = new List<ScopeChannel>();
        public List<ScopeRefMemory> RefMemories { get; set; } = new List<ScopeRefMemory>();
        public List<ScopeXmlItem> TimebaseDivisions { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> VoltageDivisions { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> MathDivisions { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TriggerSources { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TriggerSlopes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TriggerModes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TriggerCouplings { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TriggerTypes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> PulseTriggerPolarities { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> PulseTriggerWhens { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> VideoTriggerSyncs { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> VideoTriggerPolarities { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> VideoStandards { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> CouplingModes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> MeasureParameters { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> RefDisplayStates { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> FftDisplayStates { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> FftWindows { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> FftVerticalUnits { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeCommandDef> Commands { get; set; } = new List<ScopeCommandDef>();
        public List<ScopeParamCommand> CommandsWithParam { get; set; } = new List<ScopeParamCommand>();
        public List<ScopeQueryDef> Queries { get; set; } = new List<ScopeQueryDef>();
        public List<ScopeXmlItem> MathDefinitions { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> MathDisplayStates { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> ZoomFactor { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> ZoomMode { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> ZoomState { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> FftZoomFactors { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> FftSourceWfm { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> CursorFunctions { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> VBarUnits { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> AcquireModes { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> AcquireStates { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> AcquireStopAfterModes { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> CursorSources { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> AverageNumber { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> DisplayTypes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> DisplayPersists { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> DisplayFormats { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> ChannelInvertStates { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> ChannelBandwidthStates { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> ProbeAttenuation { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> ChannelStates { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> CounterChannels { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> LimitChannels { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> CounterStates { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> SelectSources { get; set; } = new List<ScopeXmlItem>();

        public List<ScopeXmlItem> TrendPlotChannels { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TrendPlotSources { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TrendPlotTypes { get; set; } = new List<ScopeXmlItem>();
        public List<ScopeXmlItem> TrendPlotStates { get; set; } = new List<ScopeXmlItem>();


        public HashSet<string> NoOpcCommands { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    }

    public class ScopeXmlItem : IScopeAliased
    {
        public string Name { get; set; }
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string ScpiValue { get; set; }
        public string QueryValue { get; set; }
        public string Description { get; set; }
    }

    public class ScopeChannel : IScopeAliased
    {
        public string Name { get; set; }       // e.g. "CH1"
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string ScpiValue { get; set; }  // e.g. "CH1"
    }

    public class ScopeRefMemory : IScopeAliased
    {
        public string Name { get; set; }       // e.g. "REFA"
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string ScpiValue { get; set; }  // e.g. "REFA"
        public string Description { get; set; }
    }

    public class ScopeCommSettings
    {
        public string SuccessPrompt { get; set; }
        public string CommandErrorPrompt { get; set; }
        public string ExecutionErrorPrompt { get; set; }
        public bool UseOpcSync { get; set; }
    }

    public class ScopeCommonCommands
    {
        // IEEE 488.2 Standard
        public string RemoteCommand { get; set; }
        public string LocalCommand { get; set; }
        public string WaitCommand { get; set; }         // *OPC?

        public double ValidationTolerance { get; set; } = 1e-3;

        public int? NbDecimalAfterPoint { get; set; }

        // ── Channel Control ────────────────────────────────────────────────
        public string ChannelDisplayCommand { get; set; }    // e.g. "SEL:{Ch} ON"
        public string ChannelDisplayQuery { get; set; }        // e.g. "SEL:{Ch}?"
 

        // ── Vertical (Voltage) ─────────────────────────────────────────────
        public string VerticalScaleCommand { get; set; }       // e.g. "{Ch}:SCA {Value}"
        public string VerticalScaleQuery { get; set; }         // e.g. "{Ch}:SCA?"
        public string VerticalPositionCommand { get; set; }    // e.g. "{Ch}:POS {Value}"
        public string VerticalPositionQuery { get; set; }      // e.g. "{Ch}:POS?"
        public string CouplingCommand { get; set; }            // e.g. "{Ch}:COUP {Value}"
        public string CouplingQuery { get; set; }              // e.g. "{Ch}:COUP?"
        public string ChannelInvertCommand { get; set; }   // CH{Ch}:INVert {Value}
        public string ChannelInvertQuery { get; set; }   // CH{Ch}:INVert?
        public string ChannelBandwidthCommand { get; set; }   // CH{Ch}:BAND {Value}
        public string ChannelBandwidthQuery { get; set; }   // CH{Ch}:BAND?
        public string ChannelProbeCommand { get; set; }   // CH{Ch}:PRO {Value}
        public string ChannelProbeQuery { get; set; }   // CH{Ch}:PRO?

        // ── Horizontal (Timebase) ──────────────────────────────────────────
        public string TimebaseScaleCommand { get; set; }       // e.g. "HOR:SCA {Value}"
        public string TimebaseScaleQuery { get; set; }         // e.g. "HOR:SCA?"
        public string TimebasePositionCommand { get; set; }    // e.g. "HOR:POS {Value}"
        public string TimebasePositionQuery { get; set; }      // e.g. "HOR:POS?"

        // ── Math (Arithmetic) ──────────────────────────────────────────────
        public string MathDisplayCommand { get; set; }   
        public string MathDisplayQuery { get; set; }   // SEL:MATH?
        public string MathDefineCommand { get; set; }   // MATH:DEF {Value}
        public string MathDefineQuery { get; set; }
        public string MathVerticalScaleCommand { get; set; }   // MATH:VER:SCA {Value}
        public string MathVerticalScaleQuery { get; set; }
        public string MathVerticalPositionCommand { get; set; }  // MATH:VER:POS {Value}
        public string MathVerticalPositionQuery { get; set; }

        // ── FFT (TBS1000B/EDU — separate waveform from Math) ──────────────
        public string FftDisplayCommand { get; set; } 
        public string FftDisplayQuery { get; set; }   // SEL:FFT?
        public string FftSourceCommand { get; set; }   // FFT:SOU {Value}
        public string FftSourceQuery { get; set; }
        public string FftWindowCommand { get; set; }   // MATH:FFT:WINdow {Value}
        public string FftWindowQuery { get; set; }
        public string FftVerticalUnitCommand { get; set; }   // MATH:FFT:VER:UNI {Value}
        public string FftVerticalUnitQuery { get; set; }
        public string FftVerticalPositionCommand { get; set; }   // MATH:FFT:VER:POS {Value}
        public string FftVerticalPositionQuery { get; set; }
        public string FftSourceWaveformCommand { get; set; }   // MATH:FFT:SRCWFM {Value}
        public string FftSourceWaveformQuery { get; set; }
        public string FftVerticalScaleCommand { get; set; }   // MATH:FFT:VER:SCA {Value}
        public string FftVerticalScaleQuery { get; set; }
        public string FftHorizontalScaleCommand { get; set; }
        public string FftHorizontalScaleQuery { get; set; }

        public string FftHorizontalPositionCommand { get; set; }  // MATH:FFT:HOR:POS {Value}
        public string FftHorizontalPositionQuery { get; set; }


        // ── Zoom ────────────────────────────────────────────────────────

        public string ZoomStateCommand { get; set; }
        public string ZoomStateQuery { get; set; }
        public string ZoomModeCommand { get; set; }
        public string ZoomModeQuery { get; set; }
        public string ZoomFactorCommand { get; set; }
        public string ZoomFactorQuery { get; set; }

        public string ZoomHorizontalPositionCommand { get; set; }
        public string ZoomHorizontalPositionQuery { get; set; }
        public string ZoomHorizontalScaleQuery { get; set; }



        // ── Trigger ────────────────────────────────────────────────────────
        public string TriggerSourceCommand { get; set; }       // e.g. "TRIG:MAIN:EDGE:SOU {Value}"
        public string TriggerSourceQuery { get; set; }
        public string TriggerSlopeCommand { get; set; }        // e.g. "TRIG:MAIN:EDGE:SLO {Value}"
        public string TriggerSlopeQuery { get; set; }
        public string TriggerLevelCommand { get; set; }        // e.g. "TRIG:MAIN:LEV {Value}"
        public string TriggerLevelQuery { get; set; }
        public string TriggerModeCommand { get; set; }         // e.g. "TRIG:MAIN:MOD {Value}"
        public string TriggerModeQuery { get; set; }
        public string TriggerCouplingCommand { get; set; }     // TRIG:MAIN:EDGE:COUP {Value}
        public string TriggerCouplingQuery { get; set; }
        public string TriggerHoldoffCommand { get; set; }     // TRIG:MAIN:HOLDOFF:TIM {Value}
        public string TriggerHoldoffQuery { get; set; }

        // ── Trigger Type ───────────────────────────────────────────────────
        public string TriggerTypeCommand { get; set; }         // TRIG:MAIN:TYPE {Value}
        public string TriggerTypeQuery { get; set; }

        // ── Pulse Width Trigger ────────────────────────────────────────────
        public string TriggerPulseSourceCommand { get; set; } // TRIG:MAIN:PUL:WID:SOU {Value}
        public string TriggerPulseSourceQuery { get; set; }
        public string TriggerPulsePolarityCommand { get; set; } // TRIG:MAIN:PUL:WID:POL {Value}
        public string TriggerPulsePolarityQuery { get; set; }
        public string TriggerPulseWhenCommand { get; set; } // TRIG:MAIN:PUL:WID:WHE {Value}
        public string TriggerPulseWhenQuery { get; set; }
        public string TriggerPulseWidthCommand { get; set; } // TRIG:MAIN:PUL:WID:WID {Value}
        public string TriggerPulseWidthQuery { get; set; }
        public string TriggerPulseLevelCommand { get; set; } // TRIG:MAIN:PUL:WID:LEV {Value}
        public string TriggerPulseLevelQuery { get; set; }

        // ── Video Trigger ──────────────────────────────────────────────────
        public string TriggerVideoSourceCommand { get; set; } // TRIG:MAIN:VID:SOU {Value}
        public string TriggerVideoSourceQuery { get; set; }
        public string TriggerVideoSyncCommand { get; set; } // TRIG:MAIN:VID:SYN {Value}
        public string TriggerVideoSyncQuery { get; set; }
        public string TriggerVideoPolarityCommand { get; set; } // TRIG:MAIN:VID:POL {Value}
        public string TriggerVideoPolarityQuery { get; set; }
        public string TriggerVideoLineCommand { get; set; } // TRIG:MAIN:VID:LINE {Value}
        public string TriggerVideoLineQuery { get; set; }
        public string TriggerVideoStandardCommand { get; set; } // TRIG:MAIN:VID:STA {Value}
        public string TriggerVideoStandardQuery { get; set; }



        // ── Acquire ────────────────────────────────────────────────────────

        public string AcquireStateCommand { get; set; }
        public string AcquireStateQuery { get; set; }
        public string AcquireStopAfterCommand { get; set; }                
        public string AcquireStopAfterQuery { get; set; }      

        public string AcquireModeCommand { get; set; }      
        public string AcquireModeQuery { get;  set; }   
        public string AcquireNumAvgCommand { get; set; }   
        public string AcquireNumAvgQuery { get; set; }


      

        // ── Measurement ────────────────────────────────────────────────────
        public string MeasureSourceCommand { get; set; }       // e.g. "MEASU:IMM:SOU {Ch}"
        public string MeasureTypeCommand { get; set; }         // e.g. "MEASU:IMM:TYP {Value}"
        public string MeasureValueQuery { get; set; }          // e.g. "MEASU:IMM:VAL?"
        public string MeasureUnitsQuery { get; set; }          // e.g. "MEASU:IMM:UNI?"

        // ── Waveform Transfer ──────────────────────────────────────────────
        public string WaveformSourceCommand         { get; set; }   // DAT:SOU {Ch}
        public string WaveformSourceQuery           { get; set; }   // DAT:SOU?
        public string WaveformStartCommand          { get; set; }   // DAT:STAR 1
        public string WaveformStopCommand           { get; set; }   // DAT:STOP 2500
        public string WaveformStartUploadCommand    { get; set; }   // DAT:STAR 1
        public string WaveformStopUploadCommand     { get; set; }   // DAT:STOP {Count}
        public string WaveformPreambleQuery         { get; set; }   // WFMPRE?
        public string WaveformDataQuery             { get; set; }   // CURVE?
        public string WaveformUploadAsciiCommand    { get; set; }   // CURV {Data}
        public string WaveformUploadBinaryCommand   { get; set; }   // CURV (prefix for binary block)
        public string WaveformDestCommand           { get; set; }   // DAT:DEST {Ref}

        // ASCII transfer (scope → PC, human-readable integers)
        public string WaveformAsciiEncodingCommand  { get; set; }   // DAT:ENC ASCII
        public string WaveformAsciiWidthCommand     { get; set; }   // DAT:WID 1

        // Binary transfer (faster, signed 16-bit big-endian)
        public string WaveformBinaryEncodingCommand { get; set; }   // DAT:ENC RIBINARY
        public string WaveformBinaryWidthCommand    { get; set; }   // DAT:WID 2

     
        // ── Reference Waveform ─────────────────────────────────────────────
        public string RefSaveCommand          { get; set; }   // SAV:WAV {Ch},{Ref}
        public string RefDisplayCommand     { get; set; }   
        public string RefDisplayQuery         { get; set; }   // SEL:{Ref}?
        public string RefSourceCommand        { get; set; }   // DAT:SOU {Ref}

        // ── Cursors ────────────────────────────────────────────────────────
        public string CursorFunctionCommand { get; set; }   // CURS:FUNC {Value}
        public string CursorFunctionQuery { get; set; }
        public string CursorSourceCommand { get; set; }   // CURS:SEL:SOU {Value}
        public string CursorSourceQuery { get; set; }



        // Vertical bar cursors (ΔT / frequency)
        public string CursorVBar1PositionCommand { get; set; }   // CURS:VBA:POSITION1 {Value}
        public string CursorVBar1PositionQuery { get; set; }
        public string CursorVBar2PositionCommand { get; set; }   // CURS:VBA:POSITION2 {Value}
        public string CursorVBar2PositionQuery { get; set; }
        public string CursorVBarDeltaTimeQuery { get; set; }   // CURS:VBA:DELTA?
        public string CursorVBarDeltaFreqQuery { get; set; }   // CURS:VBA:DELTAFREQ?

        // Horizontal bar cursors (ΔV / amplitude)
        public string CursorHBar1PositionCommand { get; set; }   // CURS:HBA:POSITION1 {Value}
        public string CursorHBar1PositionQuery { get; set; }
        public string CursorHBar2PositionCommand { get; set; }   // CURS:HBA:POSITION2 {Value}
        public string CursorHBar2PositionQuery { get; set; }
        public string CursorHBarDeltaQuery { get; set; }   // CURS:HBA:DELTA?

        // CURSor:HBArs:UNIts? — query only
        public string CursorHBarUnitsQuery { get; set; }
        public string CursorVBarUnitsCommand { get; set; }
        public string CursorVBarUnitsQuery { get; set; }
        public string CursorHBarsQuery { get; set; }


        public string CursorQuery { get; set; }
        public string CursorVBarsQuery { get; set; }


        //Counter

        public string CounterFreqQuery { get; set; }
        public string CounterStateCommand { get; set; }
        public string CounterStateQuery { get; set; }
        public string CounterLevelCommand { get; set; }
        public string CounterLevelQuery { get; set; }
        public string CounterValueQuery { get; set; }


        // FFT cursor readbacks
        public string CursorFftAmplitude1Query { get; set; }   // amplitude at cursor 1
        public string CursorFftAmplitude2Query { get; set; }   // amplitude at cursor 2
        public string CursorFftDeltaFreqQuery { get; set; }   // ΔFrequency between cursors
        public string CursorFftDeltaAmpQuery { get; set; }   // ΔAmplitude between cursors


        // ── Limit Test ─────────────────────────────────────────────────────
        public string LimitTestEnableCommand          { get; set; }
        public string LimitTestDisableCommand         { get; set; }
        public string LimitTestStateQuery             { get; set; }
        public string LimitTestSourceCommand          { get; set; }   // LIMIT:SOURCE {Ch}
        public string LimitTestVerticalCommand        { get; set; }   // tolerance in divs
        public string LimitTestHorizontalCommand      { get; set; }   // tolerance in divs
        public string LimitTestSaveSourceCommand      { get; set; }
        public string LimitTestTemplateSourceCommand  { get; set; }
        public string LimitTestPassQuery              { get; set; }
        public string LimitTestFailQuery              { get; set; }
        public string LimitTestTotalQuery             { get; set; }
        public string LimitTestTemplateApplyCommand { get; set; }
        public string LimitTestTemplateDisplayOnCommand { get; set; }
        public string LimitTestTemplateDisplayOffCommand { get; set; }
        public string LimitTestTemplateDisplayQuery  { get; set; }
        public string LimitTestVerticalQuery { get; set; }
        public string LimitTestHorizontalQuery { get; set; }
        public string LimitTestDualSourceCommand { get; set; }
        public string LimitTestSaveSecSourceCommand { get; set; }
        public string LimitTestSaveFirstSourceCommand { get; set; }


        // ── Limit Test — Compare ───────────────────────────────────────────
        public string LimitTestCompareCommand { get; set; }
        public string LimitTestCompareQuery { get; set; }

        // ── Limit Test — Template Destination (TBS1000 / TDS2000C) ────────
        public string LimitTestTemplateDestinationCommand { get; set; }
        public string LimitTestTemplateDestinationQuery { get; set; }

        // ── Display Control ────────────────────────────────────────────────
        public string DisplayTypeCommand { get; set; }        // DISPLAY:STYLE {Value}
        public string DisplayTypeQuery { get; set; }          // DISPLAY:STYLE?

        public string DisplayPersistCommand { get; set; }     // DISPLAY:PERSIST {Value}
        public string DisplayPersistQuery { get; set; }       // DISPLAY:PERSIST?

        public string DisplayFormatCommand { get; set; }      // DISPLAY:FORMAT {Value}
        public string DisplayFormatQuery { get; set; }        // DISPLAY:FORMAT?

        // ── Save/Recall ────────────────────────────────────────────────
        public string SetupSaveInternalCommand { get; set; }        
        public string SetupRecallInternalCommand { get; set; }
        public string SetupSaveUsbCommand { get; set; }
        public string SetupRecallUsbCommand { get; set; }

        // ── Select Source ────────────────────────────────────────────────
        public string SelectCommandTemplate { get; set; }
       public string SelectQueryTemplate { get; set; }

        public string TrendPlotStateCommand { get; set; }
        public string TrendPlotStateQuery { get; set; }
        public string TrendPlotTimeQuery { get; set; }
        public string TrendPlotSourceCommand { get; set; }
        public string TrendPlotSourceQuery { get; set; }
        public string TrendPlotTypeCommand { get; set; }
        public string TrendPlotTypeQuery { get; set; }
        public string TrendPlotAvgQuery { get; set; }
        public string TrendPlotMinQuery { get; set; }
        public string TrendPlotMaxQuery { get; set; }
        public string TrendPlotScaleQuery { get; set; }
        public string TrendPlotScaleMaxQuery { get; set; }
        public string TrendPlotScaleMinQuery { get; set; }
        public string TrendPlotUnitsQuery { get; set; }



    }

    public class ScopeCommandDef : IScopeAliased
    {
        public string Name { get; set; }
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; }
        public string Description { get; set; }
    }

    public class ScopeParamCommand : IScopeAliased
    {
        public string Name { get; set; }
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; }
        public string Description { get; set; }
        public string ParamLabel { get; set; }
        public string ParamLabel2 { get; set; }
        public bool HasTwoParams => !string.IsNullOrEmpty(Scpi) && Scpi.Contains("{Value2}");
    }

    public class ScopeQueryDef : IScopeAliased
    {
        public string Name { get; set; }
        private string _alias;
        public string Alias { get => string.IsNullOrEmpty(_alias) ? Name : _alias; set => _alias = value; }      // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; }
        public string Description { get; set; }
    }
}
