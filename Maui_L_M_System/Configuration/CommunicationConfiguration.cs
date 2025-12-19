namespace Maui_L_M_System.Configuration
{
    public class CommunicationConfiguration
    {
        public int DefaultTimeout { get; set; } = 5000;
        public int MaxReconnectAttempts { get; set; } = 3;
        public int ReconnectInterval { get; set; } = 3000;
        public int HeartbeatInterval { get; set; } = 10000;
    }
}