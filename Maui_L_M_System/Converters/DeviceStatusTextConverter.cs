using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 设备状态文本转换器
    /// </summary>
    public class DeviceStatusTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DeviceStatus status)
            {
                return status switch
                {
                    DeviceStatus.Online => "在线",
                    DeviceStatus.Offline => "离线",
                    DeviceStatus.Error => "错误",
                    DeviceStatus.Maintenance => "维护中",
                    _ => "未知"
                };
            }
            return "未知";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}