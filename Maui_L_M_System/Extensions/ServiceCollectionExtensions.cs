using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Maui_L_M_System.Configuration;
using Maui_L_M_System.Services;
using Maui_L_M_System.Services.Background;
using Maui_L_M_System.Services.Logging;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Repositories;
using DB_Core.Interfaces;
using DB_Core.Repositories;
using DB_Core.Factories;
using DB_Core.SqlDialects;
using CommunicationLibrary.Extensions;
using System.IO;
using DB_Core.Models.Services;
using DB_Core.Models.Extensions;

namespace Maui_L_M_System.Extensions
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// 添加实验室管理系统的所有服务
        /// </summary>
        public static IServiceCollection AddLaboratoryServices(this IServiceCollection services, IConfiguration configuration)
        {
            // 配置强类型配置对象
            services.ConfigureOptions(configuration);
            
            // 配置数据库服务
            services.AddDatabaseServices(configuration);
            
            // 配置通信服务
            services.AddCommunicationServices(configuration);
            
            // 配置业务服务
            services.AddBusinessServices();
            
            // 配置后台服务
            services.AddBackgroundServices();
            
            // 配置日志服务
            services.AddLoggingServices(configuration);
            
            return services;
        }
        
        /// <summary>
        /// 配置强类型配置对象
        /// </summary>
        private static IServiceCollection ConfigureOptions(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<DatabaseConfiguration>(configuration.GetSection("Database"));
            services.Configure<CommunicationConfiguration>(configuration.GetSection("Communication"));
            services.Configure<DataRetentionConfiguration>(configuration.GetSection("DataRetention"));
            services.Configure<MonitoringConfiguration>(configuration.GetSection("Monitoring"));
            services.Configure<SecurityConfiguration>(configuration.GetSection("Security"));
            
            return services;
        }
        
        /// <summary>
        /// 配置数据库相关服务
        /// </summary>
        private static IServiceCollection AddDatabaseServices(this IServiceCollection services, IConfiguration configuration)
        {
            var databaseConfig = configuration.GetSection("Database").Get<DatabaseConfiguration>() ?? new DatabaseConfiguration();
            
            // 构建完整的数据库连接字符串
            var connectionString = GetDatabaseConnectionString(databaseConfig.ConnectionString);
            
            // 注册数据库基础设施
            services.AddScoped<IDbConnectionFactory>(provider => 
                new DbConnectionFactory("sqlite", connectionString));
            services.AddScoped<ISqlDialect, SqliteDialect>();
            services.AddScoped<ITableInitializer, TableInitializer>();
            
            // 注册通用仓储
            services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
            
            // 注册具体仓储
            services.AddScoped<IDeviceRepository, DeviceRepository>();
            services.AddScoped<IDataPointRepository, DataPointRepository>();
            services.AddScoped<IHistoricalDataRepository, HistoricalDataRepository>();
            services.AddScoped<IDataRetentionPolicyRepository, DataRetentionPolicyRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>(); // 添加这行
            
            // 添加权限相关仓储服务
            services.AddScoped<IPermissionRepository, PermissionRepository>();
            services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            services.AddScoped<IUserRoleRepository, UserRoleRepository>();
            
            // 注册 UnitOfWork
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            
            // 注册数据库初始化服务
            services.AddScoped<DatabaseInitializationService>();
            
            return services;
        }
        
        /// <summary>
        /// 配置通信相关服务
        /// </summary>
        private static IServiceCollection AddCommunicationServices(this IServiceCollection services, IConfiguration configuration)
        {
            // 使用CommunicationLibrary的扩展方法注册通信服务
            // 通讯配置将从数据库中读取，而不是配置文件
            services.AddCommunicationServices();
            
            // 注册通信服务工厂
            services.AddScoped<ICommunicationServiceFactory, CommunicationServiceFactory>();
            
            // 配置通信服务选项（使用默认值，具体配置从数据库读取）
            services.ConfigureCommunicationOptions(options =>
            {
                // 设置默认值，具体的设备通讯配置将从数据库的Device.ConnectionConfig字段读取
                options.DefaultProtocol = "ModbusTCP";
                options.DefaultTimeout = 5000;
                options.MaxReconnectAttempts = 3;
                options.ReconnectInterval = 3000;
                options.EnableAutoReconnect = true;
                options.EnableVerboseLogging = false;
            });
            
            return services;
        }
        
        /// <summary>
        /// 配置业务服务
        /// </summary>
        private static IServiceCollection AddBusinessServices(this IServiceCollection services)
        {
            // 注册新的配置服务（数据库配置）
            services.AddScoped<IConfigurationService, ConfigurationService>();
            
            // 注册配置管理服务
            services.AddSingleton<Maui_L_M_System.Services.Configuration.IConfigurationManager, Maui_L_M_System.Services.Configuration.ConfigurationManager>();
            
            // 注册通讯服务抽象层（桥接业务层和CommunicationLibrary）
            services.AddScoped<DB_Core.Models.Interfaces.Services.ICommunicationService, DB_Core.Models.Services.CommunicationService>();
            
            // 注册权限管理服务
            services.AddPermissionServices();
            
            // 注册业务服务
            services.AddScoped<IDeviceService, Maui_L_M_System.Services.SimpleDeviceService>();
            services.AddScoped<IAnalysisService, Maui_L_M_System.Services.SimpleAnalysisService>();
            // 注册实际的监控服务
            //services.AddScoped<IMonitoringService, Maui_L_M_System.Services.ActualMonitoringService>();
            services.AddScoped<IMonitoringService, MonitoringService>();
            
            // 注册监控服务依赖的服务
            services.AddScoped<DataRetentionService>();
            services.AddScoped<AlertingService>();
            
            // 注册测试服务
            services.AddTransient<TestDataRead>();
            
            // 注册错误处理服务
            services.AddSingleton<Maui_L_M_System.Services.IErrorHandlingService, Maui_L_M_System.Services.ErrorHandlingService>();
            
            // 注册启动服务
            services.AddScoped<Maui_L_M_System.Services.Startup.IStartupService, Maui_L_M_System.Services.Startup.StartupService>();
            services.AddScoped<IApplicationStartupService, ApplicationStartupService>();
            
            return services;
        }
        
        /// <summary>
        /// 配置后台服务
        /// </summary>
        private static IServiceCollection AddBackgroundServices(this IServiceCollection services)
        {
            // 注册后台服务管理器
            services.AddSingleton<Maui_L_M_System.Services.Background.IBackgroundServiceManager, Maui_L_M_System.Services.Background.BackgroundServiceManager>();
            
            // 注册全局后台更新服务
            services.AddSingleton<Maui_L_M_System.Services.GlobalBackgroundUpdateService>();
            
            // 注册基于定时器的后台服务
            services.AddTransient<Maui_L_M_System.Services.Background.TimerDataCleanupService>();
            services.AddTransient<Maui_L_M_System.Services.Background.TimerDeviceMonitoringService>();
            services.AddTransient<Maui_L_M_System.Services.Background.TimerSystemHealthCheckService>();
            
            return services;
        }
        
        /// <summary>
        /// 配置日志服务
        /// </summary>
        private static IServiceCollection AddLoggingServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddLogging(builder =>
            {
                builder.ClearProviders();
                
                // 手动配置日志级别
                var loggingSection = configuration.GetSection("Logging");
                if (loggingSection.Exists())
                {
                    // 设置默认日志级别
                    var defaultLevel = loggingSection["LogLevel:Default"];
                    if (!string.IsNullOrEmpty(defaultLevel) && Enum.TryParse<LogLevel>(defaultLevel, out var level))
                    {
                        builder.SetMinimumLevel(level);
                    }
                }
                
#if DEBUG
                builder.AddDebug();
#endif
                
                
                // 添加控制台日志提供程序
                //builder.AddConsole();
                
                // 添加文件日志提供程序
                builder.AddProvider(new Maui_L_M_System.Services.Logging.FileLoggerProvider(configuration));
            });
            
            return services;
        }
        
        /// <summary>
        /// 获取数据库连接字符串
        /// </summary>
        private static string GetDatabaseConnectionString(string configConnectionString)
        {
            // 如果配置中包含完整路径，直接使用
            if (Path.IsPathRooted(configConnectionString) || configConnectionString.Contains("Data Source="))
            {
                return configConnectionString;
            }
            

            var currentDirectory = AppContext.BaseDirectory;
            var appDataPath = Path.Combine(currentDirectory, "AppData", "Database");
            var dbPath = Path.Combine(appDataPath, configConnectionString);
            
            // 确保目录存在
            Directory.CreateDirectory(Path.GetDirectoryName(dbPath));
            
            return $"Data Source={dbPath}";
        }
    }
}