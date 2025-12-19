using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Factories;
using CommunicationLibrary.Interfaces;

using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Maui_L_M_System
{
    /// <summary>
    /// 数据读取测试类
    /// </summary>
    public class TestDataRead
    {
        private readonly ICommunicationProtocolFactory _protocolFactory;

        public TestDataRead(ICommunicationProtocolFactory protocolFactory)
        {
            _protocolFactory = protocolFactory;
        }

        /// <summary>
        /// 测试读取数据
        /// </summary>
        public async Task TestReadData(string jsonConect)
        {
            try
            {
                Console.WriteLine("开始测试数据读取...");
                
                // 创建ModbusTCP协议实例
                var protocol = _protocolFactory.CreateProtocol("ModbusTCP");
                if (protocol == null)
                {
                    Console.WriteLine("无法创建ModbusTCP协议实例");
                    return;
                }
                
                Console.WriteLine($"成功创建协议实例: {protocol.ProtocolName}");


                //JsonSerializer.Serialize(duplexSocketConfig)
                var initialized = await protocol.InitializeAsync(jsonConect);
                if (!initialized)
                {
                    Console.WriteLine("协议初始化失败");
                    return;
                }
                
                Console.WriteLine("协议初始化成功");
                
                // 连接设备
                var connected = await protocol.ConnectAsync();
                if (!connected)
                {
                    Console.WriteLine("设备连接失败");
                    return;
                }
                
                Console.WriteLine("设备连接成功");
                
                // 读取数据
                var result = await protocol.ReadAsync(1, DataType.Int16);
                if (result.IsSuccess)
                {
                    Console.WriteLine($"读取数据成功: {result.Value}");
                }
                else
                {
                    Console.WriteLine($"读取数据失败: {result.ErrorMessage}");
                }
                
                // 断开连接
                await protocol.DisconnectAsync();
                Console.WriteLine("设备断开连接");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"测试过程中发生异常: {ex.Message}");
            }
        }
    }
}