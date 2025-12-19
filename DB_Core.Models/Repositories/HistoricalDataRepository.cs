using DB_Core.Interfaces;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using DB_Core.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DB_Core.Models.Repositories
{
    /// <summary>
    /// 历史数据仓储实现
    /// </summary>
    public class HistoricalDataRepository : BaseRepository<HistoricalData, long>, IHistoricalDataRepository
    {
        public HistoricalDataRepository(IGenericRepository<HistoricalData, long> genericRepository)
            : base(genericRepository)
        {
        }

        #region IHistoricalDataRepository Implementation

        public async Task<IEnumerable<HistoricalData>> GetDataByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            return await FindAsync(hd => hd.DeviceId == deviceId && 
                                        hd.Timestamp >= startTime && 
                                        hd.Timestamp <= endTime);
        }

        public async Task<IEnumerable<HistoricalData>> GetDataByDataPointAndTimeRangeAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            return await FindAsync(hd => hd.DataPointId == dataPointId && 
                                        hd.Timestamp >= startTime && 
                                        hd.Timestamp <= endTime);
        }

        public async Task<IEnumerable<HistoricalData>> GetPagedDataByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime, int pageNumber, int pageSize)
        {
            // 注意：这里需要先筛选再分页，但由于IGenericRepository的限制，我们需要先获取所有数据再分页
            // 在实际生产环境中，建议在具体的Repository实现中直接使用SQL查询来优化性能
            var allData = await GetDataByDeviceAndTimeRangeAsync(deviceId, startTime, endTime);
            return allData.OrderByDescending(hd => hd.Timestamp)
                         .Skip((pageNumber - 1) * pageSize)
                         .Take(pageSize);
        }

        public async Task<int> DeleteExpiredDataAsync(DateTime cutoffTime)
        {
            var expiredData = await FindAsync(hd => hd.Timestamp < cutoffTime);
            var ids = expiredData.Select(hd => hd.Id);
            return await DeleteRangeAsync(ids);
        }

        public async Task<long> GetDataCountByDeviceAsync(int deviceId)
        {
            return await CountAsync(hd => hd.DeviceId == deviceId);
        }

        public async Task<long> GetDataCountByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            return await CountAsync(hd => hd.DeviceId == deviceId && 
                                         hd.Timestamp >= startTime && 
                                         hd.Timestamp <= endTime);
        }

        public async Task<int> DeleteByDeviceIdAsync(int deviceId)
        {
            var deviceData = await FindAsync(hd => hd.DeviceId == deviceId);
            var ids = deviceData.Select(hd => hd.Id);
            return await DeleteRangeAsync(ids);
        }

        public async Task<IEnumerable<HistoricalData>> GetLatestDataByDeviceAsync(int deviceId)
        {
            var deviceData = await FindAsync(hd => hd.DeviceId == deviceId);
            
            // 获取每个数据点的最新数据
            return deviceData.GroupBy(hd => hd.DataPointId)
                            .Select(g => g.OrderByDescending(hd => hd.Timestamp).First())
                            .OrderBy(hd => hd.DataPointId);
        }

        public async Task<int> BulkInsertAsync(IEnumerable<HistoricalData> historicalDataList)
        {
            return await AddRangeAsync(historicalDataList);
        }

        public async Task<long> GetExpiredDataCountAsync(int deviceId, DateTime cutoffTime)
        {
            return await CountAsync(hd => hd.DeviceId == deviceId && hd.Timestamp < cutoffTime);
        }

        public async Task<int> DeleteExpiredDataAsync(int deviceId, DateTime cutoffTime)
        {
            var expiredData = await FindAsync(hd => hd.DeviceId == deviceId && hd.Timestamp < cutoffTime);
            var ids = expiredData.Select(hd => hd.Id);
            return await DeleteRangeAsync(ids);
        }

        public async Task<IEnumerable<HistoricalData>> GetHistoricalDataByComplexQueryAsync(
            IEnumerable<int> deviceIds,
            IEnumerable<int> dataPointIds,
            DateTime startTime,
            DateTime endTime,
            DataQuality? quality,
            int pageNumber,
            int pageSize,
            string sortBy,
            bool sortAscending)
        {
            // 构建查询条件
            var query = await FindAsync(hd => hd.Timestamp >= startTime && hd.Timestamp <= endTime);
            
            // 应用设备ID筛选
            if (deviceIds != null && deviceIds.Any())
            {
                var deviceIdList = deviceIds.ToList();
                query = query.Where(hd => deviceIdList.Contains(hd.DeviceId));
            }
            
            // 应用数据点ID筛选
            if (dataPointIds != null && dataPointIds.Any())
            {
                var dataPointIdList = dataPointIds.ToList();
                query = query.Where(hd => dataPointIdList.Contains(hd.DataPointId));
            }
            
            // 应用数据质量筛选
            if (quality.HasValue)
            {
                query = query.Where(hd => hd.Quality == quality.Value);
            }
            
            // 应用排序 - 使用旧语法
            switch (sortBy.ToLower())
            {
                case "timestamp":
                    query = sortAscending ? query.OrderBy(hd => hd.Timestamp) : query.OrderByDescending(hd => hd.Timestamp);
                    break;
                case "deviceid":
                    query = sortAscending ? query.OrderBy(hd => hd.DeviceId) : query.OrderByDescending(hd => hd.DeviceId);
                    break;
                case "datapointid":
                    query = sortAscending ? query.OrderBy(hd => hd.DataPointId) : query.OrderByDescending(hd => hd.DataPointId);
                    break;
                case "value":
                    query = sortAscending ? query.OrderBy(hd => hd.Value) : query.OrderByDescending(hd => hd.Value);
                    break;
                default:
                    query = sortAscending ? query.OrderBy(hd => hd.Timestamp) : query.OrderByDescending(hd => hd.Timestamp);
                    break;
            }
            
            // 应用分页
            return query.Skip((pageNumber - 1) * pageSize).Take(pageSize);
        }

        public async Task<long> GetHistoricalDataCountByComplexQueryAsync(
            IEnumerable<int> deviceIds,
            IEnumerable<int> dataPointIds,
            DateTime startTime,
            DateTime endTime,
            DataQuality? quality)
        {
            // 构建查询条件
            var query = await FindAsync(hd => hd.Timestamp >= startTime && hd.Timestamp <= endTime);
            
            // 应用设备ID筛选
            if (deviceIds != null && deviceIds.Any())
            {
                var deviceIdList = deviceIds.ToList();
                query = query.Where(hd => deviceIdList.Contains(hd.DeviceId));
            }
            
            // 应用数据点ID筛选
            if (dataPointIds != null && dataPointIds.Any())
            {
                var dataPointIdList = dataPointIds.ToList();
                query = query.Where(hd => dataPointIdList.Contains(hd.DataPointId));
            }
            
            // 应用数据质量筛选
            if (quality.HasValue)
            {
                query = query.Where(hd => hd.Quality == quality.Value);
            }
            
            return query.Count();
        }

        #endregion
    }
}