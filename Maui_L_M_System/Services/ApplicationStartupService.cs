using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace Maui_L_M_System.Services
{
    public interface IApplicationStartupService
    {
        Task InitializeAsync();
    }

    public class ApplicationStartupService : IApplicationStartupService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ApplicationStartupService> _logger;

        public ApplicationStartupService(IServiceProvider serviceProvider, ILogger<ApplicationStartupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            try
            {
                _logger.LogInformation("开始应用程序初始化...");

                // 1. 初始化数据库
                using var scope = _serviceProvider.CreateScope();
                var dbInitService = scope.ServiceProvider.GetRequiredService<DatabaseInitializationService>();
                await dbInitService.InitializeDatabaseAsync();

                // 2. 初始化系统配置
                var configService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
                await configService.InitializeDefaultConfigurationsAsync();

                _logger.LogInformation("应用程序初始化完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "应用程序初始化失败");
                throw;
            }
        }
    }
}