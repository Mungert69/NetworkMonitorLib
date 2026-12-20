
namespace NetworkMonitor.Objects.ServiceMessage
{
    public class ProcessorQueueDicObj : IBackendSignedMessage, IRawSignedMessage
    {
        public ProcessorQueueDicObj() { }
        private List<UpdateMonitorIP> _monitorIPs = new List<UpdateMonitorIP>();
        private string _userId = "";
        private string _authKey = "";
        private string _backendSignature = "";


        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
        public bool ReplaceAllHosts { get; set; }
        public List<UpdateMonitorIP> MonitorIPs { get => _monitorIPs; set => _monitorIPs = value; }
        public string UserId { get => _userId; set => _userId = value; }
        public string AuthKey { get => _authKey; set => _authKey = value; }
        public string BackendSignature { get => _backendSignature; set => _backendSignature = value; }

        /// <summary>Exact received <c>data</c> JSON, used for signature verification.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? RawSignedDataJson { get; set; }
        /// <summary>Current backend alert flags for this AppID; omitted when absent.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public List<MonitorAlertStateObj>? MonitorAlertStates { get; set; }
    }
}
