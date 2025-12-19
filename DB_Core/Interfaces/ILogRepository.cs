using DB_Core.LogModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Interfaces
{
    public interface ILogRepository
    {
        Task WriteLogAsync(string level, string message);
        Task<IEnumerable<DbLog>> QueryLogsAsync(DateTime? from = null, DateTime? to = null, string level = null);
        Task<int> DeleteLogsBeforeAsync(DateTime beforeTime);
    }
}


