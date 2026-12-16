using System;
using System.Collections.Generic;
using NetworkMonitor.Objects;

namespace NetworkMonitor.Objects;

public class MLParams
{
    private int _predictWindow = 300;
    private VectorSearchMode _vectorSearchMode = VectorSearchMode.content;
    private int _spikeDetectionThreshold = 5;
    private double _changeConfidence = 90;
    private double _spikeConfidence = 99;
    private int _changePreTrain = 50;
    private int _spikePreTrain = 50;
    private string _llmModelPath = "";
    private string _llmSpaceModelID = "";
    private string _llmModelFileName = "";
    private string _llmContextFileName = "";
    private string _llmSystemPrompt = "";
    private string _llmVersion = "";
    private string _gptModelVersion = "gpt";
    private int _llmThreads = 4;
    private bool _cpuUsageMonitorEnabled;
    private int _cpuUsageMonitorSampleIntervalSeconds = 10;
    private int _llmSystemPromptTimeout = 10;
    private int _llmUserPromptTimeout = 50;
    private int _llmSessionIdleTimeout = 60;
    private string _llmReversePrompt = "";
    private string _llmPromptMode = "-if -sp";
    private bool _noNShot = false;
    private int _hfRetryMaxAttempts = 3;
    private int _hfRetryDelaySeconds = 10;
    private int _hfRequestTimeoutSeconds = 120;
    private int _llmCtxSize = 12000;
    private int _llmOpenAICtxSize = 32000;
    private int _llmSystemOpenAICtxSize = 0;
    private int _llmResponseTokens = 4000;
    private int _llmPromptTokens = 28000;
    private int _llmCtxRatio = 6;
    private int _systemLlmStopAckTimeoutSeconds = 3;
    private string _llmStartName = "monitor";
    private string _llmRunnerType = "TurboLLM";
    private bool _llmNoInitMessage = false;
    private bool _llmNoThink = false;
    private string _llmReasoningEffort = LlmReasoningEfforts.Auto;
    private bool _startThisTestLLM = true;
    private string _llmGptModel = "gpt-4o-mini";
    private string _llmHFModelID = "";
    private string _llmHFKey = "";
    private string _llmEmbedKey = "";
    private string _llmHFUrl = "";
    private string _llmOpenAIUrl = "";
    private bool _llmUseHF;
    private bool _isStream;
    private bool _llmHfSupportsFunctionCalling = false;
    private string _llmHfProvider = "";
    private bool _llmUseToolRoleForFunctionResponses = true;
    private string _llmHFModelVersion;
    private bool _llmReportProcess = false;
    private bool _xmlFunctionParsing = false;
    private string _embeddingModelDir = "stsb-bert-tiny-onnx";
    private int _embeddingModelVecDim = 128;
    private string _openSearchKey = "";
    private string _openSearchUser = "admin";
    private string _openSearchDefaultIndex = "content";
    private string _openSearchUrl = "";
    private string _openAIApiKey = "Missing";
    private string _dataRepoId = "";
    private string _hFToken = "";
    private int _openSearchHttpTimeoutSeconds = 300;
    private Dictionary<string, int> _openSearchIndexTimeoutSeconds = new(StringComparer.OrdinalIgnoreCase);
    private List<string> _openSearchHybridIndices = new();
    private bool _openSearchHybridRerankEnabled = true;
    private int _openSearchHybridCandidateMultiplier = 4;
    private int _openSearchHybridMinCandidates = 12;
    private int _openSearchHybridRrfK = 60;
    private float _openSearchHybridVectorWeight = 1.0f;
    private float _openSearchHybridLexicalWeight = 1.0f;
    private bool _openSearchEnableAltQuestionFields = false;
    private bool _addSystemRag = false;
    private bool _addFunctionRag = false;
    private string _defaultAgentLocation = "";
    private bool _enableAgentFlow = false;
    private int _maxTokenLengthCap;
    private int _minTokenLengthCap;
    private string _embeddingProvider;
    private string _llmProvider = "OpenAI";
    private int _llmToolCallIdLength = 26;
    private string _llmToolCallIdPrefix = "call_";

    private string _embeddingApiModel;
    private string _embeddingApiUrl;
    private double? _llmTemperature;
    private double? _llmTopP;

    private decimal _promptCacheDiscountFraction;
    private decimal _completionCostMultiplier;
    private int _maxFunctionCallsInARow = 10;
    private Dictionary<string, string> _llmRunnerRoutingKeys = new();
    private Dictionary<string, bool> _simpleMonitorPromptByRunner = new(StringComparer.OrdinalIgnoreCase);
    private string _primaryMonitorRole = "";
    private Dictionary<string, string> _primaryMonitorRoleByRunner = new(StringComparer.OrdinalIgnoreCase);
    private string _expertPromptProfile = "";
    private Dictionary<string, string> _expertPromptProfileByToolsId = new(StringComparer.OrdinalIgnoreCase);
    private string _expertExtraPrompt = "";
    private Dictionary<string, string> _expertExtraPromptByToolsId = new(StringComparer.OrdinalIgnoreCase);
    private string _cameraReferenceIdentityName = "";
    private string _cameraReferenceIdentityImageUrl = "";
    private string _cameraReferenceIdentityInstructions = "";
    private bool _llmUseInlineImageData = false;
    private bool _llmUseCacheHttpImageUrls = false;
    private bool _llmAllowSystemMessagesAfterFirst = true;

    private Dictionary<string, string> _llmFunctionDic = new Dictionary<string, string>();
    private Dictionary<string, string> _llmAgentDic = new Dictionary<string, string>();

    public int PredictWindow { get => _predictWindow; set => _predictWindow = value; }
    public int SpikeDetectionThreshold { get => _spikeDetectionThreshold; set => _spikeDetectionThreshold = value; }
    public double ChangeConfidence { get => _changeConfidence; set => _changeConfidence = value; }
    public int ChangePreTrain { get => _changePreTrain; set => _changePreTrain = value; }
    public int SpikePreTrain { get => _spikePreTrain; set => _spikePreTrain = value; }
    public double SpikeConfidence { get => _spikeConfidence; set => _spikeConfidence = value; }
    public string LlmModelPath { get => _llmModelPath; set => _llmModelPath = value; }
    public string LlmModelFileName { get => _llmModelFileName; set => _llmModelFileName = value; }
    public string LlmContextFileName { get => _llmContextFileName; set => _llmContextFileName = value; }
    public string LlmSystemPrompt { get => _llmSystemPrompt; set => _llmSystemPrompt = value; }
    public int LlmThreads { get => _llmThreads; set => _llmThreads = value; }
    public bool CpuUsageMonitorEnabled { get => _cpuUsageMonitorEnabled; set => _cpuUsageMonitorEnabled = value; }
    public int CpuUsageMonitorSampleIntervalSeconds { get => _cpuUsageMonitorSampleIntervalSeconds; set => _cpuUsageMonitorSampleIntervalSeconds = value; }
    public int LlmSystemPromptTimeout { get => _llmSystemPromptTimeout; set => _llmSystemPromptTimeout = value; }
    public int LlmUserPromptTimeout { get => _llmUserPromptTimeout; set => _llmUserPromptTimeout = value; }
    public int LlmSessionIdleTimeout { get => _llmSessionIdleTimeout; set => _llmSessionIdleTimeout = value; }
    public string LlmReversePrompt { get => _llmReversePrompt; set => _llmReversePrompt = value; }
    public string LlmPromptMode { get => _llmPromptMode; set => _llmPromptMode = value; }
    public Dictionary<string, string> LlmFunctionDic { get => _llmFunctionDic; set => _llmFunctionDic = value; }
    public int LlmCtxSize { get => _llmCtxSize; set => _llmCtxSize = value; }
    public int LlmResponseTokens { get => _llmResponseTokens; set => _llmResponseTokens = value; }
    public int LlmPromptTokens { get => _llmPromptTokens; set => _llmPromptTokens = value; }
    public string LlmVersion { get => _llmVersion; set => _llmVersion = value; }
    public string LlmStartName { get => _llmStartName; set => _llmStartName = value; }
    public int LlmOpenAICtxSize { get => _llmOpenAICtxSize; set => _llmOpenAICtxSize = value; }
    public int LlmSystemOpenAICtxSize { get => _llmSystemOpenAICtxSize; set => _llmSystemOpenAICtxSize = value; }
    public bool StartThisTestLLM { get => _startThisTestLLM; set => _startThisTestLLM = value; }
    public string LlmGptModel { get => _llmGptModel; set => _llmGptModel = value; }
    public bool LlmNoInitMessage { get => _llmNoInitMessage; set => _llmNoInitMessage = value; }
    public bool LlmReportProcess { get => _llmReportProcess; set => _llmReportProcess = value; }
    public string LlmRunnerType { get => _llmRunnerType; set => _llmRunnerType = value; }
    public bool XmlFunctionParsing { get => _xmlFunctionParsing; set => _xmlFunctionParsing = value; }
    public string LlmHFModelID { get => _llmHFModelID; set => _llmHFModelID = value; }
    public string LlmHFKey { get => _llmHFKey; set => _llmHFKey = value; }
    public string LlmEmbedKey { get => _llmEmbedKey; set => _llmEmbedKey = value; }
    public string LlmHFUrl { get => _llmHFUrl; set => _llmHFUrl = value; }
    public string LlmOpenAIUrl { get => _llmOpenAIUrl; set => _llmOpenAIUrl = value; }
    public bool LlmUseHF { get => _llmUseHF; set => _llmUseHF = value; }
    public bool LlmHfSupportsFunctionCalling { get => _llmHfSupportsFunctionCalling; set => _llmHfSupportsFunctionCalling = value; }
    /// <summary>
    /// Upstream provider used by the HuggingFace style API: Auto (default, detected from LlmHFUrl),
    /// OpenRouter, Novita or HuggingFace. Controls provider specific request fields.
    /// </summary>
    public string LlmHfProvider { get => _llmHfProvider; set => _llmHfProvider = value ?? ""; }
    public bool LlmUseToolRoleForFunctionResponses { get => _llmUseToolRoleForFunctionResponses; set => _llmUseToolRoleForFunctionResponses = value; }
    public string LlmHFModelVersion { get => _llmHFModelVersion; set => _llmHFModelVersion = value; }
    public int LlmCtxRatio { get => _llmCtxRatio; set => _llmCtxRatio = value; }
    public int SystemLlmStopAckTimeoutSeconds { get => _systemLlmStopAckTimeoutSeconds; set => _systemLlmStopAckTimeoutSeconds = value; }
    public bool IsStream { get => _isStream; set => _isStream = value; }
    public string EmbeddingModelDir { get => _embeddingModelDir; set => _embeddingModelDir = value; }
    public int EmbeddingModelVecDim { get => _embeddingModelVecDim; set => _embeddingModelVecDim = value; }
    public bool AddSystemRag { get => _addSystemRag; set => _addSystemRag = value; }
    public bool AddFunctionRag { get => _addFunctionRag; set => _addFunctionRag = value; }
    public string OpenSearchKey { get => _openSearchKey; set => _openSearchKey = value; }
    public string OpenSearchUser { get => _openSearchUser; set => _openSearchUser = value; }
    public string OpenSearchDefaultIndex { get => _openSearchDefaultIndex; set => _openSearchDefaultIndex = value; }
    public string OpenSearchUrl { get => _openSearchUrl; set => _openSearchUrl = value; }
    public int OpenSearchHttpTimeoutSeconds { get => _openSearchHttpTimeoutSeconds; set => _openSearchHttpTimeoutSeconds = value; }
    public Dictionary<string, int> OpenSearchIndexTimeoutSeconds { get => _openSearchIndexTimeoutSeconds; set => _openSearchIndexTimeoutSeconds = value ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); }
    public List<string> OpenSearchHybridIndices { get => _openSearchHybridIndices; set => _openSearchHybridIndices = value ?? new List<string>(); }
    public bool OpenSearchHybridRerankEnabled { get => _openSearchHybridRerankEnabled; set => _openSearchHybridRerankEnabled = value; }
    public int OpenSearchHybridCandidateMultiplier { get => _openSearchHybridCandidateMultiplier; set => _openSearchHybridCandidateMultiplier = value; }
    public int OpenSearchHybridMinCandidates { get => _openSearchHybridMinCandidates; set => _openSearchHybridMinCandidates = value; }
    public int OpenSearchHybridRrfK { get => _openSearchHybridRrfK; set => _openSearchHybridRrfK = value; }
    public float OpenSearchHybridVectorWeight { get => _openSearchHybridVectorWeight; set => _openSearchHybridVectorWeight = value; }
    public float OpenSearchHybridLexicalWeight { get => _openSearchHybridLexicalWeight; set => _openSearchHybridLexicalWeight = value; }
    public bool OpenSearchEnableAltQuestionFields { get => _openSearchEnableAltQuestionFields; set => _openSearchEnableAltQuestionFields = value; }
    public string OpenAIApiKey { get => _openAIApiKey; set => _openAIApiKey = value; }
    public string DataRepoId { get => _dataRepoId; set => _dataRepoId = value; }
    public string HFToken { get => _hFToken; set => _hFToken = value; }
    public bool LlmNoThink { get => _llmNoThink; set => _llmNoThink = value; }
    /// <summary>
    /// Logical reasoning level shared by every runner: auto, none, low, medium,
    /// high, xhigh or max. The provider adapter maps it to the wire format the
    /// selected provider/model actually accepts.
    /// </summary>
    public string LlmReasoningEffort { get => _llmReasoningEffort; set => _llmReasoningEffort = LlmReasoningEfforts.Normalize(value); }
    public Dictionary<string, string> LlmRunnerRoutingKeys { get => _llmRunnerRoutingKeys; set => _llmRunnerRoutingKeys = value; }
    public Dictionary<string, bool> SimpleMonitorPromptByRunner { get => _simpleMonitorPromptByRunner; set => _simpleMonitorPromptByRunner = value ?? new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); }
    public string PrimaryMonitorRole { get => _primaryMonitorRole; set => _primaryMonitorRole = value ?? ""; }
    public Dictionary<string, string> PrimaryMonitorRoleByRunner { get => _primaryMonitorRoleByRunner; set => _primaryMonitorRoleByRunner = value ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    public string ExpertPromptProfile { get => _expertPromptProfile; set => _expertPromptProfile = value ?? ""; }
    public Dictionary<string, string> ExpertPromptProfileByToolsId { get => _expertPromptProfileByToolsId; set => _expertPromptProfileByToolsId = value ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    public string ExpertExtraPrompt { get => _expertExtraPrompt; set => _expertExtraPrompt = value ?? ""; }
    public Dictionary<string, string> ExpertExtraPromptByToolsId { get => _expertExtraPromptByToolsId; set => _expertExtraPromptByToolsId = value ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    public string CameraReferenceIdentityName { get => _cameraReferenceIdentityName; set => _cameraReferenceIdentityName = value ?? ""; }
    public string CameraReferenceIdentityImageUrl { get => _cameraReferenceIdentityImageUrl; set => _cameraReferenceIdentityImageUrl = value ?? ""; }
    public string CameraReferenceIdentityInstructions { get => _cameraReferenceIdentityInstructions; set => _cameraReferenceIdentityInstructions = value ?? ""; }
    public string DefaultAgentLocation { get => _defaultAgentLocation; set => _defaultAgentLocation = value; }
    public Dictionary<string, string> LlmAgentDic { get => _llmAgentDic; set => _llmAgentDic = value; }
    public bool EnableAgentFlow { get => _enableAgentFlow; set => _enableAgentFlow = value; }
    public int MaxTokenLengthCap { get => _maxTokenLengthCap; set => _maxTokenLengthCap = value; }
    public int MinTokenLengthCap { get => _minTokenLengthCap; set => _minTokenLengthCap = value; }
    public string EmbeddingProvider { get => _embeddingProvider; set => _embeddingProvider = value; }

    public string EmbeddingApiModel { get => _embeddingApiModel; set => _embeddingApiModel = value; }
    public string EmbeddingApiUrl { get => _embeddingApiUrl; set => _embeddingApiUrl = value; }
    public string ModelSelection { get; set; } = "TimesFM";
    public string PrimaryModelSelection { get; set; } = "TimesFM";
    public string? SecondaryModelSelection { get; set; }
    public Dictionary<string, ModelParameterSet> ModelParameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public ResolvedModelParameters ActiveModelParameters { get; set; } = new();
    public ResolvedModelParameters SecondaryModelParameters { get; set; } = new();

    // Read-only string property for VectorSearchMode
    public string VectorSearchModeStr => VectorSearchModeHelper.ToString(_vectorSearchMode);

    // Enum property for VectorSearchMode
    public VectorSearchMode VectorSearchMode
    {
        get => _vectorSearchMode;
        set => _vectorSearchMode = value;
    }
    public string LlmProvider { get => _llmProvider; set => _llmProvider = value; }
    public int LlmToolCallIdLength { get => _llmToolCallIdLength; set => _llmToolCallIdLength = value; }
    public string LlmToolCallIdPrefix { get => _llmToolCallIdPrefix; set => _llmToolCallIdPrefix = value; }
    /// <summary>
    /// Optional sampling temperature. Null means "omit the field and use the
    /// provider/model default".
    /// </summary>
    public double? LlmTemperature { get => _llmTemperature; set => _llmTemperature = value; }
    /// <summary>
    /// Optional nucleus sampling value. Null means "omit the field and use the
    /// provider/model default".
    /// </summary>
    public double? LlmTopP { get => _llmTopP; set => _llmTopP = value; }
    public string LlmSpaceModelID { get => _llmSpaceModelID; set => _llmSpaceModelID = value; }
    public global::System.Decimal PromptCacheDiscountFraction { get => _promptCacheDiscountFraction; set => _promptCacheDiscountFraction = value; }
    public global::System.Decimal CompletionCostMultiplier { get => _completionCostMultiplier; set => _completionCostMultiplier = value; }
    public global::System.Int32 MaxFunctionCallsInARow { get => _maxFunctionCallsInARow; set => _maxFunctionCallsInARow = value; }
    public global::System.Boolean NoNShot { get => _noNShot; set => _noNShot = value; }
    public global::System.Boolean LlmUseInlineImageData { get => _llmUseInlineImageData; set => _llmUseInlineImageData = value; }
    public global::System.Boolean LlmUseCacheHttpImageUrls { get => _llmUseCacheHttpImageUrls; set => _llmUseCacheHttpImageUrls = value; }
    public global::System.Boolean LlmAllowSystemMessagesAfterFirst { get => _llmAllowSystemMessagesAfterFirst; set => _llmAllowSystemMessagesAfterFirst = value; }
    public string GptModelVersion { get => _gptModelVersion; set => _gptModelVersion = value; }
    public global::System.Int32 HfRetryMaxAttempts { get => _hfRetryMaxAttempts; set => _hfRetryMaxAttempts = value; }
    public global::System.Int32 HfRetryDelaySeconds { get => _hfRetryDelaySeconds; set => _hfRetryDelaySeconds = value; }
    public global::System.Int32 HfRequestTimeoutSeconds { get => _hfRequestTimeoutSeconds; set => _hfRequestTimeoutSeconds = value; }

    // Remote Cache Configuration
    public RemoteCacheConfig RemoteCache { get; set; } = new();

    // Set from string using helper
    public void SetVectorSearchModeFromString(string value)
    {
        _vectorSearchMode = VectorSearchModeHelper.Parse(value);
    }

    /// <summary>
    /// Creates a copy of these parameters that can be modified for a single
    /// session without affecting the shared configuration. Collection and
    /// model-parameter members are copied so per-session overrides (for
    /// example BYOK provider settings) cannot mutate global state.
    /// </summary>
    public MLParams Clone()
    {
        var clone = (MLParams)MemberwiseClone();
        clone._openSearchIndexTimeoutSeconds = new Dictionary<string, int>(_openSearchIndexTimeoutSeconds ?? new(), StringComparer.OrdinalIgnoreCase);
        clone._openSearchHybridIndices = new List<string>(_openSearchHybridIndices ?? new());
        clone._llmRunnerRoutingKeys = new Dictionary<string, string>(_llmRunnerRoutingKeys ?? new(), StringComparer.Ordinal);
        clone._simpleMonitorPromptByRunner = new Dictionary<string, bool>(_simpleMonitorPromptByRunner ?? new(), StringComparer.OrdinalIgnoreCase);
        clone._primaryMonitorRoleByRunner = new Dictionary<string, string>(_primaryMonitorRoleByRunner ?? new(), StringComparer.OrdinalIgnoreCase);
        clone._expertPromptProfileByToolsId = new Dictionary<string, string>(_expertPromptProfileByToolsId ?? new(), StringComparer.OrdinalIgnoreCase);
        clone._expertExtraPromptByToolsId = new Dictionary<string, string>(_expertExtraPromptByToolsId ?? new(), StringComparer.OrdinalIgnoreCase);
        clone._llmFunctionDic = new Dictionary<string, string>(_llmFunctionDic ?? new());
        clone._llmAgentDic = new Dictionary<string, string>(_llmAgentDic ?? new());
        clone.ModelParameters = new Dictionary<string, ModelParameterSet>(ModelParameters ?? new(), StringComparer.OrdinalIgnoreCase);
        clone.ActiveModelParameters = ActiveModelParameters?.Clone() ?? new ResolvedModelParameters();
        clone.SecondaryModelParameters = SecondaryModelParameters?.Clone() ?? new ResolvedModelParameters();
        var remoteCache = RemoteCache ?? new RemoteCacheConfig();
        clone.RemoteCache = new RemoteCacheConfig
        {
            Enabled = remoteCache.Enabled,
            Type = remoteCache.Type,
            BaseUrl = remoteCache.BaseUrl,
            ApiKey = remoteCache.ApiKey,
            TimeoutSeconds = remoteCache.TimeoutSeconds,
            RetryAttempts = remoteCache.RetryAttempts
        };
        return clone;
    }

    public override string ToString()
    {
        return $"MLParams(ModelSelection={ModelSelection}, PrimaryModelSelection={PrimaryModelSelection}, SecondaryModelSelection={SecondaryModelSelection}, LlmRunnerType={LlmRunnerType}, LlmProvider={LlmProvider}, LlmGptModel={LlmGptModel}, EmbeddingProvider={EmbeddingProvider}, EmbeddingModelDir={EmbeddingModelDir}, EmbeddingModelVecDim={EmbeddingModelVecDim}, OpenSearchUrl={OpenSearchUrl}, OpenSearchDefaultIndex={OpenSearchDefaultIndex}, OpenSearchUser={OpenSearchUser}, LlmThreads={LlmThreads}, MaxTokenLengthCap={MaxTokenLengthCap}, MinTokenLengthCap={MinTokenLengthCap}, PredictWindow={PredictWindow}, VectorSearchMode={VectorSearchModeStr}, Keys=<redacted>)";
    }
}

public class ModelParameterSet
{
    public double? ChangeConfidence { get; set; }
    public double? SpikeConfidence { get; set; }
    public int? ChangePreTrain { get; set; }
    public int? SpikePreTrain { get; set; }
    public int? PredictWindow { get; set; }
    public int? SpikeDetectionThreshold { get; set; }
    public TimesFmSettingsConfig? TimesFmSettings { get; set; }
    public TimesFmSettingsConfig? TimesFmChangeSettings { get; set; }
    public TimesFmSettingsConfig? TimesFmSpikeSettings { get; set; }
}

public class ResolvedModelParameters
{
    public double ChangeConfidence { get; set; }
    public double SpikeConfidence { get; set; }
    public int ChangePreTrain { get; set; }
    public int SpikePreTrain { get; set; }
    public int PredictWindow { get; set; }
    public int SpikeDetectionThreshold { get; set; }
    public TimesFmResolvedSettings TimesFmChangeSettings { get; set; } = new();
    public TimesFmResolvedSettings TimesFmSpikeSettings { get; set; } = new();

    public ResolvedModelParameters Clone()
    {
        return new ResolvedModelParameters
        {
            ChangeConfidence = ChangeConfidence,
            SpikeConfidence = SpikeConfidence,
            ChangePreTrain = ChangePreTrain,
            SpikePreTrain = SpikePreTrain,
            PredictWindow = PredictWindow,
            SpikeDetectionThreshold = SpikeDetectionThreshold,
            TimesFmChangeSettings = TimesFmChangeSettings?.Clone() ?? new TimesFmResolvedSettings(),
            TimesFmSpikeSettings = TimesFmSpikeSettings?.Clone() ?? new TimesFmResolvedSettings()
        };
    }
}

public class TimesFmSettingsConfig
{
    public int? RunLength { get; set; }
    public int? KOfNK { get; set; }
    public int? KOfNN { get; set; }
    public double? MadAlpha { get; set; }
    public double? MinBandAbs { get; set; }
    public double? MinBandRel { get; set; }
    public int? RollSigmaWindow { get; set; }
    public int? BaselineWindow { get; set; }
    public int? SigmaCooldown { get; set; }
    public double? MinRelShift { get; set; }
    public int? SampleRows { get; set; }
    public double? NearMissFraction { get; set; }
    public bool? LogJson { get; set; }
}

public class TimesFmResolvedSettings
{
    public int RunLength { get; set; } = 3;
    public int KOfNK { get; set; } = 6;
    public int KOfNN { get; set; } = 12;
    public double MadAlpha { get; set; } = 1.0;
    public double MinBandAbs { get; set; } = 5.0;
    public double MinBandRel { get; set; } = 0.15;
    public int RollSigmaWindow { get; set; } = 60;
    public int BaselineWindow { get; set; } = 120;
    public int SigmaCooldown { get; set; } = 30;
    public double MinRelShift { get; set; } = 0.20;
    public int SampleRows { get; set; } = 6;
    public double NearMissFraction { get; set; } = 0.10;
    public bool LogJson { get; set; } = true;

    public TimesFmResolvedSettings Clone()
    {
        return new TimesFmResolvedSettings
        {
            RunLength = RunLength,
            KOfNK = KOfNK,
            KOfNN = KOfNN,
            MadAlpha = MadAlpha,
            MinBandAbs = MinBandAbs,
            MinBandRel = MinBandRel,
            RollSigmaWindow = RollSigmaWindow,
            BaselineWindow = BaselineWindow,
            SigmaCooldown = SigmaCooldown,
            MinRelShift = MinRelShift,
            SampleRows = SampleRows,
            NearMissFraction = NearMissFraction,
            LogJson = LogJson
        };
    }
}
