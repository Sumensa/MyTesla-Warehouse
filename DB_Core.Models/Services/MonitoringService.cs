// Communication interfaces will be injected through dependency injection
// using CommunicationLibrary.Events;
// using CommunicationLibrary.Interfaces;
using DB_Core.Models.Attributes;
using DB_Core.Models.DTOs;
using DB_Core.Models.Enums;
using DB_Core.Models.Events;
using DB_Core.Models.Interfaces.Repositories;
using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DB_Core.Models.Services
{
    /// <summary>
    /// 监控服务实现
    /// </summary>
    public class MonitoringService : BasePermissionService, IMonitoringService
    {
        private readonly IDeviceRepository _deviceRepository;
        private readonly IDataPointRepository _dataPointRepository;
        private readonly IHistoricalDataRepository _historicalDataRepository;
        private readonly IDataRetentionPolicyRepository _dataRetentionPolicyRepository;
        private readonly ICommunicationService _communicationService;
        private readonly DataRetentionService _dataRetentionService;
        private readonly AlertingService _alertingService;
        private readonly ILogger<MonitoringService> _logger;
        
        // 监控状态管理
        private readonly ConcurrentDictionary<int, DeviceMonitoringContext> _monitoringContexts;
        private readonly ConcurrentDictionary<int, Dictionary<string, object>> _realTimeDataCache;
        private readonly ConcurrentDictionary<int, Dictionary<int, DateTime>> _lastSaveTimes; // 记录每个数据点的最后保存时间
        private readonly object _lockObject = new object();
        
        /// <summary>
        /// 设备数据变化事件
        /// </summary>
        public event EventHandler<DeviceDataChangedEventArgs> DeviceDataChanged;
        
        /// <summary>
        /// 设备状态变化事件
        /// </summary>
        public event EventHandler<DeviceStatusChangedEventArgs> DeviceStatusChanged;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        public MonitoringService(
            IDeviceRepository deviceRepository,
            IDataPointRepository dataPointRepository,
            IHistoricalDataRepository historicalDataRepository,
            IDataRetentionPolicyRepository dataRetentionPolicyRepository,
            ICommunicationService communicationService,
            DataRetentionService dataRetentionService,
            AlertingService alertingService,
            IPermissionInterceptorService permissionInterceptor,
            IPermissionContextService permissionContext,
            ILogger<MonitoringService> logger)
            : base(permissionInterceptor, permissionContext)
        {
            _deviceRepository = deviceRepository ?? throw new ArgumentNullException(nameof(deviceRepository));
            _dataPointRepository = dataPointRepository ?? throw new ArgumentNullException(nameof(dataPointRepository));
            _historicalDataRepository = historicalDataRepository ?? throw new ArgumentNullException(nameof(historicalDataRepository));
            _dataRetentionPolicyRepository = dataRetentionPolicyRepository ?? throw new ArgumentNullException(nameof(dataRetentionPolicyRepository));
            _communicationService = communicationService ?? throw new ArgumentNullException(nameof(communicationService));
            
            // 订阅通讯服务事件
            _communicationService.DataReceived += OnCommunicationDataReceived;
            _communicationService.ConnectionStatusChanged += OnCommunicationConnectionStatusChanged;
            _communicationService.ErrorOccurred += OnCommunicationErrorOccurred;
            _dataRetentionService = dataRetentionService ?? throw new ArgumentNullException(nameof(dataRetentionService));
            _alertingService = alertingService ?? throw new ArgumentNullException(nameof(alertingService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            _monitoringContexts = new ConcurrentDictionary<int, DeviceMonitoringContext>();
            _realTimeDataCache = new ConcurrentDictionary<int, Dictionary<string, object>>();
            _lastSaveTimes = new ConcurrentDictionary<int, Dictionary<int, DateTime>>();
        }
        
        /// <summary>
        /// 开始监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>启动结果</returns>
        [RequirePermission("Monitoring", "Execute", Description = "执行监控操作")]
        public async Task<bool> StartMonitoringAsync(int deviceId)
        {
            await CheckPermissionAsync();
            
            try
            {
                if (deviceId <= 0)
                {
                    _logger.LogWarning("无效的设备ID: {DeviceId}", deviceId);
                    return false;
                }
                
                // 检查是否已在监控中
                if (_monitoringContexts.ContainsKey(deviceId))
                {
                    _logger.LogInformation("设备 {DeviceId} 已在监控中", deviceId);
                    return true;
                }
                
                // 获取设备信息
                var device = await _deviceRepository.GetByIdAsync(deviceId);
                if (device == null)
                {
                    _logger.LogWarning("设备不存在: {DeviceId}", deviceId);
                    return false;
                }
                
                // 获取设备数据点
                var dataPoints = await _dataPointRepository.GetDataPointsByDeviceIdAsync(deviceId);
                if (!dataPoints.Any())
                {
                    _logger.LogWarning("设备 {DeviceId} 没有配置数据点", deviceId);
                    return false;
                }

                // 使用通讯服务创建设备连接
                var connectResult = await _communicationService.CreateDeviceConnectionAsync(
                    deviceId, device.ProtocolType, device.ConnectionConfig);
                
                if (!connectResult)
                {
                    _logger.LogError("设备连接失败: {DeviceId}", deviceId);
                    return false;
                }

                // 创建监控上下文
                var context = new DeviceMonitoringContext
                {
                    DeviceId = deviceId,
                    Device = device,
                    DataPoints = dataPoints.ToList(),
                    IsMonitoring = true,
                    StartTime = DateTime.Now,
                    CancellationTokenSource = new CancellationTokenSource()
                };
                
                // 添加到监控上下文
                _monitoringContexts.TryAdd(deviceId, context);
                
                // 初始化实时数据缓存和保存时间记录
                _realTimeDataCache.TryAdd(deviceId, new Dictionary<string, object>());
                _lastSaveTimes.TryAdd(deviceId, new Dictionary<int, DateTime>());
                
                // 更新设备状态为在线
                await UpdateDeviceStatusAsync(device, DeviceStatus.Online, "监控启动");
                
                // 启动数据读取任务
                _ = Task.Run(() => StartDataReadingLoop(context), context.CancellationTokenSource.Token);
                
                _logger.LogInformation("设备 {DeviceId} 监控启动成功", deviceId);
                return true;
                
                _logger.LogInformation("设备 {DeviceId} 监控启动成功", deviceId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动设备监控失败: {DeviceId}", deviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 停止监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>停止结果</returns>
        [RequirePermission("Monitoring", "Execute", Description = "执行监控操作")]
        public async Task<bool> StopMonitoringAsync(int deviceId)
        {
            await CheckPermissionAsync();
            
            try
            {
                if (!_monitoringContexts.TryRemove(deviceId, out var context))
                {
                    _logger.LogWarning("设备 {DeviceId} 未在监控中", deviceId);
                    return false;
                }
                
                // 停止监控
                context.IsMonitoring = false;
                context.CancellationTokenSource?.Cancel();
                
                // 断开设备连接
                await _communicationService.DisconnectDeviceAsync(deviceId);
                
                // 清理实时数据缓存和保存时间记录
                _realTimeDataCache.TryRemove(deviceId, out _);
                _lastSaveTimes.TryRemove(deviceId, out _);
                
                // 更新设备状态为离线
                if (context.Device != null)
                {
                    await UpdateDeviceStatusAsync(context.Device, DeviceStatus.Offline, "监控停止");
                }
                
                // 释放资源
                context.CancellationTokenSource?.Dispose();
                
                _logger.LogInformation("设备 {DeviceId} 监控停止成功", deviceId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "停止设备监控失败: {DeviceId}", deviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 检查是否正在监控设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>监控状态</returns>
        [RequirePermission("Monitoring", "View", Description = "查看实时监控数据")]
        public async Task<bool> IsMonitoringAsync(int deviceId)
        {
            await CheckPermissionAsync();
            return _monitoringContexts.ContainsKey(deviceId) && 
                   _monitoringContexts[deviceId].IsMonitoring;
        }
        
        /// <summary>
        /// 获取设备实时数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>实时数据字典</returns>
        [RequirePermission("Monitoring", "View", Description = "查看实时监控数据")]
        public async Task<Dictionary<string, object>> GetRealTimeDataAsync(int deviceId)
        {
            await CheckPermissionAsync();
            
            // 如果有缓存数据，直接返回
            if (_realTimeDataCache.TryGetValue(deviceId, out var cachedData))
            {
                lock (_lockObject)
                {
                    return new Dictionary<string, object>(cachedData);
                }
            }
            
            // 如果没有缓存数据，但设备正在监控中，则从设备读取最新数据
            if (_monitoringContexts.TryGetValue(deviceId, out var context) && context.IsMonitoring)
            {
                var latestData = new Dictionary<string, object>();
                
                // 并行读取所有数据点的最新值
                var readTasks = context.DataPoints
                    .Where(dp => dp.AccessType != AccessType.WriteOnly)
                    .Select(async dataPoint =>
                    {
                        try
                        {
                            var readResult = await _communicationService.ReadDataAsync(
                                deviceId, dataPoint.Address, dataPoint.DataType);
                            
                            if (readResult.IsSuccess)
                            {
                                latestData[dataPoint.Name] = readResult.Value;
                                // 同时更新缓存
                                UpdateRealTimeDataCache(deviceId, dataPoint, readResult.Value);
                            }
                            else
                            {
                                latestData[dataPoint.Name] = $"读取失败: {readResult.ErrorMessage}";
                            }
                        }
                        catch (Exception ex)
                        {
                            latestData[dataPoint.Name] = $"读取异常: {ex.Message}";
                        }
                    })
                    .ToArray();
                
                // 等待所有读取任务完成
                await Task.WhenAll(readTasks);
                
                return latestData;
            }
            
            return new Dictionary<string, object>();
        }
        
        /// <summary>
        /// 刷新设备实时数据缓存
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>刷新结果</returns>
        [RequirePermission("Monitoring", "View", Description = "查看实时监控数据")]
        public async Task<bool> RefreshRealTimeDataCacheAsync(int deviceId)
        {
            await CheckPermissionAsync();
            
            if (!_monitoringContexts.TryGetValue(deviceId, out var context) || !context.IsMonitoring)
            {
                _logger.LogWarning("设备 {DeviceId} 未在监控中，无法刷新数据", deviceId);
                return false;
            }
            
            try
            {
                // 并行读取所有数据点的最新值并更新缓存
                var readTasks = context.DataPoints
                    .Where(dp => dp.AccessType != AccessType.WriteOnly)
                    .Select(async dataPoint =>
                    {
                        try
                        {
                            var readResult = await _communicationService.ReadDataAsync(
                                deviceId, dataPoint.Address, dataPoint.DataType);
                            
                            if (readResult.IsSuccess)
                            {
                                UpdateRealTimeDataCache(deviceId, dataPoint, readResult.Value);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "刷新数据点缓存异常: 设备 {DeviceId}, 数据点 {DataPointName}", 
                                deviceId, dataPoint.Name);
                        }
                    })
                    .ToArray();
                
                // 等待所有读取任务完成
                await Task.WhenAll(readTasks);
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "刷新设备 {DeviceId} 实时数据缓存异常", deviceId);
                return false;
            }
        }
        
        /// <summary>
        /// 写入数据到设备
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="address">地址</param>
        /// <param name="value">数据值</param>
        /// <returns>写入结果</returns>
        [RequirePermission("Monitoring", "Execute", Description = "执行监控操作")]
        public async Task<bool> WriteDataAsync(int deviceId, int address, object value)
        {
            await CheckPermissionAsync();
            
            try
            {
                if (!_monitoringContexts.TryGetValue(deviceId, out var context))
                {
                    _logger.LogWarning("设备 {DeviceId} 未在监控中，无法写入数据", deviceId);
                    return false;
                }
                
                // 查找对应的数据点
                var dataPoint = context.DataPoints.FirstOrDefault(dp => dp.Address == address);
                if (dataPoint == null)
                {
                    _logger.LogWarning("设备 {DeviceId} 中未找到地址 {Address} 对应的数据点", deviceId, address);
                    return false;
                }
                
                // 检查访问权限
                if (dataPoint.AccessType == AccessType.ReadOnly)
                {
                    _logger.LogWarning("数据点 {Address} 为只读，无法写入", address);
                    return false;
                }
                
                // 写入数据
                var writeResult = await _communicationService.WriteDataAsync(
                    deviceId, address, value, dataPoint.DataType);
                
                if (writeResult.IsSuccess)
                {
                    _logger.LogInformation("成功写入数据到设备 {DeviceId}，地址: {Address}，值: {Value}", 
                        deviceId, address, value);
                    return true;
                }
                else
                {
                    _logger.LogWarning("写入数据失败: {DeviceId}, {Address}, {Error}", 
                        deviceId, address, writeResult.ErrorMessage);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "写入数据异常: {DeviceId}, {Address}", deviceId, address);
                return false;
            }
        }     
   
        /// <summary>
        /// 数据读取循环
        /// </summary>
        /// <param name="context">监控上下文</param>
        private async Task StartDataReadingLoop(DeviceMonitoringContext context)
        {
            var cancellationToken = context.CancellationTokenSource.Token;
            
            try
            {
                while (context.IsMonitoring && !cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        // 读取所有数据点
                        foreach (var dataPoint in context.DataPoints)
                        {
                            if (cancellationToken.IsCancellationRequested)
                                break;
                                
                            // 只读取可读的数据点
                            if (dataPoint.AccessType == AccessType.WriteOnly)
                                continue;
                            
                            try
                            {
                                var readResult = await _communicationService.ReadDataAsync(
                                    context.DeviceId, dataPoint.Address, dataPoint.DataType);
                                
                                if (readResult.IsSuccess)
                                {
                                    // 更新实时数据缓存
                                    UpdateRealTimeDataCache(context.DeviceId, dataPoint, readResult.Value);
                                    
                                    // 创建实时数据项
                                    var dataItem = new RealTimeDataItem
                                    {
                                        DataPointId = dataPoint.Id,
                                        Name = dataPoint.Name,
                                        Value = readResult.Value,
                                        Unit = dataPoint.Unit,
                                        Timestamp = DateTime.Now,
                                        Quality = DataQuality.Good
                                    };
                                    
                                    // 触发数据变化事件
                                    DeviceDataChanged?.Invoke(this, new DeviceDataChangedEventArgs(context.DeviceId, dataItem));
                                    
                                    // 处理报警检查
                                    await _alertingService.HandleDeviceDataChangedAsync(context.DeviceId, dataItem);
                                    
                                    // 保存历史数据（根据保存策略）
                                    await SaveHistoricalDataAsync(context.DeviceId, dataPoint, readResult.Value);
                                }
                                else
                                {
                                    _logger.LogWarning("读取数据失败: 设备 {DeviceId}, 数据点 {DataPointName}, 错误: {Error}", 
                                        context.DeviceId, dataPoint.Name, readResult.ErrorMessage);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "读取数据点异常: 设备 {DeviceId}, 数据点 {DataPointName}", 
                                    context.DeviceId, dataPoint.Name);
                            }
                        }
                        
                        // 等待下一次读取
                        await Task.Delay(1000, cancellationToken); // 默认1秒间隔
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "数据读取循环异常: 设备 {DeviceId}", context.DeviceId);
                        await Task.Delay(5000, cancellationToken); // 异常后等待5秒再重试
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("设备 {DeviceId} 数据读取循环已取消", context.DeviceId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "设备 {DeviceId} 数据读取循环发生未处理异常", context.DeviceId);
            }
        }
        
        /// <summary>
        /// 更新实时数据缓存
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataPoint">数据点</param>
        /// <param name="value">数据值</param>
        private void UpdateRealTimeDataCache(int deviceId, DataPoint dataPoint, object value)
        {
            if (_realTimeDataCache.TryGetValue(deviceId, out var cache))
            {
                lock (_lockObject)
                {
                    cache[dataPoint.Name] = value;
                }
            }
        }
        
        /// <summary>
        /// 保存历史数据
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataPoint">数据点</param>
        /// <param name="value">数据值</param>
        private async Task SaveHistoricalDataAsync(int deviceId, DataPoint dataPoint, object value)
        {
            try
            {
                // 获取上次保存时间
                DateTime? lastSaveTime = null;
                if (_lastSaveTimes.TryGetValue(deviceId, out var deviceSaveTimes))
                {
                    deviceSaveTimes.TryGetValue(dataPoint.Id, out var lastTime);
                    if (lastTime != default(DateTime))
                        lastSaveTime = lastTime;
                }
                
                // 检查是否应该保存数据
                var shouldSave = await _dataRetentionService.ShouldSaveDataAsync(deviceId, dataPoint.Id, lastSaveTime);
                if (!shouldSave)
                {
                    _logger.LogDebug("跳过保存历史数据: 设备 {DeviceId}, 数据点 {DataPointId} (未达到采样间隔)", 
                        deviceId, dataPoint.Id);
                    return;
                }
                
                // 保存历史数据
                var saveResult = await _dataRetentionService.SaveHistoricalDataAsync(
                    deviceId, dataPoint.Id, value, DataQuality.Good);
                
                if (saveResult)
                {
                    // 更新最后保存时间
                    if (_lastSaveTimes.TryGetValue(deviceId, out var saveTimes))
                    {
                        lock (_lockObject)
                        {
                            saveTimes[dataPoint.Id] = DateTime.Now;
                        }
                    }
                    
                    _logger.LogDebug("成功保存历史数据: 设备 {DeviceId}, 数据点 {DataPointId}, 值 {Value}", 
                        deviceId, dataPoint.Id, value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存历史数据失败: 设备 {DeviceId}, 数据点 {DataPointId}", 
                    deviceId, dataPoint.Id);
            }
        }
        
        /// <summary>
        /// 更新设备状态
        /// </summary>
        /// <param name="device">设备</param>
        /// <param name="newStatus">新状态</param>
        /// <param name="reason">状态变化原因</param>
        private async Task UpdateDeviceStatusAsync(DeviceModels device, DeviceStatus newStatus, string reason)
        {
            try
            {
                var oldStatus = device.Status;
                if (oldStatus != newStatus)
                {
                    device.Status = newStatus;
                    device.UpdatedAt = DateTime.UtcNow;
                    
                    await _deviceRepository.UpdateAsync(device);
                    
                    // 触发设备状态变化事件
                    DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(device.Id, oldStatus, newStatus, reason));
                    
                    // 处理报警检查
                    await _alertingService.HandleDeviceStatusChangedAsync(device.Id, oldStatus, newStatus, reason);
                    
                    _logger.LogInformation("设备 {DeviceId} 状态从 {OldStatus} 变更为 {NewStatus}，原因: {Reason}", 
                        device.Id, oldStatus, newStatus, reason);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "更新设备状态失败: 设备 {DeviceId}", device.Id);
            }
        }
        
        /// <summary>
        /// 通讯服务数据接收事件处理
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="args">数据接收事件参数</param>
        private void OnCommunicationDataReceived(object sender, DeviceDataReceivedEventArgs args)
        {
            try
            {
                _logger.LogDebug("设备 {DeviceId} 接收到数据: {Data}", args.DeviceId, args.RawData);
                
                // 触发监控服务的数据变化事件
                var dataItem = new RealTimeDataItem
                {
                    Name = $"Address_{args.Address}",
                    Value = args.Value?.ToString() ?? "N/A",
                    Timestamp = args.Timestamp,
                    Quality = DataQuality.Good
                };
                
                DeviceDataChanged?.Invoke(this, new DeviceDataChangedEventArgs(args.DeviceId, dataItem));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理通讯服务数据接收事件异常: 设备 {DeviceId}", args.DeviceId);
            }
        }
        
        /// <summary>
        /// 通讯服务连接状态变化事件处理
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="args">连接状态变化事件参数</param>
        private async void OnCommunicationConnectionStatusChanged(object sender, DeviceConnectionStatusChangedEventArgs args)
        {
            try
            {
                _logger.LogInformation("设备 {DeviceId} 连接状态变化: {IsConnected}, 原因: {Reason}", 
                    args.DeviceId, args.IsConnected, args.Reason);
                
                if (_monitoringContexts.TryGetValue(args.DeviceId, out var context))
                {
                    var newStatus = args.IsConnected ? DeviceStatus.Online : DeviceStatus.Offline;
                    await UpdateDeviceStatusAsync(context.Device, newStatus, args.Reason);
                    
                    // 如果连接断开，尝试重连
                    if (!args.IsConnected && context.IsMonitoring)
                    {
                        _ = Task.Run(async () => await AttemptReconnection(context));
                    }
                }
                
                // 触发监控服务的状态变化事件
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    args.DeviceId, 
                    args.IsConnected ? DeviceStatus.Offline : DeviceStatus.Online, 
                    args.IsConnected ? DeviceStatus.Online : DeviceStatus.Offline, 
                    args.Reason));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理通讯服务连接状态变化事件异常: 设备 {DeviceId}", args.DeviceId);
            }
        }
        
        /// <summary>
        /// 通讯服务错误事件处理
        /// </summary>
        /// <param name="sender">事件发送者</param>
        /// <param name="args">通信错误事件参数</param>
        private async void OnCommunicationErrorOccurred(object sender, DeviceCommunicationErrorEventArgs args)
        {
            try
            {
                _logger.LogError("设备 {DeviceId} 通信错误: {ErrorMessage}", args.DeviceId, args.ErrorMessage);
                
                if (_monitoringContexts.TryGetValue(args.DeviceId, out var context))
                {
                    await UpdateDeviceStatusAsync(context.Device, DeviceStatus.Error, args.ErrorMessage);
                    
                    // 处理通信错误报警
                    await _alertingService.HandleCommunicationErrorAsync(args.DeviceId, args.ErrorMessage);
                }
                
                // 触发监控服务的错误事件
                DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs(
                    args.DeviceId, 
                    DeviceStatus.Unknown, 
                    DeviceStatus.Error, 
                    args.ErrorMessage));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理通讯服务错误事件异常: 设备 {DeviceId}", args.DeviceId);
            }
        }
        
        /// <summary>
        /// 尝试重连
        /// </summary>
        /// <param name="context">监控上下文</param>
        private async Task AttemptReconnection(DeviceMonitoringContext context)
        {
            const int maxRetryAttempts = 3;
            const int retryDelayMs = 3000;
            
            for (int attempt = 1; attempt <= maxRetryAttempts; attempt++)
            {
                try
                {
                    if (!context.IsMonitoring || context.CancellationTokenSource.Token.IsCancellationRequested)
                        break;
                    
                    _logger.LogInformation("设备 {DeviceId} 尝试重连，第 {Attempt}/{MaxAttempts} 次", 
                        context.DeviceId, attempt, maxRetryAttempts);
                    
                    // 通过断开并重新连接来实现重连
                    var disconnectResult = await _communicationService.DisconnectDeviceAsync(context.DeviceId);
                    var reconnectResult = await _communicationService.CreateDeviceConnectionAsync(
                        context.DeviceId, context.Device.ProtocolType, context.Device.ConnectionConfig);
                    if (reconnectResult)
                    {
                        _logger.LogInformation("设备 {DeviceId} 重连成功", context.DeviceId);
                        await UpdateDeviceStatusAsync(context.Device, DeviceStatus.Online, "重连成功");
                        break;
                    }
                    
                    if (attempt < maxRetryAttempts)
                    {
                        await Task.Delay(retryDelayMs, context.CancellationTokenSource.Token);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "设备 {DeviceId} 重连异常，第 {Attempt} 次", context.DeviceId, attempt);
                }
            }
            
            // 如果所有重连尝试都失败，标记设备为错误状态
            if (_monitoringContexts.TryGetValue(context.DeviceId, out var currentContext) && 
                currentContext.Device.Status != DeviceStatus.Online)
            {
                await UpdateDeviceStatusAsync(currentContext.Device, DeviceStatus.Error, "重连失败");
            }
        }
        
        /// <summary>
        /// 获取设备的数据保存策略
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>数据保存策略</returns>
        public async Task<DataRetentionPolicy> GetDeviceRetentionPolicyAsync(int deviceId)
        {
            return await _dataRetentionService.GetDeviceRetentionPolicyAsync(deviceId);
        }
        
        /// <summary>
        /// 设置设备的数据保存策略
        /// </summary>
        /// <param name="policy">数据保存策略</param>
        /// <returns>设置结果</returns>
        public async Task<bool> SetDeviceRetentionPolicyAsync(DataRetentionPolicy policy)
        {
            return await _dataRetentionService.CreateOrUpdateRetentionPolicyAsync(policy);
        }
        
        /// <summary>
        /// 获取设备的存储统计信息
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>存储统计信息</returns>
        public async Task<DataStorageStatistics> GetStorageStatisticsAsync(int deviceId)
        {
            return await _dataRetentionService.GetStorageStatisticsAsync(deviceId);
        }
        
        /// <summary>
        /// 清理过期数据
        /// </summary>
        /// <returns>清理的数据条数</returns>
        public async Task<long> CleanupExpiredDataAsync()
        {
            return await _dataRetentionService.CleanupExpiredDataAsync();
        }
        
        /// <summary>
        /// 获取所有监控中的设备ID
        /// </summary>
        /// <returns>监控中的设备ID列表</returns>
        public async Task<IEnumerable<int>> GetMonitoringDeviceIdsAsync()
        {
            await Task.CompletedTask; // 保持异步接口一致性
            return _monitoringContexts.Keys.ToList();
        }
        
        /// <summary>
        /// 获取设备监控统计信息
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>监控统计信息</returns>
        public async Task<DeviceMonitoringStatistics> GetMonitoringStatisticsAsync(int deviceId)
        {
            await Task.CompletedTask; // 保持异步接口一致性
            
            if (!_monitoringContexts.TryGetValue(deviceId, out var context))
            {
                return new DeviceMonitoringStatistics { DeviceId = deviceId, IsMonitoring = false };
            }
            
            var statistics = new DeviceMonitoringStatistics
            {
                DeviceId = deviceId,
                IsMonitoring = context.IsMonitoring,
                StartTime = context.StartTime,
                MonitoringDuration = DateTime.Now - context.StartTime,
                DataPointCount = context.DataPoints.Count,
                ProtocolType = context.Device.ProtocolType,
                DeviceStatus = context.Device.Status
            };
            
            // 获取实时数据数量
            if (_realTimeDataCache.TryGetValue(deviceId, out var realTimeData))
            {
                statistics.RealTimeDataCount = realTimeData.Count;
            }
            
            return statistics;
        }
        
        /// <summary>
        /// 获取活动报警列表
        /// </summary>
        /// <returns>活动报警列表</returns>
        public IEnumerable<Alert> GetActiveAlerts()
        {
            return _alertingService.GetActiveAlerts();
        }
        
        /// <summary>
        /// 获取设备的活动报警
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <returns>设备的活动报警列表</returns>
        public IEnumerable<Alert> GetDeviceActiveAlerts(int deviceId)
        {
            return _alertingService.GetDeviceActiveAlerts(deviceId);
        }
        
        /// <summary>
        /// 确认报警
        /// </summary>
        /// <param name="alertId">报警ID</param>
        /// <param name="acknowledgedBy">确认人</param>
        /// <returns>确认结果</returns>
        public bool AcknowledgeAlert(string alertId, string acknowledgedBy)
        {
            return _alertingService.AcknowledgeAlert(alertId, acknowledgedBy);
        }
        
        /// <summary>
        /// 清除报警
        /// </summary>
        /// <param name="alertId">报警ID</param>
        /// <returns>清除结果</returns>
        public bool ClearAlert(string alertId)
        {
            return _alertingService.ClearAlert(alertId);
        }
        
        /// <summary>
        /// 添加报警规则
        /// </summary>
        /// <param name="rule">报警规则</param>
        public void AddAlertRule(AlertRule rule)
        {
            _alertingService.AddAlertRule(rule);
        }
        
        /// <summary>
        /// 移除报警规则
        /// </summary>
        /// <param name="ruleId">规则ID</param>
        /// <returns>移除结果</returns>
        public bool RemoveAlertRule(string ruleId)
        {
            return _alertingService.RemoveAlertRule(ruleId);
        }
    }
    
    /// <summary>
    /// 设备监控上下文
    /// </summary>
    internal class DeviceMonitoringContext
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 设备信息
        /// </summary>
        public DeviceModels Device { get; set; }
        
        /// <summary>
        /// 数据点列表
        /// </summary>
        public List<DataPoint> DataPoints { get; set; } = new List<DataPoint>();
        
        // 不再需要直接引用协议实例，通过ICommunicationService进行通讯
        
        /// <summary>
        /// 是否正在监控
        /// </summary>
        public bool IsMonitoring { get; set; }
        
        /// <summary>
        /// 监控开始时间
        /// </summary>
        public DateTime StartTime { get; set; }
        
        /// <summary>
        /// 取消令牌源
        /// </summary>
        public CancellationTokenSource CancellationTokenSource { get; set; }
    }
    
    /// <summary>
    /// 设备监控统计信息
    /// </summary>
    public class DeviceMonitoringStatistics
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 是否正在监控
        /// </summary>
        public bool IsMonitoring { get; set; }
        
        /// <summary>
        /// 监控开始时间
        /// </summary>
        public DateTime StartTime { get; set; }
        
        /// <summary>
        /// 监控持续时间
        /// </summary>
        public TimeSpan MonitoringDuration { get; set; }
        
        /// <summary>
        /// 数据点数量
        /// </summary>
        public int DataPointCount { get; set; }
        
        /// <summary>
        /// 实时数据数量
        /// </summary>
        public int RealTimeDataCount { get; set; }
        
        /// <summary>
        /// 协议类型
        /// </summary>
        public string ProtocolType { get; set; } = string.Empty;
        
        /// <summary>
        /// 设备状态
        /// </summary>
        public DeviceStatus DeviceStatus { get; set; }
    }
}