// SqlDialects/MySqlDialect.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace DB_Core.SqlDialects
{
    public class MySqlDialect : ISqlDialect
    {
        public string ParameterPrefix => "@";

        public string BuildInsertQuery(string tableName, IEnumerable<string> properties)
        {
            var columns = string.Join(", ", properties);
            var parameters = string.Join(", ", properties.Select(p => ParameterPrefix + p));
            return $"INSERT INTO {tableName} ({columns}) VALUES ({parameters}); SELECT LAST_INSERT_ID();";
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
            return $" LIMIT {offset}, {pageSize}";
        }

        public string BuildOrderByClause(string column, bool ascending = true)
        {
            return $" ORDER BY {column} {(ascending ? "ASC" : "DESC")}";
        }

        public string EscapeIdentifier(string identifier)
        {
            // MySQL 使用反引号 (`) 转义标识符
            return $"`{identifier.Replace("`", "``")}`";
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
                case bool b:
                    return b ? "1" : "0";
                case byte[] bytes:
                    return $"0x{System.BitConverter.ToString(bytes).Replace("-", "")}";
                default:
                    return value.ToString();
            }
        }
    }
}