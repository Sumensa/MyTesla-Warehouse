using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 报警规则模型
    /// </summary>
    public class AlertRule
    {
        /// <summary>
        /// 规则ID
        /// </summary>
        public string Id { get; set; } = string.Empty;
        
        /// <summary>
        /// 规则名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
        
        /// <summary>
        /// 报警类型
        /// </summary>
        public AlertType Type { get; set; }
        
        /// <summary>
        /// 报警严重程度
        /// </summary>
        public AlertSeverity Severity { get; set; }
        
        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }
        
        /// <summary>
        /// 规则描述
        /// </summary>
        public string Description { get; set; } = string.Empty;
        
        /// <summary>
        /// 条件配置（JSON格式）
        /// </summary>
        public string ConditionConfig { get; set; } = string.Empty;
        
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAt { get; set; }
        
        /// <summary>
        /// 更新时间
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}