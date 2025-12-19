using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Maui_L_M_System.Configuration;
using Maui_L_M_System.Services.Configuration;
using Maui_L_M_System.Services.Background;
using DB_Core.Interfaces;
using System;
using System.IO;
using System.Threading.Tasks;
using DB_Core.Factories;

namespace Maui_L_M_System.Services.Startup
{
    public class StartupService : IStartupService
    {
        private readonly ILogger<StartupService> _logger;
        private readonly IConfigurationManager _configManager;
        private readonly IDbConnectionFactory _dbConnectionFactory;
        private readonly IBackgroundServiceManager _backgroundServiceManager;
        private readonly DatabaseConfiguration _databaseConfig;
        
        public StartupService(
            ILogger<StartupService> logger,
            IConfigurationManager configManager,
            IDbConnectionFactory dbConnectionFactory,
            IBackgroundServiceManager backgroundServiceManager,
            IOptions<DatabaseConfiguration> databaseConfig)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configManager = configManager ?? throw new ArgumentNullException(nameof(configManager));
            _dbConnectionFactory = dbConnectionFactory ?? throw new ArgumentNullException(nameof(dbConnectionFactory));
            _backgroundServiceManager = backgroundServiceManager ?? throw new ArgumentNullException(nameof(backgroundServiceManager));
            _databaseConfig = databaseConfig?.Value ?? throw new ArgumentNullException(nameof(databaseConfig));
        }
        
        public async Task InitializeAsync()
        {
            _logger.LogInformation("开始初始化应用程序...");
            
            try
            {
                // 验证配置
                var configValid = await ValidateConfigurationAsync();
                if (!configValid)
                {
                    throw new InvalidOperationException("应用程序配置验证失败");
                }
                
                // 初始化数据库
                await InitializeDatabaseAsync();
                
                // 清理临时文件
                await CleanupTempFilesAsync();
                
                // 启动后台服务
                await StartBackgroundServicesAsync();
                
                _logger.LogInformation("应用程序初始化完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "应用程序初始化失败");
                throw;
            }
        }
        
        public async Task InitializeDatabaseAsync()
        {
            _logger.LogInformation("开始初始化数据库...");
            
            try
            {
                // 确保数据库目录存在
                var connectionString = _databaseConfig.ConnectionString;
                if (connectionString.Contains("Data Source="))
                {
                    var dbPath = connectionString.Replace("Data Source=", "").Trim();
                    if (!Path.IsPathRooted(dbPath))
                    {
                        dbPath = Path.Combine(FileSystem.AppDataDirectory, dbPath);
                    }
                    
                    var dbDirectory = Path.GetDirectoryName(dbPath);
                    if (!Directory.Exists(dbDirectory))
                    {
                        Directory.CreateDirectory(dbDirectory);
                        _logger.LogInformation("创建数据库目录: {Directory}", dbDirectory);
                    }
                }
                
                // 测试数据库连接
                using var connection = _dbConnectionFactory.CreateConnection();
                connection.Open();
                _logger.LogInformation("数据库连接测试成功");
                
                // 如果配置了自动创建表，这里可以添加表创建逻辑
                if (_databaseConfig.AutoCreateTables)
                {
                    _logger.LogInformation("自动创建表功能已启用");
                    // 这里可以添加表创建逻辑
                }
                
                _logger.LogInformation("数据库初始化完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "数据库初始化失败");
                throw;
            }
        }
        
        public async Task<bool> ValidateConfigurationAsync()
        {
            _logger.LogInformation("开始验证系统配置...");
            
            try
            {
                // 验证数据库配置
                var dbConfig = _configManager.GetSection("Database");
                if (string.IsNullOrEmpty(dbConfig["ConnectionString"]))
                {
                    _logger.LogError("数据库连接字符串未配置");
                    return false;
                }
                
                // 验证通信配置
                var commConfig = _configManager.GetSection("Communication");
                var timeout = _configManager.GetValue<int>("Communication:DefaultTimeout", 0);
                if (timeout <= 0)
                {
                    _logger.LogWarning("通信超时配置无效，使用默认值");
                }
                
                // 验证日志配置
                var logPath = _configManager.GetValue<string>("Logging:LogPath");
                if (!string.IsNullOrEmpty(logPath))
                {
                    var fullLogPath = Path.Combine(FileSystem.AppDataDirectory, logPath);
                    if (!Directory.Exists(fullLogPath))
                    {
                        Directory.CreateDirectory(fullLogPath);
                        _logger.LogInformation("创建日志目录: {Directory}", fullLogPath);
                    }
                }
                
                _logger.LogInformation("系统配置验证通过");
                await Task.CompletedTask;
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "系统配置验证失败");
                return false;
            }
        }
        
        public async Task CleanupTempFilesAsync()
        {
            _logger.LogInformation("开始清理临时文件...");
            
            try
            {
                var tempPath = Path.Combine(FileSystem.AppDataDirectory, "temp");
                if (Directory.Exists(tempPath))
                {
                    var tempFiles = Directory.GetFiles(tempPath, "*", SearchOption.AllDirectories);
                    var cutoffTime = DateTime.Now.AddDays(-1); // 删除1天前的临时文件
                    
                    foreach (var file in tempFiles)
                    {
                        var fileInfo = new FileInfo(file);
                        if (fileInfo.CreationTime < cutoffTime)
                        {
                            try
                            {
                                File.Delete(file);
                                _logger.LogDebug("删除临时文件: {File}", file);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "删除临时文件失败: {File}", file);
                            }
                        }
                    }
                }
                
                _logger.LogInformation("临时文件清理完成");
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "临时文件清理失败");
            }
        }
        
        private async Task StartBackgroundServicesAsync()
        {
            try
            {
                _logger.LogInformation("启动后台服务...");
                await _backgroundServiceManager.StartAllServicesAsync();
                _logger.LogInformation("后台服务启动完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动后台服务失败");
                // 后台服务启动失败不应该阻止应用程序启动
            }
        }
    }
}