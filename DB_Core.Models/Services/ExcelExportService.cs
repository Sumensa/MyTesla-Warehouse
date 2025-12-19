using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// Excel导出服务（简化版，不依赖第三方库）
    /// </summary>
    public class ExcelExportService
    {
        /// <summary>
        /// 导出数据到Excel格式（实际为CSV格式，可被Excel打开）
        /// </summary>
        /// <param name="data">要导出的数据</param>
        /// <param name="filePath">文件路径</param>
        /// <param name="headers">表头</param>
        /// <returns>是否导出成功</returns>
        public async Task<bool> ExportToExcelAsync<T>(IEnumerable<T> data, string filePath, Dictionary<string, Func<T, object>> columnMappings)
        {
            try
            {
                var csv = new StringBuilder();
                
                // 添加BOM以支持中文
                csv.Append('\uFEFF');
                
                // 添加标题行
                var headers = string.Join(",", columnMappings.Keys.Select(h => $"\"{h}\""));
                csv.AppendLine(headers);

                // 添加数据行
                foreach (var item in data)
                {
                    var values = columnMappings.Values.Select(mapping => 
                    {
                        var value = mapping(item);
                        return value?.ToString()?.Replace("\"", "\"\"") ?? "";
                    });
                    
                    var row = string.Join(",", values.Select(v => $"\"{v}\""));
                    csv.AppendLine(row);
                }

                // 确保目录存在
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 导出历史数据到Excel
        /// </summary>
        public Task<bool> ExportHistoricalDataToExcelAsync(IEnumerable<object> data, string filePath)
        {
            var columnMappings = new Dictionary<string, Func<object, object>>
            {
                ["设备ID"] = item => GetPropertyValue(item, "DeviceId"),
                ["设备名称"] = item => GetPropertyValue(item, "DeviceName"),
                ["数据点ID"] = item => GetPropertyValue(item, "DataPointId"),
                ["数据点名称"] = item => GetPropertyValue(item, "DataPointName"),
                ["地址"] = item => GetPropertyValue(item, "Address"),
                ["数据类型"] = item => GetPropertyValue(item, "DataType"),
                ["数值"] = item => GetPropertyValue(item, "Value"),
                ["单位"] = item => GetPropertyValue(item, "Unit"),
                ["数据质量"] = item => GetPropertyValue(item, "Quality"),
                ["时间戳"] = item => {
                    var timestamp = GetPropertyValue(item, "Timestamp");
                    return timestamp is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : "";
                }
            };

            return ExportToExcelAsync(data, filePath, columnMappings);
        }

        /// <summary>
        /// 导出统计结果到Excel
        /// </summary>
        public Task<bool> ExportStatisticsToExcelAsync(IEnumerable<object> statistics, string filePath)
        {
            var columnMappings = new Dictionary<string, Func<object, object>>
            {
                ["设备ID"] = item => GetPropertyValue(item, "DeviceId"),
                ["设备名称"] = item => GetPropertyValue(item, "DeviceName"),
                ["数据点名称"] = item => GetPropertyValue(item, "DataPointName"),
                ["数据数量"] = item => GetPropertyValue(item, "Count"),
                ["平均值"] = item => {
                    var average = GetPropertyValue(item, "Average");
                    return average is double avgVal ? avgVal.ToString("F2") : "";
                },
                ["最大值"] = item => {
                    var maximum = GetPropertyValue(item, "Maximum");
                    return maximum is double maxVal ? maxVal.ToString("F2") : "";
                },
                ["最小值"] = item => {
                    var minimum = GetPropertyValue(item, "Minimum");
                    return minimum is double minVal ? minVal.ToString("F2") : "";
                },
                ["最新值"] = item => GetPropertyValue(item, "LatestValue") ?? "",
                ["最新时间"] = item => {
                    var timestamp = GetPropertyValue(item, "LatestTimestamp");
                    return timestamp is DateTime dt ? dt.ToString("yyyy-MM-dd HH:mm:ss") : "";
                },
                ["单位"] = item => GetPropertyValue(item, "Unit")
            };

            return ExportToExcelAsync(statistics, filePath, columnMappings);
        }

        /// <summary>
        /// 从对象获取属性值
        /// </summary>
        private object GetPropertyValue(object item, string propertyName)
        {
            if (item == null) return null;
            
            var type = item.GetType();
            var property = type.GetProperty(propertyName);
            return property?.GetValue(item);
        }
    }
}