using DB_Core.Models.Attributes;
using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 数据分析服务实现
    /// </summary>
    public class AnalysisService : BasePermissionService, IAnalysisService
    {
        private readonly IHistoricalDataRepository _historicalDataRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDataPointRepository _dataPointRepository;
        private readonly IDataRetentionPolicyRepository _dataRetentionPolicyRepository;
        private readonly ExcelExportService _excelExportService;

        public AnalysisService(
            IHistoricalDataRepository historicalDataRepository,
            IDeviceRepository deviceRepository,
            IDataPointRepository dataPointRepository,
            IDataRetentionPolicyRepository dataRetentionPolicyRepository,
            ExcelExportService excelExportService,
            IPermissionInterceptorService permissionInterceptor,
            IPermissionContextService permissionContext)
            : base(permissionInterceptor, permissionContext)
        {
            _historicalDataRepository = historicalDataRepository;
            _deviceRepository = deviceRepository;
            _dataPointRepository = dataPointRepository;
            _dataRetentionPolicyRepository = dataRetentionPolicyRepository;
            _excelExportService = excelExportService;
        }

        #region Task 6.1 - 历史数据查询功能

        /// <summary>
        /// 根据复杂查询条件获取历史数据
        /// </summary>
        [RequirePermission("HistoricalData", "View", Description = "查看历史数据")]
        public async Task<HistoricalDataQueryResult> GetHistoricalDataAsync(HistoricalDataQueryRequest request)
        {
            await CheckPermissionAsync();
            
            // 获取总数
            var totalCount = await _historicalDataRepository.GetHistoricalDataCountByComplexQueryAsync(
                request.DeviceIds,
                request.DataPointIds,
                request.StartTime,
                request.EndTime,
                request.Quality);

            // 获取分页数据
            var data = await _historicalDataRepository.GetHistoricalDataByComplexQueryAsync(
                request.DeviceIds,
                request.DataPointIds,
                request.StartTime,
                request.EndTime,
                request.Quality,
                request.PageNumber,
                request.PageSize,
                request.SortBy,
                request.SortAscending);

            var originalCount = totalCount;
            
            // 应用数据压缩（如果启用）
            if (request.EnableCompression)
            {
                data = ApplyDataCompression(data);
            }

            return new HistoricalDataQueryResult
            {
                Data = data,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                IsCompressed = request.EnableCompression,
                OriginalCount = originalCount
            };
        }

        /// <summary>
        /// 应用数据压缩算法
        /// </summary>
        private IEnumerable<HistoricalData> ApplyDataCompression(IEnumerable<HistoricalData> data)
        {
            var compressedData = new List<HistoricalData>();
            var groupedByDataPoint = data.GroupBy(d => d.DataPointId);

            foreach (var group in groupedByDataPoint)
            {
                var sortedData = group.OrderBy(d => d.Timestamp).ToList();
                if (sortedData.Count <= 2)
                {
                    compressedData.AddRange(sortedData);
                    continue;
                }

                // 保留第一个数据点
                compressedData.Add(sortedData.First());

                // 查找值变化的点
                for (int i = 1; i < sortedData.Count - 1; i++)
                {
                    var current = sortedData[i];
                    var previous = sortedData[i - 1];
                    var next = sortedData[i + 1];

                    // 如果当前值与前一个值不同，或者与下一个值不同，则保留
                    if (current.Value != previous.Value || current.Value != next.Value)
                    {
                        compressedData.Add(current);
                    }
                }

                // 保留最后一个数据点
                compressedData.Add(sortedData.Last());
            }

            return compressedData.OrderBy(d => d.Timestamp);
        }

        #endregion

        #region 原有接口实现

        [RequirePermission("Analysis", "View", Description = "查看数据分析结果")]
        public async Task<Dictionary<string, object>> GetDeviceStatisticsAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
            await CheckPermissionAsync();
            
            var device = await _deviceRepository.GetByIdAsync(deviceId);
            if (device == null)
                throw new ArgumentException($"Device with ID {deviceId} not found");

            var historicalData = await _historicalDataRepository.GetDataByDeviceAndTimeRangeAsync(deviceId, startTime, endTime);
            var dataPoints = await _dataPointRepository.GetDataPointsByDeviceIdAsync(deviceId);

            var statistics = new Dictionary<string, object>
            {
                ["DeviceId"] = deviceId,
                ["DeviceName"] = device.Name,
                ["StartTime"] = startTime,
                ["EndTime"] = endTime,
                ["TotalDataPoints"] = historicalData.Count(),
                ["DataPointCount"] = dataPoints.Count()
            };

            // 按数据点分组统计
            var dataPointStats = new List<object>();
            foreach (var dataPoint in dataPoints)
            {
                var pointData = historicalData.Where(hd => hd.DataPointId == dataPoint.Id);
                if (pointData.Any())
                {
                    var stat = new
                    {
                        DataPointId = dataPoint.Id,
                        Name = dataPoint.Name,
                        Count = pointData.Count(),
                        Unit = dataPoint.Unit
                    };
                    dataPointStats.Add(stat);
                }
            }

            statistics["DataPoints"] = dataPointStats;
            return statistics;
        }

        public async Task<IEnumerable<HistoricalData>> GetHistoricalDataAsync(int dataPointId, DateTime startTime, DateTime endTime, int limit = 1000)
        {
            var data = await _historicalDataRepository.GetDataByDataPointAndTimeRangeAsync(dataPointId, startTime, endTime);
            return data.OrderByDescending(hd => hd.Timestamp).Take(limit);
        }

        public async Task<double?> CalculateAverageAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            var data = await _historicalDataRepository.GetDataByDataPointAndTimeRangeAsync(dataPointId, startTime, endTime);
            var numericValues = data.Where(hd => double.TryParse(hd.Value, out _))
                                   .Select(hd => double.Parse(hd.Value));

            return numericValues.Any() ? (double?)numericValues.Average() : null;
        }

        public async Task<double?> CalculateMaximumAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            var data = await _historicalDataRepository.GetDataByDataPointAndTimeRangeAsync(dataPointId, startTime, endTime);
            var numericValues = data.Where(hd => double.TryParse(hd.Value, out _))
                                   .Select(hd => double.Parse(hd.Value));

            return numericValues.Any() ? (double?)numericValues.Max() : null;
        }

        public async Task<double?> CalculateMinimumAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
            var data = await _historicalDataRepository.GetDataByDataPointAndTimeRangeAsync(dataPointId, startTime, endTime);
            var numericValues = data.Where(hd => double.TryParse(hd.Value, out _))
                                   .Select(hd => double.Parse(hd.Value));

            return numericValues.Any() ? (double?)numericValues.Min() : null;
        }

        public async Task<string> ExportHistoricalDataAsync(int deviceId, DateTime startTime, DateTime endTime, string format = "csv")
        {
            ExportFormat exportFormat;
            switch (format.ToLower())
            {
                case "csv":
                    exportFormat = ExportFormat.CSV;
                    break;
                case "excel":
                    exportFormat = ExportFormat.Excel;
                    break;
                case "json":
                    exportFormat = ExportFormat.JSON;
                    break;
                default:
                    exportFormat = ExportFormat.CSV;
                    break;
            }

            var fileName = $"device_{deviceId}_data_{startTime:yyyyMMdd}_{endTime:yyyyMMdd}.{format.ToLower()}";
            var filePath = Path.Combine(Path.GetTempPath(), fileName);

            var success = await ExportDataAsync(deviceId, startTime, endTime, filePath, exportFormat);
            return success ? filePath : string.Empty;
        }

        #endregion

        #region Task 6.2 - 统计分析和趋势分析

        /// <summary>
        /// 获取设备统计分析结果
        /// </summary>
        public async Task<StatisticsResult> GetDeviceStatisticsResultAsync(int deviceId, DateTime startTime, DateTime endTime)
        {
                var device = await _deviceRepository.GetByIdAsync(deviceId);
                if (device == null)
                    throw new ArgumentException($"Device with ID {deviceId} not found");

                var historicalData = await _historicalDataRepository.GetDataByDeviceAndTimeRangeAsync(deviceId, startTime, endTime);
                var dataPoints = await _dataPointRepository.GetDataPointsByDeviceIdAsync(deviceId);

                var result = new StatisticsResult
                {
                    DeviceId = deviceId,
                    DeviceName = device.Name,
                    StartTime = startTime,
                    EndTime = endTime,
                    TotalDataPoints = historicalData.Count(),
                    GoodDataPoints = historicalData.Count(hd => hd.Quality == DataQuality.Good)
                };

                // 计算时间相关统计
                var totalHours = (endTime - startTime).TotalHours;
                result.RunningHours = totalHours;

                // 计算数据质量百分比
                result.DataQualityPercentage = result.TotalDataPoints > 0 
                    ? (double)result.GoodDataPoints / result.TotalDataPoints * 100 
                    : 0.0;

                // 计算数据点统计
                foreach (var dataPoint in dataPoints)
                {
                    var pointData = historicalData.Where(hd => hd.DataPointId == dataPoint.Id).ToList();
                    if (pointData.Any())
                    {
                        var stat = new DataPointStatistics
                        {
                            DataPointId = dataPoint.Id,
                            Name = dataPoint.Name,
                            Count = pointData.Count,
                            Unit = dataPoint.Unit
                        };

                        // 计算数值统计（仅对数值类型）
                        if (IsNumericDataType(dataPoint.DataType))
                        {
                            var numericValues = pointData.Where(hd => double.TryParse(hd.Value, out _))
                                                       .Select(hd => double.Parse(hd.Value)).ToList();
                            if (numericValues.Any())
                            {
                                stat.Average = numericValues.Average();
                                stat.Maximum = numericValues.Max();
                                stat.Minimum = numericValues.Min();
                            }
                        }

                        // 获取最新值
                        var latestData = pointData.OrderByDescending(hd => hd.Timestamp).FirstOrDefault();
                        if (latestData != null)
                        {
                            stat.LatestValue = latestData.Value;
                            stat.LatestTimestamp = latestData.Timestamp;
                        }

                        result.DataPointStats.Add(stat);
                    }
                }

                return result;
        }

        /// <summary>
        /// 获取数据点趋势分析结果
        /// </summary>
        public async Task<TrendAnalysisResult> GetTrendAnalysisAsync(int dataPointId, DateTime startTime, DateTime endTime)
        {
                var dataPoint = await _dataPointRepository.GetByIdAsync(dataPointId);
                if (dataPoint == null)
                    throw new ArgumentException($"DataPoint with ID {dataPointId} not found");

                var historicalData = await _historicalDataRepository.GetDataByDataPointAndTimeRangeAsync(dataPointId, startTime, endTime);
                var sortedData = historicalData.OrderBy(hd => hd.Timestamp).ToList();

                var result = new TrendAnalysisResult
                {
                    DataPointId = dataPointId,
                    DataPointName = dataPoint.Name,
                    StartTime = startTime,
                    EndTime = endTime,
                    DataPointCount = sortedData.Count
                };

                if (sortedData.Count < 2 || !IsNumericDataType(dataPoint.DataType))
                {
                    result.TrendType = TrendType.Stable;
                    return result;
                }

                // 提取数值数据
                var numericData = sortedData.Where(hd => double.TryParse(hd.Value, out _))
                                           .Select((hd, index) => new { 
                                               Index = index, 
                                               Value = double.Parse(hd.Value), 
                                               Timestamp = hd.Timestamp 
                                           }).ToList();

                if (numericData.Count < 2)
                {
                    result.TrendType = TrendType.Stable;
                    return result;
                }

                // 计算线性回归
                var regression = CalculateLinearRegression(numericData);
                result.Slope = regression.Slope;
                result.Intercept = regression.Intercept;
                result.CorrelationCoefficient = regression.Correlation;

                // 确定趋势类型和强度
                result.TrendStrength = regression.Slope;
                result.TrendType = DetermineTrendType(regression.Slope, regression.Correlation);

                // 生成趋势数据点
                result.TrendPoints = new List<TrendDataPoint>();
                for (int i = 0; i < numericData.Count; i++)
                {
                    var nd = numericData[i];
                    result.TrendPoints.Add(new TrendDataPoint
                    {
                        Timestamp = nd.Timestamp,
                        Value = regression.Intercept + regression.Slope * i
                    });
                }

                // 检测异常值
                result.Outliers = DetectOutliers(numericData, regression.Slope, regression.Intercept);

            return result;
        }

        #endregion

        #region Task 6.3 - 数据导出和清理功能

        /// <summary>
        /// 导出历史数据（支持多种格式）
        /// </summary>
        [RequirePermission("HistoricalData", "Export", Description = "导出历史数据")]
        public async Task<bool> ExportDataAsync(int deviceId, DateTime startTime, DateTime endTime, string filePath, ExportFormat format)
        {
            await CheckPermissionAsync();
            
            try
            {
                var device = await _deviceRepository.GetByIdAsync(deviceId);
                if (device == null)
                    return false;

                var historicalData = await _historicalDataRepository.GetDataByDeviceAndTimeRangeAsync(deviceId, startTime, endTime);
                var dataPoints = await _dataPointRepository.GetDataPointsByDeviceIdAsync(deviceId);

                // 创建导出数据结构
                var exportData = historicalData.Join(dataPoints,
                    hd => hd.DataPointId,
                    dp => dp.Id,
                    (hd, dp) => new
                    {
                        DeviceId = deviceId,
                        DeviceName = device.Name,
                        DataPointId = hd.DataPointId,
                        DataPointName = dp.Name,
                        Address = dp.Address,
                        DataType = dp.DataType.ToString(),
                        Value = hd.Value,
                        Unit = dp.Unit,
                        Quality = hd.Quality.ToString(),
                        Timestamp = hd.Timestamp
                    }).OrderBy(ed => ed.Timestamp);

                switch (format)
                {
                    case ExportFormat.CSV:
                        return await ExportToCsvAsync(exportData, filePath);
                    case ExportFormat.JSON:
                        return await ExportToJsonAsync(exportData, filePath);
                    case ExportFormat.Excel:
                        return await _excelExportService.ExportHistoricalDataToExcelAsync(exportData, filePath);
                    default:
                        return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 清理过期数据
        /// </summary>
        public async Task<int> CleanupExpiredDataAsync()
        {
            var policies = await _dataRetentionPolicyRepository.GetPoliciesForCleanupAsync();
            var totalDeleted = 0;

            foreach (var policy in policies)
            {
                var cutoffTime = DateTime.Now.AddDays(-policy.RetentionDays);
                var deleted = await _historicalDataRepository.DeleteExpiredDataAsync(policy.DeviceId, cutoffTime);
                totalDeleted += deleted;
            }

            return totalDeleted;
        }

        /// <summary>
        /// 根据设备ID清理过期数据
        /// </summary>
        public async Task<int> CleanupExpiredDataAsync(int deviceId)
        {
            var policy = await _dataRetentionPolicyRepository.GetByDeviceIdAsync(deviceId);
            if (policy == null || !policy.IsEnabled || policy.RetentionDays == -1)
                return 0;

            var cutoffTime = DateTime.Now.AddDays(-policy.RetentionDays);
            return await _historicalDataRepository.DeleteExpiredDataAsync(deviceId, cutoffTime);
        }

        #endregion

        #region 私有辅助方法

        /// <summary>
        /// 线性回归结果
        /// </summary>
        private class LinearRegressionResult
        {
            public double Slope { get; set; }
            public double Intercept { get; set; }
            public double Correlation { get; set; }
        }

        /// <summary>
        /// 从动态对象获取数值
        /// </summary>
        private double GetValueFromDynamic(object item)
        {
            var type = item.GetType();
            var valueProperty = type.GetProperty("Value");
            if (valueProperty != null)
            {
                return (double)valueProperty.GetValue(item);
            }
            return 0.0;
        }

        /// <summary>
        /// 从动态对象获取时间戳
        /// </summary>
        private DateTime GetTimestampFromDynamic(object item)
        {
            var type = item.GetType();
            var timestampProperty = type.GetProperty("Timestamp");
            if (timestampProperty != null)
            {
                return (DateTime)timestampProperty.GetValue(item);
            }
            return DateTime.MinValue;
        }

        /// <summary>
        /// 判断是否为数值数据类型
        /// </summary>
        private bool IsNumericDataType(DataType dataType)
        {
            return dataType == DataType.Int16 || 
                   dataType == DataType.Int32 || 
                   dataType == DataType.Float || 
                   dataType == DataType.Double;
        }

        /// <summary>
        /// 计算线性回归
        /// </summary>
        private LinearRegressionResult CalculateLinearRegression(IEnumerable<object> data)
        {
            var dataList = data.ToList();
            var n = dataList.Count;
            var sumX = 0.0;
            var sumY = 0.0;
            var sumXY = 0.0;
            var sumX2 = 0.0;
            var sumY2 = 0.0;
            
            for (int i = 0; i < n; i++)
            {
                var item = dataList[i];
                var x = (double)i;
                var y = GetValueFromDynamic(item);
                
                sumX += x;
                sumY += y;
                sumXY += x * y;
                sumX2 += x * x;
                sumY2 += y * y;
            }

            var slope = (n * sumXY - sumX * sumY) / (n * sumX2 - sumX * sumX);
            var intercept = (sumY - slope * sumX) / n;

            // 计算相关系数
            var numerator = n * sumXY - sumX * sumY;
            var denominator = Math.Sqrt((n * sumX2 - sumX * sumX) * (n * sumY2 - sumY * sumY));
            var correlation = denominator != 0 ? numerator / denominator : 0;

            return new LinearRegressionResult
            {
                Slope = slope,
                Intercept = intercept,
                Correlation = correlation * correlation // 返回R²
            };
        }

        /// <summary>
        /// 确定趋势类型
        /// </summary>
        private TrendType DetermineTrendType(double slope, double correlation)
        {
            const double slopeThreshold = 0.01;
            const double correlationThreshold = 0.5;

            if (correlation < correlationThreshold)
                return TrendType.Volatile;

            if (Math.Abs(slope) < slopeThreshold)
                return TrendType.Stable;

            return slope > 0 ? TrendType.Rising : TrendType.Falling;
        }

        /// <summary>
        /// 检测异常值
        /// </summary>
        private List<OutlierPoint> DetectOutliers(IEnumerable<object> data, double slope, double intercept)
        {
            var outliers = new List<OutlierPoint>();
            var dataList = data.ToList();
            var values = new List<double>();
            
            for (int i = 0; i < dataList.Count; i++)
            {
                values.Add(GetValueFromDynamic(dataList[i]));
            }
            
            var mean = values.Average();
            var stdDev = Math.Sqrt(values.Average(v => Math.Pow(v - mean, 2)));
            var threshold = 2 * stdDev; // 2倍标准差作为异常值阈值

            for (int i = 0; i < dataList.Count; i++)
            {
                var item = dataList[i];
                var expectedValue = intercept + slope * i;
                var actualValue = GetValueFromDynamic(item);
                var deviation = Math.Abs(actualValue - expectedValue);

                if (deviation > threshold)
                {
                    outliers.Add(new OutlierPoint
                    {
                        Timestamp = GetTimestampFromDynamic(item),
                        ActualValue = actualValue,
                        ExpectedValue = expectedValue,
                        DeviationScore = deviation / stdDev
                    });
                }
            }

            return outliers;
        }

        /// <summary>
        /// 导出到CSV格式
        /// </summary>
        private Task<bool> ExportToCsvAsync(IEnumerable<object> data, string filePath)
        {
            try
            {
                var csv = new StringBuilder();
                
                // 添加标题行
                csv.AppendLine("DeviceId,DeviceName,DataPointId,DataPointName,Address,DataType,Value,Unit,Quality,Timestamp");

                // 添加数据行
                foreach (var item in data)
                {
                    var type = item.GetType();
                    var deviceId = type.GetProperty("DeviceId")?.GetValue(item) ?? "";
                    var deviceName = type.GetProperty("DeviceName")?.GetValue(item) ?? "";
                    var dataPointId = type.GetProperty("DataPointId")?.GetValue(item) ?? "";
                    var dataPointName = type.GetProperty("DataPointName")?.GetValue(item) ?? "";
                    var address = type.GetProperty("Address")?.GetValue(item) ?? "";
                    var dataType = type.GetProperty("DataType")?.GetValue(item) ?? "";
                    var value = type.GetProperty("Value")?.GetValue(item) ?? "";
                    var unit = type.GetProperty("Unit")?.GetValue(item) ?? "";
                    var quality = type.GetProperty("Quality")?.GetValue(item) ?? "";
                    var timestamp = type.GetProperty("Timestamp")?.GetValue(item);
                    
                    var timestampStr = timestamp is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : "";
                    
                    csv.AppendLine($"{deviceId},{deviceName},{dataPointId}," +
                                 $"\"{dataPointName}\",{address},{dataType}," +
                                 $"\"{value}\",{unit},{quality}," +
                                 $"{timestampStr}");
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        /// <summary>
        /// 导出到JSON格式
        /// </summary>
        private Task<bool> ExportToJsonAsync(IEnumerable<object> data, string filePath)
        {
            try
            {
                var json = JsonSerializer.Serialize(data, new JsonSerializerOptions 
                { 
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                
                File.WriteAllText(filePath, json, Encoding.UTF8);
                return Task.FromResult(true);
            }
            catch
            {
                return Task.FromResult(false);
            }
        }

        #endregion
    }
}