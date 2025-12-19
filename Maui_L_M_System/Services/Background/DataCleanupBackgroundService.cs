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
    /// 数据清理后台服务 - 定期清理过期的历史数据
    /// </summary>
    public class DataCleanupBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DataCleanupBackgroundService> _logger;
        private readonly DataRetentionConfiguration _config;
        
        public DataCleanupBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<DataCleanupBackgroundService> logger,
            IOptions<DataRetentionConfiguration> config)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("数据清理后台服务已启动，清理间隔: {Interval}", _config.CleanupInterval);
            
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformCleanupAsync();
                    await Task.Delay(_config.CleanupInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // 正常取消，不记录错误
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "数据清理过程中发生错误");
                    // 发生错误时等待较短时间后重试
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
            
            _logger.LogInformation("数据清理后台服务已停止");
        }
        
        private async Task PerformCleanupAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var analysisService = scope.ServiceProvider.GetRequiredService<IAnalysisService>();
            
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
        
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("正在停止数据清理后台服务...");
            await base.StopAsync(cancellationToken);
        }
    }
}