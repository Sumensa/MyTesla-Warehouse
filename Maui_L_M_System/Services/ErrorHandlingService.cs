using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using Maui_L_M_System.Exceptions;

namespace Maui_L_M_System.Services
{
    public class ErrorHandlingService : IErrorHandlingService
    {
        private readonly ILogger<ErrorHandlingService> _logger;
        
        public ErrorHandlingService(ILogger<ErrorHandlingService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        public async Task HandleExceptionAsync(Exception exception, string context = null)
        {
            try
            {
                var contextInfo = string.IsNullOrEmpty(context) ? "" : $" Context: {context}";
                
                switch (exception)
                {
                    case DeviceException deviceEx:
                        _logger.LogError(deviceEx, "设备错误 (设备ID: {DeviceId}){Context}", deviceEx.DeviceId, contextInfo);
                        break;
                        
                    case CommunicationException commEx:
                        _logger.LogError(commEx, "通信错误 (协议: {ProtocolName}){Context}", commEx.ProtocolName, contextInfo);
                        break;
                        
                    case DataValidationException dataEx:
                        _logger.LogWarning(dataEx, "数据验证错误 (字段: {FieldName}){Context}", dataEx.FieldName, contextInfo);
                        break;
                        
                    case UnauthorizedAccessException:
                        _logger.LogWarning(exception, "未授权访问{Context}", contextInfo);
                        break;
                        
                    case TimeoutException:
                        _logger.LogWarning(exception, "操作超时{Context}", contextInfo);
                        break;
                        
                    default:
                        if (IsCriticalError(exception))
                        {
                            _logger.LogCritical(exception, "严重错误{Context}", contextInfo);
                        }
                        else
                        {
                            _logger.LogError(exception, "未处理的错误{Context}", contextInfo);
                        }
                        break;
                }
                
                await Task.CompletedTask;
            }
            catch (Exception logException)
            {
                // 防止日志记录本身出错
                System.Diagnostics.Debug.WriteLine($"日志记录失败: {logException.Message}");
            }
        }
        
        public async Task<string> HandleExceptionWithMessageAsync(Exception exception, string context = null)
        {
            await HandleExceptionAsync(exception, context);
            
            return exception switch
            {
                DeviceException deviceEx => $"设备操作失败: {deviceEx.Message}",
                CommunicationException commEx => $"通信失败: {commEx.Message}",
                DataValidationException dataEx => $"数据验证失败: {dataEx.Message}",
                UnauthorizedAccessException => "您没有权限执行此操作",
                TimeoutException => "操作超时，请稍后重试",
                ArgumentException argEx => $"参数错误: {argEx.Message}",
                InvalidOperationException => "当前状态下无法执行此操作",
                _ => "操作失败，请稍后重试"
            };
        }
        
        public async Task LogWarningAsync(string message, string context = null)
        {
            try
            {
                var contextInfo = string.IsNullOrEmpty(context) ? "" : $" Context: {context}";
                _logger.LogWarning("{Message}{Context}", message, contextInfo);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"警告日志记录失败: {ex.Message}");
            }
        }
        
        public async Task LogInformationAsync(string message, string context = null)
        {
            try
            {
                var contextInfo = string.IsNullOrEmpty(context) ? "" : $" Context: {context}";
                _logger.LogInformation("{Message}{Context}", message, contextInfo);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"信息日志记录失败: {ex.Message}");
            }
        }
        
        public bool IsCriticalError(Exception exception)
        {
            return exception is OutOfMemoryException ||
                   exception is StackOverflowException ||
                   exception is AccessViolationException ||
                   exception is AppDomainUnloadedException ||
                   (exception is SystemException sysEx && sysEx.HResult == -2147467259); // E_FAIL
        }
    }
}