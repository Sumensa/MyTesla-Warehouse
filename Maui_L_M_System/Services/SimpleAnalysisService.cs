using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using static DB_Core.Models.DTOs.TrendAnalysisResult;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 简单的数据分析服务实现（用于测试和演示）
    /// </summary>
    public class SimpleAnalysisService : IAnalysisService
    {
        private readonly Random _random = new Random();

        public async Task<IEnumerable<HistoricalData>> GetHistoricalDataAsync(int dataPointId, DateTime startTime, DateTime endTime, int limit = 1000)
        {
            await Task.Delay(500); // 模拟异步操作
            
            var data = new List<HistoricalData>();
            var totalHours = (int)(endTime - startTime).TotalHours;
            var recordCount = Math.Min(totalHours, limit);
            
            for (int i = 0; i < recordCount; i++)
            {
                var timestamp = startTime.AddHours(i);
                data.Add(new HistoricalData
                {
                    Id = i + 1,
                    DataPointId = dataPointId,
                    Value = (_random.NextDouble() * 100).ToString("F2"),
                    Timestamp = timestamp,
                    Quality = DataQuality.Good
                });
            }
            
            return data;
        }

        public async Task<double?> CalculateAverageAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            await Task.Delay(200);
            return _random.NextDouble() * 50 + 25; // 25-75之间的随机值
        }

        public async Task<double?> CalculateMaximumAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            await Task.Delay(200);
            return _random.NextDouble() * 50 + 75; // 75-125之间的随机值
        }

        public async Task<double?> CalculateMinimumAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            await Task.Delay(200);
            return _random.NextDouble() * 25; // 0-25之间的随机值
        }

        public async Task<string> ExportHistoricalDataAsync(int deviceId, DateTime startTime, DateTime endTime, string format = "csv")
        {
            await Task.Delay(1000); // 模拟导出时间
            var fileName = $"device_{deviceId}_{startTime:yyyyMMdd}_{endTime:yyyyMMdd}.{format}";
            return fileName;
        }

        public async Task<HistoricalDataQueryResult> GetHistoricalDataAsync(HistoricalDataQueryRequest request)
        {
            await Task.Delay(800);
            
            var data = new List<HistoricalData>();
            var totalHours = (int)(request.EndTime - request.StartTime).TotalHours;
            var recordCount = Math.Min(totalHours, request.PageSize);
            
            // 使用第一个设备ID和数据点ID（如果有的话）
            var deviceId = request.DeviceIds?.FirstOrDefault() ?? 0;
            var dataPointId = request.DataPointIds?.FirstOrDefault() ?? 0;
            
            for (int i = 0; i < recordCount; i++)
            {
                var timestamp = request.StartTime.AddHours(i);
                data.Add(new HistoricalData
                {
                    Id = i + 1,
                    DeviceId = deviceId,
                    DataPointId = dataPointId,
                    Value = (_random.NextDouble() * 100).ToString("F2"),
                    Timestamp = timestamp,
                    Quality = DataQuality.Good
                });
            }
            
            return new HistoricalDataQueryResult
            {
                Data = data,
                TotalCount = data.Count,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };
        }

        public async Task<StatisticsResult> GetDeviceStatisticsResultAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            await Task.Delay(600);
            
            var totalHours = (endTime - startTime).TotalHours;
            var onlineHours = totalHours * 0.85; // 模拟85%在线时间
            
            return new StatisticsResult
            {
                DeviceId = deviceId,
                DeviceName = $"Device_{deviceId}",
                StartTime = startTime,
                EndTime = endTime,
                RunningHours = totalHours,
                OnlineHours = onlineHours,
                OfflineHours = totalHours - onlineHours,
                ErrorCount = _random.Next(0, 5),
                ErrorHours = _random.NextDouble() * 2,
                DataQualityPercentage = 95.0 + _random.NextDouble() * 5,
                TotalDataPoints = (long)(totalHours * 24), // 假设每小时24个数据点
                GoodDataPoints = (long)(totalHours * 24 * 0.95) // 95%的数据质量良好
            };
        }

        public async Task<TrendAnalysisResult> GetTrendAnalysisAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            await Task.Delay(400);
            
            return new TrendAnalysisResult
            {
                DataPointId = dataPointId,
                DataPointName = $"DataPoint_{dataPointId}",
                StartTime = startTime,
                EndTime = endTime,
                TrendType = _random.NextDouble() > 0.5 ? TrendType.Rising : TrendType.Falling,
                TrendStrength = _random.NextDouble() * 2 - 1, // -1到1之间的趋势强度
                Slope = _random.NextDouble() * 10 - 5,
                Intercept = _random.NextDouble() * 100,
                CorrelationCoefficient = _random.NextDouble(),
                DataPointCount = (int)(endTime - startTime).TotalHours
            };
        }

        public async Task<bool> ExportDataAsync(int deviceId, DateTime startTime, DateTime endTime, string filePath, ExportFormat format)
        {
            await Task.Delay(2000); // 模拟导出时间
            
            // 模拟导出成功
            return true;
        }

        public async Task<int> CleanupExpiredDataAsync()
        {
            await Task.Delay(1000);
            return _random.Next(100, 1000); // 模拟清理的记录数
        }

        public async Task<int> CleanupExpiredDataAsync(int deviceId)
        {
            await Task.Delay(800);
            return _random.Next(50, 500); // 模拟清理的记录数
        }
    }
}