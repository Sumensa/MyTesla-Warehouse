using DB_Core.Models.Interfaces.Services;
using DB_Core.Models.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DB_Core.Models.Extensions
{
    /// <summary>
    /// 数据分析服务扩展方法
    /// </summary>
    public static class AnalysisServiceExtensions
    {
        /// <summary>
        /// 添加数据分析服务
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddAnalysisServices(this IServiceCollection services)
        {
            // 注册Excel导出服务
            services.AddScoped<ExcelExportService>();
            
            // 注册数据导出服务
            services.AddScoped<DataExportService>();
            
            // 注册分析服务
            services.AddScoped<IAnalysisService, AnalysisService>();
            
            return services;
        }
    }
}