using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Protocols;
using CommunicationLibrary.Results;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace CommunicationLibrary.Examples
{
    /// <summary>
    /// 串口协议使用示例
    /// </summary>
    public class SerialPortUsageExample
    {
        /// <summary>
        /// 基本使用示例
        /// </summary>
        public static async Task BasicUsageExample()
        {
            // 创建串口配置
            var config = new SerialPortConfig
            {
                PortName = "COM1",
                BaudRate = 9600,
                DataBits = 8,
                StopBits = System.IO.Ports.StopBits.One,
                Parity = System.IO.Ports.Parity.None,
                Handshake = System.IO.Ports.Handshake.None,
                ReadTimeout = 5000,
                WriteTimeout = 5000
            };

            // 序列化配置为JSON
            string configJson = JsonSerializer.Serialize(config);

            // 创建协议实例
            using (var protocol = new SerialPortProtocol())
            {
                // 注册事件处理
                protocol.DataReceived += (sender, e) =>
                {
                    Console.WriteLine($"接收到数据 - 地址: {e.Address}, 值: {e.Value}");
                };

                protocol.ConnectionStatusChanged += (sender, e) =>
                {
                    Console.WriteLine($"连接状态变化: {(e.IsConnected ? "已连接" : "已断开")} - {e.Reason}");
                };

                protocol.ErrorOccurred += (sender, e) =>
                {
                    Console.WriteLine($"发生错误: {e.ErrorMessage} ({e.ErrorType})");
                };

                try
                {
                    // 初始化协议
                    bool initialized = await protocol.InitializeAsync(configJson);
                    if (!initialized)
                    {
                        Console.WriteLine("协议初始化失败");
                        return;
                    }

                    // 连接设备
                    bool connected = await protocol.ConnectAsync();
                    if (!connected)
                    {
                        Console.WriteLine("设备连接失败");
                        return;
                    }

                    Console.WriteLine("设备连接成功");

                    // 读取数据
                    var readResult = await protocol.ReadAsync(1, DataType.Int32);
                    if (WriteResult.Success().IsSuccess)
                    {
                        Console.WriteLine($"读取成功: {readResult.Value}");
                    }
                    else
                    {
                        Console.WriteLine($"读取失败: {readResult.ErrorMessage}");
                    }

                    // 写入数据
                    var writeResult = await protocol.WriteAsync(1, 12345, DataType.Int32);
                    if (WriteResult.Success().IsSuccess)
                    {
                        Console.WriteLine("写入成功");
                    }
                    else
                    {
                        Console.WriteLine($"写入失败: {writeResult.ErrorMessage}");
                    }

                    // 断开连接
                    await protocol.DisconnectAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"操作异常: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 串口诊断示例
        /// </summary>
        public static void DiagnosticsExample()
        {
            Console.WriteLine("=== 串口诊断示例 ===");

            // 获取可用串口
            var availablePorts = SerialPortProtocol.GetAvailablePorts();
            Console.WriteLine($"可用串口: {string.Join(", ", availablePorts)}");

            // 诊断特定串口
            if (availablePorts.Length > 0)
            {
                string portName = availablePorts[0];
                string diagnostics = SerialPortProtocol.GetPortDiagnostics(portName);
                Console.WriteLine(diagnostics);
            }

            // 验证配置
            var testConfig = new SerialPortConfig
            {
                PortName = "COM1",
                BaudRate = 115200,
                DataBits = 8,
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };

            string compatibilityResult = SerialPortProtocol.ValidateConfigCompatibility(testConfig);
            Console.WriteLine($"配置兼容性检查: {compatibilityResult}");
        }

        /// <summary>
        /// 错误处理示例
        /// </summary>
        public static async Task ErrorHandlingExample()
        {
            Console.WriteLine("=== 错误处理示例 ===");

            var config = new SerialPortConfig
            {
                PortName = "COM999", // 不存在的串口
                BaudRate = 9600
            };

            string configJson = JsonSerializer.Serialize(config);

            using (var protocol = new SerialPortProtocol())
            {
                protocol.ErrorOccurred += (sender, e) =>
                {
                    Console.WriteLine($"错误类型: {e.ErrorType}");
                    Console.WriteLine($"错误消息: {e.ErrorMessage}");
                    if (e.Exception != null)
                    {
                        Console.WriteLine($"异常详情: {e.Exception.Message}");
                    }
                };

                // 尝试初始化不存在的串口
                bool initialized = await protocol.InitializeAsync(configJson);
                Console.WriteLine($"初始化结果: {initialized}");

                if (initialized)
                {
                    // 尝试连接
                    bool connected = await protocol.ConnectAsync();
                    Console.WriteLine($"连接结果: {connected}");
                }
            }
        }

        /// <summary>
        /// 自定义协议示例
        /// </summary>
        public class CustomSerialProtocol : SerialPortProtocol
        {
            /// <summary>
            /// 自定义读取命令格式
            /// </summary>
            protected override string BuildReadCommand(int address, DataType dataType)
            {
                // 使用自定义格式：GET address\r\n
                return $"GET {address}\r\n";
            }

            /// <summary>
            /// 自定义写入命令格式
            /// </summary>
            protected override string BuildWriteCommand(int address, object value, DataType dataType)
            {
                // 使用自定义格式：SET address value\r\n
                return $"SET {address} {value}\r\n";
            }

            /// <summary>
            /// 自定义响应解析
            /// </summary>
            protected override object ParseResponseData(string responseData, DataType dataType)
            {
                // 解析自定义格式：VALUE value
                if (responseData.StartsWith("VALUE "))
                {
                    string valueString = responseData.Substring(6);
                    return ParseValue(valueString, dataType);
                }

                return base.ParseResponseData(responseData, dataType);
            }
        }

        /// <summary>
        /// 自定义协议使用示例
        /// </summary>
        public static async Task CustomProtocolExample()
        {
            Console.WriteLine("=== 自定义协议示例 ===");

            var config = new SerialPortConfig
            {
                PortName = "COM1",
                BaudRate = 9600
            };

            string configJson = JsonSerializer.Serialize(config);

            using (var customProtocol = new CustomSerialProtocol())
            {
                customProtocol.DataReceived += (sender, e) =>
                {
                    Console.WriteLine($"自定义协议接收数据: {e.Value}");
                };

                bool initialized = await customProtocol.InitializeAsync(configJson);
                if (initialized)
                {
                    Console.WriteLine("自定义协议初始化成功");
                    // 其他操作...
                }
            }
        }
    }
}