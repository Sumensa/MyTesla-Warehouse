using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 设备报警状态模型
    /// </summary>
    public class DeviceAlertState
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 当前状态
        /// </summary>
        public DeviceStatus CurrentStatus { get; set; }
        
        /// <summary>
        /// 最后状态变化时间
        /// </summary>
        public DateTime LastStatusChange { get; set; }
        
        /// <summary>
        /// 状态变化原因
        /// </summary>
        public string StatusChangeReason { get; set; } = string.Empty;
        
        /// <summary>
        /// 最后数据接收时间
        /// </summary>
        public DateTime? LastDataReceived { get; set; }
        
        /// <summary>
        /// 最后通信错误时间
        /// </summary>
        public DateTime? LastCommunicationError { get; set; }
        
        /// <summary>
        /// 最后错误消息
        /// </summary>
        public string LastErrorMessage { get; set; } = string.Empty;
        
        /// <summary>
        /// 连续错误次数
        /// </summary>
        public int ConsecutiveErrorCount { get; set; }
        
        /// <summary>
        /// 离线持续时间（秒）
        /// </summary>
        public double OfflineDurationSeconds
        {
            get
            {
                if (CurrentStatus == DeviceStatus.Offline && LastStatusChange != default(DateTime))
                {
                    return (DateTime.Now - LastStatusChange).TotalSeconds;
                }
                return 0;
            }
        }
        
        /// <summary>
        /// 是否长时间离线
        /// </summary>
        public bool IsLongTimeOffline => OfflineDurationSeconds > 300; // 5分钟
        
        /// <summary>
        /// 数据接收超时
        /// </summary>
        public bool IsDataReceiveTimeout
        {
            get
            {
                if (!LastDataReceived.HasValue)
                    return false;
                
                return (DateTime.Now - LastDataReceived.Value).TotalSeconds > 60; // 1分钟
            }
        }
    }
}