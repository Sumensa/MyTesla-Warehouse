using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 数据导出服务
    /// </summary>
    public class DataExportService
    {
        private readonly IHistoricalDataRepository _historicalDataRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDataPointRepository _dataPointRepository;
        private readonly ExcelExportService _excelExportService;
        private readonly ILogger<DataExportService> _logger;

        public DataExportService(
            IHistoricalDataRepository historicalDataRepository,
            IDeviceRepository deviceRepository,
            IDataPointRepository dataPointRepository,
            ExcelExportService excelExportService,
            ILogger<DataExportService> logger)
        {
            _historicalDataRepository = historicalDataRepository;
            _deviceRepository = deviceRepository;
            _dataPointRepository = dataPointRepository;
            _excelExportService = excelExportService;
            _logger = logger;
        }

        /// <summary>
        /// 导出设备历史数据
        /// </summary>
        public async Task<string> ExportDeviceHistoricalDataAsync(
            int deviceId, 
            DateTime startTime, 
            DateTime endTime, 
            ExportFormat format,
            string customFilePath = null)
        {
            try
            {
                var device = await _deviceRepository.GetByIdAsync(deviceId);
                if (device == null)
                {
                    _logger.LogWarning($"Device with ID {deviceId} not found");
                    return string.Empty;
                }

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

                // 生成文件路径
                var fileName = customFilePath ?? GenerateFileName(device.Name, startTime, endTime, format);
                var filePath = Path.Combine(GetExportDirectory(), fileName);

                // 根据格式导出
                bool success;
                switch (format)
                {
                    case ExportFormat.CSV:
                        success = await ExportToCsvAsync(exportData, filePath);
                        break;
                    case ExportFormat.Excel:
                        success = await _excelExportService.ExportHistoricalDataToExcelAsync(exportData, filePath);
                        break;
                    case ExportFormat.JSON:
                        success = await ExportToJsonAsync(exportData, filePath);
                        break;
                    default:
                        success = false;
                        break;
                }

                if (success)
                {
                    _logger.LogInformation($"Successfully exported {exportData.Count()} records to {filePath}");
                    return filePath;
                }
                else
                {
                    _logger.LogError($"Failed to export data to {filePath}");
                    return string.Empty;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error exporting device {deviceId} data");
                return string.Empty;
            }
        }

        /// <summary>
        /// 导出统计报告
        /// </summary>
        public async Task<string> ExportStatisticsReportAsync(
            StatisticsResult statistics,
            ExportFormat format,
            string customFilePath = null)
        {
            try
            {
                // 转换统计数据为导出格式
                var exportData = statistics.DataPointStats.Select(stat => new
                {
                    DeviceId = statistics.DeviceId,
                    DeviceName = statistics.DeviceName,
                    DataPointName = stat.Name,
                    Count = stat.Count,
                    Average = stat.Average,
                    Maximum = stat.Maximum,
                    Minimum = stat.Minimum,
                    LatestValue = stat.LatestValue,
                    LatestTimestamp = stat.LatestTimestamp,
                    Unit = stat.Unit
                });

                // 生成文件路径
                var fileName = customFilePath ?? GenerateStatisticsFileName(statistics.DeviceName, statistics.StartTime, statistics.EndTime, format);
                var filePath = Path.Combine(GetExportDirectory(), fileName);

                // 根据格式导出
                bool success;
                switch (format)
                {
                    case ExportFormat.CSV:
                        success = await ExportStatisticsToCsvAsync(exportData, filePath);
                        break;
                    case ExportFormat.Excel:
                        success = await _excelExportService.ExportStatisticsToExcelAsync(exportData, filePath);
                        break;
                    case ExportFormat.JSON:
                        success = await ExportToJsonAsync(exportData, filePath);
                        break;
                    default:
                        success = false;
                        break;
                }

                if (success)
                {
                    _logger.LogInformation($"Successfully exported statistics report to {filePath}");
                    return filePath;
                }
                else
                {
                    _logger.LogError($"Failed to export statistics report to {filePath}");
                    return string.Empty;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting statistics report");
                return string.Empty;
            }
        }

        /// <summary>
        /// 批量导出多个设备的数据
        /// </summary>
        public async Task<List<string>> BatchExportDevicesDataAsync(
            List<int> deviceIds,
            DateTime startTime,
            DateTime endTime,
            ExportFormat format)
        {
            var exportedFiles = new List<string>();

            foreach (var deviceId in deviceIds)
            {
                var filePath = await ExportDeviceHistoricalDataAsync(deviceId, startTime, endTime, format);
                if (!string.IsNullOrEmpty(filePath))
                {
                    exportedFiles.Add(filePath);
                }
            }

            _logger.LogInformation($"Batch export completed. {exportedFiles.Count}/{deviceIds.Count} devices exported successfully.");
            return exportedFiles;
        }

        #region 私有方法

        /// <summary>
        /// 获取导出目录
        /// </summary>
        private string GetExportDirectory()
        {
            var exportDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "LaboratorySystem", "Exports");
            if (!Directory.Exists(exportDir))
            {
                Directory.CreateDirectory(exportDir);
            }
            return exportDir;
        }

        /// <summary>
        /// 生成文件名
        /// </summary>
        private string GenerateFileName(string deviceName, DateTime startTime, DateTime endTime, ExportFormat format)
        {
            var safeDeviceName = string.Join("_", deviceName.Split(Path.GetInvalidFileNameChars()));
            string extension;
            switch (format)
            {
                case ExportFormat.CSV:
                    extension = "csv";
                    break;
                case ExportFormat.Excel:
                    extension = "xlsx";
                    break;
                case ExportFormat.JSON:
                    extension = "json";
                    break;
                default:
                    extension = "txt";
                    break;
            }

            return $"{safeDeviceName}_历史数据_{startTime:yyyyMMdd}_{endTime:yyyyMMdd}.{extension}";
        }

        /// <summary>
        /// 生成统计报告文件名
        /// </summary>
        private string GenerateStatisticsFileName(string deviceName, DateTime startTime, DateTime endTime, ExportFormat format)
        {
            var safeDeviceName = string.Join("_", deviceName.Split(Path.GetInvalidFileNameChars()));
            string extension;
            switch (format)
            {
                case ExportFormat.CSV:
                    extension = "csv";
                    break;
                case ExportFormat.Excel:
                    extension = "xlsx";
                    break;
                case ExportFormat.JSON:
                    extension = "json";
                    break;
                default:
                    extension = "txt";
                    break;
            }

            return $"{safeDeviceName}_统计报告_{startTime:yyyyMMdd}_{endTime:yyyyMMdd}.{extension}";
        }

        /// <summary>
        /// 导出到CSV格式
        /// </summary>
        private Task<bool> ExportToCsvAsync(IEnumerable<object> data, string filePath)
        {
            try
            {
                var csv = new StringBuilder();
                
                // 添加BOM以支持中文
                csv.Append('\uFEFF');
                
                // 添加标题行
                csv.AppendLine("设备ID,设备名称,数据点ID,数据点名称,地址,数据类型,数值,单位,数据质量,时间戳");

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
                    
                    csv.AppendLine($"{deviceId},\"{deviceName}\",{dataPointId}," +
                                 $"\"{dataPointName}\",{address},{dataType}," +
                                 $"\"{value}\",{unit},{quality}," +
                                 $"{timestampStr}");
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to export CSV to {filePath}");
                return Task.FromResult(false);
            }
        }

        /// <summary>
        /// 导出统计数据到CSV格式
        /// </summary>
        private Task<bool> ExportStatisticsToCsvAsync(IEnumerable<object> data, string filePath)
        {
            try
            {
                var csv = new StringBuilder();
                
                // 添加BOM以支持中文
                csv.Append('\uFEFF');
                
                // 添加标题行
                csv.AppendLine("设备ID,设备名称,数据点名称,数据数量,平均值,最大值,最小值,最新值,最新时间,单位");

                // 添加数据行
                foreach (var item in data)
                {
                    var type = item.GetType();
                    var deviceId = type.GetProperty("DeviceId")?.GetValue(item) ?? "";
                    var deviceName = type.GetProperty("DeviceName")?.GetValue(item) ?? "";
                    var dataPointName = type.GetProperty("DataPointName")?.GetValue(item) ?? "";
                    var count = type.GetProperty("Count")?.GetValue(item) ?? "";
                    var average = type.GetProperty("Average")?.GetValue(item);
                    var maximum = type.GetProperty("Maximum")?.GetValue(item);
                    var minimum = type.GetProperty("Minimum")?.GetValue(item);
                    var latestValue = type.GetProperty("LatestValue")?.GetValue(item) ?? "";
                    var latestTimestamp = type.GetProperty("LatestTimestamp")?.GetValue(item);
                    var unit = type.GetProperty("Unit")?.GetValue(item) ?? "";
                    
                    var averageStr = average is double avgVal ? avgVal.ToString("F2") : "";
                    var maximumStr = maximum is double maxVal ? maxVal.ToString("F2") : "";
                    var minimumStr = minimum is double minVal ? minVal.ToString("F2") : "";
                    var latestTimestampStr = latestTimestamp is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : "";
                    
                    csv.AppendLine($"{deviceId},\"{deviceName}\",\"{dataPointName}\"," +
                                 $"{count},{averageStr}," +
                                 $"{maximumStr},{minimumStr}," +
                                 $"\"{latestValue}\",{latestTimestampStr}," +
                                 $"{unit}");
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to export statistics CSV to {filePath}");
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
                var options = new JsonSerializerOptions 
                { 
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                
                var json = JsonSerializer.Serialize(data, options);
                File.WriteAllText(filePath, json, Encoding.UTF8);
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to export JSON to {filePath}");
                return Task.FromResult(false);
            }
        }

        #endregion
    }
}