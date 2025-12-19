using Maui_L_M_System.ViewModels;
using DB_Core.Models.Interfaces.Services;
using System;
using System.Threading.Tasks;

namespace Maui_L_M_System.Examples
{
    /// <summary>
    /// MonitoringViewModel使用示例
    /// </summary>
    //public class MonitoringViewModelUsage
    //{
    //    /// <summary>
    //    /// 基本使用示例
    //    /// </summary>
    //    public async Task BasicUsageExample(IDeviceService deviceService, IMonitoringService monitoringService = null)
    //    {
    //        // 创建MonitoringViewModel实例（现在支持IDisposable）
    //        using var viewModel = new MonitoringViewModel(deviceService, monitoringService);

    //        try
    //        {
    //            // 初始化ViewModel
    //            await viewModel.InitializeAsync();
                
    //            Console.WriteLine($"加载了 {viewModel.Devices.Count} 个设备");
                
    //            // 选择第一个设备
    //            if (viewModel.Devices.Count > 0)
    //            {
    //                viewModel.SelectedDevice = viewModel.Devices[0];
    //                Console.WriteLine($"选择设备: {viewModel.SelectedDevice.Name}");
                    
    //                // 等待设备连接初始化
    //                await Task.Delay(2000);
                    
    //                Console.WriteLine($"设备连接状态: {viewModel.DeviceConnectionStatus}");
                    
    //                // 开始监控
    //                if (viewModel.StartMonitoringCommand.CanExecute(null))
    //                {
    //                    await ((Command)viewModel.StartMonitoringCommand).ExecuteAsync(null);
    //                    Console.WriteLine("监控已启动");
                        
    //                    // 等待一段时间让数据更新
    //                    await Task.Delay(5000);
                        
    //                    Console.WriteLine($"实时数据点数量: {viewModel.RealTimeData.Count}");
    //                    Console.WriteLine($"良好质量数据: {viewModel.GoodQualityCount}");
    //                    Console.WriteLine($"异常质量数据: {viewModel.BadQualityCount}");
    //                    Console.WriteLine($"报警数量: {viewModel.Alerts.Count}");
                        
    //                    // 手动刷新数据
    //                    if (viewModel.RefreshDataCommand.CanExecute(null))
    //                    {
    //                        await ((Command)viewModel.RefreshDataCommand).ExecuteAsync(null);
    //                        Console.WriteLine("数据已刷新");
    //                    }
                        
    //                    // 停止监控
    //                    if (viewModel.StopMonitoringCommand.CanExecute(null))
    //                    {
    //                        await ((Command)viewModel.StopMonitoringCommand).ExecuteAsync(null);
    //                        Console.WriteLine("监控已停止");
    //                    }
    //                }
    //                else
    //                {
    //                    Console.WriteLine("无法启动监控，请检查设备状态");
    //                }
    //            }
    //            else
    //            {
    //                Console.WriteLine("没有可用的设备");
    //            }
    //        }
    //        catch (Exception ex)
    //        {
    //            Console.WriteLine($"操作异常: {ex.Message}");
    //        }
    //        // using语句会自动调用Dispose()，释放ModbusTCP连接等资源
    //    }

    //    /// <summary>
    //    /// 多设备监控示例
    //    /// </summary>
    //    public async Task MultiDeviceMonitoringExample(IDeviceService deviceService)
    //    {
    //        var monitoringTasks = new List<Task>();
    //        var viewModels = new List<MonitoringViewModel>();

    //        try
    //        {
    //            // 获取所有在线设备
    //            var devices = await deviceService.GetAllDevicesAsync();
    //            var onlineDevices = devices.Where(d => d.Status == DB_Core.Models.Enums.DeviceStatus.Online).Take(3);

    //            foreach (var device in onlineDevices)
    //            {
    //                var viewModel = new MonitoringViewModel(deviceService);
    //                viewModels.Add(viewModel);

    //                // 为每个设备启动独立的监控任务
    //                var task = Task.Run(async () =>
    //                {
    //                    try
    //                    {
    //                        await viewModel.InitializeAsync();
    //                        viewModel.SelectedDevice = device;
                            
    //                        // 等待连接初始化
    //                        await Task.Delay(1000);
                            
    //                        if (viewModel.StartMonitoringCommand.CanExecute(null))
    //                        {
    //                            await ((Command)viewModel.StartMonitoringCommand).ExecuteAsync(null);
    //                            Console.WriteLine($"设备 {device.Name} 监控已启动");
                                
    //                            // 运行监控5分钟
    //                            await Task.Delay(TimeSpan.FromMinutes(5));
                                
    //                            if (viewModel.StopMonitoringCommand.CanExecute(null))
    //                            {
    //                                await ((Command)viewModel.StopMonitoringCommand).ExecuteAsync(null);
    //                                Console.WriteLine($"设备 {device.Name} 监控已停止");
    //                            }
    //                        }
    //                    }
    //                    catch (Exception ex)
    //                    {
    //                        Console.WriteLine($"设备 {device.Name} 监控异常: {ex.Message}");
    //                    }
    //                });

    //                monitoringTasks.Add(task);
    //            }

    //            // 等待所有监控任务完成
    //            await Task.WhenAll(monitoringTasks);
    //            Console.WriteLine("所有设备监控完成");
    //        }
    //        finally
    //        {
    //            // 释放所有ViewModel资源
    //            foreach (var viewModel in viewModels)
    //            {
    //                viewModel.Dispose();
    //            }
    //        }
    //    }

    //    /// <summary>
    //    /// 事件处理示例
    //    /// </summary>
    //    public async Task EventHandlingExample(IDeviceService deviceService)
    //    {
    //        using var viewModel = new MonitoringViewModel(deviceService);

    //        // 订阅属性变化事件
    //        viewModel.PropertyChanged += (sender, e) =>
    //        {
    //            switch (e.PropertyName)
    //            {
    //                case nameof(viewModel.IsMonitoring):
    //                    Console.WriteLine($"监控状态变化: {viewModel.MonitoringStatusText}");
    //                    break;
    //                case nameof(viewModel.DeviceConnectionStatus):
    //                    Console.WriteLine($"设备连接状态: {viewModel.DeviceConnectionStatus}");
    //                    break;
    //                case nameof(viewModel.LastUpdateTime):
    //                    Console.WriteLine($"数据更新时间: {viewModel.LastUpdateTime:HH:mm:ss}");
    //                    break;
    //            }
    //        };

    //        // 监听实时数据变化
    //        viewModel.RealTimeData.CollectionChanged += (sender, e) =>
    //        {
    //            if (e.NewItems != null)
    //            {
    //                foreach (var item in e.NewItems)
    //                {
    //                    Console.WriteLine($"新增数据点: {item}");
    //                }
    //            }
    //        };

    //        // 监听报警变化
    //        viewModel.Alerts.CollectionChanged += (sender, e) =>
    //        {
    //            if (e.NewItems != null)
    //            {
    //                foreach (var alert in e.NewItems)
    //                {
    //                    Console.WriteLine($"新报警: {alert}");
    //                }
    //            }
    //        };

    //        await viewModel.InitializeAsync();
            
    //        if (viewModel.Devices.Count > 0)
    //        {
    //            viewModel.SelectedDevice = viewModel.Devices[0];
    //            await Task.Delay(2000);
                
    //            if (viewModel.StartMonitoringCommand.CanExecute(null))
    //            {
    //                await ((Command)viewModel.StartMonitoringCommand).ExecuteAsync(null);
                    
    //                // 运行监控并观察事件
    //                await Task.Delay(TimeSpan.FromMinutes(2));
                    
    //                if (viewModel.StopMonitoringCommand.CanExecute(null))
    //                {
    //                    await ((Command)viewModel.StopMonitoringCommand).ExecuteAsync(null);
    //                }
    //            }
    //        }
    //    }

    //    /// <summary>
    //    /// 配置管理示例
    //    /// </summary>
    //    public async Task ConfigurationExample(IDeviceService deviceService)
    //    {
    //        using var viewModel = new MonitoringViewModel(deviceService);

    //        await viewModel.InitializeAsync();

    //        // 配置数据保存策略
    //        viewModel.SelectedDataRetentionOption = "90天";
    //        Console.WriteLine($"数据保存天数: {viewModel.DataRetentionDays}");

    //        // 配置刷新间隔
    //        viewModel.RefreshInterval = 10; // 10秒
    //        Console.WriteLine($"刷新间隔: {viewModel.RefreshInterval}秒");

    //        // 启用/禁用自动刷新
    //        viewModel.AutoRefreshEnabled = true;
    //        Console.WriteLine($"自动刷新: {(viewModel.AutoRefreshEnabled ? "启用" : "禁用")}");

    //        if (viewModel.Devices.Count > 0)
    //        {
    //            viewModel.SelectedDevice = viewModel.Devices[0];
                
    //            if (viewModel.StartMonitoringCommand.CanExecute(null))
    //            {
    //                await ((Command)viewModel.StartMonitoringCommand).ExecuteAsync(null);
                    
    //                // 运行一段时间观察自动刷新
    //                await Task.Delay(TimeSpan.FromMinutes(1));
                    
    //                // 动态修改刷新间隔
    //                viewModel.RefreshInterval = 5; // 改为5秒
    //                Console.WriteLine("刷新间隔已修改为5秒");
                    
    //                await Task.Delay(TimeSpan.FromSeconds(30));
                    
    //                if (viewModel.StopMonitoringCommand.CanExecute(null))
    //                {
    //                    await ((Command)viewModel.StopMonitoringCommand).ExecuteAsync(null);
    //                }
    //            }
    //        }
    //    }
    //}

    /// <summary>
    /// Command扩展方法，用于异步执行
    /// </summary>
    public static class CommandExtensions
    {
        public static async Task ExecuteAsync(this Command command, object parameter = null)
        {
            if (command.CanExecute(parameter))
            {
                command.Execute(parameter);
                // 如果Command内部是异步的，这里可能需要等待
                await Task.Delay(100); // 给异步操作一点时间
            }
        }
    }
}