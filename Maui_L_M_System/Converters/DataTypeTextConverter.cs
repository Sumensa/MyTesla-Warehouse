using System;
using System.Globalization;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 数据类型文本转换器
    /// </summary>
    public class DataTypeTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DataType dataType)
            {
                return dataType switch
                {
                    DataType.Boolean => "布尔值",
                    DataType.Int16 => "16位整数",
                    DataType.Int32 => "32位整数",
                    DataType.Float => "单精度浮点数",
                    DataType.Double => "双精度浮点数",
                    DataType.String => "字符串",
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