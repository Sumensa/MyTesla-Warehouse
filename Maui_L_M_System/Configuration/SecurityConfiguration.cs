namespace Maui_L_M_System.Configuration
{
    public class SecurityConfiguration
    {
        public TimeSpan SessionTimeout { get; set; } = TimeSpan.FromHours(2);
        public int MaxLoginAttempts { get; set; } = 3;
        public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);
    }
}