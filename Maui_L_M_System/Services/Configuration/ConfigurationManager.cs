using Microsoft.Extensions.Configuration;
using System.Reflection;

namespace Maui_L_M_System.Services.Configuration
{
    public class ConfigurationManager : IConfigurationManager
    {
        private IConfiguration _configuration;
        
        public ConfigurationManager()
        {
            LoadConfiguration();
        }
        
        public T GetValue<T>(string key, T defaultValue = default)
        {
            return _configuration.GetValue<T>(key, defaultValue);
        }
        
        public IConfigurationSection GetSection(string key)
        {
            return _configuration.GetSection(key);
        }
        
        public void Bind<T>(string key, T instance) where T : class
        {
            _configuration.GetSection(key).Bind(instance);
        }
        
        public string GetConnectionString(string name)
        {
            return _configuration.GetConnectionString(name);
        }
        
        public void Reload()
        {
            LoadConfiguration();
        }
        
        private void LoadConfiguration()
        {
            var builder = new ConfigurationBuilder();
            
            try
            {
                // 尝试从嵌入资源加载配置
                var assembly = Assembly.GetExecutingAssembly();
                using var stream = assembly.GetManifestResourceStream("Maui_L_M_System.appsettings.json");
                
                if (stream != null)
                {
                    builder.AddJsonStream(stream);
                }
                else
                {
                    // 如果嵌入资源不可用，使用默认配置
                    builder.AddInMemoryCollection(GetDefaultConfiguration());
                }
            }
            catch
            {
                // 如果加载失败，使用默认配置
                builder.AddInMemoryCollection(GetDefaultConfiguration());
            }
            
            _configuration = builder.Build();
        }
        
        private Dictionary<string, string> GetDefaultConfiguration()
        {
            return new Dictionary<string, string>
            {
                ["Database:ConnectionString"] = "LaboratoryManagement.db",
                ["Database:AutoCreateTables"] = "true",
                ["Database:CommandTimeout"] = "30",
                ["Communication:DefaultTimeout"] = "5000",
                ["Communication:MaxReconnectAttempts"] = "3",
                ["Communication:ReconnectInterval"] = "3000",
                ["Communication:HeartbeatInterval"] = "10000",
                ["DataRetention:DefaultRetentionDays"] = "30",
                ["DataRetention:CleanupInterval"] = "24:00:00",
                ["DataRetention:MaxHistoricalRecords"] = "1000000",
                ["Monitoring:SamplingInterval"] = "1000",
                ["Monitoring:MaxConcurrentConnections"] = "10",
                ["Monitoring:BufferSize"] = "1024",
                ["Logging:LogLevel:Default"] = "Information",
                ["Logging:LogLevel:Microsoft"] = "Warning",
                ["Logging:LogPath"] = "logs/",
                ["Logging:MaxLogFiles"] = "10",
                ["Logging:MaxLogSizeBytes"] = "10485760",
                ["Security:SessionTimeout"] = "02:00:00",
                ["Security:MaxLoginAttempts"] = "3",
                ["Security:LockoutDuration"] = "00:15:00"
            };
        }
    }
}