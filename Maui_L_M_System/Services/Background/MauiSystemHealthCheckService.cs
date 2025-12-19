using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Maui_L_M_System.Services.Configuration;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;

namespace Maui_L_M_System.Services.Background
{
    /// <summary>
    /// MAUI兼容的系统健康检查服务
    /// </summary>
    public class MauiSystemHealthCheckService : IBackgroundTaskService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MauiSystemHealthCheckService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);
        private CancellationTokenSource _cancellationTokenSource;
        private Task _executingTask;
        
        // 健康检查阈值
        private const long MaxMemoryUsageBytes = 500 * 1024 * 1024; // 500MB
        private const long MaxDiskUsageBytes = 1024 * 1024 * 1024; // 1GB
        
        public string ServiceName => "系统健康检查服务";
        public bool IsRunning { get; private set; }
        
        public MauiSystemHealthCheckService(
            IServiceProvider serviceProvider,
            ILogger<MauiSystemHealthCheckService> logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("启动 {ServiceName}，检查间隔: {Interval}", ServiceName, _checkInterval);
            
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
                    await PerformHealthCheckAsync();
                    await Task.Delay(_checkInterval, cancellationToken);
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
                    await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
                }
            }
        }
        
        private async Task PerformHealthCheckAsync()
        {
            _logger.LogDebug("开始执行系统健康检查");
            
            try
            {
                // 检查内存使用情况
                await CheckMemoryUsageAsync();
                
                // 检查磁盘使用情况
                await CheckDiskUsageAsync();
                
                // 检查数据库连接
                await CheckDatabaseConnectionAsync();
                
                _logger.LogDebug("系统健康检查完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "系统健康检查执行失败");
                throw;
            }
        }
        
        private async Task CheckMemoryUsageAsync()
        {
            try
            {
                var process = Process.GetCurrentProcess();
                var memoryUsage = process.WorkingSet64;
                
                _logger.LogDebug("当前内存使用: {MemoryUsage:N0} bytes", memoryUsage);
                
                if (memoryUsage > MaxMemoryUsageBytes)
                {
                    _logger.LogWarning("内存使用过高: {MemoryUsage:N0} bytes (阈值: {Threshold:N0} bytes)", 
                        memoryUsage, MaxMemoryUsageBytes);
                    
                    // 触发垃圾回收
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    
                    _logger.LogInformation("已执行垃圾回收以释放内存");
                }
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "检查内存使用情况时发生错误");
            }
        }
        
        private async Task CheckDiskUsageAsync()
        {
            try
            {
                var appDataPath = FileSystem.AppDataDirectory;
                var directoryInfo = new DirectoryInfo(appDataPath);
                
                if (directoryInfo.Exists)
                {
                    var totalSize = GetDirectorySize(directoryInfo);
                    
                    _logger.LogDebug("应用数据目录大小: {DiskUsage:N0} bytes", totalSize);
                    
                    if (totalSize > MaxDiskUsageBytes)
                    {
                        _logger.LogWarning("磁盘使用过高: {DiskUsage:N0} bytes (阈值: {Threshold:N0} bytes)", 
                            totalSize, MaxDiskUsageBytes);
                        
                        // 触发数据清理
                        await TriggerDataCleanupAsync();
                    }
                }
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "检查磁盘使用情况时发生错误");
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
                    // 尝试执行一个简单的数据库查询来检查连接
                    var devices = await deviceService.GetAllDevicesAsync();
                    _logger.LogDebug("数据库连接检查成功，设备数量: {DeviceCount}", devices?.Count() ?? 0);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "数据库连接检查失败");
                
                // 尝试重新初始化数据库连接
                await AttemptDatabaseRecoveryAsync();
            }
        }
        
        private long GetDirectorySize(DirectoryInfo directoryInfo)
        {
            long size = 0;
            
            try
            {
                // 计算文件大小
                foreach (var file in directoryInfo.GetFiles())
                {
                    size += file.Length;
                }
                
                // 递归计算子目录大小
                foreach (var subDirectory in directoryInfo.GetDirectories())
                {
                    size += GetDirectorySize(subDirectory);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "计算目录大小时发生错误: {Directory}", directoryInfo.FullName);
            }
            
            return size;
        }
        
        private async Task TriggerDataCleanupAsync()
        {
            try
            {
                _logger.LogInformation("触发数据清理以释放磁盘空间");
                
                using var scope = _serviceProvider.CreateScope();
                var analysisService = scope.ServiceProvider.GetService<DB_Core.Models.Interfaces.Services.IAnalysisService>();
                
                if (analysisService != null)
                {
                    await analysisService.CleanupExpiredDataAsync();
                    _logger.LogInformation("数据清理完成");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "触发数据清理时发生错误");
            }
        }
        
        private async Task AttemptDatabaseRecoveryAsync()
        {
            try
            {
                _logger.LogInformation("尝试恢复数据库连接");
                
                // 这里可以实现数据库连接恢复逻辑
                // 例如重新创建连接池、检查数据库文件完整性等
                
                await Task.Delay(TimeSpan.FromSeconds(5)); // 模拟恢复过程
                
                _logger.LogInformation("数据库连接恢复尝试完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "数据库连接恢复失败");
            }
        }
    }
}