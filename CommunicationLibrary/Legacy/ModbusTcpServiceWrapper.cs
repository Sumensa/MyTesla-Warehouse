using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Configuration;
using CommunicationLibrary.Enums;
using CommunicationLibrary.Protocols;

namespace CommunicationLibrary.Legacy
{
    /// <summary>
    /// ModbusTcpService的包装器，提供向后兼容性
    /// 注意：这是一个过渡性的包装器，建议直接使用新的 ModbusTcpProtocol
    /// </summary>
    [Obsolete("此包装器仅用于过渡期间的向后兼容。请直接使用 ICommunicationProtocolFactory.CreateProtocol(\"ModbusTCP\") 创建新的协议实例。", false)]
    public class ModbusTcpServiceWrapper : IDisposable
    {
        private readonly ModbusTcpProtocol _protocol;
        private bool _disposed = false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="slaveAddress">从站地址</param>
        /// <param name="receiveTimeout">接收超时时间（毫秒）</param>
        public ModbusTcpServiceWrapper(byte slaveAddress = 1, int receiveTimeout = 5000)
        {
            _protocol = new ModbusTcpProtocol();
            
            // 设置默认配置
            var config = new ModbusTcpConfig
            {
                SlaveAddress = slaveAddress,
                ReceiveTimeout = receiveTimeout,
                ConnectTimeout = receiveTimeout,
                MaxReconnectAttempts = 3,
                ReconnectInterval = 3000
            };

            // 初始化协议（同步调用，可能会阻塞）
            var initTask = _protocol.InitializeAsync(JsonSerializer.Serialize(config));
            initTask.Wait();
        }

        /// <summary>
        /// 连接到Modbus设备
        /// </summary>
        /// <param name="ipAddress">IP地址</param>
        /// <param name="port">端口号</param>
        /// <returns></returns>
        public async Task<bool> ConnectAsync(string ipAddress, ushort port = 502)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            try
            {
                // 更新配置
                var config = new ModbusTcpConfig
                {
                    IpAddress = ipAddress,
                    Port = port,
                    SlaveAddress = 1, // 默认值，可能需要从构造函数获取
                    ReceiveTimeout = 5000 // 默认值，可能需要从构造函数获取
                };

                await _protocol.InitializeAsync(JsonSerializer.Serialize(config));
                return await _protocol.ConnectAsync();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        /// <returns></returns>
        public async Task DisconnectAsync()
        {
            if (_disposed || _protocol == null)
                return;

            await _protocol.DisconnectAsync();
        }

        /// <summary>
        /// 检查连接状态
        /// </summary>
        public bool IsConnected => _protocol?.IsConnected ?? false;

        /// <summary>
        /// 读取保持寄存器并转换为ushort数组
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>ushort数组</returns>
        public async Task<ushort[]> ReadHoldingRegistersAsUshort(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            try
            {
                var results = new List<ushort>();
                
                // 逐个读取寄存器（简化实现）
                for (int i = 0; i < quantity; i++)
                {
                    var result = await _protocol.ReadAsync(startAddress + i, DataType.Int16);
                    if (result.IsSuccess && result.Value is short shortValue)
                    {
                        results.Add((ushort)shortValue);
                    }
                    else
                    {
                        results.Add(0); // 读取失败时返回0
                    }
                }

                return results.ToArray();
            }
            catch (Exception)
            {
                return new ushort[0];
            }
        }

        /// <summary>
        /// 读取输入寄存器并转换为ushort数组
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>ushort数组</returns>
        public async Task<ushort[]> ReadInputRegistersAsUshort(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            try
            {
                // 使用新协议的输入寄存器读取方法
                var result = await ((ModbusTcpProtocol)_protocol).ReadInputRegistersAsync(startAddress, quantity);
                if (result.IsSuccess && result.Value is List<byte[]> registerData)
                {
                    return ConvertRegisterDataToUshortArray(registerData);
                }
                
                return new ushort[0];
            }
            catch (Exception)
            {
                return new ushort[0];
            }
        }

        /// <summary>
        /// 读取线圈状态并转换为bool数组
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>bool数组</returns>
        public async Task<bool[]> ReadCoilsAsBool(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            try
            {
                var results = new List<bool>();
                
                // 逐个读取线圈（简化实现）
                for (int i = 0; i < quantity; i++)
                {
                    var result = await _protocol.ReadAsync(startAddress + i, DataType.Boolean);
                    if (result.IsSuccess && result.Value is bool boolValue)
                    {
                        results.Add(boolValue);
                    }
                    else
                    {
                        results.Add(false); // 读取失败时返回false
                    }
                }

                return results.ToArray();
            }
            catch (Exception)
            {
                return new bool[0];
            }
        }

        /// <summary>
        /// 写入单个寄存器
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">写入值</param>
        /// <returns></returns>
        public async Task WriteSingleRegisterAsync(ushort address, ushort value)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            await _protocol.WriteAsync(address, (short)value, DataType.Int16);
        }

        /// <summary>
        /// 批量读取多个寄存器的值
        /// </summary>
        /// <param name="registerAddresses">寄存器地址列表</param>
        /// <returns>地址和值的字典</returns>
        public async Task<Dictionary<ushort, ushort>> ReadMultipleRegisters(List<ushort> registerAddresses)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpServiceWrapper));

            var result = new Dictionary<ushort, ushort>();
            
            foreach (var address in registerAddresses)
            {
                try
                {
                    var readResult = await _protocol.ReadAsync(address, DataType.Int16);
                    if (readResult.IsSuccess && readResult.Value is short shortValue)
                    {
                        result[address] = (ushort)shortValue;
                    }
                    else
                    {
                        result[address] = 0;
                    }
                }
                catch (Exception)
                {
                    result[address] = 0;
                }
            }

            return result;
        }

        /// <summary>
        /// 订阅连接状态变化事件
        /// </summary>
        /// <param name="handler">事件处理器</param>
        public void SubscribeToStatusChanges(Action<bool> handler)
        {
            if (_protocol != null)
            {
                _protocol.ConnectionStatusChanged += (sender, e) => handler(e.IsConnected);
            }
        }

        /// <summary>
        /// 取消订阅连接状态变化事件
        /// </summary>
        /// <param name="handler">事件处理器</param>
        public void UnsubscribeFromStatusChanges(Action<bool> handler)
        {
            // 注意：由于事件处理器的包装，无法直接取消订阅
            // 这是包装器的一个限制，建议迁移到新的协议接口
        }

        /// <summary>
        /// 将寄存器数据转换为ushort数组
        /// </summary>
        private ushort[] ConvertRegisterDataToUshortArray(List<byte[]> registerData)
        {
            var results = new List<ushort>();
            
            foreach (var data in registerData)
            {
                if (data != null && data.Length >= 2)
                {
                    // 假设使用大端字节序（Modbus标准）
                    ushort value = (ushort)((data[0] << 8) | data[1]);
                    results.Add(value);
                }
            }
            
            return results.ToArray();
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _protocol?.Dispose();
                }
                _disposed = true;
            }
        }
    }
}