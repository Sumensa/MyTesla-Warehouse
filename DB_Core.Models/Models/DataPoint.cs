using Common.UtilitiesLibrary.Const;
using DB_Core.Attributes;
using DB_Core.Models;
using DB_Core.Models.Enums;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 数据点配置模型
    /// </summary>
    [Table("DataPoints")]
    public class DataPoint : BaseEntity
    {
        /// <summary>
        /// 数据点ID
        /// </summary>
        [Key(generationStrategy: IdGenerationStrategy.AutoIncrement)]
        public int Id { get; set; }
        
        /// <summary>
        /// 设备ID
        /// </summary>
        [Column("device_id")]
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 数据点名称
        /// </summary>
        [Column("point_name")]
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// 地址
        /// </summary>
        [Column("address")]
        public int Address { get; set; }
        
        /// <summary>
        /// 数据类型
        /// </summary>
        [Column("data_type")]
        public DataType DataType { get; set; }
        
        
        /// <summary>
        /// 功能码
        /// </summary>
        [Column("function_type")]
        public FunctionType FunctionType { get; set; }
        
        /// <summary>
        /// 访问类型（读、写、读写）
        /// </summary>
        [Column("access_type")]
        public AccessType AccessType { get; set; }
        
        /// <summary>
        /// 单位
        /// </summary>
        [Column("unit")]
        public string Unit { get; set; } = string.Empty;
        
        /// <summary>
        /// 描述
        /// </summary>
        [Column("description")]
        public string Description { get; set; } = string.Empty;
    }
}