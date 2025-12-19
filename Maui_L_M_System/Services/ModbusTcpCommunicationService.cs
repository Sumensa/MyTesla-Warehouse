using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Results;
using DB_Core.Models.Enums;
using DB_Core.Models.DTOs;
using Common.UtilitiesLibrary.Const;
using DataType = DB_Core.Models.Enums.DataType;
using DataType1 = CommunicationLibrary.Enums.DataType;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// ModbusTCP通信服务实现（使用新的协议工厂模式）
    /// </summary>
    public class ModbusTcpCommunicationService : ICommunicationService
    {
        private ICommunicationProtocol _protocol;
        private readonly ICommunicationProtocolFactory _protocolFactory;
        private string _ipAddress;
        private int _port;
        private int _timeout;
        private bool _isConnected;

        public ModbusTcpCommunicationService() : this(null)
        {
            // 无参构造函数，保持向后兼容性
        }

        public ModbusTcpCommunicationService(ICommunicationProtocolFactory protocolFactory)
        {
            _protocolFactory = protocolFactory;
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        public async Task<bool> ConnectAsync(string connectionConfig, string protocolType)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(connectionConfig))
                    return false;

                var config = JsonSerializer.Deserialize<Dictionary<string, object>>(connectionConfig);
                
                _ipAddress = config.ContainsKey("IpAddress") ? config["IpAddress"].ToString() : "127.0.0.1";
                _port = config.ContainsKey("Port") && int.TryParse(config["Port"].ToString(), out int port) ? port : 502;
                _timeout = config.ContainsKey("Timeout") && int.TryParse(config["Timeout"].ToString(), out int timeout) ? timeout : 5000;

                // 使用新的协议工厂模式创建协议实例
                var factory = _protocolFactory ?? new CommunicationLibrary.Factories.CommunicationProtocolFactory(null);
                _protocol = factory.CreateProtocol("ModbusTCP");
                
                // 配置连接参数
                var modbusConfig = new ModbusTcpConfig
                {
                    IpAddress = _ipAddress,
                    Port = _port,
                    ConnectTimeout = _timeout,
                    ReceiveTimeout = _timeout,
                    SlaveAddress = 1 // 默认从站地址
                };

                // 初始化协议
                bool initialized = await _protocol.InitializeAsync(JsonSerializer.Serialize(modbusConfig));
                if (!initialized)
                {
                    System.Diagnostics.Debug.WriteLine("ModbusTCP协议初始化失败");
                    _isConnected = false;
                    return false;
                }

                // 连接设备
                bool connected = await _protocol.ConnectAsync();
                _isConnected = connected;
                
                return connected;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ModbusTCP连接失败: {ex.Message}");
                _isConnected = false;
                return false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public async Task<bool> DisconnectAsync()
        {
            try
            {
                if (_protocol != null)
                {
                    await _protocol.DisconnectAsync();
                }
                _isConnected = false;
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ModbusTCP断开连接失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 检查连接状态
        /// </summary>
        public bool IsConnected()
        {
            return _protocol?.IsConnected ?? false;
        }

        /// <summary>
        /// 读取数据点值
        /// </summary>
        public async Task<object> ReadValueAsync(string address, DataType dataType)
        {
            try
            {
                if (!IsConnected())
                    throw new InvalidOperationException("设备未连接");

                var addressParts = ParseAddress(address);
                var functionCode = addressParts.FunctionCode;
                var registerAddress = addressParts.RegisterAddress;

                // 根据功能码确定读取方式
                switch (functionCode)
                {
                    case FunctionType.ReadCoils:
                    case FunctionType.ReadDiscreteInputs:
                        // 对于线圈和离散输入，使用布尔类型读取
                        var coilResult = await _protocol.ReadAsync(registerAddress, (DataType1)DataType.Boolean);
                        if (coilResult.IsSuccess)
                        {
                            return coilResult.Value;
                        }
                        else
                        {
                            throw new Exception($"读取线圈失败: {coilResult.ErrorMessage}");
                        }

                    case FunctionType.ReadHoldingRegisters:
                    case FunctionType.ReadInputRegisters:
                        // 对于寄存器，根据数据类型读取
                        var registerResult = await _protocol.ReadAsync(registerAddress, (DataType1)dataType);
                        if (registerResult.IsSuccess)
                        {
                            return registerResult.Value;
                        }
                        else
                        {
                            throw new Exception($"读取寄存器失败: {registerResult.ErrorMessage}");
                        }

                    default:
                        throw new NotSupportedException($"不支持的功能码: {functionCode}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取数据失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 写入数据点值
        /// </summary>
        public async Task<bool> WriteValueAsync(string address, object value, DataType dataType)
        {
            try
            {
                if (!IsConnected())
                    throw new InvalidOperationException("设备未连接");

                var addressParts = ParseAddress(address);
                var functionCode = addressParts.FunctionCode;
                var registerAddress = addressParts.RegisterAddress;

                WriteResult result = null;

                switch (functionCode)
                {
                    case FunctionType.WriteSingleCoil: // 写线圈使用05功能码
                        result = await _protocol.WriteAsync(registerAddress, value,(DataType1)DataType.Boolean);
                        break;

                    case FunctionType.WriteSingleRegister: // 写保持寄存器使用06功能码
                        result = await _protocol.WriteAsync(registerAddress, value, (DataType1)dataType);
                        break;

                    default:
                        throw new NotSupportedException($"地址 {address} 不支持写入操作");
                }

                return result.IsSuccess;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"写入数据失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 批量读取数据点值
        /// </summary>
        public async Task<Dictionary<string, object>> ReadMultipleValuesAsync(List<string> addresses, List<DataType> dataTypes)
        {
            var results = new Dictionary<string, object>();

            for (int i = 0; i < addresses.Count; i++)
            {
                try
                {
                    var value = await ReadValueAsync(addresses[i], dataTypes[i]);
                    results[addresses[i]] = value;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"读取地址 {addresses[i]} 失败: {ex.Message}");
                    results[addresses[i]] = null;
                }
            }

            return results;
        }

        /// <summary>
        /// 验证地址格式
        /// </summary>
        public ValidationResult ValidateAddress(string address, DataType dataType)
        {
            try
            {
                var parts = address.Split(':');
                if (parts.Length != 2)
                    return new ValidationResult(false, "地址格式必须为 '功能码:地址'");

                if (!byte.TryParse(parts[0], out var functionCode))
                    return new ValidationResult(false, "功能码必须是数字");

                if (!int.TryParse(parts[1], out var registerAddress) || registerAddress < 1 || registerAddress > 65535)
                    return new ValidationResult(false, "寄存器地址必须在1-65535范围内");

                // 验证功能码和数据类型的兼容性
                switch (functionCode)
                {
                    case 1: // 线圈
                    case 2: // 离散输入
                        if (dataType != DataType.Boolean)
                            return new ValidationResult(false, "线圈和离散输入只支持Boolean数据类型");
                        break;
                    case 3: // 保持寄存器
                    case 4: // 输入寄存器
                        if (dataType == DataType.String)
                            return new ValidationResult(false, "寄存器不支持String数据类型");
                        break;
                    default:
                        return new ValidationResult(false, "不支持的功能码，支持的功能码: 01, 02, 03, 04");
                }

                return new ValidationResult(true, "地址格式正确");
            }
            catch (Exception ex)
            {
                return new ValidationResult(false, $"地址验证失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取支持的数据类型
        /// </summary>
        public IEnumerable<DataType> GetSupportedDataTypes()
        {
            return new[] { DataType.Boolean, DataType.Int16, DataType.Int32, DataType.Float, DataType.Double };
        }

        #region 私有方法

        /// <summary>
        /// 解析地址
        /// </summary>
        private (FunctionType FunctionCode, int RegisterAddress) ParseAddress(string address)
        {
            var parts = address.Split(':');
            if (parts.Length != 2)
                throw new ArgumentException("地址格式错误");

            var functionCode = byte.Parse(parts[0]);
            var registerAddress = int.Parse(parts[1]);

            return ((FunctionType)functionCode, registerAddress);
        }

        #endregion

        public void Dispose()
        {
            _protocol?.Dispose();
            _protocol = null;
        }
    }
}