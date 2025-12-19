using System.Threading;
using System.Threading.Tasks;

namespace Maui_L_M_System.Services.Background
{
    public interface IBackgroundTaskService
    {
        /// <summary>
        /// 服务名称
        /// </summary>
        string ServiceName { get; }
        
        /// <summary>
        /// 服务是否正在运行
        /// </summary>
        bool IsRunning { get; }
        
        /// <summary>
        /// 启动服务
        /// </summary>
        Task StartAsync(CancellationToken cancellationToken = default);
        
        /// <summary>
        /// 停止服务
        /// </summary>
        Task StopAsync(CancellationToken cancellationToken = default);
        
        /// <summary>
        /// 执行服务任务
        /// </summary>
        Task ExecuteAsync(CancellationToken cancellationToken = default);
    }
}