// SqlDialects/PostgreSqlDialect.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB_Core.SqlDialects
{
    public class PostgreSqlDialect : ISqlDialect
    {
        public string ParameterPrefix => "@";

        public string BuildInsertQuery(string tableName, IEnumerable<string> properties)
        {
            var columns = string.Join(", ", properties);
            var parameters = string.Join(", ", properties.Select(p => ParameterPrefix + p));
            return $"INSERT INTO {tableName} ({columns}) VALUES ({parameters}) RETURNING id;";
        }

        public string BuildSelectQuery(string tableName, string condition = null)
        {
            return string.IsNullOrEmpty(condition)
                ? $"SELECT * FROM {tableName}"
                : $"SELECT * FROM {tableName} WHERE {condition}";
        }

        public string BuildUpdateQuery(string tableName, IEnumerable<string> properties, string keyProperty)
        {
            var setClauses = properties.Select(p => $"{p} = {ParameterPrefix}{p}");
            return $"UPDATE {tableName} SET {string.Join(", ", setClauses)} WHERE {keyProperty} = {ParameterPrefix}{keyProperty}";
        }

        public string BuildDeleteQuery(string tableName)
        {
            return $"DELETE FROM {tableName}";
        }

        public string BuildPagingClause(int pageNumber, int pageSize)
        {
            var offset = (pageNumber - 1) * pageSize;
            return $" LIMIT {pageSize} OFFSET {offset}";
        }

        public string BuildOrderByClause(string column, bool ascending = true)
        {
            return $" ORDER BY {column} {(ascending ? "ASC" : "DESC")}";
        }

        public string EscapeIdentifier(string identifier)
        {
            // PostgreSQL 使用双引号 ("") 转义标识符
            return $"\"{identifier.Replace("\"", "\"\"")}\"";
        }

        public string FormatValue(object value)
        {
            if (value == null) return "NULL";
            
            switch (value)
            {
                case string s:
                    return $"'{s.Replace("'", "''")}'";
                case DateTime dt:
                    return $"'{dt:yyyy-MM-dd HH:mm:ss}'";
                case DateTimeOffset dto:
                    return $"'{dto:yyyy-MM-dd HH:mm:ss.fffzzz}'";
                case bool b:
                    return b ? "TRUE" : "FALSE";
                case byte[] bytes:
                    return $"E'\\\\x{BitConverter.ToString(bytes).Replace("-", "")}'";
                case Guid g:
                    return $"'{g}'";
                default:
                    return value.ToString();
            }
        }

        // 处理 JSONB 类型的特殊方法
        public string BuildJsonbQuery(string column, string path, string value)
        {
            return $"({column} ->> '{path}') = '{value.Replace("'", "''")}'";
        }

        // 处理数组类型的特殊方法
        public string BuildArrayContains(string column, string value)
        {
            return $"{column} @> ARRAY['{value.Replace("'", "''")}']::text[]";
        }
    }
}