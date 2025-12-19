using System;

namespace CommunicationLibrary.Events
{
    /// <summary>
    /// 通信错误事件参数
    /// </summary>
    public class CommunicationErrorEventArgs : EventArgs
    {
        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;
        
        /// <summary>
        /// 异常对象
        /// </summary>
        public Exception Exception { get; set; }
        
        /// <summary>
        /// 错误发生时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 错误类型
        /// </summary>
        public string ErrorType { get; set; } = string.Empty;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        /// <param name="exception">异常对象</param>
        /// <param name="errorType">错误类型</param>
        public CommunicationErrorEventArgs(string errorMessage, Exception exception = null, string errorType = "")
        {
            ErrorMessage = errorMessage;
            Exception = exception;
            ErrorType = errorType;
            Timestamp = DateTime.Now;
        }
    }
}