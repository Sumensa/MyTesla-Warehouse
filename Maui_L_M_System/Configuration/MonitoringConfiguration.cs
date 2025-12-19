namespace Maui_L_M_System.Configuration
{
    public class MonitoringConfiguration
    {
        public int SamplingInterval { get; set; } = 1000;
        public int DataRetentionDays { get; set; } = 30;
        public bool EnableAlerts { get; set; } = true;
        public double AlertThreshold { get; set; } = 5.0;
        public int MaxConcurrentConnections { get; set; } = 10;
        public int BufferSize { get; set; } = 1024;
    }
}