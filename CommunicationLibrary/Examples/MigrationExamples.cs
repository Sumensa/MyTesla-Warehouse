using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Legacy;

namespace CommunicationLibrary.Examples
{
    /// <summary>
    /// 迁移示例代码，展示如何从旧API迁移到新API
    /// </summary>
    public class MigrationExamples
    {
        private readonly ICommunicationProtocolFactory _factory;

        public MigrationExamples(ICommunicationProtocolFactory factory)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        #region ModbusTCP迁移示例

        /// <summary>
        /// 旧的ModbusTcpService使用方式
        /// </summary>
        [Obsolete("此方法展示旧的使用方式，仅供参考")]
        public async Task OldModbusTcpUsage()
        {
            // 旧方式 - 不推荐
            var service = new ModbusTcpServiceWrapper(slaveAddress: 1, receiveTimeout: 5000);
            
            try
            {
                // 连接设备
                bool connected = await service.ConnectAsync("192.168.1.100", 502);
                if (!connected)
                {
                    Console.WriteLine("连接失败");
                    return;
                }

                // 读取保持寄存器
                var values = await service.ReadHoldingRegistersAsUshort(0, 10);
                Console.WriteLine($"读取到 {values.Length} 个寄存器值");

                // 写入单个寄存器
                await service.WriteSingleRegisterAsync(0, 123);

                // 批量读取
                var addresses = new List<ushort> { 0, 1, 2, 3, 4 };
                var results = await service.ReadMultipleRegisters(addresses);
                
                foreach (var kvp in results)
                {
                    Console.WriteLine($"地址 {kvp.Key}: 值 {kvp.Value}");
                }
            }
            finally
            {
                await service.DisconnectAsync();
                service.Dispose();
            }
        }

        /// <summary>
        /// 新的ModbusTCP协议使用方式
        /// </summary>
        public async Task NewModbusTcpUsage()
        {
            // 新方式 - 推荐
            var protocol = _factory.CreateProtocol("ModbusTCP");
            
            try
            {
                // 配置连接参数
                var config = new ModbusTcpConfig
                {
                    IpAddress = "192.168.1.100",
                    Port = 502,
                    SlaveAddress = 1,
                    ReceiveTimeout = 5000,
                    ConnectTimeout = 5000,
                    MaxReconnectAttempts = 3,
                    ReconnectInterval = 3000,
                    ByteOrder = ModbusByteOrder.ABCD
                };

                // 初始化协议
                bool initialized = await protocol.InitializeAsync(JsonSerializer.Serialize(config));
                if (!initialized)
                {
                    Console.WriteLine("协议初始化失败");
                    return;
                }

                // 订阅事件
                protocol.ConnectionStatusChanged += (sender, e) =>
                {
                    Console.WriteLine($"连接状态变化: {(e.IsConnected ? "已连接" : "已断开")} - {e.Reason}");
                };

                protocol.DataReceived += (sender, e) =>
                {
                    Console.WriteLine($"接收到数据: 地址 {e.Address}, 值 {e.Value}");
                };

                protocol.ErrorOccurred += (sender, e) =>
                {
                    Console.WriteLine($"发生错误: {e.ErrorMessage} (类型: {e.ErrorType})");
                };

                // 连接设备
                bool connected = await protocol.ConnectAsync();
                if (!connected)
                {
                    Console.WriteLine("连接失败");
                    return;
                }

                // 读取不同类型的数据
                var boolResult = await protocol.ReadAsync(0, DataType.Boolean);
                if (boolResult.IsSuccess)
                {
                    Console.WriteLine($"布尔值: {boolResult.Value}");
                }

                var intResult = await protocol.ReadAsync(1, DataType.Int16);
                if (intResult.IsSuccess)
                {
                    Console.WriteLine($"整数值: {intResult.Value}");
                }

                var floatResult = await protocol.ReadAsync(2, DataType.Float);
                if (floatResult.IsSuccess)
                {
                    Console.WriteLine($"浮点值: {floatResult.Value}");
                }

                // 写入不同类型的数据
                await protocol.WriteAsync(0, true, DataType.Boolean);
                await protocol.WriteAsync(1, (short)123, DataType.Int16);
                await protocol.WriteAsync(2, 3.14f, DataType.Float);

                // 批量操作
                var addresses = new[] { 0, 1, 2, 3, 4 };
                var readTasks = new List<Task>();
                
                foreach (var address in addresses)
                {
                    readTasks.Add(Task.Run(async () =>
                    {
                        var result = await protocol.ReadAsync(address, DataType.Int16);
                        if (result.IsSuccess)
                        {
                            Console.WriteLine($"地址 {address}: 值 {result.Value}");
                        }
                    }));
                }

                await Task.WhenAll(readTasks);

                // 测试重连功能
                bool reconnected = await protocol.ReconnectAsync();
                Console.WriteLine($"重连结果: {reconnected}");
            }
            finally
            {
                await protocol.DisconnectAsync();
                protocol.Dispose();
            }
        }

        #endregion

        #region DuplexSocket迁移示例

        /// <summary>
        /// 旧的DuplexSocketClient使用方式
        /// </summary>
        [Obsolete("此方法展示旧的使用方式，仅供参考")]
        public async Task OldDuplexSocketUsage()
        {
            // 旧方式 - 不推荐
            var client = DuplexSocketClientWrapper.Instance;
            
            // 订阅事件
            client.ReceivedEvent += OnDataReceived;
            client.ConnectionStatusChangedEvent += OnStatusChanged;
            client.ExceptionEvent += OnException;

            try
            {
                // 连接服务器
                await client.Connect("192.168.1.100", 8080);

                // 发送数据
                var data = System.Text.Encoding.UTF8.GetBytes("Hello Server");
                await client.Send(data);

                // 等待一段时间接收数据
                await Task.Delay(5000);
            }
            finally
            {
                await client.Disconnect();
            }

            void OnDataReceived(byte[] data)
            {
                var message = System.Text.Encoding.UTF8.GetString(data);
                Console.WriteLine($"接收到数据: {message}");
            }

            void OnStatusChanged(DuplexClientStatus status)
            {
                Console.WriteLine($"连接状态: {status}");
            }

            void OnException(Exception ex)
            {
                Console.WriteLine($"异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 新的DuplexSocket协议使用方式
        /// </summary>
        public async Task NewDuplexSocketUsage()
        {
            // 新方式 - 推荐
            var protocol = _factory.CreateProtocol("DuplexSocket");
            
            try
            {
                // 配置连接参数
                var config = new DuplexSocketConfig
                {
                    IpAddress = "192.168.1.100",
                    Port = 8080,
                    AutoReconnect = true,
                    MaxReconnectAttempts = 5,
                    ReconnectInterval = 3000,
                    ReceiveTimeout = 30000,
                    SendTimeout = 5000,
                    KeepAlive = true
                };

                // 初始化协议
                bool initialized = await protocol.InitializeAsync(JsonSerializer.Serialize(config));
                if (!initialized)
                {
                    Console.WriteLine("协议初始化失败");
                    return;
                }

                // 订阅事件
                protocol.ConnectionStatusChanged += (sender, e) =>
                {
                    Console.WriteLine($"连接状态变化: {(e.IsConnected ? "已连接" : "已断开")} - {e.Reason}");
                };

                protocol.DataReceived += (sender, e) =>
                {
                    if (e.RawData != null)
                    {
                        var message = System.Text.Encoding.UTF8.GetString(e.RawData);
                        Console.WriteLine($"接收到数据: {message}");
                    }
                };

                protocol.ErrorOccurred += (sender, e) =>
                {
                    Console.WriteLine($"发生错误: {e.ErrorMessage} (类型: {e.ErrorType})");
                };

                // 连接服务器
                bool connected = await protocol.ConnectAsync();
                if (!connected)
                {
                    Console.WriteLine("连接失败");
                    return;
                }

                // 发送不同类型的数据
                await protocol.WriteAsync(0, "Hello Server", DataType.String);
                await protocol.WriteAsync(0, 123, DataType.Int32);
                await protocol.WriteAsync(0, 3.14f, DataType.Float);

                // 直接发送字节数组（如果协议支持）
                if (protocol is Protocols.DuplexSocketProtocol duplexProtocol)
                {
                    var rawData = System.Text.Encoding.UTF8.GetBytes("Raw data message");
                    await duplexProtocol.SendAsync(rawData);
                }

                // 等待一段时间接收数据
                await Task.Delay(5000);

                // 测试重连功能
                bool reconnected = await protocol.ReconnectAsync();
                Console.WriteLine($"重连结果: {reconnected}");
            }
            finally
            {
                await protocol.DisconnectAsync();
                protocol.Dispose();
            }
        }

        #endregion

        #region 高级用法示例

        /// <summary>
        /// 多协议并发使用示例
        /// </summary>
        public async Task MultiProtocolUsage()
        {
            var modbusTcp = _factory.CreateProtocol("ModbusTCP");
            var duplexSocket = _factory.CreateProtocol("DuplexSocket");

            try
            {
                // 配置ModbusTCP
                var modbusConfig = new ModbusTcpConfig
                {
                    IpAddress = "192.168.1.100",
                    Port = 502,
                    SlaveAddress = 1
                };

                // 配置DuplexSocket
                var socketConfig = new DuplexSocketConfig
                {
                    IpAddress = "192.168.1.101",
                    Port = 8080
                };

                // 并行初始化
                var initTasks = new[]
                {
                    modbusTcp.InitializeAsync(JsonSerializer.Serialize(modbusConfig)),
                    duplexSocket.InitializeAsync(JsonSerializer.Serialize(socketConfig))
                };

                var initResults = await Task.WhenAll(initTasks);
                if (!initResults[0] || !initResults[1])
                {
                    Console.WriteLine("协议初始化失败");
                    return;
                }

                // 并行连接
                var connectTasks = new[]
                {
                    modbusTcp.ConnectAsync(),
                    duplexSocket.ConnectAsync()
                };

                var connectResults = await Task.WhenAll(connectTasks);
                Console.WriteLine($"ModbusTCP连接: {connectResults[0]}, DuplexSocket连接: {connectResults[1]}");

                // 并行操作
                var operationTasks = new List<Task>();

                // ModbusTCP读取任务
                operationTasks.Add(Task.Run(async () =>
                {
                    for (int i = 0; i < 10; i++)
                    {
                        var result = await modbusTcp.ReadAsync(i, DataType.Int16);
                        if (result.IsSuccess)
                        {
                            Console.WriteLine($"ModbusTCP 地址 {i}: {result.Value}");
                        }
                        await Task.Delay(1000);
                    }
                }));

                // DuplexSocket发送任务
                operationTasks.Add(Task.Run(async () =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        await duplexSocket.WriteAsync(0, $"Message {i}", DataType.String);
                        await Task.Delay(2000);
                    }
                }));

                await Task.WhenAll(operationTasks);
            }
            finally
            {
                // 并行断开连接
                var disconnectTasks = new[]
                {
                    modbusTcp.DisconnectAsync(),
                    duplexSocket.DisconnectAsync()
                };

                await Task.WhenAll(disconnectTasks);

                modbusTcp.Dispose();
                duplexSocket.Dispose();
            }
        }

        /// <summary>
        /// 错误处理和重连示例
        /// </summary>
        public async Task ErrorHandlingAndReconnectExample()
        {
            var protocol = _factory.CreateProtocol("ModbusTCP");

            try
            {
                var config = new ModbusTcpConfig
                {
                    IpAddress = "192.168.1.100",
                    Port = 502,
                    SlaveAddress = 1,
                    MaxReconnectAttempts = 5,
                    ReconnectInterval = 2000
                };

                await protocol.InitializeAsync(JsonSerializer.Serialize(config));

                // 设置详细的错误处理
                protocol.ErrorOccurred += (sender, e) =>
                {
                    Console.WriteLine($"错误类型: {e.ErrorType}");
                    Console.WriteLine($"错误消息: {e.ErrorMessage}");
                    
                    if (e.Exception != null)
                    {
                        Console.WriteLine($"异常详情: {e.Exception}");
                    }

                    // 根据错误类型采取不同的处理策略
                    switch (e.ErrorType)
                    {
                        case "Connect_Timeout":
                            Console.WriteLine("连接超时，将尝试重连");
                            break;
                        case "Read":
                            Console.WriteLine("读取失败，可能是设备响应问题");
                            break;
                        case "Write":
                            Console.WriteLine("写入失败，检查设备状态");
                            break;
                    }
                };

                protocol.ConnectionStatusChanged += (sender, e) =>
                {
                    Console.WriteLine($"连接状态: {(e.IsConnected ? "已连接" : "已断开")}");
                    Console.WriteLine($"状态变化原因: {e.Reason}");
                };

                // 尝试连接
                bool connected = await protocol.ConnectAsync();
                if (!connected)
                {
                    Console.WriteLine("初始连接失败，尝试重连");
                    connected = await protocol.ReconnectAsync();
                }

                if (connected)
                {
                    // 执行一些可能失败的操作
                    for (int i = 0; i < 100; i++)
                    {
                        try
                        {
                            var result = await protocol.ReadAsync(i % 10, DataType.Int16);
                            if (result.IsSuccess)
                            {
                                Console.WriteLine($"读取成功: 地址 {i % 10}, 值 {result.Value}");
                            }
                            else
                            {
                                Console.WriteLine($"读取失败: {result.ErrorMessage}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"操作异常: {ex.Message}");
                        }

                        await Task.Delay(500);
                    }
                }
            }
            finally
            {
                await protocol.DisconnectAsync();
                protocol.Dispose();
            }
        }

        #endregion

        #region 性能测试示例

        /// <summary>
        /// 性能测试示例
        /// </summary>
        public async Task PerformanceTestExample()
        {
            var protocol = _factory.CreateProtocol("ModbusTCP");

            try
            {
                var config = new ModbusTcpConfig
                {
                    IpAddress = "192.168.1.100",
                    Port = 502,
                    SlaveAddress = 1,
                    ReceiveTimeout = 1000 // 较短的超时时间以提高性能
                };

                await protocol.InitializeAsync(JsonSerializer.Serialize(config));
                bool connected = await protocol.ConnectAsync();

                if (!connected)
                {
                    Console.WriteLine("连接失败，无法进行性能测试");
                    return;
                }

                const int testCount = 1000;
                var startTime = DateTime.Now;

                // 顺序读取测试
                Console.WriteLine("开始顺序读取测试...");
                var sequentialStartTime = DateTime.Now;
                
                for (int i = 0; i < testCount; i++)
                {
                    var result = await protocol.ReadAsync(i % 100, DataType.Int16);
                    if (!result.IsSuccess)
                    {
                        Console.WriteLine($"读取失败: {result.ErrorMessage}");
                    }
                }

                var sequentialTime = DateTime.Now - sequentialStartTime;
                Console.WriteLine($"顺序读取 {testCount} 次耗时: {sequentialTime.TotalMilliseconds:F2} ms");
                Console.WriteLine($"平均每次读取: {sequentialTime.TotalMilliseconds / testCount:F2} ms");

                // 并发读取测试
                Console.WriteLine("开始并发读取测试...");
                var concurrentStartTime = DateTime.Now;

                var concurrentTasks = new List<Task>();
                for (int i = 0; i < testCount; i++)
                {
                    int address = i % 100;
                    concurrentTasks.Add(Task.Run(async () =>
                    {
                        var result = await protocol.ReadAsync(address, DataType.Int16);
                        if (!result.IsSuccess)
                        {
                            Console.WriteLine($"并发读取失败: {result.ErrorMessage}");
                        }
                    }));
                }

                await Task.WhenAll(concurrentTasks);

                var concurrentTime = DateTime.Now - concurrentStartTime;
                Console.WriteLine($"并发读取 {testCount} 次耗时: {concurrentTime.TotalMilliseconds:F2} ms");
                Console.WriteLine($"并发性能提升: {sequentialTime.TotalMilliseconds / concurrentTime.TotalMilliseconds:F2}x");

                var totalTime = DateTime.Now - startTime;
                Console.WriteLine($"总测试时间: {totalTime.TotalSeconds:F2} 秒");
            }
            finally
            {
                await protocol.DisconnectAsync();
                protocol.Dispose();
            }
        }

        #endregion
    }
}