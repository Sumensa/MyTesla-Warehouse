// Extensions/DbConnectionExtensions.cs
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace DB_Core.Extensions
{
    public static class DbConnectionExtensions
    {
        public static Task OpenAsync(this IDbConnection connection, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            try
            {
                connection.Open();
                return Task.CompletedTask;
            }
            catch (System.Exception ex)
            {
                return Task.FromException(ex);
            }
        }
    }
}