using DB_Core.Interfaces;
using DB_Core.Models.Models;
using DB_Core.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Repositories
{
    /// <summary>
    /// 历史数据仓储接口
    /// </summary>
    public interface IHistoricalDataRepository : IGenericRepository<HistoricalData, long>
    {
        /// <summary>
        /// 根据设备ID和时间范围获取历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetDataByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 根据数据点ID和时间范围获取历史数据
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetDataByDataPointAndTimeRangeAsync(int dataPointId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 根据设备ID和时间范围获取分页历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="pageNumber">页码</param>
        /// <param name="pageSize">页大小</param>
        /// <returns>历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetPagedDataByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime, int pageNumber, int pageSize);
        
        /// <summary>
        /// 删除过期数据
        /// </summary>
        /// <param name="cutoffTime">截止时间</param>
        /// <returns>删除的记录数</returns>
        Task<int> DeleteExpiredDataAsync(DateTime cutoffTime);
        

        /// <summary>
        /// 根据设备ID获取数据数量
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据数量</returns>
        Task<long> GetDataCountByDeviceAsync(int deviceId);
        
        /// <summary>
        /// 根据设备ID和时间范围获取数据数量
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>数据数量</returns>
        Task<long> GetDataCountByDeviceAndTimeRangeAsync(int deviceId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 根据设备ID删除所有历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>删除的记录数</returns>
        Task<int> DeleteByDeviceIdAsync(int deviceId);
        
        /// <summary>
        /// 获取设备的最新数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>最新历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetLatestDataByDeviceAsync(int deviceId);
        
        /// <summary>
        /// 批量插入历史数据
        /// </summary>
        /// <param name="historicalDataList">历史数据列表</param>
        /// <returns>插入的记录数</returns>
        Task<int> BulkInsertAsync(IEnumerable<HistoricalData> historicalDataList);
        
        /// <summary>
        /// 根据设备ID和时间范围获取过期数据数量
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="cutoffTime">截止时间</param>
        /// <returns>过期数据数量</returns>
        Task<long> GetExpiredDataCountAsync(int deviceId, DateTime cutoffTime);
        
        /// <summary>
        /// 根据设备ID删除过期数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="cutoffTime">截止时间</param>
        /// <returns>删除的记录数</returns>
        Task<int> DeleteExpiredDataAsync(int deviceId, DateTime cutoffTime);
        
        /// <summary>
        /// 根据复杂查询条件获取历史数据
        /// </summary>
        /// <param name="deviceIds">设备ID列表</param>
        /// <param name="dataPointIds">数据点ID列表</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="quality">数据质量筛选</param>
        /// <param name="pageNumber">页码</param>
        /// <param name="pageSize">页大小</param>
        /// <param name="sortBy">排序字段</param>
        /// <param name="sortAscending">排序方向</param>
        /// <returns>历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetHistoricalDataByComplexQueryAsync(
            IEnumerable<int> deviceIds,
            IEnumerable<int> dataPointIds,
            DateTime startTime,
            DateTime endTime,
            DataQuality? quality,
            int pageNumber,
            int pageSize,
            string sortBy,
            bool sortAscending);
            
        /// <summary>
        /// 根据复杂查询条件获取历史数据总数
        /// </summary>
        /// <param name="deviceIds">设备ID列表</param>
        /// <param name="dataPointIds">数据点ID列表</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="quality">数据质量筛选</param>
        /// <returns>数据总数</returns>
        Task<long> GetHistoricalDataCountByComplexQueryAsync(
            IEnumerable<int> deviceIds,
            IEnumerable<int> dataPointIds,
            DateTime startTime,
            DateTime endTime,
            DataQuality? quality);
    }
}