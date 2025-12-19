# ActualMonitoringService 使用说明

## 概述

[ActualMonitoringService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Services/SimpleMonitoringService.cs#L11-L384) 是一个实现了 [IMonitoringService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Services/IMonitoringService.cs#L9-L59) 接口的实际监控服务，用于替代原有的模拟实现。该服务支持与真实设备进行数据交互，提供设备连接、数据读取和写入等功能。

## 功能特性

1. **真实设备连接**：支持多种通信协议（ModbusTCP、串口等）
2. **实时数据读取**：从设备读取配置的数据点信息
3. **数据写入**：向设备写入控制命令或参数
4. **事件通知**：设备状态变化和数据变化事件通知
5. **连接管理**：自动管理设备连接状态

## 使用方法

### 1. 依赖注入

服务已在 `ServiceCollectionExtensions.cs` 中注册：

```csharp
services.AddScoped<IMonitoringService, ActualMonitoringService>();
```

### 2. 在 ViewModel 中使用

```csharp
public class MonitoringViewModel : BaseViewModel
{
    private readonly IMonitoringService _monitoringService;
    
    public MonitoringViewModel(IMonitoringService monitoringService)
    {
        _monitoringService = monitoringService;
        _monitoringService.DeviceStatusChanged += OnDeviceStatusChanged;
        _monitoringService.DeviceDataChanged += OnDeviceDataChanged;
    }
    
    public async Task StartMonitoring(int deviceId)
    {
        var success = await _monitoringService.StartMonitoringAsync(deviceId);
        // 处理结果
    }
    
    public async Task StopMonitoring(int deviceId)
    {
        var success = await _monitoringService.StopMonitoringAsync(deviceId);
        // 处理结果
    }
    
    public async Task<Dictionary<string, object>> GetRealTimeData(int deviceId)
    {
        return await _monitoringService.GetRealTimeDataAsync(deviceId);
    }
    
    public async Task<bool> WriteToDevice(int deviceId, int address, object value)
    {
        return await _monitoringService.WriteDataAsync(deviceId, address, value);
    }
}
```

## 配置要求

### 1. 设备配置

设备必须在数据库中正确配置以下信息：

- **ProtocolType**：通信协议类型（如 "ModbusTCP"）
- **ConnectionConfig**：连接配置（JSON格式）

示例 ModbusTCP 配置：
```json
{
  "IpAddress": "127.0.0.1",
  "Port": 502,
  "SlaveAddress": 1
}
```

### 2. 数据点配置

设备需要配置对应的数据点信息：

- **Address**：设备地址
- **DataType**：数据类型
- **AccessType**：访问类型（读/写/读写）

## 错误处理

服务会通过事件和返回值提供错误信息：

1. **设备状态变化事件**：包含连接错误信息
2. **数据变化事件**：包含写入错误信息
3. **方法返回值**：布尔值表示操作成功与否

## 注意事项

1. 确保设备配置信息正确且完整
2. 启动监控前确保设备可达
3. 及时处理事件通知以获得最佳用户体验
4. 使用完毕后调用停止监控方法释放资源