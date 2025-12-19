using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Background
{
    /// <summary>
    /// 基于定时器的后台服务基类
    /// </summary>
    public abstract class TimerBasedService : IBackgroundTaskService, IDisposable
    {
        private readonly ILogger _logger;
        private Timer _timer;
        private readonly SemaphoreSlim _semaphore;
        private bool _disposed = false;
        
        protected abstract TimeSpan Interval { get; }
        public abstract string ServiceName { get; }
        public bool IsRunning { get; private set; }
        
        protected TimerBasedService(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _semaphore = new SemaphoreSlim(1, 1);
        }
        
        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("启动定时服务: {ServiceName}, 间隔: {Interval}", ServiceName, Interval);
            
            _timer = new Timer(async _ => await ExecuteTimerCallbackAsync(), null, TimeSpan.Zero, Interval);
            IsRunning = true;
            
            return Task.CompletedTask;
        }
        
        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("停止定时服务: {ServiceName}", ServiceName);
            
            _timer?.Change(Timeout.Infinite, 0);
            
            // 等待当前执行完成
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                IsRunning = false;
            }
            finally
            {
                _semaphore.Release();
            }
        }
        
        public abstract Task ExecuteAsync(CancellationToken cancellationToken = default);
        
        private async Task ExecuteTimerCallbackAsync()
        {
            if (!await _semaphore.WaitAsync(100)) // 避免重叠执行
                return;
                
            try
            {
                await ExecuteAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "定时服务 {ServiceName} 执行时发生错误", ServiceName);
            }
            finally
            {
                _semaphore.Release();
            }
        }
        
        public void Dispose()
        {
            if (!_disposed)
            {
                _timer?.Dispose();
                _semaphore?.Dispose();
                _disposed = true;
            }
        }
    }
}