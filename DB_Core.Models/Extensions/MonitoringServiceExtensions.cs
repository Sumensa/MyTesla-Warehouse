using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DB_Core.Models.Extensions
{
    /// <summary>
    /// 监控服务扩展方法
    /// </summary>
    public static class MonitoringServiceExtensions
    {
        /// <summary>
        /// 添加监控服务
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddMonitoringServices(this IServiceCollection services)
        {
            // 注册通讯服务
            services.AddScoped<ICommunicationService, CommunicationService>();
            
            // 注册监控服务
            services.AddScoped<IMonitoringService, MonitoringService>();
            
            return services;
        }
    }
}