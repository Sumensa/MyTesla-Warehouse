using DB_Core.Models;
using DB_Core.Attributes;
using DB_Core.Models.Enums;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 设备信息模型
    /// </summary>
    [Table("Devices")]
    public class DeviceModels : BaseEntity
    {
        /// <summary>
        /// 设备ID
        /// </summary>
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        /// <summary>
        /// 设备名称
        /// </summary>
        [Column("device_name")]
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// 设备型号
        /// </summary>
        [Column("device_model")]
        public string Model { get; set; } = string.Empty;
        
        /// <summary>
        /// 序列号
        /// </summary>
        [Column("serial_number")]
        public string SerialNumber { get; set; } = string.Empty;
        
        /// <summary>
        /// 通信协议类型
        /// </summary>
        [Column("protocol_type")]
        public string ProtocolType { get; set; } = string.Empty;
        
        /// <summary>
        /// 连接配置（JSON格式存储连接参数）
        /// </summary>
        [Column("connection_config")]
        public string ConnectionConfig { get; set; } = string.Empty;
        
        /// <summary>
        /// 设备状态
        /// </summary>
        [Column("status")]
        public DeviceStatus Status { get; set; } = DeviceStatus.Offline;
        
        /// <summary>
        /// 设备描述
        /// </summary>
        [Column("description")]
        public string Description { get; set; } = string.Empty;
    }
}