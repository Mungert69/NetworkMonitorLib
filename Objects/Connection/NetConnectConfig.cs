using System;
using Microsoft.Extensions.Configuration;
using NetworkMonitor.Objects;
using NetworkMonitor.Objects.Factory;
using NetworkMonitor.Connection;
using NetworkMonitor.Utils.Helpers;
using NetworkMonitor.Objects.Repository.Helpers;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;


namespace NetworkMonitor.Connection
{
    public class NetConnectConfig : INotifyPropertyChanged
    {

        private SystemUrl _localSystemUrl = new SystemUrl();
        private string _appID = "";
        private string _appName = "";
        private string _pType = string.Empty;
        private string _appDataDirectory;
        private string _nativeLibDir = string.Empty;
        private string _googleSearchApiKey;
        private string _googleSearchApiCxID;

        public event Func<SystemUrl, Task>? OnSystemUrlChangedAsync;
        public event Func<string, Task>? OnAppIDChangedAsync;
        public event Func<Task>? OnAuthCompleteAsync;



        public SystemUrl LocalSystemUrl
        {
            get => _localSystemUrl;
            private set
            {
                if (_localSystemUrl != value)
                {
                    _localSystemUrl = value;
                    OnPropertyChanged();
                }
            }
        }

        public string AppID
        {
            get => _appID;
            private set
            {
                if (_appID != value)
                {
                    _appID = value;
                    ExceptionHelper.AppID = AppID;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>Build platform identifier reported when this processor registers.</summary>
        public string PType
        {
            get => _pType;
            set => _pType = value?.Trim() ?? string.Empty;
        }

        public async Task SetLocalSystemUrlAsync(SystemUrl value)
        {

            if (OnSystemUrlChangedAsync != null)
            {
                await OnSystemUrlChangedAsync(value);
            }
            LocalSystemUrl = value;
            if (value != null)
            {
                RabbitPassword = value.RabbitPassword ?? string.Empty;
            }
        }

        public async Task AuthComplete()
        {

            if (OnAuthCompleteAsync != null)
            {
                await OnAuthCompleteAsync();
            }
        }

        public async Task SetAppIDAsync(string value)
        {

            if (OnAppIDChangedAsync != null)
            {
                await OnAppIDChangedAsync(value);
            }
            AppID = value;

        }

        private int _maxTaskQueueSize;
        private string _oqsProviderPath = "";
        private string _commandPath = "";
        private bool _loadChromium = false;
        private string _oqsProviderPathReadOnly = "";
        private string _opensslVersion = "openssl-3.5.2";
        private string _clientAuthUrl = "";
        private string _authKey = "";
        private string _baseFusionAuthURL = "";
        private string _clientId = "";
        private string _owner = "";
        private string _monitorLocation = "Not set - ffffff";
        private string _loadServer = $"loadserver.{AppConstants.AppDomain}";
        private string _serviceServer = $"monitorsrv.{AppConstants.AppDomain}";
        private string _chatServer = $"chatsrv.{AppConstants.AppDomain}";
        private bool _isChatMode = false;
        private string _llmTypeMode = "limited";
        private int _maxRetries = 3;
        private string _serviceDomain = AppConstants.AppDomain;
        private string _osPlatform = "linux";
        private bool _isRestrictedPublishPerm = true;
        private List<string> _endpointTypes = new List<string>();
        private List<string> _disabledEndpointTypes = new List<string>();
        private List<string> _disabledCommands = new List<string>();
        private string _defaultEndpointType = "imcp";
        private bool _useDefaultEndpointType = false;
        private int _cmdReturnDataLineLimit = 100;
        private bool _forceHeadless = false;
        private int _retryDelayMilliseconds = 10000;
        private string _transcribeAudioUrl;
        private AgentUserFlow _agentUserFlow = new AgentUserFlow();
        private List<FilterStrategyConfig> _filterStrategies = new List<FilterStrategyConfig>();
        private string _rabbitPassword = string.Empty;
        private DeviceContext _deviceContext = new DeviceContext();
        private int _rabbitTopologyVersion = ProcessorRabbitTopology.LegacyVersion;


        public int MaxTaskQueueSize
        {
            get => _maxTaskQueueSize;
            set => SetProperty(ref _maxTaskQueueSize, value);
        }

        public string OqsProviderPath
        {
            get => _oqsProviderPath;
            set => SetProperty(ref _oqsProviderPath, value);
        }

        public string ClientAuthUrl
        {
            get => _clientAuthUrl;
            set => SetProperty(ref _clientAuthUrl, value);
        }

        public string AuthKey
        {
            get => _authKey;
            set => SetProperty(ref _authKey, value);
        }

        public string BaseFusionAuthURL
        {
            get => _baseFusionAuthURL;
            set => SetProperty(ref _baseFusionAuthURL, value);
        }

        public string ClientId
        {
            get => _clientId;
            set => SetProperty(ref _clientId, value);
        }

        public string Owner
        {
            get => _owner;
            set => SetProperty(ref _owner, value);
        }

        public string MonitorLocation
        {
            get => _monitorLocation;
            set => SetProperty(ref _monitorLocation, value);
        }

        public AgentUserFlow AgentUserFlow
        {
            get => _agentUserFlow;
            set => SetProperty(ref _agentUserFlow, value);
        }
        public string LoadServer { get => _loadServer; set => _loadServer = value; }

        public string ServiceDomain { get => _serviceDomain; set => _serviceDomain = value; }
        public string OSPlatform
        {
            get => _osPlatform;
            set => SetProperty(ref _osPlatform, string.IsNullOrWhiteSpace(value) ? "linux" : value.Trim().ToLowerInvariant());
        }
        public string ServiceServer { get => _serviceServer; set => _serviceServer = value; }
        public bool IsRestrictedPublishPerm { get => _isRestrictedPublishPerm; set => _isRestrictedPublishPerm = value; }
        public string OpensslVersion { get => _opensslVersion; set => _opensslVersion = value; }
        public string OqsProviderPathReadOnly { get => _oqsProviderPathReadOnly; }
        public List<string> EndpointTypes { get => _endpointTypes; set => _endpointTypes = value; }

        public List<string> DisabledEndpointTypes { get => _disabledEndpointTypes; set => _disabledEndpointTypes = value; }
        public string DefaultEndpointType { get => _defaultEndpointType; set => _defaultEndpointType = value; }
        public bool UseDefaultEndpointType { get => _useDefaultEndpointType; set => _useDefaultEndpointType = value; }
        public List<string> DisabledCommands { get => _disabledCommands; set => _disabledCommands = value; }
        public int CmdReturnDataLineLimit { get => _cmdReturnDataLineLimit; set => _cmdReturnDataLineLimit = value; }
        public int MaxRetries { get => _maxRetries; set => _maxRetries = value; }

        public string CommandPath { get => _commandPath; set => _commandPath = value; }
        public bool LoadChromium { get => _loadChromium; set => _loadChromium = value; }

        public string RabbitPassword
        {
            get => _rabbitPassword;
            set
            {
                var newValue = value ?? string.Empty;
                if (_rabbitPassword != newValue)
                {
                    _rabbitPassword = newValue;
                    if (LocalSystemUrl != null)
                    {
                        LocalSystemUrl.RabbitPassword = newValue;
                    }
                    OnPropertyChanged();
                }
            }
        }

        public List<FilterStrategyConfig> FilterStrategies
        {
            get => _filterStrategies;
            set => SetProperty(ref _filterStrategies, value);
        }
        public DeviceContext DeviceContext
        {
            get => _deviceContext;
            set => SetProperty(ref _deviceContext, value ?? new DeviceContext());
        }
        public string GoogleSearchApiKey { get => _googleSearchApiKey; set => _googleSearchApiKey = value; }
        public string GoogleSearchApiCxID { get => _googleSearchApiCxID; set => _googleSearchApiCxID = value; }
        public bool ForceHeadless { get => _forceHeadless; set => _forceHeadless = value; }
        public int RetryDelayMilliseconds { get => _retryDelayMilliseconds; set => _retryDelayMilliseconds = value; }
        public string ChatServer { get => _chatServer; set => _chatServer = value; }
        public bool IsChatMode { get => _isChatMode; set => _isChatMode = value; }
        /// <summary>
        /// Selects which LLM runner types the chat UI offers. "full" exposes all
        /// runner types; "limited" exposes only TurboLLM and ByokLLM (default).
        /// </summary>
        public string LlmTypeMode { get => _llmTypeMode; set => _llmTypeMode = string.IsNullOrWhiteSpace(value) ? "limited" : value.Trim(); }
        public string TranscribeAudioUrl { get => _transcribeAudioUrl; set => _transcribeAudioUrl = value; }
        public string NativeLibDir { get => _nativeLibDir; }
        public string AppName { get => _appName; set => _appName = value; }
        public int RabbitTopologyVersion
        {
            get => _rabbitTopologyVersion;
            set => SetProperty(
                ref _rabbitTopologyVersion,
                ProcessorRabbitTopology.NormalizeVersion(value));
        }
        // Runtime-negotiated topology. This is deliberately not loaded from or
        // persisted to configuration: capability does not imply successful ACLs.
        public int ActiveRabbitTopologyVersion { get; set; } = ProcessorRabbitTopology.LegacyVersion;
        public bool IsQuantumCapable { get; set; } = true;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected void SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(storage, value))
            {
                return;
            }

            storage = value;
            OnPropertyChanged(propertyName);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public NetConnectConfig(IConfiguration config, string appDataDirectory, string nativeLibDir = "")
        {
            try
            {
#pragma warning disable IL2026
                GetConfigHelper.Initialize(config);

                _appDataDirectory = appDataDirectory;
                _nativeLibDir = nativeLibDir;
                AppID = config["AppID"] ?? "";
                IsQuantumCapable = bool.TryParse(config["IsQuantumCapable"], out bool quantumCapable)
                    ? quantumCapable : true;
                RabbitTopologyVersion = int.TryParse(
                    config["RabbitTopologyVersion"],
                    out int rabbitTopologyVersion)
                    ? rabbitTopologyVersion
                    : ProcessorRabbitTopology.Version;
                BaseFusionAuthURL = config["BaseFusionAuthURL"] ?? "";
                ClientId = config["ClientId"] ?? "";
                var rabbitPassword = GetConfigHelper.GetConfigValue(config, "LocalSystemUrl:RabbitPassword", "");
                if (string.IsNullOrWhiteSpace(rabbitPassword))
                {
                    rabbitPassword = GetConfigHelper.GetConfigValue(config, "RabbitPassword", "");
                }


                LocalSystemUrl = new SystemUrl
                {
                    ExternalUrl = config["LocalSystemUrl:ExternalUrl"] ?? "",
                    IPAddress = config["LocalSystemUrl:IPAddress"] ?? "",
                    RabbitHostName = config["LocalSystemUrl:RabbitHostName"] ?? "",
                    RabbitPort = ushort.TryParse(config["LocalSystemUrl:RabbitPort"], out ushort rabbitPort) ? rabbitPort : (ushort)55671,
                    RabbitInstanceName = config["LocalSystemUrl:RabbitInstanceName"] ?? "",
                    RabbitUserName = config["LocalSystemUrl:RabbitUserName"] ?? "",
                    RabbitPassword = rabbitPassword,
                    RabbitVHost = config["LocalSystemUrl:RabbitVHost"] ?? "",
                    RequirePublisherUserId = bool.TryParse(
                        config["RequirePublisherUserId"] ?? config["LocalSystemUrl:RequirePublisherUserId"],
                        out bool requirePublisherUserId)
                        ? requirePublisherUserId
                        : true,
                    EnableMqttProcessorIngress = bool.TryParse(
                        config["EnableMqttProcessorIngress"] ?? config["LocalSystemUrl:EnableMqttProcessorIngress"],
                        out bool enableMqttProcessorIngress) && enableMqttProcessorIngress,
                    MaxLoad = int.TryParse(config["LocalSystemUrl:MaxLoad"], out int maxLoad) ? maxLoad : 1500,
                    MaxRuntime = int.TryParse(config["LocalSystemUrl:MaxRuntime"], out int maxRuntime) ? maxRuntime : 60,
                    // Default to true unless explicitly set at SystemUrl level
                    UseTls = bool.TryParse(config["LocalSystemUrl:UseTls"], out bool localUseTlsVal) ? localUseTlsVal : true,
                };

                RabbitPassword = LocalSystemUrl.RabbitPassword;


                AppName = config["AppName"] ?? "";
                LoadServer = config["LoadServer"] ?? $"loadserver.{AppConstants.AppDomain}";
                ServiceServer = config["ServiceServer"] ?? $"monitorsrv.{AppConstants.AppDomain}";
                ChatServer = config["ChatServer"] ?? $"chatsrv.{AppConstants.AppDomain}";
                FilterStrategies = config.GetSection("FilterStrategies").Get<List<FilterStrategyConfig>>() ?? new List<FilterStrategyConfig>();

                MaxTaskQueueSize = int.TryParse(config["MaxTaskQueueSize"], out int maxTaskQueueSize) ? maxTaskQueueSize : 100;
                MaxRetries = int.TryParse(config["MaxRetries"], out int maxRetries) ? maxRetries : 3;

                OqsProviderPath = config["OqsProviderPath"] ?? "";
                CommandPath = config["CommandPath"] ?? "";
                TranscribeAudioUrl = config["TranscribeAudioUrl"] ?? "";
                OqsProviderPath = FixDirPath(OqsProviderPath);
                CommandPath = FixDirPath(CommandPath);
                _oqsProviderPathReadOnly = OqsProviderPath;
                LoadChromium = bool.TryParse(config["LoadChromium"], out bool loadChromium) ? loadChromium : false;
                IsChatMode = bool.TryParse(config["IsChatMode"], out bool isChatMode) ? isChatMode : false;
                LlmTypeMode = config["LlmTypeMode"] ?? "limited";

                CmdReturnDataLineLimit = int.TryParse(config["CmdReturnDataLineLimit"], out int cmdReturnDataLineLimit) ? cmdReturnDataLineLimit : 100;
                RetryDelayMilliseconds = int.TryParse(config["RetryDelayMilliseconds"], out int retryDelayMilliseconds) ? retryDelayMilliseconds : 10000;
                OpensslVersion = config["OpensslVersion"] ?? "openssl";
                AuthKey = GetConfigHelper.GetConfigValue(config, "AuthKey", "");
                DisabledEndpointTypes = config.GetSection("DisabledEndpointTypes").Get<List<string>>() ?? new List<string>();
                DisabledCommands = config.GetSection("DisabledCommands").Get<List<string>>() ?? new List<string>();

                EndpointTypes = EndPointTypeFactory.GetEnabledEndPoints(DisabledEndpointTypes);
                OSPlatform = config["OSPlatform"] ?? "linux";
                DefaultEndpointType = config["DefaultEndpointType"] ?? "icmp";
                UseDefaultEndpointType = bool.TryParse(config["UseDefaultEndpointType"], out bool useDefaultEndpointType) ? useDefaultEndpointType : false;
                ServiceDomain = config["ServiceDomain"] ?? AppConstants.AppDomain;
                IsRestrictedPublishPerm = bool.TryParse(config["IsRestrictedPublishPerm"], out bool restrictedPublishPerm) ? restrictedPublishPerm : false;
                AgentUserFlow.IsAuthorized = bool.TryParse(config["AgentUserFlow:IsAuthorized"], out bool isAuthorized) ? isAuthorized : false;
                AgentUserFlow.IsLoggedInWebsite = bool.TryParse(config["AgentUserFlow:IsLoggedInWebsite"], out bool isLoggedInWebsite) ? isLoggedInWebsite : false;
                AgentUserFlow.IsHostsAdded = bool.TryParse(config["AgentUserFlow:IsHostsAdded"], out bool isHostsAddded) ? isHostsAddded : false;
                AgentUserFlow.IsChatOpened = bool.TryParse(config["AgentUserFlow:IsChatOpened"], out bool isChatOpened) ? isChatOpened : false;
                ForceHeadless = bool.TryParse(config["ForceHeadless"], out bool forceHeadless) ? forceHeadless : false;
                Owner = config["Owner"] ?? "";
                MonitorLocation = config["MonitorLocation"] ?? "Not set - ffffff";
                DeviceContext = config.GetSection("DeviceContext").Get<DeviceContext>() ?? new DeviceContext();
                if (string.IsNullOrWhiteSpace(MonitorLocation) || MonitorLocation.StartsWith("Not set", StringComparison.OrdinalIgnoreCase))
                {
                    MonitorLocation = DeviceContextHelper.BuildMonitorLocation(DeviceContext, MonitorLocation);
                }
                GoogleSearchApiKey = config["GoogleSearchApiKey"] ?? "Not set";
                GoogleSearchApiCxID = config["GoogleSearchApiCxID"] ?? "Not set";
#pragma warning restore IL2026
            }
            catch (Exception ex)
            {
                Console.WriteLine($" Error : Could not load config to NetConnectConfig . Error was : {ex.Message}");
            }
        }


        public string FixDirPath(string path)
        {
            if (!path.Contains(_appDataDirectory))
            {
                string[] pathComponents = path.Trim('/').Split('/');

                string fullPath = _appDataDirectory;
                foreach (var component in pathComponents)
                {
                    fullPath = Path.Combine(fullPath, component);
                }
                path = fullPath;
                System.Diagnostics.Debug.WriteLine($" Updated file path to : {path}");


            }
            path = path.TrimEnd('/') + "/";

            return path;
        }
    }
}
