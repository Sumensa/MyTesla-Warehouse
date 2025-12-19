# 自动刷新机制说明

## 概述

本系统采用统一的自动刷新机制来处理所有需要定时更新的ViewModel。该机制基于[GlobalBackgroundUpdateService](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/Services/GlobalBackgroundUpdateService.cs#L8-L13)和[BaseRefreshableViewModel](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L13-L17)实现，提供了线程安全的后台数据更新和UI线程安全的界面更新。

## 核心组件

### 1. GlobalBackgroundUpdateService
全局后台更新服务，负责管理所有注册的更新任务。

**主要功能：**
- 注册/注销更新任务
- 启用/禁用更新任务
- 更新任务执行间隔
- 立即执行指定任务
- 线程安全的UI更新方法

### 2. BaseRefreshableViewModel
可刷新的基础ViewModel，所有需要自动刷新功能的ViewModel都应该继承此类。

**主要功能：**
- 自动注册和管理后台更新任务
- 提供UI线程安全的更新方法
- 统一的资源释放机制

## 使用方法

### 1. 创建可刷新的ViewModel

```csharp
public class MyViewModel : BaseRefreshableViewModel
{
    public MyViewModel(GlobalBackgroundUpdateService backgroundUpdateService) 
        : base(backgroundUpdateService)
    {
        // 注册后台更新任务，每5秒执行一次，初始不启用
        RegisterBackgroundUpdate(5, false);
    }
    
    /// <summary>
    /// 实现后台更新逻辑
    /// </summary>
    protected override async Task OnBackgroundUpdateAsync()
    {
        // 在后台线程执行数据更新逻辑
        var newData = await GetDataFromServerAsync();
        
        // 更新UI需要切换到主线程
        await UpdateUICollectionAsync(() =>
        {
            // 在这里更新UI属性
            MyProperty = newData;
        });
    }
}
```

### 2. 启用/禁用自动刷新

```csharp
// 启用自动刷新
SetBackgroundUpdateEnabled(true);

// 禁用自动刷新
SetBackgroundUpdateEnabled(false);
```

### 3. 更新刷新间隔

```csharp
// 更新刷新间隔为10秒
UpdateBackgroundInterval(10);
```

### 4. 立即执行更新

```csharp
// 立即执行后台更新
await ExecuteBackgroundUpdateImmediately();
```

## 最佳实践

### 1. 线程安全
- 后台更新逻辑在后台线程执行
- UI更新必须通过[UpdateUICollectionAsync](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L68-L71)方法在主线程执行

### 2. 资源管理
- 所有继承[BaseRefreshableViewModel](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L13-L17)的ViewModel都实现了IDisposable接口
- 确保在适当的时候调用Dispose方法释放资源

### 3. 错误处理
- 后台更新任务的异常会被捕获并记录，不会影响其他任务
- 建议在[OnBackgroundUpdateAsync](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L67-L67)方法中添加适当的错误处理逻辑

## 现有实现

目前以下ViewModel已集成自动刷新机制：
1. [MonitoringViewModel](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/MonitoringViewModel.cs#L30-L43) - 设备监控数据自动刷新
2. [DeviceManagementViewModel](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/DeviceManagementViewModel.cs#L13-L454) - 设备列表自动刷新

## 扩展新的自动刷新ViewModel

要创建新的支持自动刷新的ViewModel，请按照以下步骤：

1. 让ViewModel继承[BaseRefreshableViewModel](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L13-L17)
2. 在构造函数中调用基类构造函数并注册更新任务
3. 实现[OnBackgroundUpdateAsync](file:///d:/1111111111111111111111111/Maui_L_M_System/Maui_L_M_System/Maui_L_M_System/ViewModels/BaseRefreshableViewModel.cs#L67-L67)方法
4. 在MauiProgramExtensions.cs中正确注册服务依赖