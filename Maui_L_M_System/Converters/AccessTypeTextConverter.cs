using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 访问类型文本转换器
    /// </summary>
    public class AccessTypeTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AccessType accessType)
            {
                return accessType switch
                {
                    AccessType.ReadOnly => "只读",
                    AccessType.WriteOnly => "只写",
                    AccessType.ReadWrite => "读写",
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