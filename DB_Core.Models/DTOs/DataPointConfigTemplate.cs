using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 数据点配置模板
    /// </summary>
    public class DataPointConfigTemplate
    {
        /// <summary>
        /// 协议类型
        /// </summary>
        public string ProtocolType { get; set; } = string.Empty;
        
        /// <summary>
        /// 地址格式说明
        /// </summary>
        public string AddressFormat { get; set; } = string.Empty;
        
        /// <summary>
        /// 地址示例
        /// </summary>
        public string[] AddressExamples { get; set; } = Array.Empty<string>();
        
        /// <summary>
        /// 支持的数据类型
        /// </summary>
        public DataType[] SupportedDataTypes { get; set; } = Array.Empty<DataType>();
        
        /// <summary>
        /// 验证规则
        /// </summary>
        public string[] ValidationRules { get; set; } = Array.Empty<string>();
        
        /// <summary>
        /// 默认访问类型
        /// </summary>
        public AccessType DefaultAccessType { get; set; }
        
        /// <summary>
        /// 配置字段
        /// </summary>
        public ConfigurationField[] ConfigurationFields { get; set; } = Array.Empty<ConfigurationField>();
    }
}