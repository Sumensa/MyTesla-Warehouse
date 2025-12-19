namespace Maui_L_M_System.Configuration
{
    public class DatabaseConfiguration
    {
        public string ConnectionString { get; set; } = string.Empty;
        public bool AutoCreateTables { get; set; } = true;
        public int CommandTimeout { get; set; } = 30;
    }
}