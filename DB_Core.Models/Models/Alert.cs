using DB_Core.Models.Enums;
using System;

namespace DB_Core.Models.Models
{
    /// <summary>
    /// 报警模型
    /// </summary>
    public class Alert
    {
        /// <summary>
        /// 报警ID
        /// </summary>
        public string Id { get; set; } = string.Empty;
        
        /// <summary>
        /// 设备ID
        /// </summary>
        public int DeviceId { get; set; }
        
        /// <summary>
        /// 数据点ID（可选）
        /// </summary>
        public int? DataPointId { get; set; }
        
        /// <summary>
        /// 报警类型
        /// </summary>
        public AlertType Type { get; set; }
        
        /// <summary>
        /// 报警严重程度
        /// </summary>
        public AlertSeverity Severity { get; set; }
        
        /// <summary>
        /// 报警标题
        /// </summary>
        public string Title { get; set; } = string.Empty;
        
        /// <summary>
        /// 报警消息
        /// </summary>
        public string Message { get; set; } = string.Empty;
        
        /// <summary>
        /// 触发时间
        /// </summary>
        public DateTime TriggeredAt { get; set; }
        
        /// <summary>
        /// 是否已确认
        /// </summary>
        public bool IsAcknowledged { get; set; }
        
        /// <summary>
        /// 确认人
        /// </summary>
        public string AcknowledgedBy { get; set; } = string.Empty;
        
        /// <summary>
        /// 确认时间
        /// </summary>
        public DateTime? AcknowledgedAt { get; set; }
        
        /// <summary>
        /// 是否已清除
        /// </summary>
        public bool IsCleared { get; set; }
        
        /// <summary>
        /// 清除时间
        /// </summary>
        public DateTime? ClearedAt { get; set; }
        
        /// <summary>
        /// 附加数据
        /// </summary>
        public string AdditionalData { get; set; } = string.Empty;
    }
}