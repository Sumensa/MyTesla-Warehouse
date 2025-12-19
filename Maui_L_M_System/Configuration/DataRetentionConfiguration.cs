namespace Maui_L_M_System.Configuration
{
    public class DataRetentionConfiguration
    {
        public int DefaultRetentionDays { get; set; } = 30;
        public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(24);
        public long MaxHistoricalRecords { get; set; } = 1000000;
    }
}