// Factories/IDbConnectionFactory.cs
using System.Data;

namespace DB_Core.Factories
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateConnection();
    }
}