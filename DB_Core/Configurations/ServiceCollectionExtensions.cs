using DB_Core.Factories;
using DB_Core.Interfaces;
using DB_Core.Repositories;
using DB_Core.SqlDialects;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Data;
using DB_Core.Enums;

namespace DB_Core.Configurations
{
    /// <summary>
    /// 服务集合扩展类，用于配置依赖注入
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// 添加数据库服务
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="databaseType">数据库类型</param>
        /// <param name="connectionString">连接字符串</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddDatabaseServices(
            this IServiceCollection services,
            DatabaseType databaseType,
            string connectionString)
        {
            // 将DatabaseType转换为provider字符串
            var provider = databaseType.ToString().ToLowerInvariant();
            
            services.AddScoped<ITableInitializer, TableInitializer>();
            
            // 注册数据库连接工厂（直接传入provider和connectionString）
            services.AddSingleton<IDbConnectionFactory>(new DbConnectionFactory(provider, connectionString));

            switch (databaseType)
                {
                    case DatabaseType.MySQL:
                        // 注册SQL方言
            services.AddSingleton<ISqlDialect>(new MySqlDialect());
                    break;
                    case DatabaseType.PostgreSQL:
                    services.AddSingleton<ISqlDialect>(new PostgreSqlDialect());
                    break; 
                    case DatabaseType.SQLite:
                    services.AddSingleton<ISqlDialect>(new SqliteDialect());
                    break; 
                    default:
                        throw new NotSupportedException($"不支持的数据库类型: {databaseType}");
                }
            

            return services;
        }

        /// <summary>
        /// 添加泛型仓储
        /// </summary>
        /// <typeparam name="TEntity">实体类型</typeparam>
        /// <typeparam name="TKey">主键类型</typeparam>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddGenericRepository<TEntity, TKey>(
            this IServiceCollection services)
            where TEntity : class
        {
            services.AddScoped<IGenericRepository<TEntity, TKey>, GenericRepository<TEntity, TKey>>();
            return services;
        }

        // 主扩展方法 - 从 IConfiguration 加载
        public static IServiceCollection AddDatabaseRepositories(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));
                
            // 获取配置节
            var configSection = configuration.GetSection("DatabaseConfig");
            
            // 验证配置
            ValidateConfiguration(configSection);
            
            // 注册数据库连接工厂（传递整个配置节）
            services.AddSingleton<IDbConnectionFactory>(sp => 
                new DbConnectionFactory(configSection));
            
            // 动态注册 SQL 方言
            services.AddSingleton<ISqlDialect>(sp => 
                CreateSqlDialect(configSection["Provider"]));
            
            // 注册泛型仓储
            services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
            
            return services;
        }
        
        // 辅助方法 - 从 appsettings.json 文件加载配置
        public static IConfiguration LoadConfigurationFromFile(string filePath = null)
        {
            // 如果未指定路径，尝试查找默认位置
            filePath = filePath ?? FindDefaultConfigFilePath();
            
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                Console.WriteLine($"警告: 配置文件 {filePath} 不存在，使用空配置");
                return new ConfigurationBuilder().Build();
            }
            
            return new ConfigurationBuilder()
                .AddJsonFile(filePath, optional: false, reloadOnChange: true)
                .Build();
        }
        
        // 查找默认配置文件路径
        private static string FindDefaultConfigFilePath()
        {
            // 检查当前目录
            var currentDir = AppContext.BaseDirectory;
            var configPath = Path.Combine(currentDir, "appsettings.json");
            
            if (File.Exists(configPath))
                return configPath;
                
            // 检查项目根目录（开发环境）
            var directory = new DirectoryInfo(currentDir);
            for (int i = 0; i < 3; i++)
            {
                directory = directory.Parent;
                if (directory == null) break;
                
                configPath = Path.Combine(directory.FullName, "appsettings.json");
                if (File.Exists(configPath))
                    return configPath;
            }
            
            return null;
        }
        
        // 验证配置
        private static void ValidateConfiguration(IConfigurationSection configSection)
        {
            if (string.IsNullOrEmpty(configSection["Provider"]))
                throw new InvalidOperationException("数据库类型未配置");
                
            if (string.IsNullOrEmpty(configSection["ConnectionString"]))
                throw new InvalidOperationException("数据库连接字符串未配置");
        }
        
        // 创建 SQL 方言实例
        private static ISqlDialect CreateSqlDialect(string provider)
        {
            switch (provider?.ToLowerInvariant())
            {
                case "mysql":
                    return new MySqlDialect();
                case "sqlite":
                    return new SqliteDialect();
                case "postgresql":
                    return new PostgreSqlDialect();
                default:
                    throw new NotSupportedException($"不支持的数据库类型: {provider}");
            }
        }

        public static IServiceCollection AddLogRepository(this IServiceCollection services)
        {
            services.AddScoped<ILogRepository, LogRepository>();
            return services;
        }
    }
}