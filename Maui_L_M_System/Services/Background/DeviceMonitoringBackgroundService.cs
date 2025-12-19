using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
    /// 设备监控后台服务 - 监控设备连接状态和健康状况
    /// </summary>
    public class DeviceMonitoringBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DeviceMonitoringBackgroundService> _logger;
        private readonly MonitoringConfiguration _config;
        
        public DeviceMonitoringBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<DeviceMonitoringBackgroundService> logger,
            IOptions<MonitoringConfiguration> config)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("设备监控后台服务已启动，监控间隔: {Interval}ms", _config.SamplingInterval);
            
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformDeviceHealthCheckAsync();
                    await Task.Delay(_config.SamplingInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // 正常取消，不记录错误
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "设备监控过程中发生错误");
                    // 发生错误时等待较短时间后重试
                    await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                }
            }
            
            _logger.LogInformation("设备监控后台服务已停止");
        }
        
        private async Task PerformDeviceHealthCheckAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var deviceService = scope.ServiceProvider.GetRequiredService<IDeviceService>();
            var monitoringService = scope.ServiceProvider.GetRequiredService<IMonitoringService>();
            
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
                            // 这里可以添加更多的健康检查逻辑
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
        
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("正在停止设备监控后台服务...");
            await base.StopAsync(cancellationToken);
        }
    }
}