using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 实时数据项
    /// </summary>
    public class RealTimeDataItem
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }

        /// <summary>
        /// 数据点ID
        /// </summary>
        public int DataPointId { get; set; }
        
        
        /// <summary>
        /// 数据点名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// 数据值
        /// </summary>
        public object Value { get; set; }
        
        /// <summary>
        /// 单位
        /// </summary>
        public string Unit { get; set; } = string.Empty;
        
        /// <summary>
        /// 时间戳
        /// </summary>
        public DateTime Timestamp { get; set; }
        
        /// <summary>
        /// 数据质量
        /// </summary>
        public DataQuality Quality { get; set; }
    }
}