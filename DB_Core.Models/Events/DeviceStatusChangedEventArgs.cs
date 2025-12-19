using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.Events
{
    /// <summary>
    /// 设备状态变化事件参数
    /// </summary>
    public class DeviceStatusChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 旧状态
        /// </summary>
        public DeviceStatus OldStatus { get; set; }
        
        /// <summary>
        /// 新状态
        /// </summary>
        public DeviceStatus NewStatus { get; set; }
        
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
        /// <param name="deviceId">设备ID</param>
        /// <param name="oldStatus">旧状态</param>
        /// <param name="newStatus">新状态</param>
        /// <param name="reason">状态变化原因</param>
        public DeviceStatusChangedEventArgs(int deviceId, DeviceStatus oldStatus, DeviceStatus newStatus, string reason = "")
        {
            DeviceId = deviceId;
            OldStatus = oldStatus;
            NewStatus = newStatus;
            Reason = reason;
            Timestamp = DateTime.Now;
        }
    }
}