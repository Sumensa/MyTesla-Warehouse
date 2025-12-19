using System;
using System.Collections.Generic;
using System.Globalization;
using DB_Core.Models.Models;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 连接信息转换器
    /// </summary>
    public class ConnectionInfoConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DeviceModels device)
            {
                return GetConnectionInfo(device);
            }
            
            return "未配置";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private string GetConnectionInfo(DeviceModels device)
        {
            if (string.IsNullOrWhiteSpace(device.ConnectionConfig))
                return "未配置";

            try
            {
                var config = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(device.ConnectionConfig);
                
                if (config.ContainsKey("IpAddress") && config.ContainsKey("Port"))
                {
                    var ip = config["IpAddress"]?.ToString() ?? "";
                    var port = config["Port"]?.ToString() ?? "";
                    return $"连接: {ip}:{port}";
                }
            }
            catch
            {
                // 解析失败时返回默认值
            }

            return "未配置";
        }
    }
}