# MonitoringService 使用说明

## 概述

[MonitoringService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Services/MonitoringService.cs#L23-L879) 是一个实现了 [IMonitoringService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Services/IMonitoringService.cs#L11-L60) 接口的监控服务实现，用于实时监控设备状态和数据。该服务通过 [ICommunicationService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Services/ICommunicationService.cs#L8-L37) 抽象层与设备进行通信。

## 功能特性

1. **设备连接管理**：支持多种通信协议的设备连接
2. **实时数据监控**：周期性读取设备数据点
3. **数据写入**：向设备写入控制命令或参数
4. **事件通知**：设备状态变化和数据变化事件通知
5. **历史数据存储**：根据策略保存历史数据
6. **报警处理**：处理设备报警和状态变化

## 依赖关系

MonitoringService 依赖以下服务：

- [ICommunicationService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Services/ICommunicationService.cs#L8-L37)：设备通信抽象层
- [IDeviceRepository](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Repositories/IDeviceRepository.cs#L8-L33)：设备数据访问
- [IDataPointRepository](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Repositories/IDataPointRepository.cs#L8-L21)：数据点数据访问
- [IHistoricalDataRepository](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Repositories/IHistoricalDataRepository.cs#L8-L24)：历史数据访问
- [IDataRetentionPolicyRepository](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Interfaces/Repositories/IDataRetentionPolicyRepository.cs#L8-L21)：数据保留策略访问
- [DataRetentionService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Services/DataRetentionService.cs#L17-L413)：数据保留服务
- [AlertingService](file:///d%3A/1111111111111111111111111/Maui_L_M_System/DB_Core.Models/Services/AlertingService.cs#L18-L529)：报警服务

## 使用方法

### 1. 依赖注入

服务已在 `MonitoringServiceExtensions.cs` 中注册：

```csharp
services.AddScoped<ICommunicationService, CommunicationService>();
services.AddScoped<IMonitoringService, MonitoringService>();
```

### 2. 在业务逻辑中使用

```csharp
public class DeviceMonitoringController
{
    private readonly IMonitoringService _monitoringService;
    
    public DeviceMonitoringController(IMonitoringService monitoringService)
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
    
    private void OnDeviceStatusChanged(object sender, DeviceStatusChangedEventArgs e)
    {
        // 处理设备状态变化
    }
    
    private void OnDeviceDataChanged(object sender, DeviceDataChangedEventArgs e)
    {
        // 处理设备数据变化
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