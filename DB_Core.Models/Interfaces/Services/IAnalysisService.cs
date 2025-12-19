using DB_Core.Models.Models;
using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DB_Core.Models.Interfaces.Services
{
    /// <summary>
    /// 数据分析服务接口
    /// </summary>
    public interface IAnalysisService
    {

        
        /// <summary>
        /// 获取数据点历史数据
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="limit">数据条数限制</param>
        /// <returns>历史数据列表</returns>
        Task<IEnumerable<HistoricalData>> GetHistoricalDataAsync(int dataPointId, DateTime startTime, DateTime endTime, int limit = 1000);
        
        /// <summary>
        /// 计算数据点平均值
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>平均值</returns>
        Task<double?> CalculateAverageAsync(int dataPointId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 计算数据点最大值
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>最大值</returns>
        Task<double?> CalculateMaximumAsync(int dataPointId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 计算数据点最小值
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>最小值</returns>
        Task<double?> CalculateMinimumAsync(int dataPointId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 导出历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="format">导出格式</param>
        /// <returns>导出文件路径</returns>
        Task<string> ExportHistoricalDataAsync(int deviceId, DateTime startTime, DateTime endTime, string format = "csv");
        
        /// <summary>
        /// 根据复杂查询条件获取历史数据
        /// </summary>
        /// <param name="request">查询请求</param>
        /// <returns>查询结果</returns>
        Task<HistoricalDataQueryResult> GetHistoricalDataAsync(HistoricalDataQueryRequest request);
        
        /// <summary>
        /// 获取设备统计分析结果
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>统计结果</returns>
        Task<StatisticsResult> GetDeviceStatisticsResultAsync(int deviceId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 获取数据点趋势分析结果
        /// </summary>
        /// <param name="dataPointId">数据点ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>趋势分析结果</returns>
        Task<TrendAnalysisResult> GetTrendAnalysisAsync(int dataPointId, DateTime startTime, DateTime endTime);
        
        /// <summary>
        /// 导出历史数据（支持多种格式）
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <param name="filePath">文件路径</param>
        /// <param name="format">导出格式</param>
        /// <returns>是否导出成功</returns>
        Task<bool> ExportDataAsync(int deviceId, DateTime startTime, DateTime endTime, string filePath, ExportFormat format);
        
        /// <summary>
        /// 清理过期数据
        /// </summary>
        /// <returns>清理的记录数</returns>
        Task<int> CleanupExpiredDataAsync();
        
        /// <summary>
        /// 根据设备ID清理过期数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>清理的记录数</returns>
        Task<int> CleanupExpiredDataAsync(int deviceId);
    }
}