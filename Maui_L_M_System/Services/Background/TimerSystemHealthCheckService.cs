using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;

namespace Maui_L_M_System.Services.Background
{
    /// <summary>
    /// 基于定时器的系统健康检查服务
    /// </summary>
    public class TimerSystemHealthCheckService : TimerBasedService
    {
        private readonly IServiceProvider _serviceProvider;
        
        public override string ServiceName => "定时系统健康检查服务";
        protected override TimeSpan Interval => TimeSpan.FromMinutes(5);
        
        // 健康检查阈值
        private const long MaxMemoryUsageBytes = 500 * 1024 * 1024; // 500MB
        
        public TimerSystemHealthCheckService(
            IServiceProvider serviceProvider,
            ILogger<TimerSystemHealthCheckService> logger)
            : base(logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        }
        
        public override async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                // 检查内存使用情况
                CheckMemoryUsage();
                
                // 检查磁盘使用情况
                CheckDiskUsage();
                
                // 检查数据库连接
                await CheckDatabaseConnectionAsync();
            }
            catch (Exception)
            {
                // 错误已在基类中记录
                throw;
            }
        }
        
        private void CheckMemoryUsage()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var memoryUsage = process.WorkingSet64;
                
                if (memoryUsage > MaxMemoryUsageBytes)
                {
                    // 触发垃圾回收
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                }
            }
            catch (Exception)
            {
                // 忽略内存检查错误
            }
        }
        
        private void CheckDiskUsage()
        {
            try
            {
                var appDataPath = FileSystem.AppDataDirectory;
                var directoryInfo = new DirectoryInfo(appDataPath);
                
                if (directoryInfo.Exists)
                {
                    // 简单的磁盘使用检查
                    var files = directoryInfo.GetFiles("*", SearchOption.AllDirectories);
                    // 这里可以添加更多的磁盘清理逻辑
                }
            }
            catch (Exception)
            {
                // 忽略磁盘检查错误
            }
        }
        
        private async Task CheckDatabaseConnectionAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var deviceService = scope.ServiceProvider.GetService<DB_Core.Models.Interfaces.Services.IDeviceService>();
                
                if (deviceService != null)
                {
                    // 简单的数据库连接检查
                    await deviceService.GetAllDevicesAsync();
                }
            }
            catch (Exception)
            {
                // 数据库连接检查失败，但不抛出异常
            }
        }
    }
}