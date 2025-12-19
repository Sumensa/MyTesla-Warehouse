using System;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DB_Core.Factories;
using DB_Core.Helpers;
using DB_Core.Interfaces;
using Dapper;
using DB_Core.Attributes;

namespace DB_Core.Repositories
{
    public class TableInitializer : ITableInitializer
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public TableInitializer(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        public async Task EnsureTableCreatedAsync<T>() where T : class
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                
                var type = typeof(T);
                var tableName = EntityHelper.GetTableName<T>();
                var properties = EntityHelper.GetProperties<T>().ToList();

                // 生成建表SQL
                var sb = new StringBuilder();
                sb.Append($"CREATE TABLE IF NOT EXISTS {tableName} (");

                foreach (var prop in properties)
                {
                    var columnName = EntityHelper.GetColumnName(prop);
                    var columnType = GetSqlType(prop.PropertyType);
                    var keyAttribute = prop.GetCustomAttribute<KeyAttribute>();
                    var isKey = keyAttribute != null;
                    var isIdentity = keyAttribute?.IsIdentity ?? false;
                    var generationStrategy = keyAttribute?.GenerationStrategy ?? IdGenerationStrategy.AutoIncrement;

                    sb.Append($"{columnName} {columnType}");

                    if (isKey)
                    {
                        sb.Append(" PRIMARY KEY");
                        if (isIdentity && generationStrategy == IdGenerationStrategy.AutoIncrement && 
                            (columnType == "INTEGER" || columnType == "INT"))
                            sb.Append(" AUTOINCREMENT");
                    }
                    sb.Append(", ");
                }
                sb.Length -= 2; // 移除最后的逗号
                sb.Append(");");

                var sql = sb.ToString();
                await connection.ExecuteAsync(sql);
            }
        }

        private string GetSqlType(Type type)
        {
            if (type == typeof(int) || type == typeof(long)) return "INTEGER";
            if (type == typeof(string)) return "TEXT";
            if (type == typeof(DateTime)) return "TEXT";
            if (type == typeof(bool)) return "INTEGER";
            if (type == typeof(double) || type == typeof(float) || type == typeof(decimal)) return "REAL";
            if (type == typeof(Guid)) return "TEXT";
            return "TEXT";
        }
    }
}
