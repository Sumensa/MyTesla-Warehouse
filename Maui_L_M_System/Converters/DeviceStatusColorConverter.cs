using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 设备状态颜色转换器
    /// </summary>
    public class DeviceStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DeviceStatus status)
            {
                return status switch
                {
                    DeviceStatus.Online => Colors.Green,
                    DeviceStatus.Offline => Colors.Gray,
                    DeviceStatus.Error => Colors.Red,
                    DeviceStatus.Maintenance => Colors.Orange,
                    _ => Colors.Gray
                };
            }
            return Colors.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}