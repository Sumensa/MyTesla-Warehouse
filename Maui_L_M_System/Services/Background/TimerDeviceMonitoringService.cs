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
    /// 基于定时器的设备监控服务
    /// </summary>
    public class TimerDeviceMonitoringService : TimerBasedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly MonitoringConfiguration _config;
        
        public override string ServiceName => "定时设备监控服务";
        protected override TimeSpan Interval => TimeSpan.FromMilliseconds(_config.SamplingInterval * 10); // 降低频率
        
        public TimerDeviceMonitoringService(
            IServiceProvider serviceProvider,
            ILogger<TimerDeviceMonitoringService> logger,
            IOptions<MonitoringConfiguration> config)
            : base(logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        public override async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var scope = _serviceProvider.CreateScope();
            var deviceService = scope.ServiceProvider.GetService<IDeviceService>();
            var monitoringService = scope.ServiceProvider.GetService<IMonitoringService>();
            
            if (deviceService == null || monitoringService == null)
            {
                return;
            }
            
            try
            {
                var devices = await deviceService.GetAllDevicesAsync();
                
                foreach (var device in devices)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;
                        
                    try
                    {
                        var isMonitoring = await monitoringService.IsMonitoringAsync(device.Id);
                        // 这里可以添加更多的设备健康检查逻辑
                    }
                    catch (Exception)
                    {
                        // 单个设备检查失败不应影响其他设备
                        continue;
                    }
                }
            }
            catch (Exception)
            {
                // 错误已在基类中记录
                throw;
            }
        }
    }
}