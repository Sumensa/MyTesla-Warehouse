using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Startup
{
    public interface IStartupService
    {
        /// <summary>
        /// 初始化应用程序
        /// </summary>
        Task InitializeAsync();
        
        /// <summary>
        /// 初始化数据库
        /// </summary>
        Task InitializeDatabaseAsync();
        
        /// <summary>
        /// 验证系统配置
        /// </summary>
        Task<bool> ValidateConfigurationAsync();
        
        /// <summary>
        /// 清理临时文件
        /// </summary>
        Task CleanupTempFilesAsync();
    }
}