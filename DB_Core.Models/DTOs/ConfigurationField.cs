using System;

namespace DB_Core.Models.DTOs
{
    /// <summary>
    /// 配置字段定义
    /// </summary>
    public class ConfigurationField
    {
        /// <summary>
        /// 字段名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;
        
        /// <summary>
        /// 字段类型 (text, number, select, checkbox)
        /// </summary>
        public string Type { get; set; } = string.Empty;
        
        /// <summary>
        /// 选项列表（用于select类型）
        /// </summary>
        public string[] Options { get; set; } = Array.Empty<string>();
        
        /// <summary>
        /// 最小值（用于number类型）
        /// </summary>
        public int? Min { get; set; }
        
        /// <summary>
        /// 最大值（用于number类型）
        /// </summary>
        public int? Max { get; set; }
        
        /// <summary>
        /// 最大长度（用于text类型）
        /// </summary>
        public int? MaxLength { get; set; }
        
        /// <summary>
        /// 是否必填
        /// </summary>
        public bool Required { get; set; } = true;
        
        /// <summary>
        /// 默认值
        /// </summary>
        public string DefaultValue { get; set; }
        
        /// <summary>
        /// 帮助文本
        /// </summary>
        public string HelpText { get; set; }
    }
}