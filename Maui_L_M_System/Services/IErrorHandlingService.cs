using System;
using System.Threading.Tasks;

namespace Maui_L_M_System.Services
{
    public interface IErrorHandlingService
    {
        /// <summary>
        /// 处理异常并记录日志
        /// </summary>
        Task HandleExceptionAsync(Exception exception, string context = null);
        
        /// <summary>
        /// 处理异常并返回用户友好的错误消息
        /// </summary>
        Task<string> HandleExceptionWithMessageAsync(Exception exception, string context = null);
        
        /// <summary>
        /// 记录警告信息
        /// </summary>
        Task LogWarningAsync(string message, string context = null);
        
        /// <summary>
        /// 记录信息
        /// </summary>
        Task LogInformationAsync(string message, string context = null);
        
        /// <summary>
        /// 检查是否为关键错误
        /// </summary>
        bool IsCriticalError(Exception exception);
    }
}