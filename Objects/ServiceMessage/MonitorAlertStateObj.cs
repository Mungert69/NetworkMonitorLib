namespace NetworkMonitor.Objects.ServiceMessage
{
    /// <summary>Current backend alert state for one monitor in a ProcessorInit snapshot.</summary>
    public class MonitorAlertStateObj
    {
        public int MonitorIPID { get; set; }
        public bool AlertFlag { get; set; }
    }
}
