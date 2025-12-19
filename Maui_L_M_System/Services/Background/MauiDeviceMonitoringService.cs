using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Maui_L_M_System.Configuration;
using DB_Core.Models.Interfaces.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Background
{
    /// <summary>
    /// MAUI兼容的设备监控后台服务
    /// </summary>
    public class MauiDeviceMonitoringService : IBackgroundTaskService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MauiDeviceMonitoringService> _logger;
        private readonly MonitoringConfiguration _config;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _executingTask;
        
        public string ServiceName => "设备监控服务";
        public bool IsRunning { get; private set; }
        
        public MauiDeviceMonitoringService(
            IServiceProvider serviceProvider,
            ILogger<MauiDeviceMonitoringService> logger,
            IOptions<MonitoringConfiguration> config)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("启动 {ServiceName}，监控间隔: {Interval}ms", ServiceName, _config.SamplingInterval);
            
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _executingTask = ExecuteAsync(_cancellationTokenSource.Token);
            IsRunning = true;
            
            return _executingTask.IsCompleted ? _executingTask : Task.CompletedTask;
        }
        
        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            if (_executingTask == null)
                return;
                
            _logger.LogInformation("正在停止 {ServiceName}...", ServiceName);
            
            try
            {
                _cancellationTokenSource?.Cancel();
            }
            finally
            {
                await Task.WhenAny(_executingTask, Task.Delay(Timeout.Infinite, cancellationToken));
                IsRunning = false;
                _logger.LogInformation("{ServiceName} 已停止", ServiceName);
            }
        }
        
        public async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await PerformDeviceHealthCheckAsync();
                    await Task.Delay(_config.SamplingInterval, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // 正常取消，不记录错误
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "{ServiceName} 执行过程中发生错误", ServiceName);
                    // 发生错误时等待较短时间后重试
                    await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                }
            }
        }
        
        private async Task PerformDeviceHealthCheckAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var deviceService = scope.ServiceProvider.GetService<IDeviceService>();
            var monitoringService = scope.ServiceProvider.GetService<IMonitoringService>();
            
            if (deviceService == null || monitoringService == null)
            {
                _logger.LogWarning("无法获取必要的服务，跳过设备健康检查");
                return;
            }
            
            try
            {
                // 获取所有设备
                var devices = await deviceService.GetAllDevicesAsync();
                
                foreach (var device in devices)
                {
                    try
                    {
                        // 检查设备监控状态
                        var isMonitoring = await monitoringService.IsMonitoringAsync(device.Id);
                        
                        if (isMonitoring)
                        {
                            // 如果设备正在监控，检查其健康状况
                            _logger.LogDebug("设备 {DeviceId} ({DeviceName}) 监控状态正常", device.Id, device.Name);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "检查设备 {DeviceId} ({DeviceName}) 状态时发生错误", device.Id, device.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "执行设备健康检查时发生错误");
                throw;
            }
        }
    }
}