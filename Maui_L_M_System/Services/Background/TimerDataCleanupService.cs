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
    /// 基于定时器的数据清理服务
    /// </summary>
    public class TimerDataCleanupService : TimerBasedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly DataRetentionConfiguration _config;
        
        public override string ServiceName => "定时数据清理服务";
        protected override TimeSpan Interval => _config.CleanupInterval;
        
        public TimerDataCleanupService(
            IServiceProvider serviceProvider,
            ILogger<TimerDataCleanupService> logger,
            IOptions<DataRetentionConfiguration> config)
            : base(logger)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
        }
        
        public override async Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            using var scope = _serviceProvider.CreateScope();
            var analysisService = scope.ServiceProvider.GetService<IAnalysisService>();
            
            if (analysisService == null)
            {
                return;
            }
            
            try
            {
                await analysisService.CleanupExpiredDataAsync();
            }
            catch (Exception)
            {
                // 错误已在基类中记录
                throw;
            }
        }
    }
}