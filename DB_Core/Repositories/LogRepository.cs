using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Dapper;
using DB_Core.Factories;
using DB_Core.Interfaces;
using DB_Core.LogModels;

namespace DB_Core.Repositories
{
    public class LogRepository : ILogRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public LogRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        public async Task WriteLogAsync(string level, string message)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = "INSERT INTO DbLogs (Level, Message, CreatedAt) VALUES (@Level, @Message, @CreatedAt)";
                await connection.ExecuteAsync(sql, new { Level = level, Message = message, CreatedAt = DateTime.Now });
            }
        }

        public async Task<IEnumerable<DbLog>> QueryLogsAsync(DateTime? from = null, DateTime? to = null, string level = null)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = "SELECT * FROM DbLogs WHERE 1=1";
                if (from.HasValue) sql += " AND CreatedAt >= @From";
                if (to.HasValue) sql += " AND CreatedAt <= @To";
                if (!string.IsNullOrEmpty(level)) sql += " AND Level = @Level";
                return await connection.QueryAsync<DbLog>(sql, new { From = from, To = to, Level = level });
            }
        }

        public async Task<int> DeleteLogsBeforeAsync(DateTime beforeTime)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                var sql = "DELETE FROM DbLogs WHERE CreatedAt < @BeforeTime";
                return await connection.ExecuteAsync(sql, new { BeforeTime = beforeTime });
            }
        }
    }
}
