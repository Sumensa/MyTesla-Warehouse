using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Background
{
    public class BackgroundServiceManager : IBackgroundServiceManager
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BackgroundServiceManager> _logger;
        private readonly ConcurrentDictionary<Type, IBackgroundTaskService> _services;
        private readonly CancellationTokenSource _cancellationTokenSource;
        
        public BackgroundServiceManager(
            IServiceProvider serviceProvider,
            ILogger<BackgroundServiceManager> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _services = new ConcurrentDictionary<Type, IBackgroundTaskService>();
            _cancellationTokenSource = new CancellationTokenSource();
        }
        
        public async Task StartAllServicesAsync()
        {
            _logger.LogInformation("启动所有后台服务...");
            
            try
            {
                // 启动数据清理服务
                await StartServiceAsync<TimerDataCleanupService>();
                
                // 启动设备监控服务
                await StartServiceAsync<TimerDeviceMonitoringService>();
                
                // 启动系统健康检查服务
                await StartServiceAsync<TimerSystemHealthCheckService>();
                
                _logger.LogInformation("所有后台服务启动完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动后台服务时发生错误");
                throw;
            }
        }
        
        public async Task StopAllServicesAsync()
        {
            _logger.LogInformation("停止所有后台服务...");
            
            try
            {
                _cancellationTokenSource.Cancel();
                
                var stopTasks = _services.Values.Select(service => service.StopAsync(_cancellationTokenSource.Token));
                await Task.WhenAll(stopTasks);
                
                _services.Clear();
                
                _logger.LogInformation("所有后台服务已停止");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "停止后台服务时发生错误");
            }
        }
        
        public async Task StartServiceAsync<T>() where T : class, IBackgroundTaskService
        {
            var serviceType = typeof(T);
            
            if (_services.ContainsKey(serviceType))
            {
                _logger.LogWarning("服务 {ServiceType} 已经在运行", serviceType.Name);
                return;
            }
            
            try
            {
                var service = _serviceProvider.GetRequiredService<T>();
                _services.TryAdd(serviceType, service);
                
                await service.StartAsync(_cancellationTokenSource.Token);
                
                _logger.LogInformation("后台服务 {ServiceName} 启动成功", service.ServiceName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "启动服务 {ServiceType} 时发生错误", serviceType.Name);
                throw;
            }
        }
        
        public async Task StopServiceAsync<T>() where T : class, IBackgroundTaskService
        {
            var serviceType = typeof(T);
            
            if (_services.TryRemove(serviceType, out var service))
            {
                try
                {
                    await service.StopAsync(_cancellationTokenSource.Token);
                    _logger.LogInformation("后台服务 {ServiceName} 停止成功", service.ServiceName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "停止服务 {ServiceType} 时发生错误", serviceType.Name);
                }
            }
        }
        
        public bool IsServiceRunning<T>() where T : class, IBackgroundTaskService
        {
            var serviceType = typeof(T);
            return _services.TryGetValue(serviceType, out var service) && service.IsRunning;
        }
    }
}