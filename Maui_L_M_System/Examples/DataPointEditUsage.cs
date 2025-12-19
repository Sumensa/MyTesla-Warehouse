using System;
using System.Threading.Tasks;
using Common.UtilitiesLibrary.Const;
using DB_Core.Models.Enums;
using DB_Core.Models.Models;
using Maui_L_M_System.ViewModels;

namespace Maui_L_M_System.Examples
{
    /// <summary>
    /// 数据点编辑使用示例
    /// </summary>
    public class DataPointEditUsage
    {
        /// <summary>
        /// 演示如何使用修改后的数据点编辑功能
        /// </summary>
        public static void DemonstrateDataPointEdit()
        {
            Console.WriteLine("=== 数据点编辑功能演示 ===");
            
            // 1. 创建示例数据点
            var dataPoint = new DataPoint
            {
                Id = 1,
                DeviceId = 1,
                Name = "温度传感器",
                Address = 1001,  // 现在是int类型
                FunctionType = FunctionType.ReadHoldingRegisters,  // 分离的功能码
                DataType = DataType.Float,
                AccessType = AccessType.ReadOnly,
                Unit = "°C",
                Description = "环境温度监测"
            };
            
            Console.WriteLine($"数据点名称: {dataPoint.Name}");
            Console.WriteLine($"功能码: {GetFunctionTypeText(dataPoint.FunctionType)}");
            Console.WriteLine($"地址: {dataPoint.Address}");
            Console.WriteLine($"数据类型: {GetDataTypeText(dataPoint.DataType)}");
            Console.WriteLine($"访问类型: {GetAccessTypeText(dataPoint.AccessType)}");
            Console.WriteLine($"单位: {dataPoint.Unit}");
            Console.WriteLine($"描述: {dataPoint.Description}");
            
            Console.WriteLine("\n=== UI改进说明 ===");
            Console.WriteLine("1. 功能码和地址现在分开输入");
            Console.WriteLine("2. 功能码使用下拉选择器，显示中文名称和代码");
            Console.WriteLine("3. 地址使用数字键盘输入，限制为0-65535");
            Console.WriteLine("4. 实时验证地址范围和有效性");
            Console.WriteLine("5. 根据功能码显示相应的地址说明");
        }
        
        private static string GetFunctionTypeText(FunctionType functionType)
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
        
        private static string GetDataTypeText(DataType dataType)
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
        
        private static string GetAccessTypeText(AccessType accessType)
        {
            return accessType switch
            {
                AccessType.ReadOnly => "只读",
                AccessType.WriteOnly => "只写",
                AccessType.ReadWrite => "读写",
                _ => "未知"
            };
        }
    }
}