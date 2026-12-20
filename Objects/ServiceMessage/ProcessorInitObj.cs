

namespace NetworkMonitor.Objects.ServiceMessage
{
    public class ProcessorInitObj : IBackendSignedMessage, IRawSignedMessage

    {
        public ProcessorInitObj() { }
        private List<MonitorIP> _monitorIPs = new List<MonitorIP>();

        private List<MonitorPingInfo> _savedMonitorPingInfos = new List<MonitorPingInfo>();

        private PingParams? _pingParams;
        private bool _isProcessorReady = false;
        private bool _reset = false;
        private bool _totalReset = false;
        private string _appID = "";
        private string _authKey = "";
        private string _authKeySignature = "";
        private string _backendSignature = "";

        private string _rabbitHostName = "";
        private int _rabbitPort;
        private int _rabbitTopologyVersion;

        public List<MonitorIP> MonitorIPs { get => _monitorIPs; set => _monitorIPs = value; }
        public List<MonitorPingInfo> SavedMonitorPingInfos { get => _savedMonitorPingInfos; set => _savedMonitorPingInfos = value; }
        public PingParams? PingParams { get => _pingParams; set => _pingParams = value; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool RequestHostConfig { get; set; }
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public System.DateTimeOffset? OldestDateStartedUtc { get; set; }
        public bool IsProcessorReady { get => _isProcessorReady; set => _isProcessorReady = value; }
        public bool Reset { get => _reset; set => _reset = value; }
        public bool TotalReset { get => _totalReset; set => _totalReset = value; }
        public string AppID { get => _appID; set => _appID = value; }
        public string AuthKey { get => _authKey; set => _authKey = value; }
        public string AuthKeySignature { get => _authKeySignature; set => _authKeySignature = value; }
        public string BackendSignature { get => _backendSignature; set => _backendSignature = value; }

        /// <summary>Exact received <c>data</c> JSON, used for signature verification.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? RawSignedDataJson { get; set; }
        /// <summary>Current backend alert flags for this AppID; omitted when absent.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public List<MonitorAlertStateObj>? MonitorAlertStates { get; set; }
        public string RabbitHostName { get => _rabbitHostName; set => _rabbitHostName = value; }
        public int RabbitPort { get => _rabbitPort; set => _rabbitPort = value; }
        public int RabbitTopologyVersion { get => _rabbitTopologyVersion; set => _rabbitTopologyVersion = value; }
    }
}
