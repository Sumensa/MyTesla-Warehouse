using System;

namespace CommunicationLibrary.Events
{
    /// <summary>
    /// 连接状态变化事件参数
    /// </summary>
    public class ConnectionStatusChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected { get; set; }
        
        /// <summary>
        /// 状态变化时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 状态变化原因
        /// </summary>
        public string Reason { get; set; } = string.Empty;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="isConnected">是否已连接</param>
        /// <param name="reason">状态变化原因</param>
        public ConnectionStatusChangedEventArgs(bool isConnected, string reason = "")
        {
            IsConnected = isConnected;
            Reason = reason;
            Timestamp = DateTime.Now;
        }
    }
}