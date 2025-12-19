using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunicationLibrary.Factories;
using CommunicationLibrary.Interfaces;
using CommunicationLibrary.Enums;
using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Events;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using CommunicationLibrary.Utils;

namespace Maui_L_M_System.Services
{
    /// <summary>
    /// 实际的监控服务实现，支持真实的设备数据读写
    /// </summary>
    public class ActualMonitoringService : IMonitoringService
    {
        private readonly IDeviceService _deviceService;
        private readonly ICommunicationProtocolFactory _protocolFactory;
        private readonly ConcurrentDictionary<int, ICommunicationProtocol> _activeConnections = new ConcurrentDictionary<int, ICommunicationProtocol>();
        private readonly ConcurrentDictionary<int, DeviceModels> _deviceCache = new ConcurrentDictionary<int, DeviceModels>();

        public event EventHandler<DeviceDataChangedEventArgs> DeviceDataChanged;
        public event EventHandler<DeviceStatusChangedEventArgs> DeviceStatusChanged;

        public ActualMonitoringService(IDeviceService deviceService, ICommunicationProtocolFactory protocolFactory)
        {
            _deviceService = deviceService ?? throw new ArgumentNullException(nameof(deviceService));
            _protocolFactory = protocolFactory ?? throw new ArgumentNullException(nameof(protocolFactory));
        }

        public async Task<bool> StartMonitoringAsync(int deviceId)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"开始启动设备 {deviceId} 的监控");

                // 获取设备信息
                var device = await GetDeviceAsync(deviceId);
                if (device == null)
                {
                    System.Diagnostics.Debug.WriteLine($"未找到设备 ID: {deviceId}");
                    throw new InvalidOperationException($"未找到设备 ID: {deviceId}");
                }

                System.Diagnostics.Debug.WriteLine($"获取到设备信息: {device.Name}, 协议类型: {device.ProtocolType}");
                
                // 打印连接配置信息
                System.Diagnostics.Debug.WriteLine($"设备连接配置:");
                DeviceConfigHelper.PrintConnectionConfig(device.ConnectionConfig);

                // 创建通信协议实例
                var protocol = _protocolFactory.CreateProtocol(device.ProtocolType);
                if (protocol == null)
                {
                    System.Diagnostics.Debug.WriteLine($"不支持的协议类型: {device.ProtocolType}");
                    throw new InvalidOperationException($"不支持的协议类型: {device.ProtocolType}");
                }

                System.Diagnostics.Debug.WriteLine($"成功创建协议实例: {protocol.ProtocolName}");

                // 订阅协议事件
                protocol.ConnectionStatusChanged += (sender, e) => HandleConnectionStatusChanged(deviceId, e);
                protocol.ErrorOccurred += (sender, e) => HandleErrorOccurred(deviceId, e);
                protocol.DataReceived += (sender, e) => HandleDataReceived(deviceId, e);

                System.Diagnostics.Debug.WriteLine("已订阅协议事件");

                // 初始化协议
                var initialized = await protocol.InitializeAsync(device.ConnectionConfig);
                if (!initialized)
                {
                    System.Diagnostics.Debug.WriteLine("协议初始化失败");
                    throw new InvalidOperationException("协议初始化失败");
                }

                System.Diagnostics.Debug.WriteLine("协议初始化成功");

                // 连接设备
                var connected = await protocol.ConnectAsync();
                if (!connected)
                {
                    System.Diagnostics.Debug.WriteLine("设备连接失败");
                    throw new InvalidOperationException("设备连接失败");
                }

                System.Diagnostics.Debug.WriteLine("设备连接成功");

                // 将协议实例添加到活动连接中
                _activeConnections[deviceId] = protocol;
                _deviceCache[deviceId] = device;

                System.Diagnostics.Debug.WriteLine("已将协议实例添加到活动连接中");

                // 触发设备状态变化事件
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    deviceId,
                    DeviceStatus.Offline,
                    DeviceStatus.Online,
                    "监控启动"));

                System.Diagnostics.Debug.WriteLine("监控启动完成");
                //TestDataRead s = App.Services.GetService<TestDataRead>();
                //s.TestReadData(device.ConnectionConfig);
                
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"启动监控失败: {ex.Message}");
                // 触发错误事件
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    deviceId,
                    DeviceStatus.Unknown,
                    DeviceStatus.Error,
                    $"启动监控失败: {ex.Message}"));

                return false;
            }
        }

        public async Task<bool> StopMonitoringAsync(int deviceId)
        {
            try
            {
                if (_activeConnections.TryRemove(deviceId, out var protocol))
                {
                    // 断开连接并释放资源
                    await protocol.DisconnectAsync();
                    protocol.Dispose();

                    _deviceCache.TryRemove(deviceId, out _);

                    // 触发设备状态变化事件
                    DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                        deviceId,
                        DeviceStatus.Online,
                        DeviceStatus.Offline,
                        "监控停止"));

                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                // 触发错误事件
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    deviceId,
                    DeviceStatus.Unknown,
                    DeviceStatus.Error,
                    $"停止监控失败: {ex.Message}"));

                return false;
            }
        }

        public async Task<bool> IsMonitoringAsync(int deviceId)
        {
            if (_activeConnections.TryGetValue(deviceId, out var protocol))
            {
                return protocol.IsConnected;
            }

            return false;
        }

        public async Task<Dictionary<string, object>> GetRealTimeDataAsync(int deviceId)
        {
            var data = new Dictionary<string, object>();

            try
            {
                System.Diagnostics.Debug.WriteLine($"开始获取设备 {deviceId} 的实时数据");

                // 获取设备信息
                var device = await GetDeviceAsync(deviceId);
                if (device == null)
                {
                    System.Diagnostics.Debug.WriteLine($"未找到设备 ID: {deviceId}");
                    throw new InvalidOperationException($"未找到设备 ID: {deviceId}");
                }

                System.Diagnostics.Debug.WriteLine($"获取到设备信息: {device.Name}");

                // 获取设备的数据点
                var dataPoints = await _deviceService.GetDeviceDataPointsAsync(deviceId);
                if (dataPoints == null || !dataPoints.Any())
                {
                    System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 没有配置数据点");
                    return data; // 没有数据点配置
                }

                System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 有 {dataPoints.Count()} 个数据点");
                
                // 打印所有数据点信息
                foreach (var dp in dataPoints)
                {
                    System.Diagnostics.Debug.WriteLine($"  数据点: {dp.Name}, 地址: {dp.Address}, 类型: {dp.DataType}, 访问类型: {dp.AccessType}");
                }

                // 获取协议实例
                if (!_activeConnections.TryGetValue(deviceId, out var protocol))
                {
                    System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 未连接");
                    throw new InvalidOperationException("设备未连接");
                }

                System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 已连接，协议: {protocol.ProtocolName}");

                // 读取每个数据点的值
                foreach (var dataPoint in dataPoints)
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"开始读取数据点: {dataPoint.Name} (地址: {dataPoint.Address}, 类型: {dataPoint.DataType})");

                        // 只读取标记为可读的数据点
                        if (dataPoint.AccessType == AccessType.WriteOnly)
                        {
                            System.Diagnostics.Debug.WriteLine($"数据点 {dataPoint.Name} 为只写，跳过读取");
                            continue;
                        }

                        var result = await protocol.ReadAsync(dataPoint.Address, MapDataType(dataPoint.DataType));
                        if (result.IsSuccess)
                        {
                            data[dataPoint.Name] = result.Value;
                            System.Diagnostics.Debug.WriteLine($"成功读取数据点 {dataPoint.Name}: {result.Value}");
                        }
                        else
                        {
                            var errorMsg = $"读取失败: {result.ErrorMessage}";
                            data[dataPoint.Name] = errorMsg;
                            System.Diagnostics.Debug.WriteLine($"读取数据点 {dataPoint.Name} 失败: {errorMsg}");
                        }
                    }
                    catch (Exception ex)
                    {
                        var errorMsg = $"读取异常: {ex.Message}";
                        data[dataPoint.Name] = errorMsg;
                        System.Diagnostics.Debug.WriteLine($"读取数据点 {dataPoint.Name} 异常: {errorMsg}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取实时数据时发生异常: {ex.Message}");
                // 添加错误信息到结果中
                data["Error"] = ex.Message;
            }

            System.Diagnostics.Debug.WriteLine($"完成获取设备 {deviceId} 的实时数据，共 {data.Count} 个数据点");
            return data;
        }

        public async Task<bool> WriteDataAsync(int deviceId, int address, object value)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"开始写入数据到设备 {deviceId}，地址: {address}，值: {value}");

                // 获取设备信息
                var device = await GetDeviceAsync(deviceId);
                if (device == null)
                {
                    System.Diagnostics.Debug.WriteLine($"未找到设备 ID: {deviceId}");
                    throw new InvalidOperationException($"未找到设备 ID: {deviceId}");
                }

                System.Diagnostics.Debug.WriteLine($"获取到设备信息: {device.Name}");

                // 获取设备的数据点
                var dataPoints = await _deviceService.GetDeviceDataPointsAsync(deviceId);
                var dataPoint = dataPoints.FirstOrDefault(dp => dp.Address == address);
                if (dataPoint == null)
                {
                    System.Diagnostics.Debug.WriteLine($"未找到地址为 {address} 的数据点");
                    throw new InvalidOperationException($"未找到地址为 {address} 的数据点");
                }

                System.Diagnostics.Debug.WriteLine($"找到数据点: {dataPoint.Name} (类型: {dataPoint.DataType})");

                // 检查数据点是否可写
                if (dataPoint.AccessType == AccessType.ReadOnly)
                {
                    System.Diagnostics.Debug.WriteLine($"数据点 {dataPoint.Name} 为只读，无法写入");
                    throw new InvalidOperationException($"数据点 {dataPoint.Name} 不可写");
                }

                // 获取协议实例
                if (!_activeConnections.TryGetValue(deviceId, out var protocol))
                {
                    System.Diagnostics.Debug.WriteLine($"设备 {deviceId} 未连接");
                    throw new InvalidOperationException("设备未连接");
                }

                System.Diagnostics.Debug.WriteLine($"设备已连接，使用协议: {protocol.ProtocolName}");

                // 写入数据
                var result = await protocol.WriteAsync(address, value, MapDataType(dataPoint.DataType));
                if (result.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine("数据写入成功");
                    // 触发数据变化事件
                    var dataItem = new RealTimeDataItem
                    {
                        Name = dataPoint.Name,
                        Value = value?.ToString() ?? "N/A",
                        Timestamp = DateTime.Now,
                        Quality = DataQuality.Good
                    };

                    DeviceDataChanged?.Invoke(this, new DeviceDataChangedEventArgs(deviceId, dataItem));

                    return true;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"数据写入失败: {result.ErrorMessage}");
                    throw new InvalidOperationException($"写入失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"写入数据异常: {ex.Message}");
                // 触发错误事件
                var dataItem = new RealTimeDataItem
                {
                    Name = "WriteError",
                    Value = ex.Message,
                    Timestamp = DateTime.Now,
                    Quality = DataQuality.Bad
                };

                DeviceDataChanged?.Invoke(this, new DeviceDataChangedEventArgs(deviceId, dataItem));

                return false;
            }
        }

        // 实现 IMonitoringService 接口中的新方法
        public async Task<bool> RefreshRealTimeDataCacheAsync(int deviceId)
        {
            // ActualMonitoringService 是一个简化的实现，不维护缓存
            // 直接返回 true 表示操作成功
            await Task.CompletedTask;
            return true;
        }

        #region 私有方法

        private async Task<DeviceModels> GetDeviceAsync(int deviceId)
        {
            // 先从缓存获取
            if (_deviceCache.TryGetValue(deviceId, out var cachedDevice))
            {
                return cachedDevice;
            }

            // 从数据库获取
            var device = await _deviceService.GetDeviceByIdAsync(deviceId);
            if (device != null)
            {
                _deviceCache[deviceId] = device;
            }

            return device;
        }

        private CommunicationLibrary.Enums.DataType MapDataType(DB_Core.Models.Enums.DataType dataType)
        {
            return dataType switch
            {
                DB_Core.Models.Enums.DataType.Boolean => CommunicationLibrary.Enums.DataType.Boolean,
                DB_Core.Models.Enums.DataType.Int16 => CommunicationLibrary.Enums.DataType.Int16,
                DB_Core.Models.Enums.DataType.Int32 => CommunicationLibrary.Enums.DataType.Int32,
                DB_Core.Models.Enums.DataType.Float => CommunicationLibrary.Enums.DataType.Float,
                DB_Core.Models.Enums.DataType.Double => CommunicationLibrary.Enums.DataType.Double,
                DB_Core.Models.Enums.DataType.String => CommunicationLibrary.Enums.DataType.String,
                _ => CommunicationLibrary.Enums.DataType.String
            };
        }

        private void HandleConnectionStatusChanged(int deviceId, CommunicationLibrary.Events.ConnectionStatusChangedEventArgs e)
        {
            try
            {
                // 根据连接状态映射设备状态
                var status = e.IsConnected ? DeviceStatus.Online : DeviceStatus.Offline;
                var reason = e.Reason ?? (e.IsConnected ? "连接建立" : "连接断开");

                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    deviceId,
                    DeviceStatus.Unknown, // 当前状态需要查询
                    status,
                    reason));
            }
            catch (Exception ex)
            {
                // 记录处理事件时的异常
                Console.WriteLine($"处理连接状态变化事件时发生异常: {ex.Message}");
            }
        }

        private void HandleErrorOccurred(int deviceId, CommunicationLibrary.Events.CommunicationErrorEventArgs e)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"处理设备 {deviceId} 的通信错误: {e.ErrorMessage}");
                
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    deviceId,
                    DeviceStatus.Unknown,
                    DeviceStatus.Error,
                    $"通信错误: {e.ErrorMessage}"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"处理错误事件时发生异常: {ex.Message}");
                // 记录处理事件时的异常
                Console.WriteLine($"处理错误事件时发生异常: {ex.Message}");
            }
        }

        private void HandleDataReceived(int deviceId, CommunicationLibrary.Events.DataReceivedEventArgs e)
        {
            try
            {
                var dataItem = new RealTimeDataItem
                {
                    Name = $"Address_{e.Address}",
                    Value = e.Value?.ToString() ?? "N/A",
                    Timestamp = DateTime.Now,
                    Quality = DataQuality.Good
                };

                DeviceDataChanged?.Invoke(this, new DeviceDataChangedEventArgs(deviceId, dataItem));
            }
            catch (Exception ex)
            {
                // 记录处理事件时的异常
                Console.WriteLine($"处理数据接收事件时发生异常: {ex.Message}");
            }
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            // 断开所有连接并释放资源
            foreach (var kvp in _activeConnections)
            {
                try
                {
                    kvp.Value?.Dispose();
                }
                catch
                {
                    // 忽略释放过程中的异常
                }
            }

            _activeConnections.Clear();
            _deviceCache.Clear();
        }

        #endregion
    }
}