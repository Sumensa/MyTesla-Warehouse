using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
using DB_Core.Factories;
using DB_Core.Interfaces;
using DB_Core.Models.Models;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Services;
using Microsoft.Extensions.Logging;
using Dapper;

namespace Maui_L_M_System.Services
{
    public class DatabaseInitializationService
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ITableInitializer _tableInitializer;
        private readonly ISystemInitializationService _systemInitializationService;
        private readonly ILogger<DatabaseInitializationService> _logger;
        private readonly string _appDataDirectory;

        public DatabaseInitializationService(
            IDbConnectionFactory connectionFactory,
            ITableInitializer tableInitializer,
            ISystemInitializationService systemInitializationService = null,
            ILogger<DatabaseInitializationService> logger = null)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _tableInitializer = tableInitializer ?? throw new ArgumentNullException(nameof(tableInitializer));
            _systemInitializationService = systemInitializationService;
            _logger = logger;
            
            // 获取当前程序运行目录
            _appDataDirectory = GetApplicationDataDirectory();
            EnsureDirectoryExists(_appDataDirectory);
        }

        public async Task InitializeDatabaseAsync()
        {
            try
            {
                // 显示应用程序初始化信息
                var appInfo = GetApplicationInfo();
                LogInfo(appInfo);
                System.Diagnostics.Debug.WriteLine(appInfo);
                
                LogInfo("开始应用程序初始化流程...");
                
                // 1. 检查并创建数据库文件
                await EnsureDatabaseFileExistsAsync();
                
                // 2. 建立数据库连接
                using var connection = _connectionFactory.CreateConnection();
                System.Diagnostics.Debug.WriteLine($"数据库连接字符串: {connection.ConnectionString}");
                
                connection.Open();
                System.Diagnostics.Debug.WriteLine("数据库连接已打开");
                
                // 3. 检查并创建数据库表结构
                await EnsureDatabaseTablesAsync(connection);
                
                // 4. 初始化系统权限和角色（如果启用了权限系统）
                await InitializeSystemPermissionsAsync();
                
                // 5. 检查并插入默认配置数据
                await EnsureDefaultConfigurationAsync(connection);
                
                // 6. 检查并插入测试数据（如果需要）
                await EnsureTestDataAsync(connection);

                LogInfo("应用程序初始化完成");
            }
            catch (Exception ex)
            {
                LogError($"应用程序初始化异常: {ex.Message}", ex);
                throw;
            }
        }

        /// <summary>
        /// 获取应用程序数据目录
        /// </summary>
        private string GetApplicationDataDirectory()
        {
            // 获取当前程序运行目录
            var currentDirectory = AppContext.BaseDirectory;
            var appDataPath = Path.Combine(currentDirectory, "AppData");
            
            LogInfo($"应用程序数据目录: {appDataPath}");
            return appDataPath;
        }

        /// <summary>
        /// 确保目录存在
        /// </summary>
        private void EnsureDirectoryExists(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
                LogInfo($"创建目录: {directoryPath}");
            }
        }

        /// <summary>
        /// 获取数据库文件路径
        /// </summary>
        public string GetDatabasePath()
        {
            return Path.Combine(_appDataDirectory, "Database", "LMSystem.db");
        }

        /// <summary>
        /// 获取日志文件目录
        /// </summary>
        public string GetLogDirectory()
        {
            return Path.Combine(_appDataDirectory, "Logs");
        }

        /// <summary>
        /// 1. 检查并创建数据库文件
        /// </summary>
        private async Task EnsureDatabaseFileExistsAsync()
        {
            try
            {
                LogInfo("检查数据库文件是否存在...");
                
                // 确保数据库目录存在
                var dbPath = GetDatabasePath();
                var dbDirectory = Path.GetDirectoryName(dbPath);
                EnsureDirectoryExists(dbDirectory);
                
                // 确保日志目录存在
                var logDirectory = GetLogDirectory();
                EnsureDirectoryExists(logDirectory);
                
                if (!File.Exists(dbPath))
                {
                    LogInfo($"数据库文件不存在，将在首次连接时创建: {dbPath}");
                }
                else
                {
                    LogInfo($"数据库文件已存在: {dbPath}");
                }
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                LogError("检查数据库文件时发生错误", ex);
                throw;
            }
        }

        /// <summary>
        /// 3. 检查并创建数据库表结构
        /// </summary>
        private async Task EnsureDatabaseTablesAsync(IDbConnection connection)
        {
            try
            {
                LogInfo("开始创建数据库表结构...");
                
                // 使用 DB_Core 的 TableInitializer 创建表
                await _tableInitializer.EnsureTableCreatedAsync<DeviceModels>();
                LogInfo("✓ Devices 表已创建");
                
                await _tableInitializer.EnsureTableCreatedAsync<DataPoint>();
                LogInfo("✓ DataPoints 表已创建");
                
                await _tableInitializer.EnsureTableCreatedAsync<HistoricalData>();
                LogInfo("✓ HistoricalData 表已创建");
                
                await _tableInitializer.EnsureTableCreatedAsync<DataRetentionPolicy>();
                LogInfo("✓ DataRetentionPolicies 表已创建");
                
                // 创建系统配置表
                await CreateSystemConfigurationTableAsync(connection);
                LogInfo("✓ SystemConfigurations 表已创建");
                
                // 如果启用了权限系统，创建权限相关表
                if (_systemInitializationService != null)
                {
                }

                await _tableInitializer.EnsureTableCreatedAsync<User>();
                await _tableInitializer.EnsureTableCreatedAsync<Role>();
                await _tableInitializer.EnsureTableCreatedAsync<Permission>();
                await _tableInitializer.EnsureTableCreatedAsync<UserRole>();
                await _tableInitializer.EnsureTableCreatedAsync<RolePermission>();
                LogInfo("✓ 权限系统表已创建");
                LogInfo("数据库表结构创建完成");
            }
            catch (Exception ex)
            {
                LogError("创建数据库表结构时发生错误", ex);
                throw;
            }
        }

        /// <summary>
        /// 4. 初始化系统权限和角色
        /// </summary>
        private async Task InitializeSystemPermissionsAsync()
        {
            try
            {
                if (_systemInitializationService == null)
                {
                    LogInfo("权限系统未启用，跳过权限初始化");
                    return;
                }
                
                LogInfo("检查系统权限初始化状态...");
                
                var isInitialized = await _systemInitializationService.IsSystemInitializedAsync();
                if (!isInitialized)
                {
                    LogInfo("开始初始化系统权限和角色...");
                    var success = await _systemInitializationService.InitializeSystemAsync();
                    
                    if (success)
                    {
                        LogInfo("✓ 系统权限和角色初始化完成");
                        
                        // 创建默认管理员用户
                        var adminCreated = await _systemInitializationService.CreateDefaultAdminUserAsync("admin", "admin123");
                        if (adminCreated)
                        {
                            LogInfo("✓ 默认管理员用户创建完成 (用户名: admin, 密码: admin123)");
                        }
                        else
                        {
                            LogInfo("! 默认管理员用户创建失败或已存在");
                        }
                    }
                    else
                    {
                        LogError("系统权限和角色初始化失败");
                    }
                }
                else
                {
                    LogInfo("系统权限已初始化，跳过");
                }
            }
            catch (Exception ex)
            {
                LogError("初始化系统权限时发生错误", ex);
                // 权限系统初始化失败不应该阻止应用启动
            }
        }

        /// <summary>
        /// 创建系统配置表
        /// </summary>
        private async Task CreateSystemConfigurationTableAsync(IDbConnection connection)
        {
            try
            {
                var createTableSql = @"
                    CREATE TABLE IF NOT EXISTS SystemConfigurations (
                        Key TEXT PRIMARY KEY,
                        Value TEXT NOT NULL,
                        CreatedAt TEXT NOT NULL,
                        UpdatedAt TEXT NOT NULL
                    )";
                
                await connection.ExecuteAsync(createTableSql);
            }
            catch (Exception ex)
            {
                LogError("创建系统配置表时发生错误", ex);
                throw;
            }
        }

        /// <summary>
        /// 5. 检查并插入默认配置数据
        /// </summary>
        private async Task EnsureDefaultConfigurationAsync(IDbConnection connection)
        {
            try
            {
                LogInfo("检查默认配置数据...");
                
                // 检查是否有数据保留策略
                var policyCount = await connection.QuerySingleAsync<int>(
                    "SELECT COUNT(*) FROM DataRetentionPolicies WHERE IsDeleted = 0");
                
                if (policyCount == 0)
                {
                    LogInfo("插入默认数据保留策略...");
                    await connection.ExecuteAsync(@"
                        INSERT INTO DataRetentionPolicies (policy_name, retention_days, description, is_enabled, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES 
                        ('默认保留策略', 365, '默认数据保留一年', 1, datetime('now'), datetime('now'), 0),
                        ('短期保留策略', 30, '短期数据保留一个月', 0, datetime('now'), datetime('now'), 0),
                        ('长期保留策略', 1825, '长期数据保留五年', 0, datetime('now'), datetime('now'), 0)
                    ");
                    LogInfo("✓ 默认数据保留策略已创建");
                }
                else
                {
                    LogInfo("默认配置数据已存在，跳过");
                }
                
                // 初始化系统配置到数据库
                await InitializeSystemConfigurationsAsync(connection);
            }
            catch (Exception ex)
            {
                LogError("插入默认配置数据时发生错误", ex);
                throw;
            }
        }

        /// <summary>
        /// 初始化系统配置到数据库
        /// </summary>
        private async Task InitializeSystemConfigurationsAsync(IDbConnection connection)
        {
            try
            {
                LogInfo("检查系统配置初始化...");
                
                var configCount = await connection.QuerySingleAsync<int>(
                    "SELECT COUNT(*) FROM SystemConfigurations");
                
                if (configCount == 0)
                {
                    LogInfo("插入默认系统配置...");
                    
                    var defaultConfigs = new[]
                    {
                        ("Communication:DefaultTimeout", "5000"),
                        ("Communication:RetryCount", "3"),
                        ("Communication:RetryDelay", "1000"),
                        ("DataRetention:DefaultRetentionDays", "365"),
                        ("DataRetention:CleanupInterval", "\"24:00:00\""),
                        ("Monitoring:ScanInterval", "\"00:01:00\""),
                        ("Monitoring:AlertThreshold", "5"),
                        ("Security:EnableAuthentication", "false"),
                        ("Security:SessionTimeout", "30"),
                        ("System:AutoBackup", "true"),
                        ("System:BackupInterval", "\"12:00:00\""),
                        ("System:MaxBackupFiles", "10")
                    };
                    
                    foreach (var (key, value) in defaultConfigs)
                    {
                        await connection.ExecuteAsync(@"
                            INSERT INTO SystemConfigurations (Key, Value, CreatedAt, UpdatedAt)
                            VALUES (@Key, @Value, datetime('now'), datetime('now'))",
                            new { Key = key, Value = value });
                    }
                    
                    LogInfo("✓ 默认系统配置已创建");
                }
                else
                {
                    LogInfo("系统配置已存在，跳过");
                }
            }
            catch (Exception ex)
            {
                LogError("初始化系统配置时发生错误", ex);
                throw;
            }
        }

        /// <summary>
        /// 6. 检查并插入测试数据
        /// </summary>
        private async Task EnsureTestDataAsync(IDbConnection connection)
        {
            try
            {
                LogInfo("检查测试数据...");
                
                // 检查是否有设备数据
                var deviceCount = await connection.QuerySingleAsync<int>(
                    "SELECT COUNT(*) FROM Devices WHERE IsDeleted = 0");
                
                if (deviceCount == 0)
                {
                    LogInfo("插入测试设备数据...");
                    await connection.ExecuteAsync(@"
                        INSERT INTO Devices (device_name, device_model, serial_number, protocol_type, connection_config, status, description, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES 
                        ('测试温度传感器', 'TempSensor-V1', 'TS001', 'ModbusTCP', '{""host"":""127.0.0.1"",""port"":502}', 0, '用于测试的温度传感器设备', datetime('now'), datetime('now'), 0),
                        ('测试压力传感器', 'PressureSensor-V2', 'PS002', 'SerialPort', '{""port"":""COM1"",""baudRate"":9600}', 0, '用于测试的压力传感器设备', datetime('now'), datetime('now'), 0)
                    ");
                    
                    // 插入对应的数据点
                    await connection.ExecuteAsync(@"
                        INSERT INTO DataPoints (device_id, point_name, address, data_type, access_type, unit, description, CreatedAt, UpdatedAt, IsDeleted)
                        VALUES 
                        (1, '温度值', '40001', 3, 1, '°C', '当前温度读数', datetime('now'), datetime('now'), 0),
                        (1, '湿度值', '40002', 3, 1, '%RH', '当前湿度读数', datetime('now'), datetime('now'), 0),
                        (2, '压力值', '40001', 3, 1, 'Pa', '当前压力读数', datetime('now'), datetime('now'), 0),
                        (2, '流量值', '40002', 3, 1, 'L/min', '当前流量读数', datetime('now'), datetime('now'), 0)
                    ");
                    
                    LogInfo("✓ 测试设备和数据点已创建");
                }
                else
                {
                    LogInfo("测试数据已存在，跳过");
                }
            }
            catch (Exception ex)
            {
                LogError("插入测试数据时发生错误", ex);
                // 测试数据插入失败不应该阻止应用启动
            }
        }

        /// <summary>
        /// 获取应用程序信息摘要
        /// </summary>
        public string GetApplicationInfo()
        {
            var info = new System.Text.StringBuilder();
            info.AppendLine("=== 实验室管理系统初始化信息 ===");
            info.AppendLine($"程序运行目录: {Directory.GetCurrentDirectory()}");
            info.AppendLine($"应用数据目录: {_appDataDirectory}");
            info.AppendLine($"数据库文件路径: {GetDatabasePath()}");
            info.AppendLine($"日志文件目录: {GetLogDirectory()}");
            info.AppendLine($"初始化时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            info.AppendLine("=====================================");
            return info.ToString();
        }

        /// <summary>
        /// 日志记录辅助方法
        /// </summary>
        private void LogInfo(string message)
        {
            _logger?.LogInformation(message);
            System.Diagnostics.Debug.WriteLine($"[DatabaseInit] {message}");
        }

        private void LogError(string message, Exception ex = null)
        {
            _logger?.LogError(ex, message);
            System.Diagnostics.Debug.WriteLine($"[DatabaseInit ERROR] {message}");
            if (ex != null)
            {
                System.Diagnostics.Debug.WriteLine($"[DatabaseInit ERROR] {ex.StackTrace}");
            }
        }
    }
}