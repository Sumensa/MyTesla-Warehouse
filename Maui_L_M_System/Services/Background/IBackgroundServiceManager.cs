using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Background
{
    public interface IBackgroundServiceManager
    {
        /// <summary>
        /// 启动所有后台服务
        /// </summary>
        Task StartAllServicesAsync();
        
        /// <summary>
        /// 停止所有后台服务
        /// </summary>
        Task StopAllServicesAsync();
        
        /// <summary>
        /// 启动特定的后台服务
        /// </summary>
        Task StartServiceAsync<T>() where T : class, IBackgroundTaskService;
        
        /// <summary>
        /// 停止特定的后台服务
        /// </summary>
        Task StopServiceAsync<T>() where T : class, IBackgroundTaskService;
        
        /// <summary>
        /// 检查服务是否正在运行
        /// </summary>
        bool IsServiceRunning<T>() where T : class, IBackgroundTaskService;
    }
}