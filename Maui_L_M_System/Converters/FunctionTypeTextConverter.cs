using System;
using System.Globalization;
using Common.UtilitiesLibrary.Const;
using DB_Core.Models.Enums;
using Microsoft.Maui.Controls;

namespace Maui_L_M_System.Converters
{
    /// <summary>
    /// 功能码文本转换器
    /// </summary>
    public class FunctionTypeTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is FunctionType functionType)
            {
                return functionType switch
                {
                    FunctionType.ReadCoils => "读线圈 (01)",
                    FunctionType.ReadDiscreteInputs => "读离散输入 (02)",
                    FunctionType.ReadHoldingRegisters => "读保持寄存器 (03)",
                    FunctionType.ReadInputRegisters => "读输入寄存器 (04)",
                    FunctionType.WriteSingleCoil => "写单个线圈 (05)",
                    FunctionType.WriteSingleRegister => "写单个寄存器 (06)",
                    FunctionType.WriteMultipleCoils => "写多个线圈 (15)",
                    FunctionType.WriteMultipleRegisters => "写多个寄存器 (16)",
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