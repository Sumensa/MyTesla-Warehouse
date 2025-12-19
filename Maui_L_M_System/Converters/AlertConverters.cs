using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 报警严重程度文本转换器
    /// </summary>
    public class AlertSeverityTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AlertSeverity severity)
            {
                return severity switch
                {
                    AlertSeverity.Info => "信息",
                    AlertSeverity.Warning => "警告",
                    AlertSeverity.Error => "错误",
                    AlertSeverity.Critical => "严重",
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

    /// <summary>
    /// 报警严重程度颜色转换器
    /// </summary>
    public class AlertSeverityColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AlertSeverity severity)
            {
                return severity switch
                {
                    AlertSeverity.Info => Colors.Blue,
                    AlertSeverity.Warning => Colors.Orange,
                    AlertSeverity.Error => Colors.Red,
                    AlertSeverity.Critical => Colors.DarkRed,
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

    /// <summary>
    /// 数据质量文本转换器
    /// </summary>
    public class DataQualityTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DataQuality quality)
            {
                return quality switch
                {
                    DataQuality.Good => "良好",
                    DataQuality.Bad => "异常",
                    DataQuality.Uncertain => "不确定",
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

    /// <summary>
    /// 数据质量颜色转换器
    /// </summary>
    public class DataQualityColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DataQuality quality)
            {
                return quality switch
                {
                    DataQuality.Good => Colors.Green,
                    DataQuality.Bad => Colors.Red,
                    DataQuality.Uncertain => Colors.Orange,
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

    /// <summary>
    /// 整数到布尔值转换器
    /// </summary>
    public class IntToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int intValue)
            {
                return intValue > 0;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 布尔值到可见性转换器
    /// </summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue;
            }
            if (value is int intValue)
            {
                return intValue > 0;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}