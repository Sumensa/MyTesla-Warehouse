using Microsoft.Extensions.Configuration;
using System;
using System.Data;
using MySqlConnector; // 需安装 NuGet 包
using Microsoft.Data.Sqlite; // 需安装 NuGet 包
using Npgsql; // 需安装 NuGet 包

namespace DB_Core.Factories
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly IConfiguration _configuration;
        private readonly string _provider;
        private readonly string _connectionString;

        /// <summary>
        /// 构造函数：通过IConfiguration配置（向后兼容）
        /// </summary>
        /// <param name="configuration">配置对象</param>
        public DbConnectionFactory(IConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

            // 从配置中获取数据库提供者和连接字符串
            _provider = _configuration["DatabaseConfig:Provider"]?.Trim() ??
                        throw new InvalidOperationException("Database provider not configured.");

            _connectionString = _configuration[$"DatabaseConfig:ConnectionStrings:{_provider}"] ??
                               throw new InvalidOperationException($"Connection string for provider '{_provider}' not found.");
        }

        /// <summary>
        /// 构造函数：直接传入provider和connectionString（新增）
        /// </summary>
        /// <param name="provider">数据库提供者名称</param>
        /// <param name="connectionString">连接字符串</param>
        public DbConnectionFactory(string provider, string connectionString)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public IDbConnection CreateConnection()
        {
            switch (_provider.ToLowerInvariant())
            {
                case "mysql":
                    return new MySqlConnection(_connectionString);
                case "sqlite":
                    return new SqliteConnection(_connectionString);
                case "postgresql":
                    return new NpgsqlConnection(_connectionString);
                default:
                    throw new NotSupportedException($"Database provider '{_provider}' is not supported.");
            }
        }
    }
}