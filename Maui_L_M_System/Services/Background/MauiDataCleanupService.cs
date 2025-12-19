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
    /// MAUI兼容的数据清理后台服务
    /// </summary>
    public class MauiDataCleanupService : IBackgroundTaskService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MauiDataCleanupService> _logger;
        private readonly DataRetentionConfiguration _config;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _executingTask;
        
        public string ServiceName => "数据清理服务";
        public bool IsRunning { get; private set; }
        
        public MauiDataCleanupService(
            IServiceProvider serviceProvider,
            ILogger<MauiDataCleanupService> logger,
            IOptions<DataRetentionConfiguration> config)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("启动 {ServiceName}，清理间隔: {Interval}", ServiceName, _config.CleanupInterval);
            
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
                    await PerformCleanupAsync();
                    await Task.Delay(_config.CleanupInterval, cancellationToken);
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
                    await Task.Delay(TimeSpan.FromMinutes(5), cancellationToken);
                }
            }
        }
        
        private async Task PerformCleanupAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var analysisService = scope.ServiceProvider.GetService<IAnalysisService>();
            
            if (analysisService == null)
            {
                _logger.LogWarning("无法获取分析服务，跳过数据清理");
                return;
            }
            
            _logger.LogInformation("开始执行数据清理任务");
            
            try
            {
                await analysisService.CleanupExpiredDataAsync();
                _logger.LogInformation("数据清理任务完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "数据清理任务执行失败");
                throw;
            }
        }
    }
}