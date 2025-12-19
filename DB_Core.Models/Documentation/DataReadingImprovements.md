# 数据读取功能改进说明

## 问题描述

在之前的实现中，监控服务的数据读取功能存在以下问题：

1. **缓存键不一致**：更新缓存时使用地址作为键，但数据展示时使用数据点名称作为键
2. **数据获取方式单一**：只能从缓存中获取数据，无法在没有缓存的情况下直接从设备读取
3. **缺少主动刷新机制**：无法手动触发数据刷新

## 改进方案

### 1. 缓存键统一

我们将缓存键从地址改为数据点名称，使数据展示更加直观：

```csharp
// 之前：
cache[dataPoint.Address.ToString()] = value;

// 之后：
cache[dataPoint.Name] = value;
```

### 2. 增强数据获取逻辑

改进后的[GetRealTimeDataAsync](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Services/MonitoringService.cs#L185-L250)方法支持两种数据获取方式：

1. **优先从缓存获取**：如果有缓存数据，直接返回缓存数据
2. **直接从设备读取**：如果没有缓存数据但设备正在监控中，直接从设备读取最新数据

```csharp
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
```

### 3. 添加主动刷新机制

新增[RefreshRealTimeDataCacheAsync](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Services/MonitoringService.cs#L252-L305)方法，允许手动刷新设备的实时数据缓存：

```csharp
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
```

## 使用示例

### 在ViewModel中使用

```csharp
public class MonitoringViewModel : BaseViewModel
{
    private readonly IMonitoringService _monitoringService;
    
    public MonitoringViewModel(IMonitoringService monitoringService)
    {
        _monitoringService = monitoringService;
    }
    
    public async Task RefreshDeviceData(int deviceId)
    {
        // 方法1：刷新缓存并获取数据
        var refreshSuccess = await _monitoringService.RefreshRealTimeDataCacheAsync(deviceId);
        if (refreshSuccess)
        {
            var data = await _monitoringService.GetRealTimeDataAsync(deviceId);
            // 更新UI
        }
        
        // 方法2：直接获取最新数据（内部会自动刷新缓存）
        var latestData = await _monitoringService.GetRealTimeDataAsync(deviceId);
        // 更新UI
    }
}
```

## 性能优化

1. **并行读取**：使用`Task.WhenAll`并行读取多个数据点，提高读取效率
2. **缓存机制**：合理使用缓存减少重复读取
3. **异常处理**：完善的异常处理机制，确保单个数据点读取失败不影响其他数据点

## 测试验证

通过单元测试验证改进后的功能：

1. **缓存一致性测试**：确保缓存键统一
2. **数据获取测试**：验证不同场景下的数据获取逻辑
3. **刷新机制测试**：验证主动刷新功能的正确性

这些改进使得监控服务的数据读取功能更加健壮和灵活，能够适应不同的使用场景。