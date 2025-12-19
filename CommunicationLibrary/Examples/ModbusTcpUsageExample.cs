using CommunicationLibrary.Helper;
using Common.UtilitiesLibrary.Model;
using Common.UtilitiesLibrary.Const;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CommunicationLibrary.Examples
{
    /// <summary>
    /// ModbusTCP使用示例
    /// </summary>
    public class ModbusTcpUsageExample
    {
        /// <summary>
        /// 基本使用示例
        /// </summary>
        public async Task BasicUsageExample()
        {
            // 创建ModbusTCP服务实例（非单例模式）
            var modbusService = new ModbusTcpService(slaveAddress: 1, receiveTimeout: 5000);

            try
            {
                // 连接到Modbus设备
                bool connected = await modbusService.ConnectAsync("192.168.1.100", 502);
                if (!connected)
                {
                    Console.WriteLine("连接失败");
                    return;
                }

                Console.WriteLine("连接成功");

                // 读取保持寄存器
                var holdingRegisters = await modbusService.ReadHoldingRegistersAsUshort(0, 10);
                Console.WriteLine($"读取到 {holdingRegisters.Length} 个保持寄存器");

                // 读取输入寄存器
                var inputRegisters = await modbusService.ReadInputRegistersAsUshort(0, 5);
                Console.WriteLine($"读取到 {inputRegisters.Length} 个输入寄存器");

                // 读取线圈状态
                var coils = await modbusService.ReadCoilsAsBool(0, 16);
                Console.WriteLine($"读取到 {coils.Length} 个线圈状态");

                // 写入单个寄存器
                await modbusService.WriteSingleRegisterAsync(100, 1234);
                Console.WriteLine("写入寄存器成功");

                // 批量读取多个寄存器
                var addresses = new List<ushort> { 0, 1, 2, 3, 4 };
                var values = await modbusService.ReadMultipleRegisters(addresses);
                foreach (var kvp in values)
                {
                    Console.WriteLine($"地址 {kvp.Key}: 值 {kvp.Value}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"操作异常: {ex.Message}");
            }
            finally
            {
                // 断开连接
                await modbusService.DisconnectAsync();
                Console.WriteLine("连接已断开");
            }
        }

        /// <summary>
        /// 直接使用ClientModbusTCP的示例
        /// </summary>
        public async Task DirectClientUsageExample()
        {
            // 直接使用ClientModbusTCP（非单例模式）
            var client = new ClientModbusTCP(slaveAddress: 1, receiveTimeout: 3000);

            // 订阅事件
            client.SocketStatusChangedEvent += (status) =>
            {
                Console.WriteLine($"连接状态变化: {status}");
            };

            client.ReceivedEvent += (transmit) =>
            {
                Console.WriteLine($"接收到数据: {transmit.Message}");
            };

            client.SentEvent += (transmit) =>
            {
                Console.WriteLine($"发送数据: {transmit.Message}");
            };

            try
            {
                // 连接
                var connection = new Connection("192.168.1.100", 502);
                await client.Connect(connection);

                if (client.Connected)
                {
                    Console.WriteLine("连接成功");
                    await client.ReadHoldingRegisters(10,10);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"操作异常: {ex.Message}");
            }
            finally
            {
                await client.Disconnect();
            }
        }

        /// <summary>
        /// 多个客户端实例示例（展示非单例的优势）
        /// </summary>
        public async Task MultipleClientsExample()
        {
            // 创建多个客户端实例连接不同的设备
            var tasks = new List<Task>();

            // 设备1
            tasks.Add(Task.Run(async () =>
            {
                var service1 = new ModbusTcpService(1, 5000);
                if (await service1.ConnectAsync("192.168.1.100"))
                {
                    var data = await service1.ReadHoldingRegistersAsUshort(0, 5);
                    Console.WriteLine($"设备1读取到 {data.Length} 个寄存器");
                }
            }));

            // 设备2
            tasks.Add(Task.Run(async () =>
            {
                var service2 = new ModbusTcpService(2, 5000);
                if (await service2.ConnectAsync("192.168.1.101"))
                {
                    var data = await service2.ReadHoldingRegistersAsUshort(0, 5);
                    Console.WriteLine($"设备2读取到 {data.Length} 个寄存器");
                }
            }));

            // 设备3
            tasks.Add(Task.Run(async () =>
            {
                var service3 = new ModbusTcpService(3, 5000);
                if (await service3.ConnectAsync("192.168.1.102"))
                {
                    var data = await service3.ReadHoldingRegistersAsUshort(0, 5);
                    Console.WriteLine($"设备3读取到 {data.Length} 个寄存器");
                }
            }));

            // 并行执行所有任务
            await Task.WhenAll(tasks);
            Console.WriteLine("所有设备通讯完成");
        }

        /// <summary>
        /// 在ViewModel中使用的示例
        /// </summary>
        public class DeviceMonitoringViewModel : IDisposable
        {
            private ModbusTcpService _modbusService;
            private bool _disposed = false;

            public DeviceMonitoringViewModel()
            {
                _modbusService = new ModbusTcpService(1, 5000);
                
                // 订阅状态变化
                _modbusService.SubscribeToStatusChanges(OnConnectionStatusChanged);
            }

            public async Task<bool> ConnectToDeviceAsync(string ipAddress, ushort port = 502)
            {
                return await _modbusService.ConnectAsync(ipAddress, port);
            }

            public async Task<Dictionary<string, object>> ReadDeviceDataAsync()
            {
                var result = new Dictionary<string, object>();

                try
                {
                    // 读取温度（假设在地址0）
                    var tempData = await _modbusService.ReadHoldingRegistersAsUshort(0, 1);
                    if (tempData.Length > 0)
                    {
                        result["Temperature"] = tempData[0] / 10.0; // 假设需要除以10
                    }

                    // 读取压力（假设在地址1）
                    var pressureData = await _modbusService.ReadHoldingRegistersAsUshort(1, 1);
                    if (pressureData.Length > 0)
                    {
                        result["Pressure"] = pressureData[0];
                    }

                    // 读取状态位（假设在线圈地址0-7）
                    var statusBits = await _modbusService.ReadCoilsAsBool(0, 8);
                    for (int i = 0; i < statusBits.Length; i++)
                    {
                        result[$"Status_{i}"] = statusBits[i];
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"读取设备数据失败: {ex.Message}");
                }

                return result;
            }

            private void OnConnectionStatusChanged(SocketStatus status)
            {
                Console.WriteLine($"设备连接状态: {status}");
                // 在这里可以更新UI或触发其他业务逻辑
            }

            public void Dispose()
            {
                if (!_disposed)
                {
                    _modbusService?.Dispose();
                    _disposed = true;
                }
            }
        }
    }
}