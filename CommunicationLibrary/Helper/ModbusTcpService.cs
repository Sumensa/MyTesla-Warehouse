using Common.UtilitiesLibrary.Model;
using Common.UtilitiesLibrary.Const;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CommunicationLibrary.Helper
{
    /// <summary>
    /// ModbusTCP服务类，封装常用的Modbus操作
    /// 注意：此类已被标记为过时，建议迁移到新的 CommunicationLibrary.Protocols.ModbusTcpProtocol
    /// 迁移指南：使用 ICommunicationProtocolFactory.CreateProtocol("ModbusTCP") 创建新的协议实例
    /// 
    /// 迁移示例：
    /// 旧方式：var service = new ModbusTcpService(1, 5000);
    /// 新方式：var protocol = factory.CreateProtocol("ModbusTCP");
    ///        await protocol.InitializeAsync(JsonSerializer.Serialize(config));
    /// 
    /// 详细迁移指南请参考：CommunicationLibrary/LEGACY_MIGRATION_GUIDE.md
    /// </summary>
    [Obsolete("此类已过时，请使用 CommunicationLibrary.Protocols.ModbusTcpProtocol 和 ICommunicationProtocol 接口。" +
              "迁移方法：通过 ICommunicationProtocolFactory.CreateProtocol(\"ModbusTCP\") 创建新实例。" +
              "新API提供统一的接口、更好的配置管理和事件处理。详见 LEGACY_MIGRATION_GUIDE.md", false)]
    public class ModbusTcpService : IDisposable
    {
        private ClientModbusTCP _client;
        private bool _disposed = false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="slaveAddress">从站地址</param>
        /// <param name="receiveTimeout">接收超时时间（毫秒）</param>
        public ModbusTcpService(byte slaveAddress = 1, int receiveTimeout = 5000)
        {
            _client = new ClientModbusTCP(slaveAddress, receiveTimeout);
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
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            try
            {
                var connection = new Connection(ipAddress, port);
                await _client.Connect(connection);
                return _client.Connected;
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
            if (_disposed || _client == null)
                return;

            await _client.Disconnect();
        }

        /// <summary>
        /// 检查连接状态
        /// </summary>
        public bool IsConnected => _client?.Connected ?? false;

        /// <summary>
        /// 读取保持寄存器并转换为ushort数组
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="quantity">读取数量</param>
        /// <returns>ushort数组</returns>
        public async Task<ushort[]> ReadHoldingRegistersAsUshort(ushort startAddress, ushort quantity)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            var data = await _client.ReadHoldingRegisters(startAddress, quantity);
            return ConvertBytesToUshortArray(data);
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
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            var data = await _client.ReadInputRegisters(startAddress, quantity);
            return ConvertBytesToUshortArray(data);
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
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            var data = await _client.ReadCoils(startAddress, quantity);
            return ConvertBytesToBoolArray(data, quantity);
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
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            await _client.WriteSingleRegister(address, value);
        }

        /// <summary>
        /// 批量读取多个寄存器的值
        /// </summary>
        /// <param name="registerAddresses">寄存器地址列表</param>
        /// <returns>地址和值的字典</returns>
        public async Task<Dictionary<ushort, ushort>> ReadMultipleRegisters(List<ushort> registerAddresses)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ModbusTcpService));

            var result = new Dictionary<ushort, ushort>();
            
            foreach (var address in registerAddresses)
            {
                try
                {
                    var values = await ReadHoldingRegistersAsUshort(address, 1);
                    if (values != null && values.Length > 0)
                    {
                        result[address] = values[0];
                    }
                }
                catch (Exception)
                {
                    // 读取失败时跳过该地址
                    result[address] = 0;
                }
            }

            return result;
        }

        /// <summary>
        /// 将字节数组转换为ushort数组
        /// </summary>
        /// <param name="data">字节数组</param>
        /// <returns>ushort数组</returns>
        private ushort[] ConvertBytesToUshortArray(byte[] data)
        {
            if (data == null || data.Length < 9) // Modbus TCP响应最少9字节
                return new ushort[0];

            // 跳过Modbus TCP头部（6字节）和功能码（1字节）和字节数（1字节）
            int dataStart = 9;
            int dataLength = data[8]; // 数据字节数
            
            if (data.Length < dataStart + dataLength)
                return new ushort[0];

            var result = new List<ushort>();
            for (int i = dataStart; i < dataStart + dataLength; i += 2)
            {
                if (i + 1 < data.Length)
                {
                    // Modbus使用大端字节序
                    ushort value = (ushort)((data[i] << 8) | data[i + 1]);
                    result.Add(value);
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// 将字节数组转换为bool数组
        /// </summary>
        /// <param name="data">字节数组</param>
        /// <param name="quantity">线圈数量</param>
        /// <returns>bool数组</returns>
        private bool[] ConvertBytesToBoolArray(byte[] data, ushort quantity)
        {
            if (data == null || data.Length < 9)
                return new bool[0];

            // 跳过Modbus TCP头部（6字节）和功能码（1字节）和字节数（1字节）
            int dataStart = 9;
            int dataLength = data[8];
            
            if (data.Length < dataStart + dataLength)
                return new bool[0];

            var result = new bool[quantity];
            int bitIndex = 0;

            for (int i = dataStart; i < dataStart + dataLength && bitIndex < quantity; i++)
            {
                for (int bit = 0; bit < 8 && bitIndex < quantity; bit++)
                {
                    result[bitIndex] = (data[i] & (1 << bit)) != 0;
                    bitIndex++;
                }
            }

            return result;
        }

        /// <summary>
        /// 订阅连接状态变化事件
        /// </summary>
        /// <param name="handler">事件处理器</param>
        public void SubscribeToStatusChanges(ClientModbusTCP.SocketStatusChangedHandler handler)
        {
            if (_client != null)
            {
                _client.SocketStatusChangedEvent += handler;
            }
        }

        /// <summary>
        /// 取消订阅连接状态变化事件
        /// </summary>
        /// <param name="handler">事件处理器</param>
        public void UnsubscribeFromStatusChanges(ClientModbusTCP.SocketStatusChangedHandler handler)
        {
            if (_client != null)
            {
                _client.SocketStatusChangedEvent -= handler;
            }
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
                    _client?.Dispose();
                }
                _disposed = true;
            }
        }
    }
}