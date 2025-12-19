// SqlDialects/ISqlDialect.cs
using System.Collections.Generic;

namespace DB_Core.SqlDialects
{
    public interface ISqlDialect
    {
        string ParameterPrefix { get; }
        string BuildInsertQuery(string tableName, IEnumerable<string> properties);
        string BuildSelectQuery(string tableName, string condition = null);
        string BuildUpdateQuery(string tableName, IEnumerable<string> properties, string keyProperty);
        string BuildDeleteQuery(string tableName);
        string BuildPagingClause(int pageNumber, int pageSize);
    }
}
