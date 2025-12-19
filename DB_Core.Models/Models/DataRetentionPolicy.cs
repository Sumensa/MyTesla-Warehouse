using DB_Core.Models;
using DB_Core.Attributes;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 数据保存策略模型
    /// </summary>
    [Table("DataRetentionPolicies")]
    public class DataRetentionPolicy : BaseEntity
    {
        /// <summary>
        /// 策略ID
        /// </summary>
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        /// <summary>
        /// 设备ID
        /// </summary>
        [Column("device_id")]
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 保存天数（-1表示永久保存）
        /// </summary>
        [Column("retention_days")]
        public int RetentionDays { get; set; }
        
        /// <summary>
        /// 采样间隔（毫秒）
        /// </summary>
        [Column("sampling_interval")]
        public int SamplingIntervalMs { get; set; }
        
        /// <summary>
        /// 是否启用
        /// </summary>
        [Column("is_enabled")]
        public bool IsEnabled { get; set; }
    }
}