using DB_Core.Models.DTOs;
using System;

namespace DB_Core.Models.Events
{
    /// <summary>
    /// 设备数据变化事件参数
    /// </summary>
    public class DeviceDataChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 实时数据项
        /// </summary>
        public RealTimeDataItem DataItem { get; set; }
        
        /// <summary>
        /// 变化时间戳
        /// </summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;
        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="deviceId">设备ID</param>
        /// <param name="dataItem">实时数据项</param>
        public DeviceDataChangedEventArgs(int deviceId, RealTimeDataItem dataItem)
        {
            DeviceId = deviceId;
            DataItem = dataItem;
            Timestamp = DateTime.Now;
        }
    }
}