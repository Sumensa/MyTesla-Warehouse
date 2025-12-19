using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using DB_Core.Interfaces;
using System.Text.Json;

namespace Maui_L_M_System.Services
{
    public interface IConfigurationService
    {
        Task<T> GetConfigurationAsync<T>(string key, T defaultValue = default);
        Task SetConfigurationAsync<T>(string key, T value);
        Task<Dictionary<string, object>> GetAllConfigurationsAsync();
        Task InitializeDefaultConfigurationsAsync();
    }

    public class ConfigurationService : IConfigurationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ConfigurationService> _logger;
        private readonly Dictionary<string, object> _configCache;
        private readonly SemaphoreSlim _cacheLock;

        public ConfigurationService(IUnitOfWork unitOfWork, ILogger<ConfigurationService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _configCache = new Dictionary<string, object>();
            _cacheLock = new SemaphoreSlim(1, 1);
        }

        public async Task<T> GetConfigurationAsync<T>(string key, T defaultValue = default)
        {
            await _cacheLock.WaitAsync();
            try
            {
                // 先检查缓存
                if (_configCache.TryGetValue(key, out var cachedValue))
                {
                    return (T)cachedValue;
                }

                // 从数据库读取
                var configRepo = _unitOfWork.GetRepository<SystemConfiguration>();
                var config = await configRepo.GetByIdAsync(key);
                
                if (config != null)
                {
                    var value = JsonSerializer.Deserialize<T>(config.Value);
                    _configCache[key] = value;
                    return value;
                }

                // 返回默认值并缓存
                _configCache[key] = defaultValue;
                return defaultValue;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting configuration for key: {Key}", key);
                return defaultValue;
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        public async Task SetConfigurationAsync<T>(string key, T value)
        {
            await _cacheLock.WaitAsync();
            try
            {
                var configRepo = _unitOfWork.GetRepository<SystemConfiguration>();
                var config = await configRepo.GetByIdAsync(key);
                
                var jsonValue = JsonSerializer.Serialize(value);
                
                if (config != null)
                {
                    config.Value = jsonValue;
                    config.UpdatedAt = DateTime.UtcNow;
                    await configRepo.UpdateAsync(config);
                }
                else
                {
                    config = new SystemConfiguration
                    {
                        Key = key,
                        Value = jsonValue,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await configRepo.AddAsync(config);
                }

                await _unitOfWork.SaveChangesAsync();
                
                // 更新缓存
                _configCache[key] = value;
                
                _logger.LogInformation("Configuration updated: {Key}", key);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting configuration for key: {Key}", key);
                throw;
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        public async Task<Dictionary<string, object>> GetAllConfigurationsAsync()
        {
            try
            {
                var configRepo = _unitOfWork.GetRepository<SystemConfiguration>();
                var configs = await configRepo.GetAllAsync();
                
                var result = new Dictionary<string, object>();
                foreach (var config in configs)
                {
                    try
                    {
                        var value = JsonSerializer.Deserialize<object>(config.Value);
                        result[config.Key] = value;
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogWarning(ex, "Failed to deserialize configuration: {Key}", config.Key);
                        result[config.Key] = config.Value;
                    }
                }
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all configurations");
                return new Dictionary<string, object>();
            }
        }

        public async Task InitializeDefaultConfigurationsAsync()
        {
            var defaultConfigs = new Dictionary<string, object>
            {
                // 通信配置
                ["Communication:DefaultTimeout"] = 5000,
                ["Communication:RetryCount"] = 3,
                ["Communication:RetryDelay"] = 1000,
                
                // 数据保留配置
                ["DataRetention:DefaultRetentionDays"] = 365,
                ["DataRetention:CleanupInterval"] = "24:00:00",
                
                // 监控配置
                ["Monitoring:ScanInterval"] = "00:01:00",
                ["Monitoring:AlertThreshold"] = 5,
                
                // 安全配置
                ["Security:EnableAuthentication"] = false,
                ["Security:SessionTimeout"] = 30,
                
                // 系统配置
                ["System:AutoBackup"] = true,
                ["System:BackupInterval"] = "12:00:00",
                ["System:MaxBackupFiles"] = 10
            };

            foreach (var kvp in defaultConfigs)
            {
                var existing = await GetConfigurationAsync<object>(kvp.Key);
                if (existing == null)
                {
                    await SetConfigurationAsync(kvp.Key, kvp.Value);
                }
            }
        }
    }

    // 系统配置实体类
    public class SystemConfiguration
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}