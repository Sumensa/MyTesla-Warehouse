using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 访问类型颜色转换器
    /// </summary>
    public class AccessTypeColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AccessType accessType)
            {
                return accessType switch
                {
                    AccessType.ReadOnly => Colors.Blue,
                    AccessType.WriteOnly => Colors.Orange,
                    AccessType.ReadWrite => Colors.Green,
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