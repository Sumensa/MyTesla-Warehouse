using DB_Core.Models;
using DB_Core.Attributes;
using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 历史数据模型
    /// </summary>
    [Table("HistoricalData")]
    public class HistoricalData : BaseEntity
    {
        /// <summary>
        /// 历史数据ID
        /// </summary>
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public long Id { get; set; }
        
        /// <summary>
        /// 设备ID
        /// </summary>
        [Column("device_id")]
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 数据点ID
        /// </summary>
        [Column("data_point_id")]
        public int DataPointId { get; set; }
        
        /// <summary>
        /// 数据值
        /// </summary>
        [Column("value")]
        public string Value { get; set; } = string.Empty;
        
        /// <summary>
        /// 时间戳
        /// </summary>
        [Column("timestamp")]
        public DateTime Timestamp { get; set; }
        
        /// <summary>
        /// 数据质量
        /// </summary>
        [Column("quality")]
        public DataQuality Quality { get; set; }
    }
}