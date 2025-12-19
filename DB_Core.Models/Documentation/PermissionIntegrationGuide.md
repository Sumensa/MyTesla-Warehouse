# 权限控制和角色管理集成指南

## 概述

本文档描述了如何在实验室仪器设备管理系统中集成权限控制和角色管理功能，实现细粒度的权限控制和实时权限变更机制。

## 核心组件

### 1. 权限特性 (RequirePermissionAttribute)

用于标记需要权限验证的方法或类：

```csharp
[RequirePermission("Device", "View", Description = "查看设备列表")]
public async Task<IEnumerable<Device>> GetAllDevicesAsync()
{
    await CheckPermissionAsync();
    return await _deviceRepository.GetAllAsync();
}
```

### 2. 权限上下文服务 (IPermissionContextService)

管理当前用户的认证状态：

```csharp
// 设置当前用户
_permissionContext.SetCurrentUser(userId);

// 检查是否已认证
bool isAuthenticated = _permissionContext.IsAuthenticated();

// 获取当前用户ID
int currentUserId = _permissionContext.CurrentUserId.Value;
```

### 3. 权限拦截器服务 (IPermissionInterceptorService)

执行权限检查逻辑：

```csharp
// 检查方法权限
bool hasPermission = await _permissionInterceptor.CheckMethodPermissionAsync(method, userId);

// 检查特定资源和操作权限
bool canAccess = await _permissionInterceptor.CheckPermissionAsync("Device", "Create", userId);
```

### 4. 基础权限服务类 (BasePermissionService)

为业务服务提供权限检查基础功能：

```csharp
public class DeviceService : BasePermissionService, IDeviceService
{
    public async Task<Device> GetDeviceByIdAsync(int id)
    {
        await CheckPermissionAsync(); // 自动检查当前方法的权限
        // 业务逻辑...
    }
}
```

### 5. 权限变更通知服务 (IPermissionChangeNotificationService)

实现权限变更的实时通知：

```csharp
// 订阅权限变更通知
_notificationService.SubscribeUserPermissionChanges(userId, (args) =>
{
    Console.WriteLine($"用户权限变更: {args.ChangeType} - {args.Details}");
});

// 通知权限变更
await _notificationService.NotifyPermissionChangedAsync(userId, "RoleAssigned", "分配了管理员角色");
```

## 权限集成实现

### 1. 设备管理服务权限集成

```csharp
[RequirePermission("Device", "View")]
public async Task<IEnumerable<Device>> GetAllDevicesAsync()

[RequirePermission("Device", "Create")]
public async Task<int> CreateDeviceAsync(Device device)

[RequirePermission("Device", "Edit")]
public async Task<bool> UpdateDeviceAsync(Device device)

[RequirePermission("Device", "Delete")]
public async Task<bool> DeleteDeviceAsync(int id)
```

### 2. 监控服务权限集成

```csharp
[RequirePermission("Monitoring", "Execute")]
public async Task<bool> StartMonitoringAsync(int deviceId)

[RequirePermission("Monitoring", "View")]
public async Task<Dictionary<string, object>> GetRealTimeDataAsync(int deviceId)

[RequirePermission("Monitoring", "Execute")]
public async Task<bool> WriteDataAsync(int deviceId, string address, object value)
```

### 3. 数据分析服务权限集成

```csharp
[RequirePermission("HistoricalData", "View")]
public async Task<HistoricalDataQueryResult> GetHistoricalDataAsync(HistoricalDataQueryRequest request)

[RequirePermission("Analysis", "View")]
public async Task<Dictionary<string, object>> GetDeviceStatisticsAsync(int deviceId, DateTime startTime, DateTime endTime)

[RequirePermission("HistoricalData", "Export")]
public async Task<bool> ExportDataAsync(int deviceId, DateTime startTime, DateTime endTime, string filePath, ExportFormat format)
```

## 实时权限变更机制

### 1. 权限变更触发

当用户角色或权限发生变更时，系统会自动触发通知：

```csharp
// 分配角色时
await _authorizationService.AssignRoleToUserAsync(userId, roleId, assignedBy);
// 自动发送通知: "用户被分配角色: 管理员"

// 移除权限时
await _authorizationService.RemovePermissionFromRoleAsync(roleId, permissionId);
// 自动发送通知给所有拥有该角色的用户: "角色 管理员 失去权限: 设备删除"
```

### 2. 权限缓存刷新

权限变更时会自动刷新相关用户的权限缓存：

```csharp
// 刷新单个用户权限缓存
await _authorizationService.RefreshUserPermissionsAsync(userId);

// 刷新角色相关的所有用户权限缓存
private async Task RefreshRoleUsersPermissionsAsync(int roleId)
{
    var userRoles = await _userRoleRepository.GetByRoleIdAsync(roleId);
    foreach (var userRole in userRoles)
    {
        await RefreshUserPermissionsAsync(userRole.UserId);
    }
}
```

## 系统权限定义

系统预定义了以下权限资源和操作：

### 设备管理权限
- `Device:View` - 查看设备信息
- `Device:Create` - 创建新设备
- `Device:Edit` - 编辑设备信息
- `Device:Delete` - 删除设备
- `Device:Manage` - 完全管理设备

### 数据点权限
- `DataPoint:View` - 查看数据点配置
- `DataPoint:Create` - 创建数据点
- `DataPoint:Edit` - 编辑数据点配置
- `DataPoint:Delete` - 删除数据点

### 实时监控权限
- `Monitoring:View` - 查看实时监控数据
- `Monitoring:Execute` - 执行监控操作
- `Monitoring:Manage` - 管理监控配置

### 历史数据权限
- `HistoricalData:View` - 查看历史数据
- `HistoricalData:Export` - 导出历史数据
- `HistoricalData:Delete` - 删除历史数据

### 数据分析权限
- `Analysis:View` - 查看数据分析结果
- `Analysis:Execute` - 执行数据分析
- `Analysis:Export` - 导出分析结果

### 用户管理权限
- `User:View` - 查看用户信息
- `User:Create` - 创建新用户
- `User:Edit` - 编辑用户信息
- `User:Delete` - 删除用户
- `User:Manage` - 完全管理用户

### 角色管理权限
- `Role:View` - 查看角色信息
- `Role:Create` - 创建新角色
- `Role:Edit` - 编辑角色信息
- `Role:Delete` - 删除角色
- `Role:Manage` - 完全管理角色

### 权限管理权限
- `Permission:View` - 查看权限信息
- `Permission:Manage` - 管理权限分配

## 依赖注入配置

使用扩展方法简化服务注册：

```csharp
// 基本注册
services.AddPermissionServices();

// 带配置的注册
services.AddPermissionServices(options =>
{
    options.EnablePermissionCache = true;
    options.PermissionCacheExpirationMinutes = 30;
    options.EnablePermissionChangeNotification = true;
    options.DefaultAdminRoleName = "Administrator";
});
```

## 使用示例

### 1. 在业务服务中使用权限检查

```csharp
public class CustomService : BasePermissionService
{
    public CustomService(
        IPermissionInterceptorService permissionInterceptor,
        IPermissionContextService permissionContext)
        : base(permissionInterceptor, permissionContext)
    {
    }

    [RequirePermission("CustomResource", "CustomAction")]
    public async Task<string> DoSomethingAsync()
    {
        await CheckPermissionAsync(); // 自动检查权限
        
        // 或者手动检查特定权限
        await CheckPermissionAsync("AnotherResource", "AnotherAction");
        
        return "操作成功";
    }
}
```

### 2. 在控制器或UI中设置用户上下文

```csharp
public class DeviceController
{
    private readonly IPermissionContextService _permissionContext;
    private readonly IDeviceService _deviceService;

    public async Task<IActionResult> GetDevices()
    {
        // 设置当前用户（通常在认证中间件中完成）
        _permissionContext.SetCurrentUser(GetCurrentUserId());
        
        try
        {
            var devices = await _deviceService.GetAllDevicesAsync();
            return Ok(devices);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }
}
```

### 3. 监听权限变更

```csharp
public class UserSessionManager
{
    private readonly IPermissionChangeNotificationService _notificationService;

    public void StartSession(int userId)
    {
        // 订阅用户权限变更通知
        _notificationService.SubscribeUserPermissionChanges(userId, OnPermissionChanged);
    }

    private void OnPermissionChanged(PermissionChangedEventArgs args)
    {
        // 处理权限变更，例如刷新UI、重新加载菜单等
        Console.WriteLine($"权限变更: {args.ChangeType} - {args.Details}");
        
        // 可以触发UI更新或其他业务逻辑
        RefreshUserInterface();
    }

    public void EndSession(int userId)
    {
        // 取消订阅
        _notificationService.UnsubscribeUserPermissionChanges(userId);
    }
}
```

## 最佳实践

1. **权限粒度**: 根据业务需求合理设计权限粒度，避免过于细化或过于粗糙
2. **缓存策略**: 合理使用权限缓存，平衡性能和实时性
3. **异常处理**: 统一处理权限异常，提供友好的用户提示
4. **审计日志**: 记录权限变更和访问日志，便于审计和问题排查
5. **测试覆盖**: 编写完整的权限测试用例，确保权限控制的正确性

## 注意事项

1. 权限检查会增加一定的性能开销，建议在关键业务方法上使用
2. 权限缓存需要在权限变更时及时刷新，避免权限不一致
3. 实时通知机制需要考虑并发和异常处理
4. 在分布式环境中需要考虑权限数据的一致性问题