using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Enums;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Events;
using CommunicationLibrary.Results;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 通讯服务实现 - 桥接业务层和CommunicationLibrary
    /// </summary>
    public class CommunicationService : ICommunicationService, IDisposable
    {
        private readonly ICommunicationProtocolFactory _protocolFactory;
        private readonly IDeviceRepository _deviceRepository;
        private readonly ILogger<CommunicationService> _logger;
        
        // 设备连接管理
        private readonly ConcurrentDictionary<int, ICommunicationProtocol> _deviceConnections;
        private readonly object _lockObject = new object();
        private bool _disposed = false;
        
        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event EventHandler<DeviceDataReceivedEventArgs> DataReceived;
        
        /// <summary>
        /// 连接状态变化事件
        /// </summary>
        public event EventHandler<DeviceConnectionStatusChangedEventArgs> ConnectionStatusChanged;
        
        /// <summary>
        /// 通讯错误事件
        /// </summary>
        public event EventHandler<DeviceCommunicationErrorEventArgs> ErrorOccurred;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public CommunicationService(
            ICommunicationProtocolFactory protocolFactory,
            IDeviceRepository deviceRepository,
            ILogger<CommunicationService> logger)
        {
            _protocolFactory = protocolFactory ?? throw new ArgumentNullException(nameof(protocolFactory));
            _deviceRepository = deviceRepository ?? throw new ArgumentNullException(nameof(deviceRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            _deviceConnections = new ConcurrentDictionary<int, ICommunicationProtocol>();
        }
        
        /// <summary>
        /// 创建设备连接
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="protocolType">协议类型</param>
        /// <param name="connectionConfig">连接配置</param>
        /// <returns>连接结果</returns>
        public async Task<bool> CreateDeviceConnectionAsync(int deviceId, string protocolType, string connectionConfig)
        {
            ThrowIfDisposed();
            
            try
            {
                if (deviceId <= 0)
                {
                    _logger.LogWarning("无效的设备ID: {DeviceId}", deviceId);
                    return false;
                }
                
                if (string.IsNullOrWhiteSpace(protocolType))
                {
                    _logger.LogWarning("协议类型不能为空: 设备 {DeviceId}", deviceId);
                    return false;
                }
                
                if (string.IsNullOrWhiteSpace(connectionConfig))
                {
                    _logger.LogWarning("连接配置不能为空: 设备 {DeviceId}", deviceId);
                    return false;
                }
                
                // 检查是否已存在连接
                if (_deviceConnections.ContainsKey(deviceId))
                {
                    _logger.LogInformation("设备 {DeviceId} 已存在连接，先断开现有连接", deviceId);
                    await DisconnectDeviceAsync(deviceId);
                }
                
                // 创建协议实例
                var protocol = _protocolFactory.CreateProtocol(protocolType);
                if (protocol == null)
                {
                    _logger.LogError("无法创建协议实例: {ProtocolType}, 设备 {DeviceId}", protocolType, deviceId);
                    return false;
                }
                
                // 订阅协议事件
                SubscribeToProtocolEvents(deviceId, protocol);
                
                // 初始化协议
                var initResult = await protocol.InitializeAsync(connectionConfig);
                if (!initResult)
                {
                    _logger.LogError("协议初始化失败: 设备 {DeviceId}", deviceId);
                    UnsubscribeFromProtocolEvents(deviceId, protocol);
                    protocol.Dispose();
                    return false;
                }
                
                // 连接设备
                var connectResult = await protocol.ConnectAsync();
                if (!connectResult)
                {
                    _logger.LogError("设备连接失败: 设备 {DeviceId}", deviceId);
                    UnsubscribeFromProtocolEvents(deviceId, protocol);
                    protocol.Dispose();
                    return false;
                }
                
                // 添加到连接管理
                _deviceConnections.TryAdd(deviceId, protocol);
                
                _logger.LogInformation("设备 {DeviceId} 连接成功，协议: {ProtocolType}", deviceId, protocolType);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "创建设备连接异常: 设备 {DeviceId}", deviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 断开设备连接
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>断开结果</returns>
        public async Task<bool> DisconnectDeviceAsync(int deviceId)
        {
            ThrowIfDisposed();
            
            try
            {
                if (!_deviceConnections.TryRemove(deviceId, out var protocol))
                {
                    _logger.LogWarning("设备 {DeviceId} 未找到连接", deviceId);
                    return false;
                }
                
                // 取消事件订阅
                UnsubscribeFromProtocolEvents(deviceId, protocol);
                
                // 断开连接
                await protocol.DisconnectAsync();
                
                // 释放资源
                protocol.Dispose();
                
                _logger.LogInformation("设备 {DeviceId} 连接已断开", deviceId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "断开设备连接异常: 设备 {DeviceId}", deviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 读取设备数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>读取结果</returns>
        public async Task<CommunicationResult> ReadDataAsync(int deviceId, int address, DataType dataType)
        {
            ThrowIfDisposed();
            
            try
            {
                if (!_deviceConnections.TryGetValue(deviceId, out var protocol))
                {
                    return new CommunicationResult
                    {
                        IsSuccess = false,
                        ErrorMessage = $"设备 {deviceId} 未连接"
                    };
                }
                
                if (!protocol.IsConnected)
                {
                    return new CommunicationResult
                    {
                        IsSuccess = false,
                        ErrorMessage = $"设备 {deviceId} 连接已断开"
                    };
                }
                
                // 转换数据类型
                var commDataType = ConvertToCommDataType(dataType);
                
                // 读取数据
                var readResult = await protocol.ReadAsync(address, commDataType);
                
                return new CommunicationResult
                {
                    IsSuccess = readResult.IsSuccess,
                    Value = readResult.Value,
                    ErrorMessage = readResult.ErrorMessage,
                    RawData = readResult.RawData
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "读取设备数据异常: 设备 {DeviceId}, 地址 {Address}", deviceId, address);
                return new CommunicationResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"读取数据异常: {ex.Message}"
                };
            }
        }
        
        /// <summary>
        /// 写入设备数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <param name="dataType">数据类型</param>
        /// <returns>写入结果</returns>
        public async Task<CommunicationResult> WriteDataAsync(int deviceId, int address, object value, DataType dataType)
        {
            ThrowIfDisposed();
            
            try
            {
                if (!_deviceConnections.TryGetValue(deviceId, out var protocol))
                {
                    return new CommunicationResult
                    {
                        IsSuccess = false,
                        ErrorMessage = $"设备 {deviceId} 未连接"
                    };
                }
                
                if (!protocol.IsConnected)
                {
                    return new CommunicationResult
                    {
                        IsSuccess = false,
                        ErrorMessage = $"设备 {deviceId} 连接已断开"
                    };
                }
                
                // 转换数据类型
                var commDataType = ConvertToCommDataType(dataType);
                
                // 写入数据
                var writeResult = await protocol.WriteAsync(address, value, commDataType);
                
                return new CommunicationResult
                {
                    IsSuccess = writeResult.IsSuccess,
                    ErrorMessage = writeResult.ErrorMessage
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "写入设备数据异常: 设备 {DeviceId}, 地址 {Address}", deviceId, address);
                return new CommunicationResult
                {
                    IsSuccess = false,
                    ErrorMessage = $"写入数据异常: {ex.Message}"
                };
            }
        }
        
        /// <summary>
        /// 检查设备连接状态
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>连接状态</returns>
        public async Task<bool> IsDeviceConnectedAsync(int deviceId)
        {
            ThrowIfDisposed();
            
            await Task.CompletedTask; // 保持异步签名一致性
            
            if (_deviceConnections.TryGetValue(deviceId, out var protocol))
            {
                return protocol.IsConnected;
            }
            
            return false;
        }
        
        /// <summary>
        /// 订阅协议事件
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="protocol">协议实例</param>
        private void SubscribeToProtocolEvents(int deviceId, ICommunicationProtocol protocol)
        {
            protocol.DataReceived += (sender, args) => OnProtocolDataReceived(deviceId, args);
            protocol.ConnectionStatusChanged += (sender, args) => OnProtocolConnectionStatusChanged(deviceId, args);
            protocol.ErrorOccurred += (sender, args) => OnProtocolErrorOccurred(deviceId, args);
        }
        
        /// <summary>
        /// 取消订阅协议事件
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="protocol">协议实例</param>
        private void UnsubscribeFromProtocolEvents(int deviceId, ICommunicationProtocol protocol)
        {
            try
            {
                protocol.DataReceived -= (sender, args) => OnProtocolDataReceived(deviceId, args);
                protocol.ConnectionStatusChanged -= (sender, args) => OnProtocolConnectionStatusChanged(deviceId, args);
                protocol.ErrorOccurred -= (sender, args) => OnProtocolErrorOccurred(deviceId, args);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "取消订阅协议事件时发生异常: 设备 {DeviceId}", deviceId);
            }
        }
        
        /// <summary>
        /// 协议数据接收事件处理
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="args">数据接收事件参数</param>
        private void OnProtocolDataReceived(int deviceId, DataReceivedEventArgs args)
        {
            try
            {
                var eventArgs = new DeviceDataReceivedEventArgs(deviceId, args.Address, args.Value, args.RawData);
                DataReceived?.Invoke(this, eventArgs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理协议数据接收事件异常: 设备 {DeviceId}", deviceId);
            }
        }
        
        /// <summary>
        /// 协议连接状态变化事件处理
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="args">连接状态变化事件参数</param>
        private void OnProtocolConnectionStatusChanged(int deviceId, ConnectionStatusChangedEventArgs args)
        {
            try
            {
                var eventArgs = new DeviceConnectionStatusChangedEventArgs(deviceId, args.IsConnected, args.Reason);
                ConnectionStatusChanged?.Invoke(this, eventArgs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理协议连接状态变化事件异常: 设备 {DeviceId}", deviceId);
            }
        }
        
        /// <summary>
        /// 协议错误事件处理
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="args">通信错误事件参数</param>
        private void OnProtocolErrorOccurred(int deviceId, CommunicationErrorEventArgs args)
        {
            try
            {
                var eventArgs = new DeviceCommunicationErrorEventArgs(deviceId, args.ErrorMessage, args.Exception, args.ErrorType);
                ErrorOccurred?.Invoke(this, eventArgs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理协议错误事件异常: 设备 {DeviceId}", deviceId);
            }
        }
        
        /// <summary>
        /// 转换数据类型
        /// </summary>
        /// <param name="dataType">业务层数据类型</param>
        /// <returns>通讯库数据类型</returns>
        private CommunicationLibrary.Enums.DataType ConvertToCommDataType(DataType dataType)
        {
            switch (dataType)
            {
                case DataType.Boolean:
                    return CommunicationLibrary.Enums.DataType.Boolean;
                case DataType.Int16:
                    return CommunicationLibrary.Enums.DataType.Int16;
                case DataType.Int32:
                    return CommunicationLibrary.Enums.DataType.Int32;
                case DataType.Float:
                    return CommunicationLibrary.Enums.DataType.Float;
                case DataType.Double:
                    return CommunicationLibrary.Enums.DataType.Double;
                case DataType.String:
                    return CommunicationLibrary.Enums.DataType.String;
                default:
                    return CommunicationLibrary.Enums.DataType.Int16;
            }
        }
        
        /// <summary>
        /// 检查对象是否已释放
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(CommunicationService), "通讯服务已被释放");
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
        /// 释放资源的具体实现
        /// </summary>
        /// <param name="disposing">是否正在释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                try
                {
                    // 断开所有设备连接
                    var deviceIds = _deviceConnections.Keys;
                    foreach (var deviceId in deviceIds)
                    {
                        try
                        {
                            DisconnectDeviceAsync(deviceId).Wait(5000); // 最多等待5秒
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "释放资源时断开设备连接异常: 设备 {DeviceId}", deviceId);
                        }
                    }
                    
                    _deviceConnections.Clear();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "释放通讯服务资源时发生异常");
                }
                finally
                {
                    _disposed = true;
                }
            }
        }
        
        /// <summary>
        /// 析构函数
        /// </summary>
        ~CommunicationService()
        {
            Dispose(false);
        }
    }
}