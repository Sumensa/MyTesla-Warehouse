using DB_Core.Models.Models;
using System;

namespace DB_Core.Models.Events
{
    /// <summary>
    /// 报警触发事件参数
    /// </summary>
    public class AlertTriggeredEventArgs : EventArgs
    {
        /// <summary>
        /// 报警信息
        /// </summary>
        public Alert Alert { get; set; }
        
        /// <summary>
        /// 触发时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="alert">报警信息</param>
        public AlertTriggeredEventArgs(Alert alert)
        {
            Alert = alert;
            Timestamp = DateTime.Now;
        }
    }
}